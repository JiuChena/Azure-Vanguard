using System;
using System.Collections.Generic;
using System.Reflection;
using Framework.Gameplay.Abilities;
using Framework.Gameplay.Battle;
using UnityEngine;

/// <summary>
/// 子弹锁头 + 停走侧偏 + 无种子停走射程抖动验证（2026-10-26）：
/// A FieldUnitRegistry 场内 head 注册表（命中/守点/死亡过滤/注销/清空）；
/// B BattleAimMath 锁头散射数学（精准锁头/斜向/散射有界/同点回退）；
/// C 停走横向偏移数学（幅度 0/负不偏/连续区间封顶/斜角垂直/y 忽略/同点不偏/连续值域多样）；
/// E 停走射程随机偏移无种子分布（范围 [−0.3, 0.3] 且跨单位独立采样）。
/// </summary>
public static class VerifyBulletAim
{
    private const string Tag = "[VerifyBulletAim]";

    private static int _passed;
    private static int _failed;

    /// <summary>run_script 入口：逐段验证并在失败时抛出（console 回读按 Tag grep）。</summary>
    public static string Run()
    {
        // 注册表跨 run_script 存活（同 DataTableManager._tables 坑），开头清空防上一脚本残留
        FieldUnitRegistry.Clear();
        VerifyFieldUnitRegistry();
        VerifyAimMath();
        VerifyStopLateralOffset();
        VerifyStopRangeJitter();
        if (_failed > 0)
        {
            Debug.LogError($"{Tag} AIM-FAIL：{_passed}/{_passed + _failed} 通过，失败明细见上方 FAIL 行");
            throw new InvalidOperationException($"{Tag} {_failed} 项断言失败");
        }
        return $"AIM-ALL-PASS {_passed}/{_passed + _failed}";
    }

    // ---------- A：场内 head 注册表（命中/守点/死亡过滤/注销/清空） ----------

    private static void VerifyFieldUnitRegistry()
    {
        Debug.Log($"{Tag} === A FieldUnitRegistry ===");

        // 灯头夹具：GameObject 只为取 Transform 引用，测完即毁（不留场景残留）
        var head = new GameObject("VerifyAimHead").transform;
        var guardNode = new GameObject("VerifyGuardHead").transform;
        var alive = new BattleUnitState("U1", BattleCamp.Character,
            new BattleUnitStats(10, 1, 0, 0f, 0f, 1f, 1f, 1f), Vector3.zero);

        FieldUnitRegistry.Register("U1", alive, head);
        Check("A1 注册后命中 head",
            FieldUnitRegistry.TryGetHead("U1", out Transform got) && got == head);
        Check("A2 未注册返回 false", !FieldUnitRegistry.TryGetHead("U2", out _));
        Check("A3 null id 返回 false", !FieldUnitRegistry.TryGetHead((string)null, out _));

        FieldUnitRegistry.RegisterGuardPoint(guardNode);
        Check("A4 守点命中（unit 为 null 恒活）",
            FieldUnitRegistry.TryGetHead(FieldUnitRegistry.GuardPointKey, out Transform g) && g == guardNode);

        FieldUnitRegistry.Register("U3", alive, null);
        Check("A5 head 未解析返回 false", !FieldUnitRegistry.TryGetHead("U3", out _));

        // 死亡过滤：反射写 Vital 是测试夹具（同 VerifyBattleSimulation.SetHp 模式），非战斗结算通道
        FieldUnitRegistry.Register("U2", alive, head);
        SetVital(alive, UnitVitalState.Downed);
        Check("A6 单位倒地锁头失效", !FieldUnitRegistry.TryGetHead("U2", out _));
        SetVital(alive, UnitVitalState.Alive);
        Check("A7 复活后锁头恢复",
            FieldUnitRegistry.TryGetHead("U2", out Transform revived) && revived == head);

        FieldUnitRegistry.Unregister("U2");
        Check("A8 注销后失效", !FieldUnitRegistry.TryGetHead("U2", out _));
        FieldUnitRegistry.Clear();
        Check("A9 Clear 后守点一并清", !FieldUnitRegistry.TryGetHead(FieldUnitRegistry.GuardPointKey, out _));

        UnityEngine.Object.DestroyImmediate(head.gameObject);
        UnityEngine.Object.DestroyImmediate(guardNode.gameObject);
    }

    // ---------- B：锁头散射数学（精准/斜向/散射有界/同点回退） ----------

    private static void VerifyAimMath()
    {
        Debug.Log($"{Tag} === B BattleAimMath ===");

        // B1：scatter=0 精准锁头——枪口原点、目标 +Z 10m → 方向 = +Z
        Vector3 d1 = BattleAimMath.ResolveDirection(Vector3.zero, new Vector3(0f, 0f, 10f), 0f);
        Check("B1 精准锁头 +Z", Near(d1.x, 0f) && Near(d1.y, 0f) && Near(d1.z, 1f));

        // B2：斜向目标——(1,2,3)−(1,1,1) 归一化
        Vector3 d2 = BattleAimMath.ResolveDirection(new Vector3(1f, 1f, 1f), new Vector3(1f, 2f, 3f), 0f);
        Vector3 expected2 = new Vector3(0f, 1f, 2f).normalized;
        Check("B2 斜向归一化", (d2 - expected2).sqrMagnitude < 1e-4f);

        // B3：散射有界——scatter 0.2 @ 10m 最大角偏差 ≈ atan(0.2/10)≈0.02 rad，
        // 200 采样均单位长度且与正前方向差 < 0.06（上界留 3 倍裕量）
        bool unitLength = true;
        bool bounded = true;
        Vector3 forward = new Vector3(0f, 0f, 1f);
        for (int i = 0; i < 200; i++)
        {
            Vector3 d = BattleAimMath.ResolveDirection(Vector3.zero, new Vector3(0f, 0f, 10f), 0.2f);
            unitLength &= Near(d.magnitude, 1f);
            bounded &= (d - forward).magnitude < 0.06f;
        }
        Check("B3a 散射 200 采样均单位长度", unitLength);
        Check("B3b 散射偏差有界（0.2/10m）", bounded);

        // B4：枪口与目标重合 → 回退正前方向
        Vector3 d4 = BattleAimMath.ResolveDirection(new Vector3(5f, 5f, 5f), new Vector3(5f, 5f, 5f), 0f);
        Check("B4 同点回退 +Z", d4 == Vector3.forward);
    }

    // ---------- C：停走横向偏移数学（纯函数） ----------

    private static void VerifyStopLateralOffset()
    {
        Debug.Log($"{Tag} === C ResolveStopLateralOffset ===");

        var unit = new BattleUnitState("EN_TEST", BattleCamp.Enemy,
            new BattleUnitStats(10, 1, 0, 0f, 0f, 1f, 1f, 1f), Vector3.zero);

        // C1：幅度 0 / 负 → 零向量
        unit.MoveDestination = new Vector3(10f, 0f, 0f);
        Check("C1 幅度 0 不偏移",
            BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, 0f) == Vector3.zero);
        Check("C1b 负幅度不偏移",
            BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, -1f) == Vector3.zero);

        // C2：朝向 +X → 偏移落在 ±Z，|z| 连续区间 (0, 0.5]（不再固定端点幅度 0.5）
        Vector3 o2 = BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, 0.5f);
        Check("C2 +X 朝向垂线 ±Z 幅度≤0.5 且非零",
            Near(o2.x, 0f) && Near(o2.y, 0f)
            && Math.Abs(o2.z) > 1e-4f && Math.Abs(o2.z) <= 0.5f + 1e-4f);

        // C3：斜角朝向 (3,0,4) → 偏移与 facing 垂直且长度 ≤ 幅度（连续区间上限）
        unit.MoveDestination = new Vector3(3f, 0f, 4f);
        Vector3 o3 = BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, 0.5f);
        Vector3 facing3 = new Vector3(3f, 0f, 4f).normalized;
        Check("C3 斜向垂直 长度≤0.5 且非零",
            Math.Abs(Vector3.Dot(o3, facing3)) < 1e-3f
            && o3.magnitude > 1e-4f && o3.magnitude <= 0.5f + 1e-4f);

        // C4：目的地与位置同点（原地驻守）→ 朝向无效不偏移
        unit.Position = Vector3.zero;
        unit.MoveDestination = Vector3.zero;
        Check("C4 同点不偏移",
            BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, 0.5f) == Vector3.zero);

        // C5：朝向 y 分量忽略——(0,5,0)→(10,5,0) 视作 +X，偏移仍在 ±Z
        unit.Position = new Vector3(0f, 5f, 0f);
        unit.MoveDestination = new Vector3(10f, 5f, 0f);
        Vector3 o5 = BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, 0.5f);
        Check("C5 y 分量忽略 垂线 ±Z 幅度≤0.5",
            Near(o5.x, 0f) && Near(o5.y, 0f) && Math.Abs(o5.z) <= 0.5f + 1e-4f);

        // C6：连续区间随机——同朝向 200 采样：幅度封顶 0.5、左右符号都出现、存在中间值、值域多样
        //（与旧"随机左右 + 固定幅度"二值区分：连续分布必落非端点，多值域；两错一致的对账是同义反复）
        unit.Position = Vector3.zero;
        unit.MoveDestination = new Vector3(10f, 0f, 0f);
        bool allBounded = true;
        bool leftSeen = false;
        bool rightSeen = false;
        bool interior = false;
        var seen = new HashSet<int>();
        for (int i = 0; i < 200; i++)
        {
            Vector3 o = BattleMoveAbilityRuntime.ResolveStopLateralOffset(unit, 0.5f);
            float az = Math.Abs(o.z);
            allBounded &= Near(o.x, 0f) && Near(o.y, 0f) && az <= 0.5f + 1e-4f;
            leftSeen |= o.z < -1e-4f;
            rightSeen |= o.z > 1e-4f;
            interior |= az > 1e-4f && az < 0.5f - 1e-4f;
            seen.Add((int)(az * 1000f));
        }
        Check("C6a 200 采样均封顶 0.5 且 ±Z", allBounded);
        Check("C6b 左右符号都出现", leftSeen && rightSeen);
        Check("C6c 存在中间值（连续分布非端点）", interior);
        Check("C6d 幅度值多样（>3 种）", seen.Count > 3);
    }

    // ---------- E：停走射程随机偏移——无种子独立采样（范围 + 跨单位不同） ----------

    private static void VerifyStopRangeJitter()
    {
        Debug.Log($"{Tag} === E StopRangeJitter（无种子） ===");

        // 单波 8 只 @(10,0,0)，时刻表 0/0.1/…/0.7；Step 20×0.05s = 1.0s 时钟出齐
        var pack = new BattleDataPack();
        string key = BattleDataModule.EnemyCacheKey("EN_Solider_AR_0001", 1);
        pack.Stats[key] = new BattleUnitStats(30, 5, 0, 0f, 0f, 2f, 1f, 1f);
        using var controller = CombatService.CreateForSimulation(
            new GuardPointState(100), Vector3.zero,
            new PointLedger(0, 2f, 1, 99), new ScriptedWaveDriver(new[] { MakeWave(8, 0.1f) }),
            pack, new GuardPointEvaluator());
        for (int i = 0; i < 20 && controller.Units.Count < 8; i++) controller.Step(0.05f);

        Check("E1 停走抖动 8 只出齐", controller.Units.Count == 8);

        // E2：每只偏移落在 [−0.3, 0.3]（Random.Range 半开区间，断言留 1e-4 裕量）
        bool inRange = true;
        for (int i = 0; i < controller.Units.Count; i++)
        {
            inRange &= Math.Abs(controller.Units[i].StopRangeOffset) <= 0.3f + 1e-4f;
        }
        Check("E2 每只 |offset|≤0.3", inRange);

        // E3：无种子独立采样 → 8 只不全同（连续分布两两相等概率近零）
        bool varied = false;
        for (int i = 0; i < controller.Units.Count; i++)
        {
            for (int j = i + 1; j < controller.Units.Count; j++)
            {
                if (!Near(controller.Units[i].StopRangeOffset, controller.Units[j].StopRangeOffset)) varied = true;
            }
        }
        Check("E3 跨单位随机不同（无种子）", varied);
    }

    // ---------- 装配桩（复刻 VerifyBattleSimulation 口径） ----------

    // 单波时刻表：首只 t=0 立即出，其后按 interval 逐只
    private static float[] MakeWave(int count, float interval)
    {
        var times = new float[count];
        for (int i = 0; i < count; i++) times[i] = i * interval;
        return times;
    }

    // 脚本化波次驱动（纯 C# 桩）：出 EN_Solider_AR_0001@1 @(10,0,0)，波内出完即切下波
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

    // 反射写 Vital 是测试夹具（同 VerifyBattleSimulation.SetHp），非战斗结算通道
    private static void SetVital(BattleUnitState unit, UnitVitalState vital)
    {
        var prop = typeof(BattleUnitState).GetProperty("Vital",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        prop.SetValue(unit, vital);
    }

    // ---------- 工具 ----------

    // 浮点断言容差：公式值域内表示误差远小于 1e-3
    private static bool Near(float actual, float expected)
    {
        return Math.Abs(actual - expected) < 1e-3f;
    }

    private static void Check(string label, bool condition)
    {
        if (condition) _passed++; else _failed++;
        Debug.Log($"{Tag} {(condition ? "PASS " : "FAIL ")}{label}");
    }
}
