using Business.UI;
using System;
using System.Collections.Generic;
using Business.Gameplay.Battle;
using UnityEditor;
using UnityEditor.U2D;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UIElements;
using VertexHelper = UnityEngine.UI.VertexHelper;

/// <summary>按类型调节战斗跳字外观并实时预览。</summary>
internal sealed class CombatFloaterSetting : EditorWindow
{
    // Preload 使用的 StatPanel 预制体，通过 GUID 跟随资产移动。
    private const string StatPanelGuid = "52255dfaad3ed8e4ba06b4e547db1585";
    // 两种伤害共用一个入口，预制体中的样式编号保持不变。
    private static readonly List<string> TypeLabels = new List<string>
    {
        "伤害", "回血", "护盾", "Weak", "Resist", "Block", "Immune", "Miss"
    };
    private static readonly string[] AttackIds = { "Normal", "Piercing", "Special", "Explosive" };
    // 下拉选项与实际写入预制体的枚举值一一对应。
    private static readonly List<string> AnchorLabels = new List<string> { "左上", "右上", "左下", "右下", "中心" };
    private static readonly FloaterAnchor[] Anchors =
    {
        FloaterAnchor.TopLeft, FloaterAnchor.TopRight, FloaterAnchor.BottomLeft,
        FloaterAnchor.BottomRight, FloaterAnchor.Center
    };
    // 仅缓存预览所需的图集字形，不创建战斗场景对象。
    private readonly CombatFloaterService previewService = new CombatFloaterService();
    private readonly FloaterView.Glyph[] glyphBuffer = new FloaterView.Glyph[10];
    private readonly List<UIVertex> triangles = new List<UIVertex>();
    private VertexHelper mesh;
    private SerializedObject panel;
    // 每个类型的未保存设置，切换类型时保留。
    private readonly FloaterStyle[] drafts = new FloaterStyle[(int)FloaterStyleId.Miss + 1];
    // 战斗使用的图集，读取旧配置时从打包源恢复 Sprite 引用。
    private SpriteAtlas atlas;
    // 预览绘制所需的纹理、主内容边界和参考点。
    private Texture texture;
    private Rect contentBounds;
    private Vector2 referencePoint;
    private bool hasIcon;
    private Vector2 extent;
    // 当前类型的设置、示例和双档预览控件。
    private PopupField<string> typeField;
    private PopupField<string> attackField;
    private Toggle criticalField;
    private int StyleIndex => typeField.index == 0
        ? (int)(criticalField.value ? FloaterStyleId.Critical : FloaterStyleId.Damage)
        : typeField.index + 1;
    private FloatField minField;
    private FloatField maxField;
    // 数字类型的缩放前额外字间距。
    private FloatField spacingField;
    // 数字间距输入框和批量应用按钮所在的行。
    private VisualElement spacingRow;
    private ObjectField iconField;
    private FloatField heightField;
    private VisualElement iconOptions;
    private PopupField<string> anchorField;
    private Vector2Field offsetField;
    private IntegerField amountField;
    private Toggle guidesField;
    private VisualElement minPreview;
    private VisualElement maxPreview;
    private Label minLabel;
    private Label maxLabel;
    private HelpBox status;
    private Button saveButton;

    #region Editor window

    /// <summary>从 Tools 菜单打开预览与调参窗口。</summary>
    [MenuItem("Tools/战斗/战斗跳字设置与预览")]
    private static void Open()
    {
        var window = GetWindow<CombatFloaterSetting>("CombatFloaterSetting");
        window.minSize = new Vector2(570f, 490f);
    }

    /// <summary>创建调参控件和网格预览，并读取 StatPanel 的已保存值。</summary>
    public void CreateGUI()
    {
        var root = rootVisualElement;
        root.Clear();
        root.style.paddingTop = root.style.paddingBottom = 10f;
        root.style.paddingLeft = root.style.paddingRight = 12f;

        // 从实际 HUD 资源取图集和定位配置。
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(StatPanelGuid));
        if (prefab == null || !prefab.TryGetComponent(out StatPanel statPanel))
        {
            root.Add(new HelpBox("找不到战斗使用的 StatPanel 预制体。", HelpBoxMessageType.Error));
            return;
        }

        panel?.Dispose();
        panel = new SerializedObject(statPanel);
        atlas = (SpriteAtlas)panel.FindProperty("floaterAtlas").objectReferenceValue;
        previewService.Reset();
        if (atlas != null)
        {
            if (atlas.spriteCount == 0)
                SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget, false);
            previewService.LoadGlyphs(atlas);
        }
        mesh ??= new VertexHelper();

        // 附图可直接从 Project 拖入持久化的 Sprite 资源。
        typeField = new PopupField<string>("跳字类型", TypeLabels, 0);
        attackField = new PopupField<string>("预览攻击属性", new List<string>
            { "普通 · 白", "贯穿 · 黄", "特殊 · 蓝", "爆炸 · 红" }, 0)
        { tooltip = "攻击属性只决定数字颜色。四种属性共用非暴击与暴击两套样式。" };
        criticalField = new Toggle("暴击（显示底板）") { value = true };
        minField = new FloatField("最小缩放") { tooltip = "跳字出现时的倍率，1 为原始排版尺寸" };
        maxField = new FloatField("最大缩放") { tooltip = "跳字弹出到峰值时的倍率" };
        spacingField = new FloatField("数字字间距")
        {
            tooltip = "相邻数字的额外间距，单位为缩放前的 Canvas UI 单位。负值收紧，正值拉开。",
            style = { width = 220f }
        };
        spacingRow = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center } };
        spacingRow.Add(spacingField);
        spacingRow.Add(new Button(ApplySpacingToAllNumbers)
        {
            text = "应用到所有数字跳字",
            tooltip = "将当前字间距同步到非暴击伤害、暴击伤害、回血和护盾。"
        });
        iconField = new ObjectField("附加图标")
        {
            objectType = typeof(Sprite),
            allowSceneObjects = false,
            tooltip = "从 Project 拖入 Floater 图集中的 Sprite，清空后隐藏。"
        };
        heightField = new FloatField("图标原始高度") { tooltip = "Canvas UI 单位，随后跟随整条跳字一起缩放" };
        anchorField = new PopupField<string>("数字参考点", AnchorLabels, 3);
        anchorField.label = "主内容参考点";
        offsetField = new Vector2Field("图标轴心偏移") { tooltip = "Canvas UI 单位，X 向右，Y 向上" };
        amountField = new IntegerField("示例数值") { value = 1234 };
        guidesField = new Toggle("显示辅助线") { value = true, tooltip = "蓝色为主内容参考点，黄色为图标轴心" };
        root.Add(typeField);
        root.Add(attackField);
        root.Add(criticalField);
        root.Add(minField);
        root.Add(maxField);
        root.Add(spacingRow);
        root.Add(iconField);
        iconOptions = new VisualElement();
        iconOptions.Add(heightField);
        iconOptions.Add(anchorField);
        iconOptions.Add(offsetField);
        root.Add(iconOptions);
        root.Add(amountField);
        root.Add(guidesField);

        // 两格共用取景倍率，能直接对比最小和最大状态。
        var previewRow = new VisualElement { style = { flexDirection = FlexDirection.Row, flexGrow = 1f } };
        minPreview = AddPreview(previewRow, true, out minLabel);
        maxPreview = AddPreview(previewRow, false, out maxLabel);
        root.Add(previewRow);

        var actions = new VisualElement { style = { flexDirection = FlexDirection.Row } };
        saveButton = new Button(SaveStyles) { text = "保存到 StatPanel" };
        actions.Add(saveButton);
        actions.Add(new Button(ReadStyles) { text = "读取已保存值" });
        root.Add(actions);
        status = new HelpBox();
        root.Add(status);

        typeField.RegisterValueChangedCallback(_ => ShowStyle());
        attackField.RegisterValueChangedCallback(_ => RefreshPreview());
        criticalField.RegisterValueChangedCallback(_ => ShowStyle());
        minField.RegisterValueChangedCallback(_ => EditStyle());
        maxField.RegisterValueChangedCallback(_ => EditStyle());
        spacingField.RegisterValueChangedCallback(change =>
        {
            // 只有编辑间距才覆盖该类型的原有默认值。
            ref var style = ref drafts[StyleIndex];
            style.OverrideDigitSpacing = true;
            style.DigitSpacing = change.newValue;
            RefreshPreview();
        });
        iconField.RegisterValueChangedCallback(change =>
        {
            // 清空旧名称，显式清除引用时不会恢复旧图标。
            ref var style = ref drafts[StyleIndex];
            style.IconSprite = (Sprite)change.newValue;
            style.LegacyIcon = string.Empty;
            RefreshPreview();
        });
        heightField.RegisterValueChangedCallback(_ => EditStyle());
        anchorField.RegisterValueChangedCallback(_ => EditStyle());
        offsetField.RegisterValueChangedCallback(_ => EditStyle());
        amountField.RegisterValueChangedCallback(_ => RefreshPreview());
        guidesField.RegisterValueChangedCallback(_ =>
        {
            minPreview.MarkDirtyRepaint();
            maxPreview.MarkDirtyRepaint();
        });
        ReadStyles();
    }

    /// <summary>关闭窗口或重载脚本时释放图集精灵副本和预览缓冲区。</summary>
    private void OnDisable()
    {
        previewService.Reset();
        mesh?.Dispose();
        mesh = null;
        panel?.Dispose();
        panel = null;
    }

    #endregion

    #region Settings

    /// <summary>重新读取全部已保存样式，覆盖窗口里的临时编辑。</summary>
    private void ReadStyles()
    {
        panel.Update();
        for (int i = 0; i < drafts.Length; i++) drafts[i] = FloaterStyle.DefaultFor((FloaterStyleId)i);
        var array = panel.FindProperty("floaterStyles");
        for (int i = 0; i < array.arraySize; i++)
        {
            var entry = array.GetArrayElementAtIndex(i);
            int id = entry.FindPropertyRelative(nameof(FloaterStyle.Id)).intValue;
            if ((uint)id >= (uint)drafts.Length) continue;
            drafts[id] = new FloaterStyle
            {
                Id = (FloaterStyleId)id,
                MinScale = entry.FindPropertyRelative(nameof(FloaterStyle.MinScale)).floatValue,
                MaxScale = entry.FindPropertyRelative(nameof(FloaterStyle.MaxScale)).floatValue,
                OverrideDigitSpacing = entry.FindPropertyRelative(nameof(FloaterStyle.OverrideDigitSpacing)).boolValue,
                DigitSpacing = entry.FindPropertyRelative(nameof(FloaterStyle.DigitSpacing)).floatValue,
                IconSprite = (Sprite)entry.FindPropertyRelative(nameof(FloaterStyle.IconSprite)).objectReferenceValue,
                LegacyIcon = entry.FindPropertyRelative(nameof(FloaterStyle.LegacyIcon)).stringValue,
                IconHeight = entry.FindPropertyRelative(nameof(FloaterStyle.IconHeight)).floatValue,
                Anchor = (FloaterAnchor)entry.FindPropertyRelative(nameof(FloaterStyle.Anchor)).intValue,
                Offset = entry.FindPropertyRelative(nameof(FloaterStyle.Offset)).vector2Value
            };
        }
        // 旧名称迁移到原始 Sprite 资产，避免保存图集生成的临时副本。
        for (int i = 0; i < drafts.Length; i++)
        {
            ref var style = ref drafts[i];
            style.NormalizeDamageIcon();
            if (style.IconSprite != null || string.IsNullOrEmpty(style.LegacyIcon)) continue;
            style.IconSprite = FindLegacyIcon(style.LegacyIcon);
            if (style.IconSprite != null) style.LegacyIcon = string.Empty;
        }
        ShowStyle();
    }

    /// <summary>从同一图集的打包源定位旧名称对应的原始精灵。</summary>
    /// <param name="iconName">已保存的图集字形名称。</param>
    /// <returns>可保存的 Sprite 引用，缺少资源时为空。</returns>
    private Sprite FindLegacyIcon(string iconName)
    {
        if (atlas == null) return null;
        foreach (var packable in atlas.GetPackables())
        {
            if (packable is Sprite sprite && sprite.name == iconName) return sprite;
            if (packable is not Texture2D) continue;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(packable)))
                if (asset is Sprite candidate && candidate.name == iconName && atlas.CanBindTo(candidate)) return candidate;
        }
        return null;
    }

    /// <summary>将选中类型的草稿显示到控件。</summary>
    private void ShowStyle()
    {
        var style = drafts[StyleIndex];
        minField.SetValueWithoutNotify(style.MinScale);
        maxField.SetValueWithoutNotify(style.MaxScale);
        spacingField.SetValueWithoutNotify(style.EffectiveDigitSpacing);
        iconField.SetValueWithoutNotify(style.IconSprite);
        heightField.SetValueWithoutNotify(style.IconHeight);
        int index = Array.IndexOf(Anchors, style.Anchor);
        anchorField.SetValueWithoutNotify(AnchorLabels[index >= 0 ? index : 3]);
        offsetField.SetValueWithoutNotify(style.Offset);
        var numberFieldDisplay = CombatFloaterService.IsNumber(style.Id) ? DisplayStyle.Flex : DisplayStyle.None;
        spacingRow.style.display = amountField.style.display = numberFieldDisplay;
        attackField.style.display = criticalField.style.display = typeField.index == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        iconField.style.display = style.Id == FloaterStyleId.Damage ? DisplayStyle.None : DisplayStyle.Flex;
        iconField.SetEnabled(style.Id != FloaterStyleId.Critical);
        iconField.label = style.Id == FloaterStyleId.Critical ? "暴击底板" : "附加图标";
        iconField.tooltip = style.Id == FloaterStyleId.Critical ? "所有暴击固定使用红色 Crit 底板，可调整尺寸与位置。"
            : "从 Project 拖入 Floater 图集中的 Sprite，清空后隐藏。";
        RefreshPreview();
    }

    /// <summary>把当前字间距写入所有数字跳字的草稿。</summary>
    private void ApplySpacingToAllNumbers()
    {
        float spacing = spacingField.value;
        if (float.IsNaN(spacing) || float.IsInfinity(spacing)) return;

        // 保留每种跳字的其他设置，只同步字间距。
        for (int i = 0; i < drafts.Length; i++)
        {
            ref var style = ref drafts[i];
            if (!CombatFloaterService.IsNumber(style.Id)) continue;
            style.OverrideDigitSpacing = true;
            style.DigitSpacing = spacing;
        }
        RefreshPreview();
    }

    /// <summary>将窗口输入更新到当前类型的草稿并刷新参考图。</summary>
    private void EditStyle()
    {
        ref var style = ref drafts[StyleIndex];
        style.MinScale = minField.value;
        style.MaxScale = maxField.value;
        style.IconHeight = heightField.value;
        style.Anchor = Anchors[anchorField.index];
        style.Offset = offsetField.value;
        RefreshPreview();
    }

    /// <summary>保存所有类型的草稿到实际战斗 HUD 预制体。</summary>
    private void SaveStyles()
    {
        panel.Update();
        var array = panel.FindProperty("floaterStyles");
        array.arraySize = drafts.Length;
        for (int i = 0; i < drafts.Length; i++)
        {
            var style = drafts[i];
            var entry = array.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative(nameof(FloaterStyle.Id)).intValue = (int)style.Id;
            entry.FindPropertyRelative(nameof(FloaterStyle.MinScale)).floatValue = style.MinScale;
            entry.FindPropertyRelative(nameof(FloaterStyle.MaxScale)).floatValue = style.MaxScale;
            entry.FindPropertyRelative(nameof(FloaterStyle.OverrideDigitSpacing)).boolValue = style.OverrideDigitSpacing;
            entry.FindPropertyRelative(nameof(FloaterStyle.DigitSpacing)).floatValue = style.DigitSpacing;
            entry.FindPropertyRelative(nameof(FloaterStyle.IconSprite)).objectReferenceValue = style.IconSprite;
            entry.FindPropertyRelative(nameof(FloaterStyle.LegacyIcon)).stringValue = style.LegacyIcon ?? string.Empty;
            entry.FindPropertyRelative(nameof(FloaterStyle.IconHeight)).floatValue = style.IconHeight;
            entry.FindPropertyRelative(nameof(FloaterStyle.Anchor)).intValue = (int)style.Anchor;
            entry.FindPropertyRelative(nameof(FloaterStyle.Offset)).vector2Value = style.Offset;
        }
        panel.ApplyModifiedProperties();
        AssetDatabase.SaveAssetIfDirty(panel.targetObject);
        status.text = "已保存。下次初始化战斗 HUD 时生效。";
        status.messageType = HelpBoxMessageType.Info;
        status.style.display = DisplayStyle.Flex;
    }

    #endregion

    #region Preview

    /// <summary>构建用于绘制单档大小的预览区域。</summary>
    /// <param name="row">双档预览的容器。</param>
    /// <param name="minimum">true 时显示最小倍率，否则显示最大倍率。</param>
    /// <param name="label">显示档位倍率的标签。</param>
    /// <returns>用于展示该档网格的绘制区域。</returns>
    private VisualElement AddPreview(VisualElement row, bool minimum, out Label label)
    {
        var column = new VisualElement { style = { flexGrow = 1f, flexBasis = 0f, marginTop = 6f, marginBottom = 8f } };
        if (minimum) column.style.marginRight = 8f;
        label = new Label { style = { unityTextAlign = TextAnchor.MiddleCenter } };
        var area = new VisualElement
        {
            style = { flexGrow = 1f, minHeight = 120f, backgroundColor = new Color(0.105f, 0.125f, 0.16f) }
        };
        area.generateVisualContent += context => DrawPreview(context, area, minimum);
        column.Add(label);
        column.Add(area);
        row.Add(column);
        return area;
    }

    /// <summary>从战斗共用的网格构建方法读取用于预览的三角形。</summary>
    private void RefreshPreview()
    {
        amountField.SetValueWithoutNotify(Mathf.Max(1, amountField.value));
        var style = drafts[StyleIndex];
        bool wantsIcon = style.HasIcon;
        iconOptions.style.display = wantsIcon ? DisplayStyle.Flex : DisplayStyle.None;
        guidesField.style.display = wantsIcon ? DisplayStyle.Flex : DisplayStyle.None;
        minLabel.text = $"最小 {style.MinScale:0.##}×";
        maxLabel.text = $"最大 {style.MaxScale:0.##}×";

        // 记录网格的统一取景范围，两档在同一比例尺下渲染。
        triangles.Clear();
        extent = Vector2.zero;
        texture = style.IsValid ? previewService.BuildPreview(mesh, glyphBuffer, amountField.value, style,
            AttackIds[attackField.index], out contentBounds, out referencePoint, out hasIcon) : null;
        if (texture != null)
        {
            mesh.GetUIVertexStream(triangles);
            foreach (var vertex in triangles)
                extent = Vector2.Max(extent, new Vector2(Mathf.Abs(vertex.position.x), Mathf.Abs(vertex.position.y)));
        }

        int invalid = Array.FindIndex(drafts, draft => !draft.IsValid);
        bool missingIcon = texture != null && wantsIcon && !hasIcon;
        bool missingPlate = !previewService.CanDrawCriticalPlate(drafts[(int)FloaterStyleId.Critical]);
        saveButton.SetEnabled(invalid < 0 && texture != null && !missingPlate);
        status.style.display = invalid < 0 && texture != null && !missingIcon && !missingPlate ? DisplayStyle.None : DisplayStyle.Flex;
        status.messageType = HelpBoxMessageType.Warning;
        if (invalid >= 0)
        {
            string label = invalid == 0 ? "非暴击伤害" : invalid == 1 ? "暴击伤害" : TypeLabels[invalid - 1];
            status.text = $"{label}的设置无效。最小倍率须大于 0，最大倍率须大于或等于最小倍率，图标高度须为正数，字间距与偏移须为有限数值。";
        }
        else if (missingPlate)
            status.text = "请检查 Floater 图集，红色 Crit 底板与四套数字必须在同一图集页。";
        else if (texture == null)
            status.text = "Floater 图集中找不到该类型使用的字形。";
        else if (missingIcon)
            status.text = "附加图标需要与主内容处于同一 Floater 图集页，当前只显示主内容。";
        minPreview.MarkDirtyRepaint();
        maxPreview.MarkDirtyRepaint();
    }

    /// <summary>将战斗网格绘制到窗口，叠加数字边界及两个定位点。</summary>
    /// <param name="context">UI Toolkit 当前预览区域的绘制上下文。</param>
    /// <param name="preview">当前档位的绘制区域。</param>
    /// <param name="minimum">true 时使用最小倍率，否则使用最大倍率。</param>
    private void DrawPreview(MeshGenerationContext context, VisualElement preview, bool minimum)
    {
        Rect area = preview.contentRect;
        if (texture == null || triangles.Count == 0 || area.width <= 32f || area.height <= 32f) return;

        // 以较大档的占位取景，再应用各自实际倍率。
        var style = drafts[StyleIndex];
        float fit = Mathf.Min(2f, Mathf.Min((area.width * 0.5f - 16f) / extent.x / style.MaxScale,
            (area.height * 0.5f - 16f) / extent.y / style.MaxScale));
        float scale = fit * (minimum ? style.MinScale : style.MaxScale);
        Vector2 origin = area.center;
        Vector2 ToPreview(Vector2 point) => origin + new Vector2(point.x, -point.y) * scale;

        // 按战斗网格的绘制顺序提交三角形，并转为 UI Toolkit 的顺时针绕序。
        MeshWriteData data = context.Allocate(triangles.Count, triangles.Count, texture);
        Rect uvRegion = data.uvRegion;
        foreach (var vertex in triangles)
        {
            Vector2 position = ToPreview(vertex.position);
            data.SetNextVertex(new Vertex
            {
                position = new Vector3(position.x, position.y, Vertex.nearZ),
                tint = vertex.color,
                uv = uvRegion.min + Vector2.Scale(vertex.uv0, uvRegion.size)
            });
        }
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 ab = triangles[i + 1].position - triangles[i].position;
            Vector3 ac = triangles[i + 2].position - triangles[i].position;
            bool clockwise = Vector3.Cross(ab, ac).z < 0f;
            data.SetNextIndex((ushort)i);
            data.SetNextIndex((ushort)(i + (clockwise ? 1 : 2)));
            data.SetNextIndex((ushort)(i + (clockwise ? 2 : 1)));
        }

        if (!guidesField.value || !hasIcon) return;

        // 蓝色标记主内容边界和参考点，黄色十字标记偏移后的图标轴心。
        var painter = context.painter2D;
        var topLeft = ToPreview(new Vector2(contentBounds.xMin, contentBounds.yMax));
        var bottomRight = ToPreview(new Vector2(contentBounds.xMax, contentBounds.yMin));
        var anchor = ToPreview(referencePoint);
        var pivot = ToPreview(referencePoint + style.Offset);
        painter.lineWidth = 1f;
        painter.strokeColor = new Color(0.30f, 0.76f, 0.98f, 0.85f);
        painter.BeginPath();
        painter.MoveTo(topLeft);
        painter.LineTo(new Vector2(bottomRight.x, topLeft.y));
        painter.LineTo(bottomRight);
        painter.LineTo(new Vector2(topLeft.x, bottomRight.y));
        painter.ClosePath();
        painter.MoveTo(anchor);
        painter.LineTo(pivot);
        painter.Stroke();
        painter.BeginPath();
        painter.Arc(anchor, 5f, 0f, 360f);
        painter.Stroke();
        painter.strokeColor = new Color(1f, 0.84f, 0.35f);
        painter.BeginPath();
        painter.MoveTo(pivot - Vector2.right * 4f);
        painter.LineTo(pivot + Vector2.right * 4f);
        painter.MoveTo(pivot - Vector2.up * 4f);
        painter.LineTo(pivot + Vector2.up * 4f);
        painter.Stroke();
    }

    #endregion
}
