using System;
using System.Collections.Generic;
using System.Reflection;
using BehaviorEditor;
using Framework.Gameplay.Abilities;
using Framework.Gameplay.Abilities.BetterHSM.Combat;
using UnityEngine;

/// <summary>攻击循环段 80% 转出口径验证（2026-10-20 拍板）：真实 BehaviorExecutor 驱动归一化进度，
/// 逐拍断言圈内进度过八成即放行收招（不等整圈回绕）、留守期跨 0.8 与回绕均不转出、倒地豁免不读完成度。</summary>
public static class VerifyAttackExitGate
{
    private const string Tag = "[VerifyAttackExitGate]";
    // 拍长 0.1s、循环段时长 1s：一圈 10 拍，80% 在第 8 拍，断言对 80% 与整圈两种口径有 1~2 拍分辨力。
    private const float DT = 0.1f;

    // BetterHSMAbilityContext.Update 为 internal（仅 BetterHSMAbilityRuntime 应调），测试反射驱动。
    private static readonly MethodInfo HsmTick = typeof(BetterHSMAbilityContext)
        .GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);

    private static int _passed;
    private static int _failed;
    private static readonly List<UnityEngine.Object> Temp = new List<UnityEngine.Object>();

    /// <summary>run_script 入口：逐段验证并在失败时抛出（console 回读按 Tag grep）。</summary>
    public static string Run()
    {
        try
        {
            VerifyEarlyExit();
            VerifyHoldRhythm();
            VerifyDownedExempt();
        }
        finally
        {
            foreach (UnityEngine.Object item in Temp) if (item != null) UnityEngine.Object.DestroyImmediate(item);
            Temp.Clear();
        }
        if (_failed > 0)
        {
            Debug.LogError($"{Tag} EXITGATE-FAIL：{_passed}/{_passed + _failed} 通过，失败明细见上方 FAIL 行");
            throw new InvalidOperationException($"{Tag} {_failed} 项断言失败");
        }
        return $"EXITGATE-ALL-PASS {_passed}/{_passed + _failed}";
    }

    // ---------- 断言 A：清欲望后 80% 放行收招（耗时 < 整圈） ----------

    private static void VerifyEarlyExit()
    {
        Debug.Log($"{Tag} === A EarlyExit ===");
        AbilityOwnerContext owner;
        BetterHSMAbilityContext wrap;
        CharacterCombatStateContext ctx;
        BehaviorExecutor executor;
        (owner, wrap, ctx, executor) = CreateStation();

        // Idle→AttackStart：WantAttack 变更标脏，一拍换状态。
        ctx.WantAttack = true;
        MarkGate(owner);
        Beat(executor, wrap);
        Check("A1 WantAttack 置位进 AttackStart",
            wrap.CurrentStateType == typeof(CombatAttackStartState<CharacterCombatStateContext>));

        // Start 段 0.2s Once：三拍内停播完成，gate 放行进循环段。
        int guard = 0;
        while (wrap.CurrentStateType != typeof(CombatAttackingState<CharacterCombatStateContext>) && guard++ < 10)
            Beat(executor, wrap);
        Check("A2 Start 播完进 Attacking",
            wrap.CurrentStateType == typeof(CombatAttackingState<CharacterCombatStateContext>));

        // 循环段推进 4 拍（进度 ≈0.4~0.5）再清欲望：新口径 0.8 放行需 3~4 拍 +1 门控拍 ≤5；
        // 旧口径整圈回绕需 5~6 拍 +1 ≥6——guard ≤5 只在新口径下成立（对旧代码该断言必失败）。
        for (int i = 0; i < 4; i++) Beat(executor, wrap);
        float atClear = executor.NormalizedTime;
        ctx.WantAttack = false;
        MarkGate(owner);
        guard = 0;
        while (wrap.CurrentStateType != typeof(CombatAttackEndState<CharacterCombatStateContext>) && guard++ < 20)
            Beat(executor, wrap);
        Check("A3 清欲望后 80% 提前放行收招",
            wrap.CurrentStateType == typeof(CombatAttackEndState<CharacterCombatStateContext>) && guard <= 5);
        Debug.Log($"{Tag} 清欲望时圈内进度={atClear:F2} 转出耗时={guard} 拍");
    }

    // ---------- 断言 B：留守期跨 0.8 与整圈回绕均不转出 ----------

    private static void VerifyHoldRhythm()
    {
        Debug.Log($"{Tag} === B HoldRhythm ===");
        AbilityOwnerContext owner;
        BetterHSMAbilityContext wrap;
        CharacterCombatStateContext ctx;
        BehaviorExecutor executor;
        (owner, wrap, ctx, executor) = CreateStation();

        ctx.WantAttack = true;
        MarkGate(owner);
        Beat(executor, wrap);
        int guard = 0;
        while (wrap.CurrentStateType != typeof(CombatAttackingState<CharacterCombatStateContext>) && guard++ < 10)
            Beat(executor, wrap);

        // 持续留守 25 拍（2.5 圈）：0.8 两次越过与两次回绕都不得弹出，攻击节拍按整圈维持。
        bool stayed = true;
        for (int i = 0; i < 25; i++)
        {
            Beat(executor, wrap);
            stayed &= wrap.CurrentStateType == typeof(CombatAttackingState<CharacterCombatStateContext>);
        }
        Check("B1 留守期跨 0.8 与回绕均不转出", stayed);

        // 长期留守后清欲望仍能收招（圈内位置任意，20 拍内必有 0.8 放行点）。
        ctx.WantAttack = false;
        MarkGate(owner);
        guard = 0;
        while (wrap.CurrentStateType != typeof(CombatAttackEndState<CharacterCombatStateContext>) && guard++ < 20)
            Beat(executor, wrap);
        Check("B2 长期留守后欲望消失仍收招",
            wrap.CurrentStateType == typeof(CombatAttackEndState<CharacterCombatStateContext>));
    }

    // ---------- 断言 C：Downed 立即倒地豁免（不读 80% 完成度） ----------

    private static void VerifyDownedExempt()
    {
        Debug.Log($"{Tag} === C DownedExempt ===");
        AbilityOwnerContext owner;
        BetterHSMAbilityContext wrap;
        CharacterCombatStateContext ctx;
        BehaviorExecutor executor;
        (owner, wrap, ctx, executor) = CreateStation();

        ctx.WantAttack = true;
        MarkGate(owner);
        Beat(executor, wrap);
        int guard = 0;
        while (wrap.CurrentStateType != typeof(CombatAttackingState<CharacterCombatStateContext>) && guard++ < 10)
            Beat(executor, wrap);

        // 圈内早期（进度 ≈0.2，远未到 0.8）倒地：priority 50 豁免边立即转 Death，不等完成度。
        for (int i = 0; i < 2; i++) Beat(executor, wrap);
        float atDowned = executor.NormalizedTime;
        ctx.Downed = true;
        MarkGate(owner);
        Beat(executor, wrap);
        Check("C1 圈内早期倒地立即转 Death",
            wrap.CurrentStateType == typeof(CombatDeathState<CharacterCombatStateContext>));
        Debug.Log($"{Tag} 倒地时圈内进度={atDowned:F2}");
    }

    // ---------- 接线与驱动 ----------

    /// <summary>构建站姿七键全配的真实战斗站：内存 UnitConfig + 真执行器 + 注册方案（含门控入口登记）。</summary>
    private static (AbilityOwnerContext, BetterHSMAbilityContext, CharacterCombatStateContext, BehaviorExecutor)
        CreateStation()
    {
        UnitConfig config = ScriptableObject.CreateInstance<UnitConfig>();
        Temp.Add(config);
        // 循环段 1s（一圈 10 拍）；其余分段/常规键配 0.2s 短 Once 片段，保证 Start/End/Death 正常起停。
        foreach (string key in new[] { "NormalIdle", "Move", "MoveEndToNormal", "NormalAttackStart", "NormalAttackEnd", "Death" })
            config.BehaviorClips.Add(MakeClip(key, 0.2f, WrapMode.Once));
        config.BehaviorClips.Add(MakeClip("NormalAttacking", 1f, WrapMode.Loop));

        var root = new GameObject("AttackExitGateUnit");
        Temp.Add(root);
        var executor = new BehaviorExecutor(root);
        var owner = new AbilityOwnerContext(null);
        owner.Register(AbilityRuntimeDataType.Behavior, new BehaviorAbilityRuntimeData(executor, config, root));
        BetterHSMAbilityContext wrap = CharacterCombatRegistration.Create(owner);
        return (owner, wrap, ((BetterHSMAbilityContext<CharacterCombatStateContext>)wrap).TypedStateContext, executor);
    }

    /// <summary>构建内存行为片段：键名即 clip.name（运行时按名解析）。</summary>
    private static BehaviorClip MakeClip(string key, float duration, WrapMode wrap)
    {
        BehaviorClip clip = ScriptableObject.CreateInstance<BehaviorClip>();
        clip.name = key;
        clip.playbackSettings.duration = duration;
        clip.playbackSettings.wrapMode = wrap;
        Temp.Add(clip);
        return clip;
    }

    /// <summary>一拍：先推进表现进度（运行时由 BE 能力驱动，测试显式控制），再走 HSM 读进度与门控评估。</summary>
    private static void Beat(BehaviorExecutor executor, BetterHSMAbilityContext wrap)
    {
        executor.Tick(DT);
        HsmTick.Invoke(wrap, null);
    }

    /// <summary>镜像驱动的变更标脏入口：标志写完手动唤醒门控层。</summary>
    private static void MarkGate(AbilityOwnerContext owner)
    {
        if (owner.TryGet(AbilityRuntimeDataType.HSMGate, out HSMGateRuntimeData gate)) gate.MarkGatedDirty();
    }

    private static void Check(string label, bool condition)
    {
        if (condition) _passed++; else _failed++;
        Debug.Log($"{Tag} {(condition ? "PASS " : "FAIL ")}{label}");
    }
}
