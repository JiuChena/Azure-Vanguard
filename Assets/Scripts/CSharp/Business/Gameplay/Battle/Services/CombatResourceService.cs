using System.Collections.Generic;
using UnityEngine;
using Business.Gameplay.GAS.Stat;
using Business.Gameplay.Unit;

namespace Business.Gameplay.Battle
{
    /// <summary>
    /// 战斗资源子服务：点数台账供给/扣费、技能 CD 节拍、能量入账/消耗。
    /// 所有计时跟随模拟 Step，暂停/倍速天然生效。
    /// </summary>
    public sealed class CombatResourceService : ICombatSubservice
    {
        /// <summary>单位成功支付大招消耗并进入冷却后通知效果脚本。</summary>
        internal event System.Action<BattleUnitState> BurstStarted;

        // 所属战斗服务（能量结算读光环）。
        private CombatService service;

        /// <summary>点数台账（每场新建；Reset 置空）。</summary>
        public PointLedger Ledger { get; private set; }

        /// <summary>技能 CD 管理器（常驻实例，Reset 清空）。</summary>
        public SkillCooldownManager Cooldowns { get; } = new SkillCooldownManager();

        /// <summary>当前点数（无战斗时为 0）。</summary>
        public int Points => Ledger != null ? Ledger.Current : 0;

        /// <summary>距下次点数补给的秒数（无战斗/到顶为 0）。</summary>
        public float SecondsToNextSupply => Ledger != null ? Ledger.SecondsToNextSupply : 0f;

        /// <summary>绑定战斗服务与点数台账（重复调用先清空）。</summary>
        /// <param name="combatService">所属战斗服务；不允许为 null。</param>
        /// <param name="ledger">点数台账；不允许为 null。</param>
        public void Begin(CombatService combatService, PointLedger ledger)
        {
            Reset();
            service = combatService;
            Ledger = ledger;
        }

        /// <summary>清空点数台账与全部 CD 记录。</summary>
        public void Reset()
        {
            Ledger = null;
            Cooldowns.Clear();
            BurstStarted = null;
            service = null;
        }

        /// <summary>推进一拍：点数供给 + 技能 CD。</summary>
        /// <param name="dt">本拍时长（秒）。</param>
        public void Tick(float dt)
        {
            Ledger?.Tick(dt);
            Cooldowns.Tick(dt);
        }

        /// <summary>尝试扣费（余额不足返回 false，不动余额）。</summary>
        /// <param name="cost">费用。</param>
        /// <returns>扣费成功返回 true。</returns>
        public bool TrySpend(int cost)
        {
            return Ledger != null && Ledger.TrySpend(cost);
        }

        /// <summary>能量入账（受光环充能效率乘区，clamp 到单位上限）。</summary>
        /// <param name="unit">目标单位。</param>
        /// <param name="amount">基础回能量。</param>
        public void AddEnergy(BattleUnitState unit, int amount)
        {
            if (unit == null || !unit.IsAlive || unit.MaxEnergy <= 0 || amount <= 0) return;
            float energyRecharge = unit.GetStat(StatType.EnergyRecharge);
            int gained = Mathf.RoundToInt(amount * energyRecharge);
            if (gained <= 0) return;
            unit.Energy = Mathf.Min(unit.MaxEnergy, unit.Energy + gained);
        }

        /// <summary>按敌人表给仍在场的击杀者增加能量。</summary>
        /// <param name="enemy">刚被击杀的敌人。</param>
        internal void RewardEnemyKill(BattleUnitState enemy)
        {
            BattleUnitState killer = enemy.LastDamageSource;
            if (killer == null || killer.Hp <= 0 || !BattleDataModule.TryGetEnemyEnergyOnKill(enemy.UnitId, out int gain)) return;
            IReadOnlyList<BattleUnitState> units = service.Units;
            for (int i = 0; i < units.Count; i++)
            {
                if (!ReferenceEquals(units[i], killer)) continue;
                AddEnergy(killer, gain);
                return;
            }
        }

        /// <summary>抽取能量，允许部分扣除；技能施放必须使用 TryStartSkillCast 的足额校验。</summary>
        /// <param name="unit">目标单位。</param>
        /// <param name="amount">请求消耗量。</param>
        /// <returns>实际扣除量。</returns>
        public int SpendEnergy(BattleUnitState unit, int amount)
        {
            if (unit == null || unit.MaxEnergy <= 0 || amount <= 0) return 0;
            int actual = Mathf.Min(unit.Energy, amount);
            unit.Energy -= actual;
            return actual;
        }

        /// <summary>按技能配置统一判定能量与冷却，零消耗技能不要求能量上限。</summary>
        /// <param name="unit">施放单位，必须存活。</param>
        /// <param name="skillId">本次施放的技能编号。</param>
        /// <returns>技能存在、冷却就绪且能量足额时返回 true。</returns>
        public bool CanCastSkill(BattleUnitState unit, int skillId)
        {
            return unit != null && unit.IsAlive && skillId > 0
                && BattleDataModule.TryGetSkill(skillId, out CharacterSkillRow row)
                && row.EnergyCost >= 0 && unit.Energy >= row.EnergyCost
                && Cooldowns.IsReady(unit, skillId);
        }

        /// <summary>足额支付配置的技能能量，再启动冷却与施放回能；拒绝时不产生任何资源副作用。</summary>
        /// <param name="unit">施放单位，必须存活。</param>
        /// <param name="skillId">本次施放的技能编号。</param>
        /// <returns>施放资源结算成功时返回 true。</returns>
        public bool TryStartSkillCast(BattleUnitState unit, int skillId)
        {
            if (!CanCastSkill(unit, skillId) || !BattleDataModule.TryGetSkill(skillId, out CharacterSkillRow row)) return false;

            // 支付先于回能，禁止用本次技能回能垫付施放消耗。
            unit.Energy -= row.EnergyCost;
            Cooldowns.StartCooldown(unit, skillId, row.Cooldown);
            AddEnergy(unit, row.EnergyGain);
            if (skillId == unit.Stats.SkillQId) BurstStarted?.Invoke(unit);
            return true;
        }
    }
}
