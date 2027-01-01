using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Business.UI
{
    /// <summary>
    /// Binds the shared unit details and the three tab pages under UnitStatPage.
    /// </summary>
    public class UnitStatPanelView : MonoBehaviour
    {
        [Header("头部")]
        [Tooltip("关闭按钮（点击关闭面板并恢复兄弟节点）")]
        [SerializeField] private Button closeBtn;

        [Tooltip("单位显示名（UnitName）")]
        [SerializeField] private TMP_Text unitNameText;

        [Tooltip("生命文本（HealthText）")]
        [SerializeField] private TMP_Text healthText;

        // Clips the sliced health fill without changing its dimensions.
        [Tooltip("Mask on HelathFillContainer that clips the sliced health fill.")]
        [SerializeField] private RectMask2D hpMask;

        [Tooltip("单位头像，敌人无头像时隐藏")]
        [SerializeField] private Image avatarImage;

        [Header("Tab 页")]
        [Tooltip("三页切换 Toggle（序 = 页序：Stat / Skills / Effect）")]
        [SerializeField] private Toggle[] pageToggles;

        [Tooltip("三页根节点（与 pageToggles 同序）")]
        [SerializeField] private GameObject[] pageRoots;

        [Header("Shared Unit Details")]
        [Tooltip("职业定位整块根节点（敌人 v1 无角色表行时整体失活）")]
        [SerializeField] private GameObject archetypeRoot;

        [Tooltip("职业定位文本（Archetype/Text）")]
        [SerializeField] private TMP_Text archetypeText;

        [Tooltip("职业定位图标（Archetype/Icon；Tag 图集 Tag_Small_* 切片）")]
        [SerializeField] private Image archetypeIcon;

        [Tooltip("角色标签容器（Tags/Viewport/Content；CHTagView 池化单元格）")]
        [SerializeField] private RectTransform tagContent;

        [Header("SkillsPage 技能行（4 行）")]
        [Tooltip("技能行绑定（序 = NormalAttack / Talent / Skill / EX）")]
        [SerializeField] private SkillRowBinding[] skillRows;

        [Header("EffectPage")]
        [Tooltip("buff 动态行容器（EffectPage 内 Scroll View 的 Content；v1 恒空）")]
        [SerializeField] private GameObject effectContentRoot;

        [Tooltip("buff 动态行模板（Content 下嵌套实例 EffectItem；SetupUnitStatPanel 拖引用，兜底按路径找）")]
        [SerializeField] private GameObject effectRowTemplate;

        // Format captured from the UnitName preview before runtime text replaces it.
        private string unitNameFormat;

        // Last name and level rendered by the per-frame detail refresh.
        private string displayedUnitName;
        private int displayedUnitLevel;

        /// <summary>关闭按钮。</summary>
        public Button CloseBtn => closeBtn;

        /// <summary>单位显示名。</summary>
        public TMP_Text UnitNameText => unitNameText;

        /// <summary>生命文本。</summary>
        public TMP_Text HealthText => healthText;

        /// <summary>单位头像。</summary>
        public Image AvatarImage => avatarImage;

        /// <summary>三页切换 Toggle（序 = 页序）。</summary>
        public Toggle[] PageToggles => pageToggles;

        /// <summary>三页根节点（与 Toggle 同序）。</summary>
        public GameObject[] PageRoots => pageRoots;

        /// <summary>Stat labels in the visual order of the rows under StatPage.</summary>
        public TMP_Text[] StatRowNames { get; private set; }

        /// <summary>Stat values in the same order as <see cref="StatRowNames"/>.</summary>
        public TMP_Text[] StatRowValues { get; private set; }

        /// <summary>职业定位整块根节点（敌人 v1 隐藏）。</summary>
        public GameObject ArchetypeRoot => archetypeRoot;

        /// <summary>职业定位文本。</summary>
        public TMP_Text ArchetypeText => archetypeText;

        /// <summary>职业定位图标。</summary>
        public Image ArchetypeIcon => archetypeIcon;

        /// <summary>角色标签容器（CHTagView 池化单元格）。</summary>
        public RectTransform TagContent => tagContent;

        /// <summary>The shared tag section under Container.</summary>
        public GameObject TagsRoot { get; private set; }

        /// <summary>技能行绑定（4 行）。</summary>
        public SkillRowBinding[] SkillRows => skillRows;

        /// <summary>效果条目列表的容器。</summary>
        public GameObject EffectContentRoot => effectContentRoot;

        /// <summary>buff 动态行模板（null 表示面板未装配模板，Control 首见告警一次后跳过）。</summary>
        public GameObject EffectRowTemplate => effectRowTemplate;

        /// <summary>Resolves unassigned references and discovers the stat rows from the prefab.</summary>
        public void EnsureBindings()
        {
            Transform t = transform;
            if (closeBtn == null) closeBtn = FindComponent<Button>(t, "CloseBtn");
            if (unitNameText == null) unitNameText = FindComponent<TMP_Text>(t, "Container/UnitName");
            unitNameFormat ??= BuildNameLevelFormat(unitNameText.text);
            if (healthText == null) healthText = FindComponent<TMP_Text>(t, "Container/HelathBG/HealthText");
            if (hpMask == null) hpMask = FindComponent<RectMask2D>(t, "Container/HelathBG/HelathFillContainer");
            if (avatarImage == null) avatarImage = FindComponent<Image>(t, "Container/UnitAvatar");

            if (pageToggles == null || pageToggles.Length == 0)
            {
                pageToggles = new[]
                {
                    FindComponent<Toggle>(t, "Container/Toggles/List/Item/BG"),
                    FindComponent<Toggle>(t, "Container/Toggles/List/Item (1)/BG"),
                    FindComponent<Toggle>(t, "Container/Toggles/List/Item (2)/BG"),
                };
            }
            if (pageRoots == null || pageRoots.Length == 0)
            {
                pageRoots = new[]
                {
                    FindGameObject(t, "Container/Page/StatPage"),
                    FindGameObject(t, "Container/Page/SkillsPage"),
                    FindGameObject(t, "Container/Page/EffectPage"),
                };
            }

            // Bind stat rows in hierarchy order and leave decorative children alone.
            Transform statContent = pageRoots[0].transform.Find("Scroll View/Viewport/Content");
            var names = new List<TMP_Text>(statContent.childCount);
            var values = new List<TMP_Text>(statContent.childCount);
            foreach (Transform row in statContent)
            {
                TMP_Text name = row.Find("Name")?.GetComponent<TMP_Text>();
                TMP_Text value = row.Find("Number")?.GetComponent<TMP_Text>();
                if (name == null || value == null) continue;
                names.Add(name);
                values.Add(value);
            }
            StatRowNames = names.ToArray();
            StatRowValues = values.ToArray();

            // Archetype and tags belong to the details container and stay visible across tabs.
            if (archetypeRoot == null)
                archetypeRoot = FindGameObject(t, "Container/Archetype");
            if (archetypeText == null) archetypeText = FindComponent<TMP_Text>(archetypeRoot.transform, "Text");
            if (archetypeIcon == null) archetypeIcon = FindComponent<Image>(archetypeRoot.transform, "Icon");
            TagsRoot = FindGameObject(t, "Container/Tags");
            if (tagContent == null) tagContent = FindComponent<RectTransform>(TagsRoot.transform, "Viewport/Content");

            if (skillRows == null || skillRows.Length == 0)
            {
                string[] rowNames = { "NormalAttack", "Talent", "Skill", "EX" };
                skillRows = new SkillRowBinding[rowNames.Length];
                for (int i = 0; i < rowNames.Length; i++)
                {
                    string basePath = $"Container/Page/SkillsPage/SkillsContainer/Scroll View/Viewport/Content/{rowNames[i]}";
                    skillRows[i] = new SkillRowBinding
                    {
                        rowRoot = FindGameObject(t, basePath),
                        skillName = FindComponent<TMP_Text>(t, $"{basePath}/SkillName"),
                        skillDescription = FindComponent<TMP_Text>(t, $"{basePath}/SkillDescription/Viewport/Content"),
                        skillIcon = FindComponent<Image>(t, $"{basePath}/Icon"),
                        skillType = SkillTypeForRow(rowNames[i]),
                    };
                }
            }

            // Each skill row keeps the markup from its own preview text.
            foreach (SkillRowBinding row in skillRows)
            {
                if (row?.SkillName == null) continue;
                row.NameLevelFormat ??= BuildNameLevelFormat(row.SkillName.text);
            }

            if (effectContentRoot == null)
            {
                effectContentRoot = FindGameObject(t,
                    "Container/Page/EffectPage/SkillsContainer/Scroll View/Viewport/Content");
            }

        }

        /// <summary>Displays the selected unit's name using the prefab's level suffix.</summary>
        /// <param name="displayName">The unit's current display name.</param>
        /// <param name="level">The character level, or zero for a name without a suffix.</param>
        public void SetUnitName(string displayName, int level)
        {
            if (displayedUnitName == displayName && displayedUnitLevel == level) return;
            displayedUnitName = displayName;
            displayedUnitLevel = level;
            unitNameText.text = level > 0 ? string.Format(unitNameFormat, displayName, level) : displayName;
        }

        /// <summary>Builds a two-value format from the prefab's name and Lv. preview.</summary>
        /// <param name="preview">The authored TMP text.</param>
        /// <returns>A format for the name and numeric level, or the name alone.</returns>
        private static string BuildNameLevelFormat(string preview)
        {
            int suffixStart = preview.IndexOf('<');
            if (suffixStart < 0) return "{0}";

            const string levelPrefix = "Lv.";
            int prefixStart = preview.IndexOf(levelPrefix, suffixStart, StringComparison.Ordinal);
            if (prefixStart < 0) return "{0}";

            // Replace only the preview name and the digits after Lv., keeping spacing and TMP tags intact.
            int numberStart = prefixStart + levelPrefix.Length;
            int numberEnd = numberStart;
            while (numberEnd < preview.Length && char.IsDigit(preview[numberEnd])) numberEnd++;
            if (numberEnd == numberStart) return "{0}";

            string beforeLevel = preview.Substring(suffixStart, numberStart - suffixStart);
            string afterLevel = preview.Substring(numberEnd);
            return "{0}" + beforeLevel + "{1}" + afterLevel;
        }

        /// <summary>Clips the health fill from the right while preserving its sliced sprite size.</summary>
        /// <param name="ratio">Current health divided by maximum health.</param>
        public void SetHealthRatio(float ratio)
        {
            bool visible = ratio > 0f;
            if (visible)
            {
                Vector4 padding = hpMask.padding;
                float rightPadding = Mathf.Max(0f, hpMask.rectTransform.rect.width - padding.x)
                    * (1f - Mathf.Clamp01(ratio));
                if (!Mathf.Approximately(padding.z, rightPadding))
                {
                    padding.z = rightPadding;
                    hpMask.padding = padding;
                }
            }
            if (hpMask.gameObject.activeSelf != visible) hpMask.gameObject.SetActive(visible);
        }

        // 行节点名 → 技能表槽位类型（与 CharacterSkillRow.SkillTypes 约定一致；本项目命名 EX = burst/Q）
        private static string SkillTypeForRow(string rowName)
        {
            switch (rowName)
            {
                case "Talent": return Business.Gameplay.Unit.CharacterSkillRow.SkillTypes.Talent;
                case "Skill": return Business.Gameplay.Unit.CharacterSkillRow.SkillTypes.E;
                case "EX": return Business.Gameplay.Unit.CharacterSkillRow.SkillTypes.Burst;
                default: return Business.Gameplay.Unit.CharacterSkillRow.SkillTypes.Normal;
            }
        }

        // 兜底路径查找组件；节点/组件缺失抛异常（早炸好过静默漏接）
        private static T FindComponent<T>(Transform root, string path) where T : Component
        {
            Transform t = root.Find(path);
            if (t == null) throw new InvalidOperationException($"[UnitStatPanelView] 节点缺失：{path}");
            T c = t.GetComponent<T>();
            if (c == null) throw new InvalidOperationException($"[UnitStatPanelView] {path} 上无 {typeof(T).Name}");
            return c;
        }

        private static GameObject FindGameObject(Transform root, string path)
        {
            Transform t = root.Find(path);
            if (t == null) throw new InvalidOperationException($"[UnitStatPanelView] 节点缺失：{path}");
            return t.gameObject;
        }


        /// <summary>一条技能行的节点绑定（行根 + 三引用 + 槽位类型）。</summary>
        [Serializable]
        public sealed class SkillRowBinding
        {
            [Tooltip("技能行根节点（行显隐用）")]
            [SerializeField] internal GameObject rowRoot;

            [Tooltip("技能名（SkillName）")]
            [SerializeField] internal TMP_Text skillName;

            [Tooltip("技能描述（SkillDescription）")]
            [SerializeField] internal TMP_Text skillDescription;

            [Tooltip("技能图标（Icon）")]
            [SerializeField] internal Image skillIcon;

            [Tooltip("槽位类型（CharacterSkillRow.SkillTypes：normal/e/burst/talent）")]
            [SerializeField] internal string skillType;

            /// <summary>技能行根节点（行显隐用）。</summary>
            public GameObject RowRoot => rowRoot;

            /// <summary>技能名。</summary>
            public TMP_Text SkillName => skillName;

            /// <summary>The format captured from this row's name and level preview.</summary>
            internal string NameLevelFormat { get; set; }

            /// <summary>技能描述。</summary>
            public TMP_Text SkillDescription => skillDescription;

            /// <summary>技能图标。</summary>
            public Image SkillIcon => skillIcon;

            /// <summary>槽位类型（CharacterSkillRow.SkillTypes）。</summary>
            public string SkillType => skillType;
        }

    }
}
