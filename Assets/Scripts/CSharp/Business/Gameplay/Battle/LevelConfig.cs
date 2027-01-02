using System;
using System.Collections.Generic;
using UnityEngine;

namespace Business.Gameplay.Battle
{
    /// <summary>一条攻击属性对护甲属性的最终伤害倍率。</summary>
    [Serializable]
    public struct BattleAttributeRule
    {
        // 与攻击属性配置的 ID 一致。
        [Tooltip("攻击属性 ID")]
        public string attackAttribute;

        // 与受击方护甲属性配置的 ID 一致。
        [Tooltip("护甲属性 ID")]
        public string armorAttribute;

        // 最终伤害乘区，0 表示免疫。
        [Min(0f), Tooltip("最终伤害倍率，1 为中性，0 为免疫")]
        public float multiplier;
    }

    /// <summary>
    /// 关卡配置（SO）：一场战斗的静态参数——守点/点数经济/波次序列。
    /// 资产放 Assets/Configurations/Battle/，入 Addressables 组 Configuration-Battle（地址=levelId）。
    /// 本 SO 只承载关卡静态参数与胜负策略资产引用；关卡身份（stageId）与章波次表
    /// 由选关面板在出击时注入 CombatService，不走 SO。
    /// 胜负策略经 evaluatorAsset（GuardPointEvaluatorAsset 引用）关卡级注入，切片 2 随胜负系统补字段。
    /// </summary>
    [CreateAssetMenu(menuName = "AzureVanguard/Battle/LevelConfig", fileName = "LV_New")]
    public sealed class LevelConfig : ScriptableObject
    {
        [Header("Guard Point")]
        [Tooltip("守点最大生命（每关自由配置；2026-10-27 口径：不提倡超过 99——敌人每只按 EnemyTable.guardPointDamage 扣点血，守点血小才有破点压力）")]
        [SerializeField] private int guardPointMaxHp = 20;

        [Header("Point Economy")]
        [Tooltip("初始点数（开局立得）")]
        [SerializeField] private int initialPoints = 20;

        [Tooltip("点数供给间隔（秒）")]
        [SerializeField] private float pointSupplyInterval = 2f;

        [Tooltip("每次供给点数")]
        [SerializeField] private int pointSupplyAmount = 1;

        [Tooltip("点数上限（时间供给封顶，服务器可推算任意时刻上限）")]
        [SerializeField] private int pointCap = 50;

        [Header("Outcome")]
        [Tooltip("胜负策略资产（普通关=守点默认实现；挑战关引用继承变体）")]
        [SerializeField] private GuardPointEvaluatorAsset evaluatorAsset;

        // 仅覆盖本关需要改动的组合。
        [SerializeField, Tooltip("优先使用首个匹配项，其他组合读取 BattleAttributeTable")]
        private BattleAttributeRule[] attributeRules = Array.Empty<BattleAttributeRule>();

        /// <summary>当前关卡启用的属性克制规则。</summary>
        public IReadOnlyList<BattleAttributeRule> AttributeRules => attributeRules;

        // 守点最大生命
        public int GuardPointMaxHp => guardPointMaxHp;

        // 初始点数
        public int InitialPoints => initialPoints;

        // 点数供给间隔（秒）
        public float PointSupplyInterval => pointSupplyInterval;

        // 每次供给点数
        public int PointSupplyAmount => pointSupplyAmount;

        // 点数上限
        public int PointCap => pointCap;

        // 胜负策略资产（关卡级注入；null 时装配层兜底 new GuardPointEvaluator）
        public GuardPointEvaluatorAsset EvaluatorAsset => evaluatorAsset;
    }
}
