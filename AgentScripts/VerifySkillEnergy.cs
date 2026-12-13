using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using BehaviorEditor;
using Core.Gear;
using UnityEditor;
using Framework.Gameplay.Abilities;
using Framework.Gameplay.Abilities.Buff;
using Framework.Gameplay.Abilities.BetterHSM.Combat;
using Framework.Gameplay.Abilities.Configuration;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Progression;
using Framework.Gameplay.Unit;
using UnityEngine;

/// <summary>
/// 技能系统验证（2026-10-27 EQ 技能方案交付）：A 能量管理器（乘区/clamp/消耗）、
/// B 技能 CD 管理器（注册/就绪/节拍推进/重设）、C 角色能量与技能 id 表装配（真实预热）、
/// D 感知层技能意图和施放入口（按配置足额扣能量、冷却、回能，覆盖 E/Q 与零消耗）。
/// 感知层意图复用 VerifyCombatDecision WireIntentOnly 模式（七叶图 + 感知运行时，不 tick HSM）。
/// </summary>
public static class VerifySkillEnergy
{
    private const string Tag = "[VerifySkillEnergy]";

    private static PerceptionAbilitySO perceptionConfig;
    private static int _passed;
    private static int _failed;

    /// <summary>执行资源、冷却、正式表装配及技能状态入口验证，不写玩家存档。</summary>
    /// <returns>成功断言总数；失败抛出异常并保留具体日志。</returns>
    public static async Task<string> Run()
    {
        _passed = _failed = 0;
        var sourceField = typeof(DataTableManager).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic);
        object previousSource = sourceField.GetValue(DataTableManager.Instance);
        perceptionConfig = ScriptableObject.CreateInstance<PerceptionAbilitySO>();
        try
        {
            VerifyResourceEnergy();      // A
            VerifyCooldownManager();    // B
            await VerifyTableAssemblyAsync(); // C
            VerifySkillIntent();        // D
            Report();
            if (_failed > 0) throw new InvalidOperationException($"{Tag} 失败 {_failed} 项，见上方 FAIL 行");
            return $"SKILL-ENERGY-ALL-PASS {_passed}/{_passed + _failed}";
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(perceptionConfig);
            BattleDataModule.Clear();
            sourceField.SetValue(DataTableManager.Instance, previousSource);
        }
    }

    // ---------- A 能量管理器 ----------

    private static void VerifyResourceEnergy()
    {
        Debug.Log($"{Tag} === A CombatResourceService ===");
        BattleUnitState unit = NewCharacter(80, 1f);
        var resources = new CombatResourceService();

        resources.AddEnergy(unit, 1);
        Check("A1 命中+1", unit.Energy == 1);

        resources.AddEnergy(unit, 200);
        Check("A2 入账 clamp 到上限", unit.Energy == 80);

        BattleUnitState boosted = NewCharacter(80, 2f);
        resources.AddEnergy(boosted, 1);
        Check("A3 充能效率乘区(×2)", boosted.Energy == 2);

        int spent = resources.SpendEnergy(unit, 30);
        Check("A4 消耗扣减", spent == 30 && unit.Energy == 50);
        resources.SpendEnergy(unit, 100);
        Check("A5 消耗 clamp 0", unit.Energy == 0);

        BattleUnitState enemy = new BattleUnitState("EN_X", BattleCamp.Enemy,
            new BattleUnitStats(100, 1, 1, 0f, 0f, 1f, 1f, 1f), Vector3.zero);
        resources.AddEnergy(enemy, 1);
        Check("A6 敌人无能量上限不入账", enemy.Energy == 0);
    }

    // ---------- B 技能 CD 管理器 ----------

    private static void VerifyCooldownManager()
    {
        Debug.Log($"{Tag} === B SkillCooldownManager ===");
        var cd = new SkillCooldownManager();
        BattleUnitState unit = NewCharacter(80, 1f);
        const int skillE = 22102;

        Check("B1 未注册按就绪", cd.IsReady(unit, skillE));
        cd.Register(unit, skillE);
        Check("B2 注册初始就绪", cd.IsReady(unit, skillE));

        cd.StartCooldown(unit, skillE, 8f);
        Check("B3 施放后冷却中", !cd.IsReady(unit, skillE));

        cd.Tick(1f);
        cd.Tick(3f);
        Check("B4 节拍推进剩4s", !cd.IsReady(unit, skillE));
        cd.Tick(4f);
        Check("B5 推进归零就绪", cd.IsReady(unit, skillE));

        cd.Unregister(unit);
        Check("B6 退场注销按就绪", cd.IsReady(unit, skillE));
    }

    // ---------- C 角色能量/技能 id 表装配（真实预热） ----------

    private static async Task VerifyTableAssemblyAsync()
    {
        Debug.Log($"{Tag} === C 表装配 ===");
        DataTableManager.Instance.SetSource(new SyncLocalTableSource());
        ClearTableCacheForTest();
        bool ok = await BattleDataModule.PreloadAsync(new[] { "CH0221" }, "LV_0001", "Wave_LV_0001",
            id => Task.FromResult(new CharacterStats(900, 110, 42, 0.05f, 0.5f, 1f, 0f)));
        Check("C1 预热成功", ok);
        if (BattleDataModule.TryGetUnitStats("CH0221", out BattleUnitStats stats))
        {
            Check($"C2 MaxEnergy=80（实测 {stats.MaxEnergy}）", stats.MaxEnergy == 80);
            Check($"C3 SkillEId=22102（实测 {stats.SkillEId}）", stats.SkillEId == 22102);
            Check($"C4 SkillQId=22103（实测 {stats.SkillQId}）", stats.SkillQId == 22103);
        }
        else Check("C2 取角色数值", false);
    }

    // ---------- D 感知层技能意图（七叶图 + 感知运行时） ----------

    private static void VerifySkillIntent()
    {
        CombatService controller = MakeController();
        try { VerifySkillIntent(controller); }
        finally { controller.Dispose(); }
    }

    private static void VerifySkillIntent(CombatService controller)
    {
        Debug.Log($"{Tag} === D 感知层技能意图 ===");
        BattleUnitState unit = NewCharacter(120, 1f);

        var owner = new AbilityOwnerContext(null);
        EnemyMeleeStateContext ctx = new EnemyMeleeStateContext(owner);
        BetterHSM<EnemyMeleeStateContext> hsm = new BetterHSM<EnemyMeleeStateContext>(ctx);
        // 七叶图（WireIntentOnly 同款：无门控，感知写标志）
        CombatIdleState<EnemyMeleeStateContext> idleState = new CombatIdleState<EnemyMeleeStateContext>();
        CombatMoveState<EnemyMeleeStateContext> moveState = new CombatMoveState<EnemyMeleeStateContext>();
        CombatMoveEndState<EnemyMeleeStateContext> moveEndState = new CombatMoveEndState<EnemyMeleeStateContext>();
        CombatAttackStartState<EnemyMeleeStateContext> attackStartState = new CombatAttackStartState<EnemyMeleeStateContext>();
        CombatAttackingState<EnemyMeleeStateContext> attackingState = new CombatAttackingState<EnemyMeleeStateContext>();
        CombatAttackEndState<EnemyMeleeStateContext> attackEndState = new CombatAttackEndState<EnemyMeleeStateContext>();
        CombatDeathState<EnemyMeleeStateContext> deathState = new CombatDeathState<EnemyMeleeStateContext>();
        CombatSkillState<EnemyMeleeStateContext> skillState = new CombatSkillState<EnemyMeleeStateContext>();
        StateGraphBuilder<EnemyMeleeStateContext> graph = hsm.BeginBuild();
        graph.AddState(idleState).AddState(moveState).AddState(moveEndState)
            .AddState(attackStartState).AddState(attackingState).AddState(attackEndState).AddState(deathState).AddState(skillState);
        graph.From(idleState).To(deathState, () => ctx.Downed, priority: 50);
        graph.From(moveState).To(deathState, () => ctx.Downed, priority: 50);
        graph.From(attackStartState).To(deathState, () => ctx.Downed, priority: 50);
        graph.From(attackingState).To(deathState, () => ctx.Downed, priority: 50);
        graph.From(attackEndState).To(deathState, () => ctx.Downed, priority: 50);
        graph.From(moveEndState).To(deathState, () => ctx.Downed, priority: 50);
        graph.From(idleState).To(moveState, () => ctx.IsMoving, priority: 10);
        graph.From(moveState).To(idleState, () => !ctx.IsMoving, priority: 10);
        graph.From(idleState).To(attackStartState, () => ctx.WantAttack, priority: 20);
        graph.From(moveState).To(attackStartState, () => ctx.WantAttack, priority: 20);
        graph.From(moveEndState).To(moveState, () => moveEndState.SegmentFinished && ctx.IsMoving, priority: 10);
        graph.From(moveEndState).To(idleState, () => moveEndState.SegmentFinished && !ctx.IsMoving, priority: 10);
        graph.From(attackStartState).To(attackingState, () => attackStartState.SegmentFinished && ctx.WantAttack, priority: 10);
        graph.From(attackStartState).To(attackEndState, () => attackStartState.SegmentFinished && !ctx.WantAttack, priority: 10);
        graph.From(attackingState).To(attackEndState, () => attackingState.SegmentFinished && !ctx.WantAttack, priority: 10);
        graph.From(attackEndState).To(idleState, () => attackEndState.SegmentFinished && !ctx.IsMoving, priority: 10);
        graph.From(attackEndState).To(moveState, () => attackEndState.SegmentFinished && ctx.IsMoving, priority: 10);
        graph.From(deathState).To(idleState, () => deathState.SegmentFinished && !ctx.Downed, priority: 10);
        graph.Build(moveState);
        owner.Register(AbilityRuntimeDataType.BetterHSM,
            new BetterHSMAbilityRuntimeData(new BetterHSMAbilityContext<EnemyMeleeStateContext>(ctx, hsm)));
        owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(unit));
        owner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(controller));
        // 感知层技能意图需 Buff 能力就绪（BuffAbilityRuntime 懒就绪）——注册 Stat + Buff 键模拟已就绪
        owner.Register(AbilityRuntimeDataType.Stat, unit.StatData);
        owner.Register(AbilityRuntimeDataType.Buff, new BuffRuntimeData(unit, controller));
        var unitConfig = AssetDatabase.LoadAssetAtPath<CharacterUnitConfig>("Assets/Configurations/Unit/Character/CH0221.asset");
        owner.Register(AbilityRuntimeDataType.Behavior, new BehaviorAbilityRuntimeData(new BehaviorExecutor(null, false), unitConfig, null, owner));
        var perception = new PerceptionAbilityRuntime(perceptionConfig);
        perception.AbilityInit(owner);

        // D1 E CD 初始就绪 → WantSkill=E
        controller.Cooldowns.Register(unit, unit.Stats.SkillEId);
        perception.AbilityUpdate(0.1f);
        Check("D1 E 就绪→WantSkill=E", ctx.WantSkill && ctx.PendingSkillSlot == SkillSlot.E);

        // D2 E 冷却 + Q 能量不足 → 无技能意图
        controller.Cooldowns.StartCooldown(unit, unit.Stats.SkillEId, 999f);
        perception.AbilityUpdate(0.1f);
        Check("D2 E冷却+能量不足→无技能意图", !ctx.WantSkill);

        // D3 达到真实配置的 80 消耗但未达 120 上限，仍允许 Q。
        SetEnergy(unit, 80);
        perception.AbilityUpdate(0.1f);
        Check("D3 能量80未满120→WantSkill=Q", ctx.WantSkill && ctx.PendingSkillSlot == SkillSlot.Q);

        // D4 敌人无技能 → 恒无技能意图（新图新建状态实例，避免绑定冲突）
        BattleUnitState enemyUnit = new BattleUnitState("EN_Solider_AR_0001", BattleCamp.Enemy,
            new BattleUnitStats(3000, 50, 10, 0f, 0f, 2f, 1.5f, 3f), Vector3.zero);
        var enemyOwner = new AbilityOwnerContext(null);
        EnemyMeleeStateContext enemyCtx = new EnemyMeleeStateContext(enemyOwner);
        BetterHSM<EnemyMeleeStateContext> enemyHsm = new BetterHSM<EnemyMeleeStateContext>(enemyCtx);
        CombatIdleState<EnemyMeleeStateContext> enemyIdle = new CombatIdleState<EnemyMeleeStateContext>();
        CombatMoveState<EnemyMeleeStateContext> enemyMove = new CombatMoveState<EnemyMeleeStateContext>();
        StateGraphBuilder<EnemyMeleeStateContext> enemyGraph = enemyHsm.BeginBuild();
        enemyGraph.AddState(enemyIdle).AddState(enemyMove);
        enemyGraph.From(enemyIdle).To(enemyMove, () => enemyCtx.IsMoving, priority: 10);
        enemyGraph.Build(enemyMove);
        enemyOwner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(enemyUnit));
        enemyOwner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(controller));
        enemyOwner.Register(AbilityRuntimeDataType.BetterHSM,
            new BetterHSMAbilityRuntimeData(new BetterHSMAbilityContext<EnemyMeleeStateContext>(enemyCtx, enemyHsm)));
        var enemyPerception = new PerceptionAbilityRuntime(perceptionConfig);
        enemyPerception.AbilityInit(enemyOwner);
        enemyPerception.AbilityUpdate(0.1f);
        Check("D4 敌人无技能意图", !enemyCtx.WantSkill);

        // D5 施放结算重置 CD → 感知层意图消失（排除"放完不冷却无限放 E"；D2 已证感知层读 CD）
        controller.Cooldowns.Register(unit, unit.Stats.SkillEId);
        perception.AbilityUpdate(0.1f);
        Check("D5a 就绪→意图 E", ctx.WantSkill && ctx.PendingSkillSlot == SkillSlot.E);
        ctx.StartSkillCast(SkillSlot.E); // 技能态施放结算（重设 CD）
        Check("D5b 施放后 E 冷却中", !controller.Cooldowns.IsReady(unit, unit.Stats.SkillEId));
        ctx.StopCastingSkill();
        SetEnergy(unit, 0); // 清能量（D3 残留 80，否则 E 冷却时 Q 判定命中）
        perception.AbilityUpdate(0.1f);
        Check("D5c 冷却中能量不足→无技能意图", !ctx.WantSkill);

        // D6 实际 Q 配置贯通感知和状态入口，按 EnergyCost 精确扣除而非 MaxEnergy。
        SetEnergy(unit, 100);
        perception.AbilityUpdate(0.1f);
        Check("D6a Q实际配置80且未满可施放", ctx.WantSkill && ctx.PendingSkillSlot == SkillSlot.Q
            && ctx.StartSkillCast(SkillSlot.Q) && unit.Energy == 20 && unit.CastingSkillId == 22103);
        Check("D6b Q启动配置冷却", !controller.Cooldowns.IsReady(unit, 22103));
        Check("D6c 冷却中重复请求拒绝且不扣能量", !ctx.StartSkillCast(SkillSlot.Q) && unit.Energy == 20);

        controller.Cooldowns.Register(unit, 22103);
        SetEnergy(unit, 79);
        perception.AbilityUpdate(0.1f);
        Check("D7a 少1能量无意图", !ctx.WantSkill);
        Check("D7b 少1能量状态入口拒绝且资源不变", !ctx.StartSkillCast(SkillSlot.Q) && unit.Energy == 79
            && controller.Cooldowns.IsReady(unit, 22103));
        ctx.StopCastingSkill();
        ctx.WantSkill = true;
        ctx.PendingSkillSlot = SkillSlot.Q;
        skillState.OnEnter();
        Check("D7c 过期意图进入技能态立即完成并取消槽位", skillState.SegmentFinished && !ctx.WantSkill
            && ctx.PendingSkillSlot == SkillSlot.None && unit.CastingSkillId == 0 && unit.Energy == 79
            && controller.Cooldowns.IsReady(unit, 22103));
        skillState.OnExit();

        // 仅修改已加载行作为可配置边界夹具；finally 恢复，不写 Excel、导出文件或玩家存档。
        BattleDataModule.TryGetSkill(22102, out CharacterSkillRow eRow);
        BattleDataModule.TryGetSkill(22103, out CharacterSkillRow qRow);
        int originalECost = eRow.EnergyCost;
        int originalQCost = qRow.EnergyCost;
        try
        {
            qRow.EnergyCost = 0;
            SetEnergy(unit, 0);
            perception.AbilityUpdate(0.1f);
            Check("D8a 零消耗Q零能量产生意图", ctx.WantSkill && ctx.PendingSkillSlot == SkillSlot.Q);
            Check("D8b 零消耗Q入口成功且能量仍零", ctx.StartSkillCast(SkillSlot.Q) && unit.Energy == 0);
            ctx.StopCastingSkill();
            BattleUnitState zeroCapacity = NewCharacter(0, 1f);
            Check("D8c 零消耗不依赖能量上限", controller.Resources.TryStartSkillCast(zeroCapacity, 22103)
                && zeroCapacity.Energy == 0);

            qRow.EnergyCost = originalQCost;
            eRow.EnergyCost = 30;
            controller.Cooldowns.Register(unit, 22102);
            SetEnergy(unit, 29);
            perception.AbilityUpdate(0.1f);
            Check("D9a 有消耗E不足不产生意图", !ctx.WantSkill);
            Check("D9b E回能不能垫付消耗且拒绝不扣能量", !ctx.StartSkillCast(SkillSlot.E) && unit.Energy == 29
                && controller.Cooldowns.IsReady(unit, 22102));
            SetEnergy(unit, 30);
            perception.AbilityUpdate(0.1f);
            Check("D9c 有消耗E足额产生意图", ctx.WantSkill && ctx.PendingSkillSlot == SkillSlot.E);
            Check("D9d E先扣30再按配置回能10", ctx.StartSkillCast(SkillSlot.E) && unit.Energy == 10
                && !controller.Cooldowns.IsReady(unit, 22102));
            Check("D10 无效槽位拒绝且资源不变", !ctx.StartSkillCast(SkillSlot.None) && unit.Energy == 10);
        }
        finally
        {
            eRow.EnergyCost = originalECost;
            qRow.EnergyCost = originalQCost;
            enemyPerception.AbilityDispose();
            perception.AbilityDispose();
        }
    }

    // ---------- 基建 ----------

    private static BattleUnitState NewCharacter(int maxEnergy, float energyRecharge)
    {
        return new BattleUnitState("CH0221", BattleCamp.Character,
            new BattleUnitStats(900, 110, 42, 0f, 0f, 3.2f, 1.1f, 5.5f,
                maxEnergy: maxEnergy, energyRecharge: energyRecharge, skillEId: 22102, skillQId: 22103),
            Vector3.zero);
    }

    private static CombatService MakeController()
    {
        return CombatService.CreateForSimulation(
            new GuardPointState(10000), Vector3.zero,
            new PointLedger(40, 2f, 1, 99), new ScriptedWaveDriver(new float[0][]),
            new BattleDataPack(), new GuardPointEvaluator());
    }

    // 反射写 Energy（internal setter；验证口）
    private static void SetEnergy(BattleUnitState unit, int value)
    {
        typeof(BattleUnitState).GetProperty("Energy",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            ?.SetValue(unit, value);
    }

    private sealed class ScriptedWaveDriver : IBattleWaveDriver
    {
        private readonly float[][] _waves;
        private int _index;
        private int _cursor;
        private float _clock;

        public ScriptedWaveDriver(float[][] waves) { _waves = waves ?? new float[0][]; }

        public int CurrentWaveNumber => _index + 1;
        public bool AllSpawned => _index >= _waves.Length;
        public int TotalWaves => _waves.Length;

        public void Tick(float dt, Action<string, int, Vector3, IReadOnlyList<Vector3>> spawn)
        {
            _clock += dt;
            while (_index < _waves.Length)
            {
                float[] times = _waves[_index];
                if (_cursor >= times.Length) { _index++; _cursor = 0; continue; }
                if (_clock < times[_cursor]) return;
                spawn("EN_Solider_AR_0001", 1, new Vector3(10f, 0f, 0f), null);
                _cursor++;
            }
        }
    }

    // 同步本地表源（自包含副本）
    private sealed class SyncLocalTableSource : ITableSource
    {
        private Dictionary<string, byte[]> index;

        public Task<byte[]> LoadTableBytesAsync(string tableName)
        {
            if (index == null)
            {
                index = new Dictionary<string, byte[]>(StringComparer.Ordinal);
                string moduleRoot = Path.Combine(Application.dataPath, "Module");
                if (Directory.Exists(moduleRoot))
                {
                    foreach (string file in Directory.GetFiles(moduleRoot, "*.bytes", SearchOption.AllDirectories))
                    {
                        index[Path.GetFileNameWithoutExtension(file)] = File.ReadAllBytes(file);
                    }
                }
            }
            return Task.FromResult(index.TryGetValue(tableName, out byte[] bytes) ? bytes : null);
        }
    }

    private static void ClearTableCacheForTest()
    {
        var field = typeof(DataTableManager).GetField("_tables",
            BindingFlags.NonPublic | BindingFlags.Instance);
        var tables = field?.GetValue(DataTableManager.Instance) as IDictionary;
        if (tables == null) throw new InvalidOperationException("DataTableManager._tables 反射失败");
        tables.Clear();

        const BindingFlags staticFlags = BindingFlags.NonPublic | BindingFlags.Static;
        BattleDataModule.Clear();
        foreach (string name in new[]
                 { "characterTable", "enemyTable", "levelTable", "waveRows", "loadTask" })
        {
            typeof(BattleDataModule).GetField(name, staticFlags)?.SetValue(null, null);
        }
    }

    private static void Check(string name, bool condition)
    {
        if (condition) { _passed++; Debug.Log($"{Tag} PASS {name}"); }
        else { _failed++; Debug.LogError($"{Tag} FAIL {name}"); }
    }

    private static void Report()
    {
        Debug.Log($"{Tag} SKILL-ENERGY-ALL-PASS {_passed}/{_passed + _failed}");
    }
}
