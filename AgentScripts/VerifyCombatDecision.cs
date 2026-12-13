using System;
using System.Collections.Generic;
using System.Reflection;
using BehaviorEditor;
using Core.Gear;
using Framework.Gameplay.Abilities;
using Framework.Gameplay.Abilities.BetterHSM.Combat;
using Framework.Gameplay.Abilities.Configuration;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Unit;
using UnityEngine;

/// <summary>
/// 批 3A→能力化新架构（④决策层）验证脚本：感知→标志→门控标脏→中断换状态全链推演。
/// 六段：①门控计数器（真实 PerceptionAbilityRuntime + 七叶带计数等形图——照 EnemyMeleeRegistration
/// 逐边同构，逐拍手推评估次数：门控冻结/滞留脏/分段 3 拍节奏/攻击链 Start→Attacking→End 全覆盖）→
/// ②敌人注册+感知+控制器全链（逼近→索敌→歼敌→回 Move/Idle；新阻挡语义下角色不在敌去路、
/// 敌恒 Move）→ ③角色注册全链（Idle→Move→到位回 Idle→邻接→Attack→倒地 Death→复活回 Idle→再
/// Attack）→ ④未门控 HSM 恒评估（七叶）+ 数据缺失空转 → ⑤UnitConfig TryGetBehaviorClip
///（空槽/重名/未命中）→ ⑥路线制意图（首路点/抵达前移/无回退/去路阻挡停走/目标丢失恢复/
/// 走完转守点/守点停走/无路线兜底）。
/// 每拍序列镜像真机帧序：④感知（GAS Update 执行序 -1000）→ BHSM 轮询 → ②位移镜像（Move 态才走）
/// → ③Step；敌人实体逐出生独立接线（镜像 ②一个 prefab 实例一个 GAS，Register 重复键会抛）。
/// 零表依赖（手搓 BattleDataPack），期望值全部硬编码独立口径（不抄实现，见
/// verify-scripts-independent-simulation 教训）。
/// 入口：VerifyCombatDecision.Run（UnityCLI run_script）。
/// </summary>
public static class VerifyCombatDecision
{
    private const string Tag = "[VerifyCombatDecision]";

    private const float DT = 0.5f;

    private static int total;
    private static int passed;

    // 共享感知配置（CreateInstance 一次，各实体运行时只读引用；Run 末尾销毁）。
    private static PerceptionAbilitySO perceptionConfig;

    // BetterHSMAbilityContext.Update 为 internal（仅 BetterHSMAbilityRuntime 应调）；
    // 模拟域无 GAS Mono 驱动，验证脚本以反射代持每拍 tick，语义与生产链一致。
    private static readonly MethodInfo HsmTick =
        typeof(BetterHSMAbilityContext).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);


    public static string Run()
    {
        perceptionConfig = ScriptableObject.CreateInstance<PerceptionAbilitySO>();
        try
        {
            VerifyGatingChain();
            VerifyEnemyFlow();
            VerifyCharacterFlow();
            VerifyUngatedAndMissingData();
            VerifyUnitConfigLookup();
            VerifyRouteIntent();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(perceptionConfig);
        }

        if (passed != total)
        {
            Debug.LogError($"{Tag} DECISION-FAIL：{passed}/{total} 通过，失败明细见上方 FAIL 行");
            throw new InvalidOperationException($"{Tag} {total - passed} 项断言失败");
        }
        return $"DECISION-ALL-PASS {passed}/{total}";
    }

    // ---------- 断言 1：门控全链（真实感知运行时 + 七叶带计数等形图，逐拍手推评估次数） ----------

    // 七叶等形图（与 EnemyMeleeRegistration 逐边同构，注册序亦同——同级先注册赢），全边挂计数闭包。
    // 手推口径（BetterHSM.Update 真身）：每拍当前层脏才消费评估（优先级降序、首真即停——命中后低优先
    // 级边不再评），全部未命中才调当前态 OnUpdate；切换帧不调 OnUpdate。分段态表现缺失（无 BE 能力，
    // IsBehaviorPlaying 恒 false / Duration 恒 0）时：进入次拍 OnUpdate 即置 SegmentFinished，再次拍
    // 评估出边——分段占用恒 3 拍。场景主线：角色挡在敌去路（出兵点→守点）上且进射程 → 攻击链；
    // 挪远出射程 → 收招回 Move。
    private static void VerifyGatingChain()
    {
        Debug.Log($"{Tag} === 1 GatingChain ===");

        var owner = new AbilityOwnerContext(null);
        EnemyMeleeStateContext context = new EnemyMeleeStateContext(owner);
        BetterHSM<EnemyMeleeStateContext> hsm = new BetterHSM<EnemyMeleeStateContext>(context);
        CombatIdleState<EnemyMeleeStateContext> idleState = new CombatIdleState<EnemyMeleeStateContext>();
        CombatMoveState<EnemyMeleeStateContext> moveState = new CombatMoveState<EnemyMeleeStateContext>();
        CombatMoveEndState<EnemyMeleeStateContext> moveEndState = new CombatMoveEndState<EnemyMeleeStateContext>();
        CombatAttackStartState<EnemyMeleeStateContext> attackStartState = new CombatAttackStartState<EnemyMeleeStateContext>();
        CombatAttackingState<EnemyMeleeStateContext> attackingState = new CombatAttackingState<EnemyMeleeStateContext>();
        CombatAttackEndState<EnemyMeleeStateContext> attackEndState = new CombatAttackEndState<EnemyMeleeStateContext>();
        CombatDeathState<EnemyMeleeStateContext> deathState = new CombatDeathState<EnemyMeleeStateContext>();
        int idleDeath = 0, idleMove = 0, idleStart = 0;
        int moveDeath = 0, moveIdle = 0, moveStart = 0;
        int moveEndDeath = 0, moveEndMove = 0, moveEndIdle = 0;
        int startDeath = 0, startAttacking = 0, startEnd = 0;
        int attackDeath = 0, attackEnd = 0;
        int endDeath = 0, endIdle = 0, endMove = 0;
        int deathIdle = 0;
        StateGraphBuilder<EnemyMeleeStateContext> graph = hsm.BeginBuild();
        graph.AddState(idleState).AddState(moveState).AddState(moveEndState)
            .AddState(attackStartState).AddState(attackingState).AddState(attackEndState).AddState(deathState);
        graph.From(idleState).To(deathState, () => { idleDeath++; return context.Downed; }, priority: 50);
        graph.From(moveState).To(deathState, () => { moveDeath++; return context.Downed; }, priority: 50);
        graph.From(moveEndState).To(deathState, () => { moveEndDeath++; return context.Downed; }, priority: 50);
        graph.From(attackStartState).To(deathState, () => { startDeath++; return context.Downed; }, priority: 50);
        graph.From(attackingState).To(deathState, () => { attackDeath++; return context.Downed; }, priority: 50);
        graph.From(attackEndState).To(deathState, () => { endDeath++; return context.Downed; }, priority: 50);
        graph.From(idleState).To(moveState, () => { idleMove++; return context.IsMoving; }, priority: 10);
        graph.From(moveState).To(idleState, () => { moveIdle++; return !context.IsMoving; }, priority: 10);
        graph.From(idleState).To(attackStartState, () => { idleStart++; return context.WantAttack; }, priority: 20);
        graph.From(moveState).To(attackStartState, () => { moveStart++; return context.WantAttack; }, priority: 20);
        graph.From(moveEndState).To(moveState, () => { moveEndMove++; return moveEndState.SegmentFinished && context.IsMoving; }, priority: 10);
        graph.From(moveEndState).To(idleState, () => { moveEndIdle++; return moveEndState.SegmentFinished && !context.IsMoving; }, priority: 10);
        graph.From(attackStartState).To(attackingState, () => { startAttacking++; return attackStartState.SegmentFinished && context.WantAttack; }, priority: 10);
        graph.From(attackStartState).To(attackEndState, () => { startEnd++; return attackStartState.SegmentFinished && !context.WantAttack; }, priority: 10);
        graph.From(attackingState).To(attackEndState, () => { attackEnd++; return attackingState.SegmentFinished && !context.WantAttack; }, priority: 10);
        graph.From(attackEndState).To(idleState, () => { endIdle++; return attackEndState.SegmentFinished && !context.IsMoving; }, priority: 10);
        graph.From(attackEndState).To(moveState, () => { endMove++; return attackEndState.SegmentFinished && context.IsMoving; }, priority: 10);
        graph.From(deathState).To(idleState, () => { deathIdle++; return deathState.SegmentFinished && !context.Downed; }, priority: 10);
        graph.EnableInterruptGating(idleState, moveState, moveEndState,
            attackStartState, attackingState, attackEndState, deathState);
        graph.Build(moveState);
        var wrap = new BetterHSMAbilityContext<EnemyMeleeStateContext>(context, hsm);

        // 敌单位独立构造（不入 ③ 注册表——本段只验感知→HSM 链，③ 攻击结算不参与）；
        // 角色进 ③ 注册表作索敌候选；控制器守点原点只作意图查询面载体。
        // 角色部署 (0.5,0,0) 挡在敌去路上（投影 t=0.95、垂距 0）但 dist 9.5 远超敌射程 1——
        // 阻挡语义的射程条件生效：远端挡路者不算撞上，敌照常机动（否则首拍即停走进不了
        // 的攻击态，1.1/1.2 计数形态全崩）。
        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(100, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 40, 10000, new[] { MakeWave(1, 100f) });
        controller.SubmitDeploy("CH0001", new Vector3(0.5f, 0f, 0f));
        BattleUnitState enemyUnit = new BattleUnitState(
            "EN_Solider_AR_0001", BattleCamp.Enemy, MakeStats(30, 5, 0, 2f, 1f), new Vector3(10f, 0f, 0f));

        // ④ 全接线：HSM 数据 + 门控标脏入口（七叶闭包）+ 单位面 + 战场面 + 感知运行时。
        owner.Register(AbilityRuntimeDataType.BetterHSM, new BetterHSMAbilityRuntimeData(wrap));
        owner.Register(AbilityRuntimeDataType.HSMGate, new HSMGateRuntimeData(new Action[]
        {
            () => idleState.MarkDirty(), () => moveState.MarkDirty(), () => moveEndState.MarkDirty(),
            () => attackStartState.MarkDirty(), () => attackingState.MarkDirty(),
            () => attackEndState.MarkDirty(), () => deathState.MarkDirty(),
        }));
        owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(enemyUnit));
        owner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(controller));
        var perception = new PerceptionAbilityRuntime(perceptionConfig);
        perception.AbilityInit(owner);

        // 首拍：无目标 → 意图清守点向（出兵点 10，守点原点）→ IsMoving 初值 false→true 回写标脏一次。
        // 手推：Move 层三边各评 1（death 扫描、idle !IsMoving=false、attackStart WantAttack=false），不换状态。
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("1.1 首拍 IsMoving 初值回写标脏一次", moveDeath == 1 && moveIdle == 1 && moveStart == 1
            && wrap.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>));

        // 第二拍无标志变更 → 未标脏层零评估（门控生效），评估数冻结。
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("1.2 无变更帧零评估", moveDeath == 1 && moveIdle == 1 && moveStart == 1
            && wrap.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>));

        // 角色挪到敌去路上且进射程（(9.5,0,0)：t=0.05、垂距 0、dist 0.5 ≤ 1）：WantAttack false→true
        // 同帧变更 → 标脏全层 → 本拍 Move 层评估（优先级降序 death50→attackStart20→idle10，
        // 首真即停）：death 扫过、attackStart 命中即换 AttackStart——idle 边排在命中边之后不再评。
        FindUnit(controller, "CH0001").Position = new Vector3(9.5f, 0f, 0f);
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("1.3 阻挡进射程本拍换 AttackStart", moveDeath == 2 && moveIdle == 1 && moveStart == 2
            && wrap.CurrentStateType == typeof(CombatAttackStartState<EnemyMeleeStateContext>) && context.WantAttack);

        // AttackStart 层滞留脏（换态帧未评估）下拍消费一次；分段表现缺失当拍 OnUpdate 即完成。
        HsmTick.Invoke(wrap, null);
        Check("1.4 滞留脏消费 + 起手段完成置位",
            startDeath == 1 && startAttacking == 1 && startEnd == 1
            && wrap.CurrentStateType == typeof(CombatAttackStartState<EnemyMeleeStateContext>)
            && attackStartState.SegmentFinished);

        // 起手段完成脏下拍评估：death 扫过后 attacking 命中进循环段（attackEnd 未评——首真即停）。
        HsmTick.Invoke(wrap, null);
        Check("1.5 起手播完进循环段", startDeath == 2 && startAttacking == 2 && startEnd == 1
            && wrap.CurrentStateType == typeof(CombatAttackingState<EnemyMeleeStateContext>));

        // 循环段滞留脏下拍消费 + 表现缺失当拍完成；WantAttack 恒 true → 出边不命中留守。
        HsmTick.Invoke(wrap, null);
        Check("1.6 循环段完成留守", attackDeath == 1 && attackEnd == 1
            && wrap.CurrentStateType == typeof(CombatAttackingState<EnemyMeleeStateContext>));

        // 留守冻结前完成脏消费一次：1.6 拍 OnUpdate 完成自标脏 → 本拍评估 death 扫过、attackEnd
        // 出边因 WantAttack 恒 true 不命中——留守，计数 +1 后冻结（无变更帧不再评估）。
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("1.7 循环段完成脏消费后留守冻结", attackDeath == 2 && attackEnd == 2
            && wrap.CurrentStateType == typeof(CombatAttackingState<EnemyMeleeStateContext>));

        // 角色挪远出射程（(5,0,0)：在去路上 t=0.5 但 dist 5 > 1）：WantAttack true→false →
        // 本拍评估 attackEnd 边命中收招（循环段完成已置位，出边即放行）。
        FindUnit(controller, "CH0001").Position = new Vector3(5f, 0f, 0f);
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("1.8 欲望消失收招", attackDeath == 3 && attackEnd == 3
            && wrap.CurrentStateType == typeof(CombatAttackEndState<EnemyMeleeStateContext>) && !context.WantAttack);

        // 收招段：滞留脏消费（完成置位）→ 完成脏评估按 IsMoving=true 分流回 Move。
        HsmTick.Invoke(wrap, null);
        HsmTick.Invoke(wrap, null);
        Check("1.9 收招播完按 IsMoving 回 Move", endDeath == 2 && endIdle == 2 && endMove == 2
            && wrap.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>));
    }

    // ---------- 断言 2：敌人注册 + 感知 + 控制器全链（逼近→索敌→歼敌→回 Move/Idle） ----------

    private static void VerifyEnemyFlow()
    {
        Debug.Log($"{Tag} === 2 EnemyFlow ===");

        // 角色 hp100/atk10/射程10/间隔1（部署 -6）；敌 hp30/atk5/射程1/间隔2（出兵点 10，移速 1 → 0.5 格/拍）。
        // 阻挡语义前提：角色 -6 在敌去路（出兵点 (10,0,0)→守点原点）的延伸线外（投影 t>1）——敌全程
        // 无视角色恒 Move；守点至死不进敌射程 → 敌 1 恒无攻击意图。
        // 帧序（出兵拍无意图，次拍起效）：敌 1 第 1 拍出兵，第 2 拍起每拍走 0.5，第 14 拍感知时 x=4
        // （dist=10 达界）→ 角色转 AttackStart。伤害链退役（2026-10-22）后角色零出手，歼敌由测试夹具
        // 直构敌 Hp=0（SetHp 反射写，非伤害通道）→ 死亡扫描移除 → 感知清意图回 Idle；两敌直构移除 → 清波 Victory。
        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(100, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 40, 10000, new[] { MakeWave(2, 5f) });
        EventCounter events = new EventCounter();
        events.Attach(controller);

        controller.SubmitDeploy("CH0001", new Vector3(-6f, 0f, 0f));
        BattleUnitState charUnit = FindUnit(controller, "CH0001");

        // 角色实体：注册工厂 + ④ 全接线（部署已完成，直接挂单位面）。
        var charOwner = new AbilityOwnerContext(null);
        BetterHSMAbilityContext charWrap = CharacterCombatRegistration.Create(charOwner);
        CharacterCombatStateContext charCtx =
            ((BetterHSMAbilityContext<CharacterCombatStateContext>)charWrap).TypedStateContext;
        List<SimUnit> sims = new List<SimUnit> { WireUnit(charUnit, charWrap, charOwner, controller) };

        // 敌人实体逐出生独立接线（镜像 ②一个 prefab 实例一个 GAS）；首只引用留作断言。
        SimUnit e1Sim = null;
        controller.UnitSpawned += u =>
        {
            if (u.Camp != BattleCamp.Enemy) return;
            var owner = new AbilityOwnerContext(null);
            BetterHSMAbilityContext wrap = EnemyMeleeRegistration.Create(owner);
            SimUnit sim = WireUnit(u, wrap, owner, controller);
            if (e1Sim == null) e1Sim = sim;
            sims.Add(sim);
        };

        // 敌被 ③ 移除即销毁其 GAS（镜像 ② 桥：EnemyRemoved → 预制体销毁 → 感知停摆）——
        // 否则替身会替阵亡敌人继续走向守点并误翻 WantAttack。
        controller.EnemyRemoved += u =>
        {
            for (int i = sims.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(sims[i].Unit, u)) continue;
                sims[i].Perception.AbilityDispose();
                sims.RemoveAt(i);
            }
        };

        Pump(controller, DT, sims);   // 第 1 拍：出兵（新帧序出兵拍无意图）
        EnemyMeleeStateContext e1Ctx =
            ((BetterHSMAbilityContext<EnemyMeleeStateContext>)e1Sim.Hsm).TypedStateContext;

        // 初始：敌 1 尚在半途，双方无攻击意图，角色 Idle / 敌 Move 稳定（初始态无脏零评估）。
        Check("2.1 初始 Idle/Move 无攻击意图",
            charWrap.CurrentStateType == typeof(CombatIdleState<CharacterCombatStateContext>)
            && e1Sim.Hsm.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>)
            && !charCtx.WantAttack && !e1Ctx.WantAttack);

        // 敌向守点机动（0.5 格/拍）进角色射程 10（第 14 拍感知 x=4，dist=10 达界）→ WantAttack 变更 →
        // AttackStart（2026-10-20 分段语义：攻击入口先进起手段，播完才进循环段）。
        int guard = 0;
        while (!charCtx.WantAttack && guard++ < 60) Pump(controller, DT, sims);
        Check("2.2 敌进射程角色转 AttackStart", charCtx.WantAttack
            && charWrap.CurrentStateType == typeof(CombatAttackStartState<CharacterCombatStateContext>)
            && e1Sim.Hsm.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>));

        // 敌 1 全程未获目标（角色 -6 不在阻挡路径）：逼近中 WantAttack 恒 false、恒 Move
        // （移到歼敌前断言——移除后其 GAS 已销毁不可再查）。
        Check("2.5 敌全程无攻击意图", !e1Ctx.WantAttack
            && e1Sim.Hsm.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>));

        // 伤害链退役（2026-10-22），角色零出手：歼敌由测试夹具直构敌 Hp=0（SetHp 反射写，非伤害通道）
        // → 死亡扫描移除 → 感知清意图 → 循环段轮完收招 → AttackEnd 播完回 Idle（分段完成度 gate：
        // 等待循环而非法返回，guard 轮询）。
        SetHp(e1Sim.Unit, 0);
        guard = 0;
        while (events.Removed < 1 && guard++ < 60) Pump(controller, DT, sims);
        guard = 0;
        while (charWrap.CurrentStateType != typeof(CombatIdleState<CharacterCombatStateContext>) && guard++ < 60)
            Pump(controller, DT, sims);
        Check("2.3 歼敌后角色回 Idle",
            controller.Units.Count == 2 && events.Removed == 1 && events.Decided == 0
            && charWrap.CurrentStateType == typeof(CombatIdleState<CharacterCombatStateContext>)
            && !charCtx.WantAttack);

        // 敌 2 进射程 → 再 Attack → 直构移除 → 全清 Victory（判定一次）。
        guard = 0;
        while (events.Removed < 2 && guard++ < 60)
        {
            BattleUnitState enemy = FindUnit(controller, "EN_Solider_AR_0001");
            if (enemy != null) SetHp(enemy, 0);
            Pump(controller, DT, sims);
        }
        Check("2.4 清波胜利", controller.Outcome == BattleOutcome.Victory
            && events.Decided == 1 && controller.Units.Count == 1);
    }

    // ---------- 断言 3：角色注册全链（Idle→Move→到位回 Idle→邻接 Attack→Death→复活→再 Attack） ----------

    private static void VerifyCharacterFlow()
    {
        Debug.Log($"{Tag} === 3 CharacterFlow ===");

        // 角色 hp5/atk10/射程10/间隔1（一刀倒地口径，部署 -6）；敌 hp30/atk5/射程1/间隔2。守点 10000 血。
        // 帧序：第 2 拍转 Move，第 6 拍到位回 Idle（敌此时 x=8.0 距 12 出界）；第 7 拍敌瞬移 (-4.5,0,0)
        // 邻接（角色恰在敌去路+射程内→敌锁定站桩）；伤害链退役（2026-10-22）后敌不出伤害，第 8 拍测试
        // 夹具直构角色 Hp=0（SetHp 反射写，非伤害通道）→ 死亡扫描倒地；第 9 拍感知镜像 Vital → Death；
        // 3.6 复活后回 Idle，敌仍在射程 → 再 AttackStart（无伤害来源不打断复活链）。
        //（到位判定帧序：到位拍感知时角色仍在倒数第二步位，距离按该位算——部署-6/目标-4/瞬移-4.5 使
        // 到位拍 dist=12 留足余量，邻接拍 dist=0.5 双方互达射程。）
        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(5, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 60, 10000, new[] { MakeWave(1, 100f) });
        EventCounter events = new EventCounter();
        events.Attach(controller);

        controller.SubmitDeploy("CH0001", new Vector3(-6f, 0f, 0f));
        BattleUnitState charUnit = FindUnit(controller, "CH0001");

        var charOwner = new AbilityOwnerContext(null);
        BetterHSMAbilityContext charWrap = CharacterCombatRegistration.Create(charOwner);
        CharacterCombatStateContext charCtx =
            ((BetterHSMAbilityContext<CharacterCombatStateContext>)charWrap).TypedStateContext;
        List<SimUnit> sims = new List<SimUnit> { WireUnit(charUnit, charWrap, charOwner, controller) };

        SimUnit enemySim = null;
        controller.UnitSpawned += u =>
        {
            if (u.Camp != BattleCamp.Enemy) return;
            var owner = new AbilityOwnerContext(null);
            BetterHSMAbilityContext wrap = EnemyMeleeRegistration.Create(owner);
            enemySim = WireUnit(u, wrap, owner, controller);
            sims.Add(enemySim);
        };

        Pump(controller, DT, sims);   // 第 1 拍：出兵（新帧序出兵拍无意图）
        Check("3.1 部署后 Idle", charWrap.CurrentStateType == typeof(CombatIdleState<CharacterCombatStateContext>)
            && !charCtx.IsMoving);

        // 玩家指令移向 (-4,0,0)：目的地变更 → IsMoving true → Idle→Move。
        controller.SubmitMove("CH0001", new Vector3(-4f, 0f, 0f));
        Pump(controller, DT, sims);
        Check("3.2 移动指令转 Move", charWrap.CurrentStateType == typeof(CombatMoveState<CharacterCombatStateContext>)
            && charCtx.IsMoving);

        // 行走 2 格（第 2-5 拍 0.5×4）到位 → 第 6 拍 IsMoving false → 回 Idle（敌此时 x=8.0 距 12 出界）。
        int guard = 0;
        while (charCtx.IsMoving && guard++ < 20) Pump(controller, DT, sims);
        Check("3.3 到位回 Idle", !charCtx.IsMoving
            && charWrap.CurrentStateType == typeof(CombatIdleState<CharacterCombatStateContext>)
            && Near(charUnit.Position.x, -4f));

        // 敌瞬移邻接 (-4.5,0,0)：角色 (-4,0,0) 恰在敌去路（当前位置→守点原点）投影上（t≈0.02、垂距
        // ≈0.06 ≤ 0.8、dist 0.5 ≤ 敌射程 1）——阻挡语义下敌锁定角色站桩；伤害链退役后敌不出伤害，
        // 倒地改测试夹具直构角色 Hp=0（SetHp）→ 下一拍死亡扫描倒地（Downed 标志立即翻转）。
        enemySim.Unit.Position = new Vector3(-4.5f, 0f, 0f);
        Pump(controller, DT, sims);          // 敌感知锁定角色（阻挡 → WantAttack，无伤害）
        SetHp(charUnit, 0);
        Pump(controller, DT, sims);          // 死亡扫描直构倒地
        Check("3.4 邻接倒地", charUnit.IsDowned && events.Downed == 1);

        // 倒地后感知镜像 Vital（策略对倒地单位自守卫不产意图，Downed 标志照常翻转）→ Death 优先级 50 胜出。
        Pump(controller, DT, sims);
        Check("3.5 倒地转 Death", charWrap.CurrentStateType == typeof(CombatDeathState<CharacterCombatStateContext>));

        // 复活：Vital 回 Alive → Downed false → Death 播完（完成度 gate）且 Downed 解除才回 Idle。
        Check("3.6 复活扣费成功", controller.SubmitRevive("CH0001") && charUnit.IsAlive);
        guard = 0;
        while (charWrap.CurrentStateType != typeof(CombatIdleState<CharacterCombatStateContext>) && guard++ < 20)
            Pump(controller, DT, sims);
        Check("3.7 复活回 Idle", charWrap.CurrentStateType == typeof(CombatIdleState<CharacterCombatStateContext>)
            && !charCtx.Downed && charUnit.ReviveCount == 1 && events.Revived == 1);

        // 敌仍在射程 → WantAttack → 再转 AttackStart（严格重走起手，Idle 层滞留脏下一拍消费）。
        guard = 0;
        while (charWrap.CurrentStateType != typeof(CombatAttackStartState<CharacterCombatStateContext>) && guard++ < 10)
            Pump(controller, DT, sims);
        Check("3.8 复活后再 Attack",
            charWrap.CurrentStateType == typeof(CombatAttackStartState<CharacterCombatStateContext>)
            && charCtx.WantAttack);
    }

    // ---------- 断言 4：未门控 HSM 恒评估 + 数据缺失空转 ----------

    private static void VerifyUngatedAndMissingData()
    {
        Debug.Log($"{Tag} === 4 UngatedAndMissingData ===");

        // 未门控七叶等形图（与 EnemyMeleeRegistration 同形，不调 EnableInterruptGating）：
        // 感知照写标志（gate 缺失不标脏），HSM 每帧恒评估当前层全部出边——Move/AttackStart 两层
        // 的出边挂计数，其余四叶当前场景不可达、边只补结构。
        var owner = new AbilityOwnerContext(null);
        EnemyMeleeStateContext context = new EnemyMeleeStateContext(owner);
        BetterHSM<EnemyMeleeStateContext> hsm = new BetterHSM<EnemyMeleeStateContext>(context);
        CombatIdleState<EnemyMeleeStateContext> idleState = new CombatIdleState<EnemyMeleeStateContext>();
        CombatMoveState<EnemyMeleeStateContext> moveState = new CombatMoveState<EnemyMeleeStateContext>();
        CombatMoveEndState<EnemyMeleeStateContext> moveEndState = new CombatMoveEndState<EnemyMeleeStateContext>();
        CombatAttackStartState<EnemyMeleeStateContext> attackStartState = new CombatAttackStartState<EnemyMeleeStateContext>();
        CombatAttackingState<EnemyMeleeStateContext> attackingState = new CombatAttackingState<EnemyMeleeStateContext>();
        CombatAttackEndState<EnemyMeleeStateContext> attackEndState = new CombatAttackEndState<EnemyMeleeStateContext>();
        CombatDeathState<EnemyMeleeStateContext> deathState = new CombatDeathState<EnemyMeleeStateContext>();
        int moveDeath = 0, moveIdle = 0, moveStart = 0;
        int startDeath = 0, startAttacking = 0, startEnd = 0;
        StateGraphBuilder<EnemyMeleeStateContext> graph = hsm.BeginBuild();
        graph.AddState(idleState).AddState(moveState).AddState(moveEndState)
            .AddState(attackStartState).AddState(attackingState).AddState(attackEndState).AddState(deathState);
        graph.From(idleState).To(deathState, () => context.Downed, priority: 50);
        graph.From(moveState).To(deathState, () => { moveDeath++; return context.Downed; }, priority: 50);
        graph.From(moveEndState).To(deathState, () => context.Downed, priority: 50);
        graph.From(attackStartState).To(deathState, () => { startDeath++; return context.Downed; }, priority: 50);
        graph.From(attackingState).To(deathState, () => context.Downed, priority: 50);
        graph.From(attackEndState).To(deathState, () => context.Downed, priority: 50);
        graph.From(idleState).To(moveState, () => context.IsMoving, priority: 10);
        graph.From(moveState).To(idleState, () => { moveIdle++; return !context.IsMoving; }, priority: 10);
        graph.From(idleState).To(attackStartState, () => context.WantAttack, priority: 20);
        graph.From(moveState).To(attackStartState, () => { moveStart++; return context.WantAttack; }, priority: 20);
        graph.From(moveEndState).To(moveState, () => moveEndState.SegmentFinished && context.IsMoving, priority: 10);
        graph.From(moveEndState).To(idleState, () => moveEndState.SegmentFinished && !context.IsMoving, priority: 10);
        graph.From(attackStartState).To(attackingState, () => { startAttacking++; return attackStartState.SegmentFinished && context.WantAttack; }, priority: 10);
        graph.From(attackStartState).To(attackEndState, () => { startEnd++; return attackStartState.SegmentFinished && !context.WantAttack; }, priority: 10);
        graph.From(attackingState).To(attackEndState, () => attackingState.SegmentFinished && !context.WantAttack, priority: 10);
        graph.From(attackEndState).To(idleState, () => attackEndState.SegmentFinished && !context.IsMoving, priority: 10);
        graph.From(attackEndState).To(moveState, () => attackEndState.SegmentFinished && context.IsMoving, priority: 10);
        graph.From(deathState).To(idleState, () => deathState.SegmentFinished && !context.Downed, priority: 10);
        graph.Build(moveState);
        var wrap = new BetterHSMAbilityContext<EnemyMeleeStateContext>(context, hsm);

        // 角色部署 (0.5,0,0) 挡在敌去路上但 dist 9.5 > 敌射程 1：射程条件拦下远端锁定——
        // 首拍无攻击目标恒 Move（若无射程条件此处即停走进不了的攻击态）。
        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(100, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 40, 10000, new[] { MakeWave(1, 100f) });
        controller.SubmitDeploy("CH0001", new Vector3(0.5f, 0f, 0f));
        BattleUnitState enemyUnit = new BattleUnitState(
            "EN_Solider_AR_0001", BattleCamp.Enemy, MakeStats(30, 5, 0, 2f, 1f), new Vector3(10f, 0f, 0f));

        // ④ 接线但不注册 HSMGate：感知 _gate 为 null，只写标志。
        owner.Register(AbilityRuntimeDataType.BetterHSM, new BetterHSMAbilityRuntimeData(wrap));
        owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(enemyUnit));
        owner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(controller));
        var perception = new PerceptionAbilityRuntime(perceptionConfig);
        perception.AbilityInit(owner);

        // 第 1 拍：IsMoving 初值回写（无门控不标脏）→ Move 层恒评估三边各 1，WantAttack false 不换状态。
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("4.1 未门控层每帧恒评估", moveDeath == 1 && moveIdle == 1 && moveStart == 1
            && wrap.CurrentStateType == typeof(CombatMoveState<EnemyMeleeStateContext>));

        // 敌瞬移到阻挡射程内（(1,0,0)：角色投影 t=0.5、垂距 0、dist 0.5 ≤ 1）：WantAttack true——
        // 无门控无标脏照常换状态（本帧评估 death 扫过、attackStart 命中即停，idle 边不再评）。
        enemyUnit.Position = new Vector3(1f, 0f, 0f);
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("4.2 无门控无标脏照常换状态", moveDeath == 2 && moveIdle == 1 && moveStart == 2
            && wrap.CurrentStateType == typeof(CombatAttackStartState<EnemyMeleeStateContext>) && context.WantAttack);

        // AttackStart 层持续恒评估：三边各 1、表现缺失当拍 OnUpdate 完成置位。
        perception.AbilityUpdate(DT);
        HsmTick.Invoke(wrap, null);
        Check("4.3 每帧评估持续 + 分段完成置位",
            startDeath == 1 && startAttacking == 1 && startEnd == 1
            && wrap.CurrentStateType == typeof(CombatAttackStartState<EnemyMeleeStateContext>)
            && attackStartState.SegmentFinished);

        // 数据缺失空转：只有单位数据、缺战场面 → 感知整能力空转：不产意图、不误写、无异常。
        var bareOwner = new AbilityOwnerContext(null);
        BattleUnitState bareUnit = new BattleUnitState(
            "EN_BARE", BattleCamp.Enemy, MakeStats(30, 5, 0, 2f, 1f), new Vector3(10f, 0f, 0f));
        bareOwner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(bareUnit));
        var barePerception = new PerceptionAbilityRuntime(perceptionConfig);
        barePerception.AbilityInit(bareOwner);
        barePerception.AbilityUpdate(DT);
        barePerception.AbilityUpdate(DT);
        Check("4.4 缺战场面数据空转", bareUnit.TargetUnitId == null && !bareUnit.HasAttackIntent
            && bareUnit.MoveDestination == new Vector3(10f, 0f, 0f));
    }

    // ---------- 断言 5：UnitConfig TryGetBehaviorClip ----------

    private static void VerifyUnitConfigLookup()
    {
        Debug.Log($"{Tag} === 5 UnitConfigLookup ===");

        UnitConfig config = ScriptableObject.CreateInstance<UnitConfig>();
        BehaviorClip clipA = ScriptableObject.CreateInstance<BehaviorClip>();
        BehaviorClip clipB = ScriptableObject.CreateInstance<BehaviorClip>();
        BehaviorClip clipC = ScriptableObject.CreateInstance<BehaviorClip>();
        clipA.name = "Idle";
        clipB.name = "Idle";
        clipC.name = "Move";

        try
        {
            // null 槽夹在中间：空槽跳过、同名首者生效、按资产名建键。
            config.BehaviorClips.Add(null);
            config.BehaviorClips.Add(clipA);
            config.BehaviorClips.Add(null);
            config.BehaviorClips.Add(clipB);
            config.BehaviorClips.Add(clipC);

            Check("5.1 重名首者生效", config.TryGetBehaviorClip("Idle", out BehaviorClip hitIdle) && hitIdle == clipA);
            Check("5.2 常规命中", config.TryGetBehaviorClip("Move", out BehaviorClip hitMove) && hitMove == clipC);
            Check("5.3 未命中", !config.TryGetBehaviorClip("Missing", out BehaviorClip miss) && miss == null);
            Check("5.4 空键安全", !config.TryGetBehaviorClip("", out _) && !config.TryGetBehaviorClip(null, out _));
            Check("5.5 null 槽跳过", config.BehaviorClips.Count == 5);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(config);
            UnityEngine.Object.DestroyImmediate(clipA);
            UnityEngine.Object.DestroyImmediate(clipB);
            UnityEngine.Object.DestroyImmediate(clipC);
        }
    }

    // ---------- 断言 6：路线制意图（RouteIndex 进度单调 + 停走恢复 + 走完转守点 + 无路线兜底） ----------

    private static void VerifyRouteIntent()
    {
        Debug.Log($"{Tag} === 6 RouteIntent ===");

        // 路线 R：(10,0,0)→(6,0,1)→(3,0,-1)→(2,0,0)，守点原点，敌射程 1、出生 (11,0,0)。
        // 末路点 (2,0,0) 特意在守点射程 1 之外——走完转守点分支才可达（末路点进守点射程会在
        // 路线耗尽前被 IsGuardPointInRange 拦下转入停走攻击，见 6.7b）。
        // 纯意图层推演：感知逐拍跑，Position 直写模拟走位（BattleUnitState 验证口）；不跑 ③ Step。
        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(100, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 40, 10000, new[] { MakeWave(0, 1f) });
        IReadOnlyList<Vector3> route = new List<Vector3>
        {
            new Vector3(10f, 0f, 0f), new Vector3(6f, 0f, 1f),
            new Vector3(3f, 0f, -1f), new Vector3(2f, 0f, 0f),
        };
        BattleUnitState enemy = new BattleUnitState(
            "EN_Solider_AR_0001", BattleCamp.Enemy, MakeStats(30, 5, 0, 2f, 1f), new Vector3(11f, 0f, 0f), route);
        PerceptionAbilityRuntime perception = WireIntentOnly(enemy, controller);

        // 出生离首路点 1 格：无任何目标 → 意图 = 首路点 (10,0,0)。
        perception.AbilityUpdate(DT);
        Check("6.1 首路点意图", enemy.MoveDestination == new Vector3(10f, 0f, 0f)
            && enemy.RouteIndex == 0 && !enemy.HasAttackIntent);

        // 抵达首路点（写位=直落路点）→ 前移至第二路点；再走出判定圈 0.5 → 目的地不回摆（进度单调，
        // 回归断言：无索引扫描会在此把目的地翻回路点 0 而振荡）。
        enemy.Position = new Vector3(10f, 0f, 0f);
        perception.AbilityUpdate(DT);
        Check("6.2 抵达前移第二路点", enemy.MoveDestination == new Vector3(6f, 0f, 1f) && enemy.RouteIndex == 1);
        enemy.Position = new Vector3(9.5f, 0f, 0.07f);
        perception.AbilityUpdate(DT);
        Check("6.3 走出判定圈不开倒车", enemy.MoveDestination == new Vector3(6f, 0f, 1f) && enemy.RouteIndex == 1);

        // 角色挡在去路上且入射程（(9,0,0)：投影 t≈0.13、垂距≈0.2 ≤ 0.8、dist≈0.5 ≤ 1 三条件齐备）
        // → 停走：目标切换、路点目的地冻结在原值不推进。
        controller.SubmitDeploy("CH0001", new Vector3(9f, 0f, 0f));
        perception.AbilityUpdate(DT);
        Check("6.4 遇敌停走目的地冻结", enemy.TargetUnitId == "CH0001"
            && enemy.MoveDestination == new Vector3(6f, 0f, 1f) && enemy.RouteIndex == 1);

        // 目标出射程（死亡移除同路径：射程内无角色）→ 从当前路点恢复（RouteIndex 未回退）。
        BattleUnitState charUnit = FindUnit(controller, "CH0001");
        charUnit.Position = new Vector3(-10f, 0f, 0f);
        perception.AbilityUpdate(DT);
        Check("6.5 目标丢失恢复当前路点", enemy.TargetUnitId == null
            && enemy.MoveDestination == new Vector3(6f, 0f, 1f) && enemy.RouteIndex == 1);

        // 依序抵达剩余路点（严格沿折线）→ 走完转守点。
        enemy.Position = new Vector3(6f, 0f, 1f);
        perception.AbilityUpdate(DT);
        Check("6.6 第三路点推进", enemy.MoveDestination == new Vector3(3f, 0f, -1f) && enemy.RouteIndex == 2);
        enemy.Position = new Vector3(3f, 0f, -1f);
        perception.AbilityUpdate(DT);
        enemy.Position = new Vector3(2f, 0f, 0f);
        perception.AbilityUpdate(DT);
        Check("6.7 走完转守点", enemy.RouteIndex == 4
            && enemy.MoveDestination == new Vector3(0f, 0f, 0f) && !enemy.HasAttackIntent);

        // 贴近守点进射程（dist 1）→ 不再停打守点（2026-10-27 守点交互重做）：保持向守点机动、无攻击意图。
        enemy.Position = new Vector3(1f, 0f, 0f);
        perception.AbilityUpdate(DT);
        Check("6.7b 守点进射程不停走(向守点机动)", !enemy.TargetIsGuardPoint
            && !enemy.HasAttackIntent
            && enemy.MoveDestination == new Vector3(0f, 0f, 0f) && enemy.RouteIndex == 4);

        // 无路线（波次行 routeId 空）→ 兜底直奔守点。
        BattleUnitState bare = new BattleUnitState(
            "EN_BARE", BattleCamp.Enemy, MakeStats(30, 5, 0, 2f, 1f), new Vector3(10f, 0f, 0f));
        PerceptionAbilityRuntime barePerception = WireIntentOnly(bare, controller);
        barePerception.AbilityUpdate(DT);
        Check("6.8 无路线兜底直奔守点", bare.Route == null
            && bare.MoveDestination == new Vector3(0f, 0f, 0f));
    }

    // 路线意图推演用最小接线：七叶等形 HSM 图（照 EnemyMeleeRegistration 全边，无门控——感知
    // TryGet 不到 gate 只写标志）+ 单位/战场面 + 感知运行时——感知依赖齐备即产意图；
    // 本段只断意图字段，不 tick HSM、不跑 ③ Step。
    private static PerceptionAbilityRuntime WireIntentOnly(BattleUnitState unit, CombatService controller)
    {
        var owner = new AbilityOwnerContext(null);
        EnemyMeleeStateContext context = new EnemyMeleeStateContext(owner);
        BetterHSM<EnemyMeleeStateContext> hsm = new BetterHSM<EnemyMeleeStateContext>(context);
        CombatIdleState<EnemyMeleeStateContext> idleState = new CombatIdleState<EnemyMeleeStateContext>();
        CombatMoveState<EnemyMeleeStateContext> moveState = new CombatMoveState<EnemyMeleeStateContext>();
        CombatMoveEndState<EnemyMeleeStateContext> moveEndState = new CombatMoveEndState<EnemyMeleeStateContext>();
        CombatAttackStartState<EnemyMeleeStateContext> attackStartState = new CombatAttackStartState<EnemyMeleeStateContext>();
        CombatAttackingState<EnemyMeleeStateContext> attackingState = new CombatAttackingState<EnemyMeleeStateContext>();
        CombatAttackEndState<EnemyMeleeStateContext> attackEndState = new CombatAttackEndState<EnemyMeleeStateContext>();
        CombatDeathState<EnemyMeleeStateContext> deathState = new CombatDeathState<EnemyMeleeStateContext>();
        StateGraphBuilder<EnemyMeleeStateContext> graph = hsm.BeginBuild();
        graph.AddState(idleState).AddState(moveState).AddState(moveEndState)
            .AddState(attackStartState).AddState(attackingState).AddState(attackEndState).AddState(deathState);
        graph.From(idleState).To(deathState, () => context.Downed, priority: 50);
        graph.From(moveState).To(deathState, () => context.Downed, priority: 50);
        graph.From(moveEndState).To(deathState, () => context.Downed, priority: 50);
        graph.From(attackStartState).To(deathState, () => context.Downed, priority: 50);
        graph.From(attackingState).To(deathState, () => context.Downed, priority: 50);
        graph.From(attackEndState).To(deathState, () => context.Downed, priority: 50);
        graph.From(idleState).To(moveState, () => context.IsMoving, priority: 10);
        graph.From(moveState).To(idleState, () => !context.IsMoving, priority: 10);
        graph.From(idleState).To(attackStartState, () => context.WantAttack, priority: 20);
        graph.From(moveState).To(attackStartState, () => context.WantAttack, priority: 20);
        graph.From(moveEndState).To(moveState, () => moveEndState.SegmentFinished && context.IsMoving, priority: 10);
        graph.From(moveEndState).To(idleState, () => moveEndState.SegmentFinished && !context.IsMoving, priority: 10);
        graph.From(attackStartState).To(attackingState, () => attackStartState.SegmentFinished && context.WantAttack, priority: 10);
        graph.From(attackStartState).To(attackEndState, () => attackStartState.SegmentFinished && !context.WantAttack, priority: 10);
        graph.From(attackingState).To(attackEndState, () => attackingState.SegmentFinished && !context.WantAttack, priority: 10);
        graph.From(attackEndState).To(idleState, () => attackEndState.SegmentFinished && !context.IsMoving, priority: 10);
        graph.From(attackEndState).To(moveState, () => attackEndState.SegmentFinished && context.IsMoving, priority: 10);
        graph.From(deathState).To(idleState, () => deathState.SegmentFinished && !context.Downed, priority: 10);
        graph.Build(moveState);
        owner.Register(AbilityRuntimeDataType.BetterHSM,
            new BetterHSMAbilityRuntimeData(new BetterHSMAbilityContext<EnemyMeleeStateContext>(context, hsm)));
        owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(unit));
        owner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(controller));
        var perception = new PerceptionAbilityRuntime(perceptionConfig);
        perception.AbilityInit(owner);
        return perception;
    }

    // ---------- 测试基建 ----------

    // 单实体模拟驱动件：④感知运行时 + HSM 包装 + 对应单位状态（出生注册后回填；位移裁决读 HSM 状态）。
    private sealed class SimUnit
    {
        public readonly PerceptionAbilityRuntime Perception;
        public readonly BetterHSMAbilityContext Hsm;
        public BattleUnitState Unit;

        public SimUnit(PerceptionAbilityRuntime perception, BetterHSMAbilityContext hsm)
        {
            Perception = perception;
            Hsm = hsm;
        }
    }

    // 每拍序列（镜像真机帧序）：④感知（GAS Update，执行序 -1000）→ BHSM 轮询（同一能力链内随后）→
    // ②位移执行镜像 → ③Step（CombatManager.Update）。出兵拍新单位无感知（下一拍起效）。
    private static void Pump(CombatService controller, float dt, List<SimUnit> units)
    {
        for (int i = 0; i < units.Count; i++) units[i].Perception.AbilityUpdate(dt);
        for (int i = 0; i < units.Count; i++) HsmTick.Invoke(units[i].Hsm, null);
        for (int i = 0; i < units.Count; i++) SimulateMove(units[i], dt);
        controller.Step(dt);
    }

    // ② 位移执行镜像：仅当 HSM 处于 Move 态才向 MoveDestination 推进（BattleMoveAbility 走停裁决：
    // CurrentState is ICombatMoveState；未出生单位跳过。Position 直写 = BattleUnitState 注释许可的验证口）。
    private static void SimulateMove(SimUnit sim, float dt)
    {
        if (sim.Unit == null || !(sim.Hsm.CurrentState is ICombatMoveState)) return;

        Vector3 toDestination = sim.Unit.MoveDestination - sim.Unit.Position;
        float step = sim.Unit.Stats.MoveSpeed * dt;
        if (toDestination.sqrMagnitude <= step * step) sim.Unit.Position = sim.Unit.MoveDestination;
        else sim.Unit.Position += toDestination.normalized * step;
    }

    // 单实体 ④ 全接线（镜像 ② 出生注册 + BHSM 能力初始化注册的合成时机）：BetterHSM/BattleUnit/BattleWorld
    // 三数据 + 感知运行时。HSMGate 数据由注册工厂建图时注册，此处不重复。
    private static SimUnit WireUnit(BattleUnitState unit, BetterHSMAbilityContext wrap,
        AbilityOwnerContext owner, CombatService controller)
    {
        owner.Register(AbilityRuntimeDataType.BetterHSM, new BetterHSMAbilityRuntimeData(wrap));
        owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(unit));
        owner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(controller));
        var perception = new PerceptionAbilityRuntime(perceptionConfig);
        perception.AbilityInit(owner);
        return new SimUnit(perception, wrap) { Unit = unit };
    }

    // 统一数值形状（暴击恒 0、移速 1；攻击间隔/射程逐单位给）
    private static BattleUnitStats MakeStats(int maxHp, int atk, int def, float atkInterval, float range)
    {
        return new BattleUnitStats(maxHp, atk, def, 0f, 0f, 1f, atkInterval, range);
    }

    // 手搓数据包：数值+普攻解析包直填；CH 前缀自动进部署白名单（费用 20）。
    // 敌人双键直填：裸 id（直构 BattleUnitState 的 StatsKey 缺省 = UnitId）+ id@1（驱动出兵
    // 经 SpawnEnemyInternal 走 EnemyCacheKey 真键）——两种来源都可查
    private static BattleDataPack MakePack(params (string id, BattleUnitStats stats, float rate, float atkAdd)[] units)
    {
        var pack = new BattleDataPack();
        foreach (var unit in units)
        {
            pack.Stats[unit.id] = unit.stats;
            if (unit.id.StartsWith("EN"))
            {
                string leveled = BattleDataModule.EnemyCacheKey(unit.id, 1);
                pack.Stats[leveled] = unit.stats;
            }
            if (unit.id.StartsWith("CH")) pack.DeployCosts[unit.id] = 20;
        }
        return pack;
    }

    // 单波时刻表：首只 t=0 立即出，其后按 interval 逐只（镜像旧 WaveDirector 口径，既有手推断言不变）
    private static float[] MakeWave(int count, float interval)
    {
        var times = new float[count];
        for (int i = 0; i < count; i++) times[i] = i * interval;
        return times;
    }

    // 统一装配：守点在原点，出兵点 (10,0,0)（脚本化驱动出兵坐标），供给 2s/1 点 cap 99
    private static CombatService MakeController(BattleDataPack pack, int initialPoints, int guardHp,
        float[][] waves)
    {
        return CombatService.CreateForSimulation(
            new GuardPointState(guardHp), Vector3.zero,
            new PointLedger(initialPoints, 2f, 1, 99), new ScriptedWaveDriver(waves),
            pack, new GuardPointEvaluator());
    }

    // 脚本化波次驱动（纯 C# 桩，模拟域脱离场景 Mono 用；与 VerifyBattleSimulation 同构副本，
    // run_script 单文件编译单元各自独立）：每波给战场绝对时刻表（出 EN_Solider_AR_0001 @(10,0,0)），到点逐只出；
    // 波内出完同拍即切下波并继续检查（镜像旧 WaveDirector 波间零间隔口径）
    private sealed class ScriptedWaveDriver : IBattleWaveDriver
    {
        private readonly float[][] waveSpawnTimes;
        private readonly Vector3 spawnPosition = new Vector3(10f, 0f, 0f);
        private int waveIndex;
        private int spawnCursor;
        private float clock;

        public ScriptedWaveDriver(float[][] waveSpawnTimes)
        {
            this.waveSpawnTimes = waveSpawnTimes;
        }

        public int TotalWaves => waveSpawnTimes.Length;
        public int CurrentWaveNumber => Math.Min(waveIndex + 1, waveSpawnTimes.Length);
        public bool AllSpawned => waveIndex >= waveSpawnTimes.Length;

        public void Tick(float dt, Action<string, int, Vector3, IReadOnlyList<Vector3>> spawnOne)
        {
            if (AllSpawned) return;
            clock += dt;
            while (!AllSpawned)
            {
                float[] times = waveSpawnTimes[waveIndex];
                while (spawnCursor < times.Length && times[spawnCursor] <= clock)
                {
                    spawnOne?.Invoke("EN_Solider_AR_0001", 1, spawnPosition, null);
                    spawnCursor++;
                }
                if (spawnCursor < times.Length) break;
                waveIndex++;
                spawnCursor = 0;
                clock = 0f;
            }
        }
    }

    // 直构濒死夹具（伤害链已于 2026-10-22 退役，模拟域无伤害来源；反射写 Hp 是测试夹具，非伤害通道）
    private static void SetHp(BattleUnitState unit, int hp)
    {
        var prop = typeof(BattleUnitState).GetProperty("Hp",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        prop.SetValue(unit, hp, null);
    }

    private static BattleUnitState FindUnit(CombatService controller, string unitId)
    {
        for (int i = 0; i < controller.Units.Count; i++)
        {
            if (controller.Units[i].UnitId == unitId) return controller.Units[i];
        }
        return null;
    }

    // 事件计数（模拟域 C# event → 断言触发次数与语义）
    private sealed class EventCounter
    {
        public int Spawned;
        public int Downed;
        public int Revived;
        public int Removed;
        public int Decided;

        public void Attach(CombatService controller)
        {
            controller.UnitSpawned += _ => Spawned++;
            controller.UnitDowned += _ => Downed++;
            controller.UnitRevived += _ => Revived++;
            controller.EnemyRemoved += _ => Removed++;
            controller.OutcomeDecided += _ => Decided++;
        }
    }

    private static bool Near(float actual, float expected)
    {
        return Math.Abs(actual - expected) < 0.001f;
    }

    private static void Check(string name, bool condition)
    {
        total++;
        if (condition)
        {
            passed++;
            Debug.Log($"{Tag} {name} PASS");
        }
        else
        {
            Debug.LogError($"{Tag} {name} FAIL");
        }
    }
}
