using Core.Gear;
using Framework.Gameplay.Abilities.BetterHSM.Combat;
using Framework.Gameplay.Abilities.Stat;
using Framework.Gameplay.Abilities.Buff;
using Framework.Gameplay.Abilities.Configuration;
using Framework.Gameplay.Battle;
using UnityEngine;
using XLua;

namespace Framework.Gameplay.Abilities
{
    /// <summary>
    /// 区域检测（感知）能力运行时：从 ② 注册的战场面采集全部状态转移所需外部数据
    /// （敌人位置/有无/守点等），按阵营走既有意图策略写 ③ 意图字段，
    /// 再把决策结论镜像成上下文标志（WantAttack/IsMoving/Downed）——标志变化帧经 HSM 门控入口标脏，
    /// BHSM 下帧评估中断。中断切换状态即决策，本能力不做状态仲裁。
    /// 战斗数据未就绪（非战斗 prefab/未出生）时整能力空转。
    /// </summary>
    public sealed class PerceptionAbilityRuntime : AbilityRuntime
    {
        // 本能力在拥有者上下文中的读取键：单位模拟状态 / 战场共享面 / HSM 上下文 / HSM 门控入口。
        private const AbilityRuntimeDataType UnitDataType = AbilityRuntimeDataType.BattleUnit;
        private const AbilityRuntimeDataType WorldDataType = AbilityRuntimeDataType.BattleWorld;
        private const AbilityRuntimeDataType HsmDataType = AbilityRuntimeDataType.BetterHSM;
        private const AbilityRuntimeDataType GateDataType = AbilityRuntimeDataType.HSMGate;

        // 当前能力的静态配置。
        private readonly PerceptionAbilitySO _configuration;
        // 敌人侧的近战意图策略。
        private readonly EnemyMeleeIntentStrategy _enemyStrategy = new EnemyMeleeIntentStrategy();
        // 意图查询面：战场数据全战斗不变，首次就绪时接线一次。
        private readonly BattleIntentContext _intentContext = new BattleIntentContext();

        // 模拟层控制器（能量/技能 CD 读取入口；② 注册战场面时接线）。
        private CombatService _controller;

        // 当前单位模拟状态；② 注册就绪前为 null。
        private BattleUnitState _unit;
        // 当前单位战斗状态上下文；决策标志的写入目标。
        private CombatStateContext _stateContext;
        // 当前单位 HSM 门控标脏入口；HSM 未启用门控时为 null（未门控层每帧照常评估）。
        private HSMGateRuntimeData _gate;
        // 意图查询面是否已接线。
        private bool _intentContextWired;
        // HSM 上下文类型不符只报一次错（配置缺陷，能力此后停摆）。
        private bool _stateContextTypeLogged;

        // 每个单位各自持有脚本实例和输入表，复用表以避免逐帧创建 Lua 对象。
        private LuaTable _skillPolicy;
        private LuaTable _skillInputs;
        private LuaFunction _chooseSkill;
        private CharacterUnitConfig _characterConfig;

        /// <summary>创建感知能力运行时并保存配置引用。</summary>
        /// <param name="configuration">感知能力配置资产。</param>
        public PerceptionAbilityRuntime(PerceptionAbilitySO configuration)
        {
            _configuration = configuration;
        }

        /// <summary>绑定能力拥有者上下文并校验配置。</summary>
        /// <param name="ownerContext">当前单位的能力拥有者上下文。</param>
        public override void AbilityInit(AbilityOwnerContext ownerContext)
        {
            base.AbilityInit(ownerContext);
            if (_configuration == null) throw new System.InvalidOperationException("感知能力配置不能为空。");
        }

        /// <summary>执行能力普通帧逻辑：采数据 → 产意图 → 镜像标志 → 变化才标脏。</summary>
        /// <param name="deltaTime">当前帧时长，单位：秒。</param>
        public override void AbilityUpdate(float deltaTime)
        {
            // 依赖惰性就绪：② 注册数据与 HSM 初始化前整能力空转。
            if (_unit == null && !TryAcquireDependencies()) return;
            if (_stateContext == null) return;

            // 决策标志镜像：只比标志值不比原始数据（位置每帧变，按值比较才保门控生效）。
            float arriveSq = _configuration.MoveArriveDistance * _configuration.MoveArriveDistance;
            bool downed = _unit.IsDowned;

            // 意图生产：角色只判断“有没有可打候选”（不选目标；目标由 AttackStart/Attacking 状态索敌）；
            // 敌人仍走路径阻挡策略写目标。
            bool wantAttack;
            if (_unit.Camp == BattleCamp.Character)
            {
                wantAttack = DefaultTargetingStrategy.HasCandidate(_unit, _intentContext);
            }
            else
            {
                _enemyStrategy.UpdateIntent(_unit, _intentContext);
                wantAttack = _unit.HasAttackIntent;
            }

            // isMoving 必须在策略之后算：敌人策略会写 MoveDestination（路由/守点），提前算会读上一帧目的地
            bool isMoving = (_unit.MoveDestination - _unit.Position).sqrMagnitude > arriveSq;
            SkillSlot choice = downed || _unit.Hp <= 0
                ? SkillSlot.None : ChooseSkill(wantAttack, isMoving);
            bool wantTalent = choice == SkillSlot.Talent;
            SkillSlot pendingSkill = wantTalent ? SkillSlot.None : choice;
            bool wantSkill = pendingSkill != SkillSlot.None;

            if (_stateContext.WantAttack == wantAttack
                && _stateContext.IsMoving == isMoving
                && _stateContext.Downed == downed
                && _stateContext.WantSkill == wantSkill
                && _stateContext.WantTalent == wantTalent
                && _stateContext.PendingSkillSlot == pendingSkill) return;

            _stateContext.WantAttack = wantAttack;
            _stateContext.IsMoving = isMoving;
            _stateContext.Downed = downed;
            _stateContext.WantSkill = wantSkill;
            _stateContext.WantTalent = wantTalent;
            _stateContext.PendingSkillSlot = pendingSkill;
            _gate?.MarkGatedDirty();
        }

        /// <summary>释放能力持有的运行时依赖。</summary>
        public override void AbilityDispose()
        {
            ReleaseSkillPolicy();
            _characterConfig = null;
            _unit = null;
            _stateContext = null;
            _gate = null;
            base.AbilityDispose();
        }

        /// <summary>供 Lua 选择技能，并用底层可施放条件验证返回的槽位。</summary>
        /// <param name="hasTarget">是否存在可攻击目标。</param>
        /// <param name="isMoving">单位当前是否有移动意图。</param>
        /// <returns>Lua 返回且当前允许执行的槽位。</returns>
        private SkillSlot ChooseSkill(bool hasTarget, bool isMoving)
        {
            if (_chooseSkill == null || _unit.CastingSkillId != 0 ||
                !OwnerContext.TryGet(AbilityRuntimeDataType.Buff, out BuffRuntimeData _)) return SkillSlot.None;

            BattleUnitStats stats = _unit.Stats;
            CombatResourceService resources = _controller.Resources;
            bool canE = resources.CanCastSkill(_unit, stats.SkillEId)
                && _characterConfig.TryGetBehaviorClip(CombatSkillState<CombatStateContext>.BehaviorKeyE, out _);
            bool canQ = resources.CanCastSkill(_unit, stats.SkillQId)
                && _characterConfig.TryGetBehaviorClip(CombatSkillState<CombatStateContext>.BehaviorKeyQ, out _);
            bool canTalent = stats.TalentSkillId > 0 && stats.TalentSkillLevel > 0
                && _unit.TalentCastOnReviveCount != _unit.ReviveCount
                && _characterConfig.TryGetBehaviorClip(CombatTalentState<CombatStateContext>.BehaviorKey, out _);
            if (!canE && !canQ && !canTalent) return SkillSlot.None;

            try
            {
                _skillInputs.Set("canE", canE);
                _skillInputs.Set("canQ", canQ);
                _skillInputs.Set("canTalent", canTalent);
                _skillInputs.Set("hasTarget", hasTarget);
                _skillInputs.Set("isMoving", isMoving);
                _skillInputs.Set("hp", _unit.Hp);
                _skillInputs.Set("maxHp", _unit.GetStat(StatType.MaxHp));
                _skillInputs.Set("energy", _unit.Energy);
                _skillInputs.Set("maxEnergy", _unit.MaxEnergy);
                _skillInputs.Set("reviveCount", _unit.ReviveCount);
                string choice = _chooseSkill.Func<LuaTable, LuaTable, string>(_skillPolicy, _skillInputs);
                return choice switch
                {
                    "E" when canE => SkillSlot.E,
                    "Q" when canQ => SkillSlot.Q,
                    "Talent" when canTalent => SkillSlot.Talent,
                    _ => SkillSlot.None,
                };
            }
            catch (System.Exception exception)
            {
                // 脚本失败仅停用当前单位的策略，普攻与移动可以继续。
                ReleaseSkillPolicy();
                Debug.LogException(exception, OwnerContext.Owner);
                return SkillSlot.None;
            }
        }

        /// <summary>释放脚本实例、函数和复用的输入表。</summary>
        private void ReleaseSkillPolicy()
        {
            _chooseSkill?.Dispose();
            _skillInputs?.Dispose();
            _skillPolicy?.Dispose();
            _chooseSkill = null;
            _skillInputs = null;
            _skillPolicy = null;
        }

        // 惰性采集依赖：单位状态/战场面（②注册）与 HSM 上下文（BHSM 能力初始化注册）。
        private bool TryAcquireDependencies()
        {
            if (!OwnerContext.TryGet(UnitDataType, out BattleUnitRuntimeData unitData)) return false;
            if (!OwnerContext.TryGet(WorldDataType, out BattleWorldRuntimeData worldData)) return false;

            // 战场数据全战斗不变，首次接线一次（控制器内单位列表实例稳定）。
            if (!_intentContextWired)
            {
                CombatService controller = worldData.Controller;
                _controller = controller;
                _intentContext.Units = controller.Units;
                _intentContext.GuardPoint = controller.GuardPoint;
                _intentContext.GuardPointPosition = controller.GuardPointPosition;
                _intentContextWired = true;
            }

            _unit = unitData.Unit;

            // HSM 上下文：非战斗上下文属配置缺陷，报错一次后整能力停摆。
            if (!OwnerContext.TryGet(HsmDataType, out BetterHSMAbilityRuntimeData hsmData)) return false;
            if (!(hsmData.AbilityContext.StateContext is CombatStateContext stateContext))
            {
                if (!_stateContextTypeLogged)
                {
                    _stateContextTypeLogged = true;
                    Debug.LogError(
                        $"[感知能力] '{OwnerContext.Owner.name}' 的 HSM 上下文不是 CombatStateContext，感知停摆。",
                        OwnerContext.Owner);
                }
                return false;
            }
            _stateContext = stateContext;
            _unit = unitData.Unit;
            if (_unit.Camp == BattleCamp.Character &&
                OwnerContext.TryGet(AbilityRuntimeDataType.Behavior, out BehaviorAbilityRuntimeData behavior))
            {
                _characterConfig = behavior.UnitConfig as CharacterUnitConfig;
                if (_characterConfig != null && _characterConfig.SkillPolicy != null)
                {
                    try
                    {
                        _skillPolicy = LuaService.Instance.LoadInstance(_characterConfig.SkillPolicy);
                        _chooseSkill = _skillPolicy.Get<LuaFunction>("chooseSkill")
                            ?? throw new System.InvalidOperationException("策略缺少 chooseSkill 函数。");
                        _skillInputs = LuaService.Instance.NewTable();
                    }
                    catch (System.Exception exception)
                    {
                        ReleaseSkillPolicy();
                        Debug.LogException(exception, OwnerContext.Owner);
                    }
                }
            }

            // 门控入口：注册工厂在建图后注册；未启用门控的 HSM 没有，感知退化为仅写标志。
            OwnerContext.TryGet(GateDataType, out _gate);
            return true;
        }
    }
}
