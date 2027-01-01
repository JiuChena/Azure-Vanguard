using System.Collections.Generic;
using Core.Base;
using Business.Gameplay.GAS.Buff;
using Business.Gameplay.Battle;
using UnityEngine;
using UnityEngine.U2D;

namespace Business.UI
{
    [DefaultExecutionOrder(1000)]
    public sealed class StatPanel : PanelBase
    {
        private const string BossPool = nameof(StatPanel) + "_BossStat";
        private const string CharacterPool = nameof(StatPanel) + "_CharacterStat";
        private const string EnemyPool = nameof(StatPanel) + "_EnemyStat";
        private static readonly string[] PoolNames = { BossPool, CharacterPool, EnemyPool };

        [SerializeField, Tooltip("普通敌人血条模板")]
        private UnitStatView enemyTemplate;
        [SerializeField, Tooltip("角色血条模板")]
        private UnitStatView characterTemplate;
        [SerializeField, Tooltip("固定在屏幕上方的 Boss 血条模板")]
        private UnitStatView bossTemplate;
        [SerializeField, Tooltip("敌人血条的承载层")]
        private RectTransform enemyLayer;
        [SerializeField, Tooltip("角色血条的承载层")]
        private RectTransform characterLayer;
        [SerializeField, Tooltip("Boss 血条的承载层")]
        private RectTransform bossLayer;
        [SerializeField, Tooltip("战斗跳字图集 Floater")]
        private SpriteAtlas floaterAtlas;
        // 每种跳字的外观覆盖，由战斗跳字设置窗口保存。
        [SerializeField, Tooltip("战斗跳字的缩放和附加图标，未配置的类型沿用默认值")]
        private FloaterStyle[] floaterStyles;

        public static StatPanel Current { get; private set; }
        private readonly Dictionary<BattleUnitState, UnitStatView> units = new Dictionary<BattleUnitState, UnitStatView>();
        private Canvas hudCanvas;
        private bool closing;

        protected override void EventInit()
        {
            Current = this;
            hudCanvas = GetComponent<Canvas>();
            if (Application.isPlaying)
                CombatService.Instance.Floater.Begin(hudCanvas, floaterAtlas, floaterStyles);
            SetHudVisible(!UnitStatPanel.HasVisibleDetails);
        }

        protected override void ComponentInit() { }
        public override bool ReceivesEscape => false;

        internal void SetHudVisible(bool visible)
        {
            if (hudCanvas != null) hudCanvas.enabled = visible;
        }

        /// <summary>按单位类型取用对应模板的血条，并刷新显示数据。</summary>
        /// <param name="unit">血条绑定的战斗单位。</param>
        /// <param name="target">用于投影的单位根节点。</param>
        /// <param name="effects">单位的效果容器。</param>
        /// <param name="hudHeight">相对世界 Y 轴的偏移高度，单位为米。</param>
        /// <param name="specialHp">额外可抵扣的生命值，未提供时不显示。</param>
        public void UpdateUnit(BattleUnitState unit, Transform target, BuffRuntimeData effects, float hudHeight, float specialHp = 0f)
        {
            if (closing || unit == null || target == null || effects == null) return;
            if (!units.TryGetValue(unit, out UnitStatView view))
            {
                UnitStatView template = GetTemplate(unit);
                if (template == null) return;
                RectTransform layer = unit.Stats.IsBoss ? bossLayer
                    : unit.Camp == BattleCamp.Character ? characterLayer : enemyLayer;
                if (layer == null) return;
                string poolName = unit.Stats.IsBoss ? BossPool
                    : unit.Camp == BattleCamp.Character ? CharacterPool : EnemyPool;
                GameObject item = ObjectsPool.Instance.Get(poolName, template.gameObject, layer, worldPositionStays: false);
                view = item.GetComponent<UnitStatView>();
                view.PoolName = poolName;
                view.transform.localScale = Vector3.one;
                view.transform.SetAsLastSibling();
                units.Add(unit, view);
                view.BindEffects(effects, this);
            }

            view.Refresh(unit, target, hudHeight, specialHp);
        }

        /// <summary>在战斗相机更新后统一投影普通单位的血条。</summary>
        private void LateUpdate()
        {
            if (units.Count == 0 && !Application.isPlaying) return;
            Camera camera = Camera.main;
            if (Application.isPlaying && Current == this) CombatService.Instance.Floater.Tick(camera, Time.deltaTime);
            if (units.Count == 0) return;
            Camera uiCamera = hudCanvas != null && hudCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? hudCanvas.worldCamera : null;
            foreach (var pair in units) pair.Value.UpdatePosition(pair.Key, camera, uiCamera);
        }

        /// <summary>选择单位样式，Boss 优先于阵营。</summary>
        /// <param name="unit">需要查找样式的战斗单位。</param>
        /// <returns>单位对应的血条模板。</returns>
        private UnitStatView GetTemplate(BattleUnitState unit) => unit.Stats.IsBoss ? bossTemplate
            : unit.Camp == BattleCamp.Character ? characterTemplate : enemyTemplate;

        /// <summary>重置实例并归还到同样式的血条池。</summary>
        /// <param name="unit">不再显示血条的战斗单位。</param>
        public void RemoveUnit(BattleUnitState unit)
        {
            if (unit == null || !units.TryGetValue(unit, out UnitStatView view)) return;
            units.Remove(unit);
            RecycleUnit(view);
        }

        private static void RecycleUnit(UnitStatView view)
        {
            if (view == null) return;
            view.Release();
            ObjectsPool.Existing?.Put(view.PoolName, view.gameObject, worldPositionStays: false);
        }

        public override void HidePanel()
        {
            closing = true;
            RecycleUnits();
            base.HidePanel();
        }

        private void RecycleUnits()
        {
            foreach (UnitStatView view in units.Values) RecycleUnit(view);
            units.Clear();
        }

        protected override void OnDestroy()
        {
            RecycleUnits();
            if (ObjectsPool.Existing is ObjectsPool pool)
            {
                foreach (string poolName in PoolNames)
                {
                    pool.Clear(poolName + UnitStatView.EffectIconPoolSuffix);
                    pool.Clear(poolName);
                }
            }
            if (Current == this)
            {
                if (Application.isPlaying && CombatService.TryGetExisting(out var battle)) battle.Floater.Reset();
                Current = null;
            }
            base.OnDestroy();
        }
    }
}
