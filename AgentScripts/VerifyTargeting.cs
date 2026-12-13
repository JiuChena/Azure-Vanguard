using System;
using System.Collections.Generic;
using System.Reflection;
using Framework.Gameplay.Battle;
using UnityEngine;

/// <summary>
/// 索敌引用验证（2026-11-04）：敌人同 UnitId 多实例时按实例锁定；死亡移除后清引用；
/// FieldUnitRegistry 按实例取 head（不互相覆盖/误删）。
/// </summary>
public static class VerifyTargeting
{
    private const string Tag = "[VerifyTargeting]";
    private const string EnemyId = "EN_Solider_AR_0001";
    private static int _passed;
    private static int _failed;

    public static string Run()
    {
        VerifyStrategyAndClear();
        VerifyPolicies();
        VerifyRegistryByInstance();
        Debug.Log($"{Tag} TARGETING-ALL-{( _failed == 0 ? "PASS" : "FAIL")} {_passed}/{_passed + _failed}");
        if (_failed > 0) throw new InvalidOperationException($"{Tag} 失败 {_failed} 项");
        return $"TARGETING-ALL-PASS {_passed}/{_passed + _failed}";
    }

    private static void VerifyStrategyAndClear()
    {
        CombatService controller = MakeController();
        controller.SubmitDeploy("CH0221", new Vector3(0, 0, 0));
        controller.Step(1f);

        List<BattleUnitState> enemies = new List<BattleUnitState>();
        for (int i = 0; i < controller.Units.Count; i++)
        {
            if (controller.Units[i].Camp == BattleCamp.Enemy) enemies.Add(controller.Units[i]);
        }
        BattleUnitState caster = Find(controller, "CH0221");
        if (caster == null || enemies.Count != 2)
        {
            Check("A0 夹具（角色 + 两只同 id 敌人）", false);
            controller.Dispose();
            return;
        }

        BattleUnitState near = enemies[0];
        BattleUnitState far = enemies[1];
        var context = new BattleIntentContext { Units = controller.Units };
        var strategy = new DefaultTargetingStrategy();
        strategy.UpdateIntent(caster, context);
        Check($"A1 同 id 多实例选中最近实例（near={near.Position.x} far={far.Position.x}）",
            caster.TargetUnit == near && caster.TargetUnitId == EnemyId && caster.HasAttackIntent);

        // 最近敌人死亡移除 → 引用清空，重选远敌
        SetHp(near, 0);
        controller.Step(0.1f);
        Check("A2 目标死亡移除后引用清空", caster.TargetUnit == null && caster.TargetUnitId == null);
        strategy.UpdateIntent(caster, context);
        Check("A3 重新索敌到剩余同 id 实例", caster.TargetUnit == far && caster.TargetUnitId == EnemyId);

        // 远敌死亡移除 → 无目标
        SetHp(far, 0);
        controller.Step(0.1f);
        strategy.UpdateIntent(caster, context);
        Check("A4 全部死亡后无目标", caster.TargetUnit == null && !caster.HasAttackIntent);
        controller.Dispose();
    }

    private static void VerifyRegistryByInstance()
    {
        FieldUnitRegistry.Clear();
        GameObject a = new GameObject("A");
        GameObject b = new GameObject("B");
        GameObject headA = new GameObject("HeadA");
        GameObject headB = new GameObject("HeadB");
        headA.transform.SetParent(a.transform);
        headB.transform.SetParent(b.transform);
        try
        {
            var stats = new BattleUnitStats(100, 10, 0, 0f, 0f, 1f, 1f, 1f);
            var unitA = new BattleUnitState(EnemyId, BattleCamp.Enemy, stats, Vector3.zero);
            var unitB = new BattleUnitState(EnemyId, BattleCamp.Enemy, stats, Vector3.one);
            FieldUnitRegistry.Register(EnemyId, unitA, headA.transform);
            FieldUnitRegistry.Register(EnemyId, unitB, headB.transform);

            Check("B1 同 id 两实例各自取到自己的 head",
                FieldUnitRegistry.TryGetHead(unitA, out Transform gotA) && gotA == headA.transform
                && FieldUnitRegistry.TryGetHead(unitB, out Transform gotB) && gotB == headB.transform);

            FieldUnitRegistry.Unregister(unitA);
            Check("B2 注销 A 不影响 B",
                !FieldUnitRegistry.TryGetHead(unitA, out _)
                && FieldUnitRegistry.TryGetHead(unitB, out Transform stillB) && stillB == headB.transform);

            SetHp(unitB, 0);
            Check("B3 死亡实例锁头失效", !FieldUnitRegistry.TryGetHead(unitB, out _)
                                        && !FieldUnitRegistry.TryGetHead(EnemyId, out _));
        }
        finally
        {
            FieldUnitRegistry.Clear();
            UnityEngine.Object.DestroyImmediate(a);
            UnityEngine.Object.DestroyImmediate(b);
            UnityEngine.Object.DestroyImmediate(headA);
            UnityEngine.Object.DestroyImmediate(headB);
        }
    }

    private static CombatService MakeController(string policy = null, Vector3[] positions = null)
    {
        var pack = new BattleDataPack();
        pack.Stats["CH0221"] = new BattleUnitStats(900, 110, 42, 0f, 0f, 3.2f, 1.1f, 10f,
            energyRecharge: 1f, maxEnergy: 80, targetingPolicy: policy);
        var enemyStats = new BattleUnitStats(3000, 50, 10, 0f, 0f, 2f, 1.5f, 3f);
        pack.Stats[EnemyId] = enemyStats;
        pack.Stats[EnemyId + "@1"] = enemyStats;
        pack.DeployCosts["CH0221"] = 10;
        Vector3[] spawns = positions ?? new[] { new Vector3(3f, 0f, 0f), new Vector3(7f, 0f, 0f) };
        return CombatService.CreateForSimulation(
            new GuardPointState(10000), Vector3.zero,
            new PointLedger(40, 2f, 1, 99), new FixedDriver(spawns),
            pack, new GuardPointEvaluator(), new System.Random(1));
    }

    // 按表 targetingPolicy 选目标：Nearest / LowestHP / Middle
    private static void VerifyPolicies()
    {
        var positions = new[] { new Vector3(3f, 0f, 0f), new Vector3(5f, 0f, 0f), new Vector3(9f, 0f, 0f) };

        CombatService low = MakeController("LowestHP", positions);
        low.SubmitDeploy("CH0221", Vector3.zero);
        low.Step(1f);
        BattleUnitState lowCaster = Find(low, "CH0221");
        List<BattleUnitState> lowEnemies = CollectEnemies(low);
        if (lowCaster == null || lowEnemies.Count != 3)
        {
            Check("C0 LowestHP 夹具", false);
            low.Dispose();
            return;
        }
        SetHp(lowEnemies[0], 3000);
        SetHp(lowEnemies[1], 100);
        SetHp(lowEnemies[2], 4000);
        new DefaultTargetingStrategy().UpdateIntent(lowCaster, new BattleIntentContext { Units = low.Units });
        Check("C1 LowestHP 选血量最低", lowCaster.TargetUnit == lowEnemies[1]);
        low.Dispose();

        CombatService middle = MakeController("Middle", positions);
        middle.SubmitDeploy("CH0221", Vector3.zero);
        middle.Step(1f);
        BattleUnitState midCaster = Find(middle, "CH0221");
        List<BattleUnitState> midEnemies = CollectEnemies(middle);
        if (midCaster == null || midEnemies.Count != 3)
        {
            Check("C2 Middle 夹具", false);
            middle.Dispose();
            return;
        }
        new DefaultTargetingStrategy().UpdateIntent(midCaster, new BattleIntentContext { Units = middle.Units });
        Check("C3 Middle 选最近最远中点附近（3 与 9 的中点 6 → 5）",
            midCaster.TargetUnit == midEnemies[1]);
        middle.Dispose();
    }

    private static List<BattleUnitState> CollectEnemies(CombatService controller)
    {
        var list = new List<BattleUnitState>();
        for (int i = 0; i < controller.Units.Count; i++)
        {
            if (controller.Units[i].Camp == BattleCamp.Enemy) list.Add(controller.Units[i]);
        }
        return list;
    }

    private static BattleUnitState Find(CombatService controller, string unitId)
    {
        for (int i = 0; i < controller.Units.Count; i++)
        {
            if (controller.Units[i].UnitId == unitId) return controller.Units[i];
        }
        return null;
    }

    private static void SetHp(BattleUnitState unit, int hp)
    {
        typeof(BattleUnitState).GetProperty("Hp", BindingFlags.Public | BindingFlags.Instance)
            ?.SetValue(unit, hp);
    }

    private static void Check(string name, bool ok)
    {
        if (ok) { _passed++; Debug.Log($"{Tag} PASS {name}"); }
        else { _failed++; Debug.LogError($"{Tag} FAIL {name}"); }
    }

    private sealed class FixedDriver : IBattleWaveDriver
    {
        private readonly Vector3[] _positions;
        private bool _spawned;

        public FixedDriver(Vector3[] positions) { _positions = positions ?? Array.Empty<Vector3>(); }
        public int CurrentWaveNumber => 1;
        public bool AllSpawned => _spawned;
        public int TotalWaves => 1;

        public void Tick(float dt, Action<string, int, Vector3, IReadOnlyList<Vector3>> spawn)
        {
            if (_spawned) return;
            _spawned = true;
            for (int i = 0; i < _positions.Length; i++) spawn(EnemyId, 1, _positions[i], null);
        }
    }
}
