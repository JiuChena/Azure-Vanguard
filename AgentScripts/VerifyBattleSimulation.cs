using System;
using System.Collections.Generic;
using System.Reflection;
using Framework.Gameplay.Abilities.BetterHSM.Combat;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Unit;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 批 2（③模拟规则层）验证脚本：BattleMath 边界 → PointLedger 经济 → 波次驱动时间轴（CombatManager）→
/// 评估器三态 → 指令校验+流水记账 → Revive 递增链 → 破点 Defeat → 清波 Victory 全链推演。
/// 零表依赖（手搓 BattleDataPack 脱离 ①），期望值全部硬编码（含手推时间轴的精确快照值，
/// 独立口径不抄实现，见 verify-scripts-independent-simulation 教训）。
/// 感知替身 SimPerception 镜像能力化新架构帧序：每拍先 ④感知（意图复用真策略 DefaultTargetingStrategy/
/// EnemyMeleeIntentStrategy，敌人位移直写 Position 模拟 ②执行）再 ③Step——真机即 GAS.Update（执行序 -1000）
/// 先于 CombatManager.Update，出兵拍无意图、次拍起效（时间轴比旧帧序整体后移一拍）。
/// 入口：VerifyBattleSimulation.RunSim（UnityCLI run_script）。
/// </summary>
public static class VerifyBattleSimulation
{
    private const string Tag = "[VerifyBattleSim]";

    private const float EPS = 0.001f;

    // 全部推演统一步长（手推时间轴按此口径：t2/t4/t6/t8 供给、t2.0 复活链双判定、t11.0 破点）
    private const float DT = 0.5f;

    private static int total;
    private static int passed;


    public static string RunSim()
    {
        VerifyBattleMath();
        VerifyPointLedger();
        VerifyWaveManager();
        VerifyOutcomeEvaluator();
        VerifyCommandValidation();
        VerifyReviveChain();
        VerifyGuardBroken();
        VerifyWaveClearVictory();

        if (passed != total)
        {
            Debug.LogError($"{Tag} SIM-FAIL：{passed}/{total} 通过，失败明细见上方 FAIL 行");
            throw new InvalidOperationException($"{Tag} {total - passed} 项断言失败");
        }
        return $"SIM-ALL-PASS {passed}/{total}";
    }

    // ---------- 断言 1：BattleMath 双通道伤害边界 ----------

    private static void VerifyBattleMath()
    {
        Debug.Log($"{Tag} === 1 BattleMath ===");

        // atk(10) 远小于 def(50)：伤害 clamp 到最低 1
        Check("1.1 atk<=def 最低1", BattleMath.CalcDamage(10, 1f, 0f, 50, 0f, 0f, null) == 1);

        // 双通道：10×1.5+20=35，减 def 5 → 30
        Check("1.2 双通道公式", BattleMath.CalcDamage(10, 1.5f, 20f, 5, 0f, 0f, null) == 30);

        // 10×1.05=10.5 → AwayFromZero 进位 11（银行家舍入会得 10，此处锁死口径）
        Check("1.3 AwayFromZero 舍入", BattleMath.CalcDamage(10, 1.05f, 0f, 0, 0f, 0f, null) == 11);

        // rng=null 视为不暴击（确定性推演口径），即使 critRate>0
        Check("1.4 null rng 不暴击", BattleMath.CalcDamage(10, 1f, 0f, 0, 0.5f, 1f, null) == 10);

        // NextDouble 恒 0.0 < 0.5 → 必暴击：raw 10×(1+1.0)=20，减 def 2 → 18
        Check("1.5 暴击倍率", BattleMath.CalcDamage(10, 1f, 0f, 2, 0.5f, 1f, new FixedRandom(0.0)) == 18);

        // NextDouble 恒 0.999 >= 0.5 → 不暴击：10-2=8
        Check("1.6 暴击未触发", BattleMath.CalcDamage(10, 1f, 0f, 2, 0.5f, 1f, new FixedRandom(0.999)) == 8);

        // 负 atkadd 打穿下限：raw 5×0.5-10=-7.5 → round -8 → clamp 1
        Check("1.7 负值 clamp 1", BattleMath.CalcDamage(5, 0.5f, -10f, 0, 0f, 0f, null) == 1);
    }

    // ---------- 断言 2：PointLedger 供给/封顶/扣费 ----------

    private static void VerifyPointLedger()
    {
        Debug.Log($"{Tag} === 2 PointLedger ===");

        // 供给节奏：interval 2，不满间隔不供给
        var ledger = new PointLedger(0, 2f, 1, 99);
        ledger.Tick(1.9f);
        Check("2.1 不满间隔不供给", ledger.Current == 0);
        ledger.Tick(0.1f);
        Check("2.2 跨阈值供给+1", ledger.Current == 1);

        // 封顶：到顶后溢出丢失（明日方舟口径，到顶期间不累计）
        var capped = new PointLedger(0, 2f, 1, 2);
        capped.Tick(2f);
        capped.Tick(2f);
        capped.Tick(2f);
        Check("2.3 封顶溢出丢失", capped.Current == 2);

        // 扣费边界：不足不动余额，负数拒绝
        Check("2.4 CanAfford 边界", capped.CanAfford(2) && !capped.CanAfford(3));
        Check("2.5 超额 TrySpend 拒绝", !capped.TrySpend(3) && capped.Current == 2);
        capped.TrySpend(2);
        Check("2.6 扣费归零", capped.Current == 0);
        Check("2.7 负数 TrySpend 拒绝", !capped.TrySpend(-1));
    }

    // ---------- 断言 3：CombatWaveService 波次驱动时间轴（条目到点整队入队、间隔逐只出、波完成切波） ----------

    private static void VerifyWaveManager()
    {
        Debug.Log($"{Tag} === 3 波次驱动（CombatWaveService） ===");

        // 纯 C# 波次服务：直接构造配置（等价场景入口注入）
        var host = new GameObject("VerifyWaveServiceHost");
        GameObject spawnPointGo = null;
        try
        {
            var wave = new CombatWaveService();
            spawnPointGo = new GameObject("VerifySpawnPoint1");
            spawnPointGo.transform.position = new Vector3(10f, 0f, 0f);
            var config = new CombatBattleConfig
            {
                SpawnInterval = 1f,
                SpawnPoints = new List<SpawnPointBinding>
                {
                    new SpawnPointBinding { pointId = "P1", point = spawnPointGo.transform },
                },
            };

            // 波数据手搓：W1 = 第 1s 出 2 只、第 3s 出 1 只；W2 = 开波即出 1 只（T 列走真实懒解析）
            WaveRow w1 = MakeRow("WT0001", "W0001", "P1", "1[EN_Solider_AR_0001:2]", "3[EN_Solider_AR_0001:1]");
            WaveRow w2 = MakeRow("WT0002", "W0002", "P1", "0[EN_Solider_AR_0001:1]", null);
            var groups = new List<WaveGroup>
            {
                new WaveGroup("W0001", new[] { w1 }),
                new WaveGroup("W0002", new[] { w2 }),
            };
            wave.Begin(groups, config);

            var spawned = new List<Vector3>();
            var spawnedRoutes = new List<IReadOnlyList<Vector3>>();
            var spawnedLevels = new List<int>();
            // 回调签名四参（等级+route）：MakeRow 未配 routeId → 透传 null（无路线合法语义）；
            // T 列无 @ 后缀 → 等级缺省 1
            Action<string, int, Vector3, IReadOnlyList<Vector3>> record =
                (id, level, pos, route) => { spawnedLevels.Add(level); spawned.Add(pos); spawnedRoutes.Add(route); };

            // 拍 1（t0.5）：无到点条目
            wave.Tick(0.5f, record);
            Check("3.1 未到点不出兵", spawned.Count == 0 && wave.CurrentWaveNumber == 1);

            // 拍 2（t1.0）：W1 条目 1 到点 → 2 只入队，首只立即出，位置 = 绑定点 (10,0,0)
            wave.Tick(0.5f, record);
            Check("3.2 到点首只立即出+点位绑定+无路线透传+等级缺省1", spawned.Count == 1 && Near(spawned[0].x, 10f)
                && spawnedRoutes[0] == null && spawnedLevels[0] == 1);

            // 拍 3（t1.5）：第 2 只按间隔出
            wave.Tick(0.5f, record);
            Check("3.3 间隔逐只出", spawned.Count == 2);

            // 拍 4/5（t2.0/t2.5）：队列排空不出兵，波不切
            wave.Tick(0.5f, record);
            wave.Tick(0.5f, record);
            Check("3.4 队列空不出兵", spawned.Count == 2 && wave.CurrentWaveNumber == 1);

            // 拍 6（t3.0）：条目 2 到点出 1 只 → W1 全触发+队列空 → 切 W2
            wave.Tick(0.5f, record);
            Check("3.5 波完成切波", spawned.Count == 3 && wave.CurrentWaveNumber == 2);

            // 拍 7（W2 t0.5）：W2 条目 t=0 到点 → 1 只立即出 → 全部波次完成
            wave.Tick(0.5f, record);
            Check("3.6 新波首拍即出+AllSpawned", spawned.Count == 4 && wave.AllSpawned
                && wave.TotalWaves == 2 && wave.CurrentWaveNumber == 2);

            // 出完空转
            wave.Tick(0.5f, record);
            Check("3.7 出完空转", spawned.Count == 4);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            if (spawnPointGo != null) UnityEngine.Object.DestroyImmediate(spawnPointGo);
        }
    }

    // ---------- 断言 4：胜负评估器三态 ----------

    private static void VerifyOutcomeEvaluator()
    {
        Debug.Log($"{Tag} === 4 OutcomeEvaluator ===");

        var evaluator = new GuardPointEvaluator();

        var brokenCtx = new BattleEvaluationContext
        {
            GuardPoint = new GuardPointState(10),
            AllWavesSpawned = true,
            Units = new List<BattleUnitState>(),
        };
        brokenCtx.GuardPoint.TakeDamage(10);
        Check("4.1 破守点→Defeat", evaluator.Evaluate(brokenCtx) == BattleOutcome.Defeat);

        var clearCtx = new BattleEvaluationContext
        {
            GuardPoint = new GuardPointState(10),
            AllWavesSpawned = true,
            Units = new List<BattleUnitState>(),
        };
        Check("4.2 清波无存敌→Victory", evaluator.Evaluate(clearCtx) == BattleOutcome.Victory);

        var oneEnemyCtx = new BattleEvaluationContext
        {
            GuardPoint = new GuardPointState(10),
            AllWavesSpawned = true,
            Units = new List<BattleUnitState>
            {
                new BattleUnitState("EN_Solider_AR_0001", BattleCamp.Enemy, MakeStats(30, 5, 0, 2f, 1f), Vector3.zero),
            },
        };
        Check("4.3 有存敌→Ongoing", evaluator.Evaluate(oneEnemyCtx) == BattleOutcome.Ongoing);

        var notSpawnedCtx = new BattleEvaluationContext
        {
            GuardPoint = new GuardPointState(10),
            AllWavesSpawned = false,
            Units = new List<BattleUnitState>(),
        };
        Check("4.4 未出完不判胜", evaluator.Evaluate(notSpawnedCtx) == BattleOutcome.Ongoing);
    }

    // ---------- 断言 5：指令校验 + 流水记账（REJECT 不断号；本节零 Step） ----------

    private static void VerifyCommandValidation()
    {
        Debug.Log($"{Tag} === 5 CommandValidation ===");

        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(100, 10, 0, 1f, 10f), 1f, 0f),
            ("CH0002", MakeStats(80, 8, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 30, 10000, new[] { MakeWave(1, 100f) });
        EventCounter events = new EventCounter();
        events.Attach(controller);

        // 名额口径 = 编队白名单键数
        Check("5.1 名额=白名单键数", controller.MaxDeployed == 2);

        // 非白名单拒
        Check("5.2 非白名单拒", !controller.SubmitDeploy("EN_Solider_AR_0001", Vector3.zero));

        // 首次部署成功：30-20=10
        Check("5.3 部署成功扣费", controller.SubmitDeploy("CH0001", Vector3.zero)
            && controller.Ledger.Current == 10 && controller.DeployedCharacterCount == 1);

        // 重复上场拒（余额不动）
        Check("5.4 重复上场拒", !controller.SubmitDeploy("CH0001", Vector3.zero)
            && controller.Ledger.Current == 10);

        // 点数不足拒（10 < 20）
        Check("5.5 点数不足拒", !controller.SubmitDeploy("CH0002", Vector3.zero)
            && controller.Ledger.Current == 10);

        // Move 未知单位拒
        Check("5.6 Move 未知单位拒", !controller.SubmitMove("CH9999", Vector3.zero));

        // Move 成功写意图：目的地落位，Position 不动（②执行缺位）
        Check("5.7 Move 写意图不位移", controller.SubmitMove("CH0001", new Vector3(5f, 0f, 0f))
            && Near(controller.Units[0].MoveDestination.x, 5f)
            && Near(controller.Units[0].Position.x, 0f));

        // 流水：6 条（4 拒 2 成），seq 从 1 连续
        Check("5.8 流水条数", controller.CommandLog.Count == 6);
        Check("5.9 seq 连续", controller.CommandLog.ValidateSequence()
            && controller.CommandLog.Records[0].Seq == 1);

        // REJECT 记账：占号、原因可查、cost 恒 0
        BattleCommandRecord rejected = controller.CommandLog.Records[0];
        Check("5.10 REJECT 记账", rejected.Result == BattleCommandResult.Rejected
            && !string.IsNullOrEmpty(rejected.RejectReason) && rejected.Cost == 0);

        // Applied 记账：部署 cost 20、Move cost 0
        BattleCommandRecord deployed = controller.CommandLog.Records[1];
        BattleCommandRecord moved = controller.CommandLog.Records[5];
        Check("5.11 Applied 记账", deployed.Result == BattleCommandResult.Applied && deployed.Cost == 20
            && moved.Type == BattleCommandType.Move && moved.Cost == 0);
    }

    // ---------- 断言 6：Revive 递增费用链（伤害链已退役，改直构濒死夹具：模拟层零伤害，
    // 直构 Hp=0 触发死亡扫描 → 复活 → 再倒地；敌直构归零出表 → 清波 Victory） ----------

    private static void VerifyReviveChain()
    {
        Debug.Log($"{Tag} === 6 ReviveChain ===");

        // 角色 5 血、敌 1 只、守点 10000（不因破点判负）；初始 55 = 部署 20 + 复活 20 后剩 15
        BattleDataPack pack = MakePack(
            ("CH0003", MakeStats(5, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 1.5f, 1f), 1f, 0f));
        using CombatService controller = MakeController(pack, 55, 10000, new[] { MakeWave(1, 100f) });
        SimPerception sim = new SimPerception();
        EventCounter events = new EventCounter();
        events.Attach(controller);

        controller.SubmitDeploy("CH0003", new Vector3(9.5f, 0f, 0f));

        // 第 1 拍出兵；直构角色 Hp=0 → 第 2 拍死亡扫描倒地
        PumpStep(controller, sim);
        SetHp(controller.Units[0], 0);
        PumpStep(controller, sim);
        BattleUnitState character = controller.Units[0];
        Check("6.1 直构倒地", character.IsDowned && events.Downed == 1);

        // 首次复活费用 20×2^0=20
        Check("6.2 首次复活费用20", controller.GetReviveCost(character) == 20);

        // 复活满血、计数 +1
        Check("6.3 复活满血", controller.SubmitRevive("CH0003")
            && character.IsAlive && character.Hp == 5 && character.ReviveCount == 1);

        // 扣费：55-20-20=15
        Check("6.4 复活扣费", controller.Ledger.Current == 15 && events.Revived == 1);

        // 复活后角色回 Alive：再直构角色 Hp=0 + 敌 Hp=0 → 第 3 拍死亡扫描：角色二度倒地、敌出表 →
        // 波清 Victory（倒地不清场，复活链完整走一遍）
        SetHp(character, 0);
        SetHp(FindEnemy(controller), 0);
        PumpStep(controller, sim);
        Check("6.5 再度倒地+敌移除+清波胜利", character.IsDowned && events.Downed == 2
            && events.Removed == 1 && controller.Outcome == BattleOutcome.Victory);

        // 递增费用 20×2^1=40
        Check("6.6 复活费用递增40", controller.GetReviveCost(character) == 40);

        // 余额 15 < 40 → 拒，且保持倒地
        Check("6.7 点数不足复活拒", !controller.SubmitRevive("CH0003") && character.IsDowned);

        // 判定只发一次；倒地角色不清场（敌已出表）
        Check("6.8 判定一次+敌清场", events.Decided == 1 && controller.Units.Count == 1);

        // 供给未到 2s（3 拍 1.5s）→ 余额仍 15
        Check("6.9 冻结前供给快照", controller.Snapshot.Points == 15);

        Check("6.10 流水完整", controller.CommandLog.ValidateSequence()
            && events.Spawned == 2 && events.Wave == 0);
    }

    // ---------- 断言 7：破点 Defeat（伤害链已退役：守点伤害无 BE 链输入，直构 GuardPointState.TakeDamage
    // 验证 ③ 破点扫描与胜负评估；敌留存不因 Defeat 清场） ----------

    private static void VerifyGuardBroken()
    {
        Debug.Log($"{Tag} === 7 GuardBroken ===");

        BattleDataPack pack = MakePack(("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        // 守点 10 血：直构扣满即破
        using CombatService controller = MakeController(pack, 0, 10, new[] { MakeWave(1, 100f) });
        SimPerception sim = new SimPerception();
        EventCounter events = new EventCounter();
        events.Attach(controller);

        // 第 1 拍出兵；直构守点扣满 → 第 2 拍评估 Defeat
        PumpStep(controller, sim);
        controller.GuardPoint.TakeDamage(10);
        PumpStep(controller, sim);
        Check("7.1 直构破点判负", controller.Outcome == BattleOutcome.Defeat
            && controller.GuardPoint.Hp == 0 && controller.Snapshot.GuardPointHp == 0);

        // 判定只发一次；敌人不因 Defeat 被移除（⑥结算善后）
        Check("7.2 判定一次+敌留存", events.Decided == 1 && controller.Units.Count == 1);
    }

    // ---------- 断言 8：清波 Victory（伤害链已退役：敌直构 Hp=0 由死亡扫描出表，角色零出手；
    // 帧序：E1 第 1 拍出（wave0 [0,1]），E2/E3 第 2 拍同出（wave1 [0] 切换即出）；第 1/2 拍移除；
    // 第 2 拍清波 Victory；供给累计 1.0s 未到 2s → 余额仍 20） ----------

    private static void VerifyWaveClearVictory()
    {
        Debug.Log($"{Tag} === 8 WaveClearVictory ===");

        BattleDataPack pack = MakePack(
            ("CH0001", MakeStats(100, 10, 0, 1f, 10f), 1f, 0f),
            ("EN_Solider_AR_0001", MakeStats(30, 5, 0, 2f, 1f), 1f, 0f));
        // 守点 100 血（敌直构移除到不了）；两波 2+1 只
        using CombatService controller = MakeController(pack, 40, 100,
            new[] { MakeWave(2, 1f), MakeWave(1, 2f) });
        SimPerception sim = new SimPerception();
        EventCounter events = new EventCounter();
        events.Attach(controller);

        Check("8.1 部署扣费", controller.SubmitDeploy("CH0001", Vector3.zero)
            && controller.Ledger.Current == 20);

        // 逐拍直构现存敌人 Hp=0，死亡扫描出表；两波全出+全清 → Victory
        int guard = 0;
        while (controller.Outcome == BattleOutcome.Ongoing && guard++ < 40)
        {
            for (int i = 0; i < controller.Units.Count; i++)
            {
                if (controller.Units[i].Camp == BattleCamp.Enemy) SetHp(controller.Units[i], 0);
            }
            PumpStep(controller, sim);
        }
        Check("8.2 全歼清波胜利", controller.Outcome == BattleOutcome.Victory);

        // 敌人直构移除，到不了守点
        Check("8.3 守点未受损", controller.GuardPoint.Hp == 100);

        Check("8.4 战场只剩角色", controller.Units.Count == 1
            && controller.Units[0].Camp == BattleCamp.Character);

        // 供给：Victory 第 2 拍（累计 1.0s 未到 2s）→ 无供给，余额仍 20
        Check("8.5 供给节奏快照", controller.Snapshot.Points == 20);

        Check("8.6 事件账", events.Spawned == 4 && events.Removed == 3
            && events.Wave == 1 && events.Decided == 1 && controller.CommandLog.ValidateSequence());
    }

    // ---------- 测试基建 ----------

    // 感知替身（镜像能力化新架构）：意图生产直接复用两真策略——角色 DefaultTargetingStrategy、
    // 敌人 EnemyMeleeIntentStrategy（新架构 ④感知能力按阵营调用的同一对实现）；位移模拟 ②执行：
    // 敌人无攻击意图才朝 MoveDestination 直线走（镜像 BattleMoveAbility 走停裁决——WantAttack=false 即 Move 态，
    // 有目标/打守点站桩；角色位移玩家指令驱动，本脚本不模拟）。Position 直写 = BattleUnitState 注释许可的验证口。
    private sealed class SimPerception
    {
        private readonly DefaultTargetingStrategy characterSide = new DefaultTargetingStrategy();
        private readonly EnemyMeleeIntentStrategy enemySide = new EnemyMeleeIntentStrategy();

        public void UpdateAll(CombatService controller, float dt)
        {
            var context = new BattleIntentContext
            {
                Units = controller.Units,
                GuardPoint = controller.GuardPoint,
                GuardPointPosition = controller.GuardPointPosition,
            };
            for (int i = 0; i < controller.Units.Count; i++)
            {
                BattleUnitState unit = controller.Units[i];
                if (unit.Camp == BattleCamp.Character)
                {
                    characterSide.UpdateIntent(unit, context);
                    continue;
                }

                enemySide.UpdateIntent(unit, context);
                if (unit.HasAttackIntent) continue;

                Vector3 toDest = unit.MoveDestination - unit.Position;
                float step = unit.Stats.MoveSpeed * dt;
                if (toDest.sqrMagnitude <= step * step) unit.Position = unit.MoveDestination;
                else unit.Position += toDest.normalized * step;
            }
        }
    }

    // 恒定随机源（NextDouble 恒定值，暴击判定确定性；全限定避开 UnityEngine.Random 歧义）
    private sealed class FixedRandom : System.Random
    {
        private readonly double value;

        public FixedRandom(double value)
        {
            this.value = value;
        }

        public override double NextDouble() => value;
    }

    // 事件计数（模拟域 C# event → 断言触发次数与语义）
    private sealed class EventCounter
    {
        public int Spawned;
        public int Downed;
        public int Revived;
        public int Removed;
        public int Decided;
        public int Wave;

        public void Attach(CombatService controller)
        {
            controller.UnitSpawned += _ => Spawned++;
            controller.UnitDowned += _ => Downed++;
            controller.UnitRevived += _ => Revived++;
            controller.EnemyRemoved += _ => Removed++;
            controller.OutcomeDecided += _ => Decided++;
            controller.WaveChanged += _ => Wave++;
        }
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

    // 波表行手搓：timeNode 走真实懒解析入口（ParseCell），两个时间点用分号合成一格
    private static WaveRow MakeRow(string id, string waveId, string pointId, string t1, string t2)
    {
        string timeNode = string.IsNullOrEmpty(t2) ? t1 : $"{t1};{t2}";
        return new WaveRow { Id = id, WaveId = waveId, EnemyCreatePointId = pointId, TimeNode = timeNode };
    }

    // 统一推进一拍：④感知（意图+位移）先于 ③Step——镜像真机帧序（GAS Update 执行序 -1000 先于 CombatManager.Update）
    private static void PumpStep(CombatService controller, SimPerception sim)
    {
        sim.UpdateAll(controller, DT);
        controller.Step(DT);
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

    // 脚本化波次驱动（纯 C# 桩，模拟域脱离场景 Mono 用）：每波给战场绝对时刻表（出 EN_Solider_AR_0001 @(10,0,0)），
    // 到点逐只出；波内出完同拍即切下波并继续检查（镜像旧 WaveDirector 波间零间隔口径）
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

    // 取战场首个敌方单位（直构清场循环用；倒序遍历移除在 Step 内完成）
    private static BattleUnitState FindEnemy(CombatService controller)
    {
        IReadOnlyList<BattleUnitState> units = controller.Units;
        for (int i = 0; i < units.Count; i++)
            if (units[i].Camp == BattleCamp.Enemy) return units[i];
        return null;
    }

    private static bool Near(float actual)
    {
        return Math.Abs(actual) < EPS;
    }

    private static bool Near(float actual, float expected)
    {
        return Math.Abs(actual - expected) < EPS;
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
