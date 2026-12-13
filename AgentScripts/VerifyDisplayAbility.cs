using System;
using System.Collections.Generic;
using System.Reflection;
using Framework.Gameplay.Abilities;
using Framework.Gameplay.Abilities.Display;
using Framework.Gameplay.Abilities.Stat;
using Framework.Gameplay.Battle;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 显示能力首切片验证（2026-10-22）：
/// A SO 配置解析（条目序列化/默认 buff 段关闸/空条目）→ B BuildModel 纯函数取数（数值源格式化、
/// 文本源、Modified、HpRatio、Vital 活读）→ C 能力链接线（SO→Runtime→OwnerContext 注册、未就绪不误炸、
/// 重复帧幂等）→ D 敌我方案差异（同单位两 SO 各自字段集，证明无阵营 Switch；MaxHp 以 Stat final 为准）
/// → E buff 分组（Modifiers 只读出口、按 SourceId 分组叠层/边际贡献、maxShown 截断）→ G 选中纯逻辑
/// （BattleSelection Select/Clear/事件/Dispose）。
/// 不可 EditMode 测的部分（射线点击拾取、面板打开、敌人碰撞体补挂）在脚本注释明示，挂账对接期补跑。
/// 入口：VerifyDisplayAbility.Run（UnityCLI run_script）。
/// </summary>
public static class VerifyDisplayAbility
{
    private const string Tag = "[VerifyDisplayAbility]";

    private static int _passed;
    private static int _failed;

    /// <summary>run_script 入口：逐段验证并在失败时抛出（console 回读按 Tag grep）。</summary>
    /// <returns>实际通过的断言数量。</returns>
    public static string Run()
    {
        _passed = _failed = 0;
        List<UnityEngine.Object> trash = new List<UnityEngine.Object>();
        try
        {
            VerifySoParsing();
            VerifyBuildModel();
            VerifyAbilityWiring();
            VerifyCampDifference();
            VerifyBuffGrouping();
            VerifySelectionLogic(trash);
        }
        finally
        {
            for (int i = 0; i < trash.Count; i++)
            {
                if (trash[i] != null) UnityEngine.Object.DestroyImmediate(trash[i]);
            }
        }

        if (_failed > 0)
        {
            Debug.LogError($"{Tag} DISPLAY-FAIL：{_passed}/{_passed + _failed} 通过，失败明细见上方 FAIL 行");
            throw new InvalidOperationException($"{Tag} {_failed} 项断言失败");
        }
        Debug.Log($"{Tag} DISPLAY-ALL-PASS {_passed}/{_passed + _failed}");
        return $"DISPLAY-ALL-PASS {_passed}/{_passed + _failed}";
    }

    // ---------- A：SO 配置解析 ----------

    private static void VerifySoParsing()
    {
        Debug.Log($"{Tag} === A SoParsing ===");

        DisplayAbilitySO so = NewSo(
            ("atk", "ATK", DisplaySource.Stat, StatType.Atk, DisplayStyle.Number),
            ("hp", "HP", DisplaySource.CurrentHp, StatType.Atk, DisplayStyle.Number),
            ("status", "STATUS", DisplaySource.Vital, StatType.Atk, DisplayStyle.Text));
        Check("A1 条目数 3", so.FieldEntries.Count == 3);
        Check("A1b 条目字段序", so.FieldEntries[0].Key == "atk" && so.FieldEntries[0].Label == "ATK"
            && so.FieldEntries[0].Source == DisplaySource.Stat && so.FieldEntries[0].StatType == StatType.Atk
            && so.FieldEntries[0].Style == DisplayStyle.Number);
        Check("A1c 文本源条目", so.FieldEntries[2].Source == DisplaySource.Vital && so.FieldEntries[2].Style == DisplayStyle.Text);

        Check("A2 默认 buff 段关闸", !so.BuffSection.Enabled);
        Check("A2b 默认标题 BUFFS", so.BuffSection.HeaderLabel == "BUFFS");

        // 空条目 SO → 模型 Fields/Buffs 恒空
        DisplayAbilitySO empty = NewSo();
        StatRuntimeData stat0 = NewStat((StatType.Atk, 100f));
        BattleUnitState unit0 = NewUnit("CH0221", BattleCamp.Character,
            new BattleUnitStats(1000, 100, 20, 0.05f, 0.5f, 3.2f, 1.1f, 5.5f));
        DisplayModel emptyModel = Build(empty, unit0, stat0);
        Check("A3 空条目 SO 模型恒空", emptyModel.Fields.Count == 0 && emptyModel.Buffs.Count == 0);
    }

    // ---------- B：BuildModel 取数（数值源格式化/文本源/Modified/头部/活读） ----------

    private static void VerifyBuildModel()
    {
        Debug.Log($"{Tag} === B BuildModel ===");

        DisplayAbilitySO so = NewSo(
            ("atk", "ATK", DisplaySource.Stat, StatType.Atk, DisplayStyle.Number),
            ("hpCur", "HP", DisplaySource.CurrentHp, StatType.Atk, DisplayStyle.Number),
            ("maxHp", "MAX HP", DisplaySource.MaxHp, StatType.Atk, DisplayStyle.Number),
            ("hpPct", "HP%", DisplaySource.HpPercent, StatType.Atk, DisplayStyle.Percent),
            ("name", "NAME", DisplaySource.DisplayName, StatType.Atk, DisplayStyle.Text),
            ("camp", "CAMP", DisplaySource.Camp, StatType.Atk, DisplayStyle.Text),
            ("vital", "STATUS", DisplaySource.Vital, StatType.Atk, DisplayStyle.Text),
            ("hpBar", "HP BAR", DisplaySource.HpPercent, StatType.Atk, DisplayStyle.Bar));

        // stat：Atk base 100 + buff_x Flat +30 → final 130；MaxHp base 1000
        StatRuntimeData stat = NewStat((StatType.Atk, 100f), (StatType.MaxHp, 1000f));
        stat.AddModifier(new StatModifier("buff_x", StatType.Atk, StatModifier.ModifierType.Flat, 30f));

        BattleUnitState unit = NewUnit("CH0221", BattleCamp.Character,
            new BattleUnitStats(1000, 100, 20, 0.05f, 0.5f, 3.2f, 1.1f, 5.5f));
        SetHp(unit, 500); // 构造初值 Hp=MaxHp，反射改当前生命验证活读

        DisplayRuntimeData data = new DisplayRuntimeData(so, unit, stat) { DisplayName = "Test Char" };
        DisplayModel model = data.BuildModel();

        Check("B1 头部单元信息",
            model.UnitId == "CH0221" && model.DisplayName == "Test Char" && model.Camp == BattleCamp.Character
            && model.Vital == UnitVitalState.Alive);
        Check("B1b 头部生命/HpRatio", model.CurrentHp == 500 && model.MaxHp == 1000 && Near(model.HpRatio, 0.5f));
        Check("B1c 条目数 8", model.Fields.Count == 8);

        Check("B2 Stat 数值源含加成 final=130",
            Field(model, "atk").Text == "130" && Field(model, "atk").Modified);
        Check("B3 CurrentHp 活读", Field(model, "hpCur").Text == "500");
        Check("B4 MaxHp 数值源", Field(model, "maxHp").Text == "1000");
        Check("B5 Percent 百分数", Field(model, "hpPct").Text == "50%");
        Check("B6 DisplayName 文本源", Field(model, "name").Text == "Test Char");
        Check("B7 Camp 文本", Field(model, "camp").Text == "CHARACTER");
        Check("B8 Vital 文本", Field(model, "vital").Text == "ALIVE");
        Check("B9 Bar 比例源", Field(model, "hpBar").Ratio > 0.499f && Field(model, "hpBar").Ratio < 0.501f
            && Field(model, "hpBar").Text == "50%");

        // Vital 活读：单位倒地 → 重读模型跟随
        SetVital(unit, UnitVitalState.Downed);
        DisplayModel downed = data.BuildModel();
        Check("B10 Vital 倒地活读", downed.Vital == UnitVitalState.Downed
            && Field(downed, "vital").Text == "DOWNED" && Field(downed, "hpCur").Text == "500");

        // 未受影响的属性行 Modified=false（Stat 源 + 无该属性条目）
        StatRuntimeData plain = NewStat((StatType.Def, 50f));
        DisplayAbilitySO defSo = NewSo(("def", "DEF", DisplaySource.Stat, StatType.Def, DisplayStyle.Number));
        DisplayModel plainModel = Build(defSo, unit, plain);
        Check("B11 无条目属性 Modified=false", Field(plainModel, "def").Text == "50" && !Field(plainModel, "def").Modified);
    }

    // ---------- C：能力链接线（SO → Runtime → OwnerContext 注册） ----------

    private static void VerifyAbilityWiring()
    {
        Debug.Log($"{Tag} === C AbilityWiring ===");

        DisplayAbilitySO so = NewSo(
            ("atk", "ATK", DisplaySource.Stat, StatType.Atk, DisplayStyle.Number),
            ("name", "NAME", DisplaySource.DisplayName, StatType.Atk, DisplayStyle.Text));
        StatRuntimeData stat = NewStat((StatType.Atk, 100f), (StatType.MaxHp, 1000f));
        BattleUnitState unit = NewUnit("CH0221", BattleCamp.Character,
            new BattleUnitStats(1000, 100, 20, 0.05f, 0.5f, 3.2f, 1.1f, 5.5f));

        var owner = new AbilityOwnerContext(null);
        AbilityRuntime ability = so.CreateRuntime();
        ability.AbilityInit(owner);
        owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(unit));
        owner.Register(AbilityRuntimeDataType.Stat, stat);

        // 数据键未齐 → 一帧不建数据（模拟 GAS Awake 早于出生注册的惰性等待）
        var ownerEarly = new AbilityOwnerContext(null);
        AbilityRuntime early = so.CreateRuntime();
        early.AbilityInit(ownerEarly);
        early.AbilityUpdate(0.016f);
        Check("C1 未就绪不注册不误炸", !ownerEarly.TryGet<DisplayRuntimeData>(AbilityRuntimeDataType.Display, out _));

        // 数据键齐 → 一帧建数据并注册 Display 键
        ability.AbilityUpdate(0.016f);
        Check("C2 能力建数据并注册 Display 键",
            owner.TryGet(AbilityRuntimeDataType.Display, out DisplayRuntimeData wired) && wired != null);

        // 重复帧幂等（_displayData 非 null 短路，不重复注册抛异常）
        ability.AbilityUpdate(0.016f);
        Check("C3 重复帧幂等", owner.TryGet<DisplayRuntimeData>(AbilityRuntimeDataType.Display, out _));

        // 模型可读：头部 + 条目取数（显示名 = UnitId 兜底或缓存配置名，不断言具体值——异步回填不定）
        DisplayModel model = wired.BuildModel();
        Check("C4 链接后模型读数", model.UnitId == "CH0221" && model.MaxHp == 1000 && model.Fields.Count == 2
            && Field(model, "atk").Text == "100" && !string.IsNullOrEmpty(model.DisplayName));
    }

    // ---------- D：敌我方案差异（同单位两 SO 各自字段集；MaxHp 以 Stat final 为准） ----------

    private static void VerifyCampDifference()
    {
        Debug.Log($"{Tag} === D CampDifference ===");

        // 敌我两份 SO：角色显示攻/血，敌人显示 id/状态/移速——字段集完全由 SO 条目驱动
        DisplayAbilitySO charSo = NewSo(
            ("atk", "ATK", DisplaySource.Stat, StatType.Atk, DisplayStyle.Number),
            ("maxHp", "MAX HP", DisplaySource.MaxHp, StatType.Atk, DisplayStyle.Number));
        DisplayAbilitySO enemySo = NewSo(
            ("id", "ID", DisplaySource.UnitId, StatType.Atk, DisplayStyle.Text),
            ("status", "STATUS", DisplaySource.Vital, StatType.Atk, DisplayStyle.Text),
            ("speed", "SPEED", DisplaySource.Stat, StatType.MoveSpeed, DisplayStyle.Float));

        StatRuntimeData stat = NewStat((StatType.Atk, 100f), (StatType.MaxHp, 1000f), (StatType.MoveSpeed, 3.5f));
        BattleUnitState unit = NewUnit("EN_Test", BattleCamp.Enemy,
            new BattleUnitStats(1000, 50, 10, 0f, 0f, 3.5f, 1f, 2f));

        // 同一单位喂敌人 SO → 字段集跟随 SO（证明无阵营代码 Switch，阵营只是数据）
        DisplayModel enemyModel = Build(enemySo, unit, stat);
        Check("D1 同单位敌人 SO 字段集",
            enemyModel.Fields.Count == 3 && Field(enemyModel, "id").Text == "EN_Test"
            && Field(enemyModel, "speed").Text == "3.5");
        Check("D1b 敌人 SO 无攻/血条目", Field(enemyModel, "atk") == null && Field(enemyModel, "maxHp") == null);

        // 同单位角色 SO → 字段集不同（数值源 + 头部队列）
        DisplayModel charModel = Build(charSo, unit, stat);
        Check("D2 同单位角色 SO 字段集",
            charModel.Fields.Count == 2 && Field(charModel, "atk").Text == "100" && Field(charModel, "maxHp").Text == "1000");

        // MaxHp 以 Stat final 为准：加 100 平面条目 → 模型 MaxHp 1100 ≠ 装配快照 1000
        stat.AddModifier(new StatModifier("buff_c", StatType.MaxHp, StatModifier.ModifierType.Flat, 100f));
        DisplayModel buffed = Build(charSo, unit, stat);
        Check("D3 MaxHp 跟随 Stat final", buffed.MaxHp == 1100 && unit.Stats.MaxHp == 1000
            && Field(buffed, "maxHp").Text == "1100");
    }

    // ---------- E：buff 分组（Modifiers 只读出口 + 按 SourceId 分组） ----------

    private static void VerifyBuffGrouping()
    {
        Debug.Log($"{Tag} === E BuffGrouping ===");

        // 四条目两来源：buff_a 叠 2 层 Flat；buff_b 1 条 PercentAdd + 1 条 Flat(MaxHp)
        StatRuntimeData stat = NewStat((StatType.Atk, 100f), (StatType.MaxHp, 1000f));
        stat.AddModifier(new StatModifier("buff_a", StatType.Atk, StatModifier.ModifierType.Flat, 10f));
        stat.AddModifier(new StatModifier("buff_a", StatType.Atk, StatModifier.ModifierType.Flat, 10f));
        stat.AddModifier(new StatModifier("buff_b", StatType.Atk, StatModifier.ModifierType.PercentAdd, 0.1f));
        stat.AddModifier(new StatModifier("buff_b", StatType.MaxHp, StatModifier.ModifierType.Flat, 100f));
        Check("E1 Modifiers 只读出口", stat.Modifiers.Count == 4);

        DisplayAbilitySO so = NewSo(("atk", "ATK", DisplaySource.Stat, StatType.Atk, DisplayStyle.Number));
        EnableBuffSection(so);
        BattleUnitState unit = NewUnit("CH0221", BattleCamp.Character,
            new BattleUnitStats(1000, 100, 20, 0.05f, 0.5f, 3.2f, 1.1f, 5.5f));
        DisplayModel model = Build(so, unit, stat);

        // 分组：首次出现序 buff_a → buff_b；各自叠层数
        Check("E2 按 SourceId 分组", model.Buffs.Count == 2
            && model.Buffs[0].SourceId == "buff_a" && model.Buffs[0].StackCount == 2
            && model.Buffs[1].SourceId == "buff_b" && model.Buffs[1].StackCount == 2);

        // 边际贡献（剔除重算，非线性正确）：
        // final Atk = (100+10+10)×(1+0.1) = 132；去 buff_a = 100×1.1 = 110 → delta 22
        // 去 buff_b = 120 → delta 12；MaxHp 去 buff_b = 1000 → delta 100
        DisplayBuffValue ba = model.Buffs[0];
        DisplayBuffValue bb = model.Buffs[1];
        Check("E3 buff_a 边际贡献 22", ba.Effects.Count == 1 && ba.Effects[0].Type == StatType.Atk
            && Near(ba.Effects[0].Delta, 22f));
        Check("E4 buff_b 两属性边际贡献", bb.Effects.Count == 2
            && Near(bb.Effects[0].Delta, 12f) && Near(bb.Effects[1].Delta, 100f));

        // maxShown 截断：只显示首条
        SerializedObject cap = new SerializedObject(so);
        cap.FindProperty("buffSection").FindPropertyRelative("maxShown").intValue = 1;
        cap.ApplyModifiedPropertiesWithoutUndo();
        DisplayModel capped = Build(so, unit, stat);
        Check("E5 maxShown 截断", capped.Buffs.Count == 1 && capped.Buffs[0].SourceId == "buff_a");

        // 关闸 → 恒空（默认配置不启用 buff 段）
        DisplayAbilitySO off = NewSo(("atk", "ATK", DisplaySource.Stat, StatType.Atk, DisplayStyle.Number));
        Check("E6 默认关闸恒空", Build(off, unit, stat).Buffs.Count == 0);
    }

    // ---------- G：选中纯逻辑（BattleSelection） ----------

    private static void VerifySelectionLogic(List<UnityEngine.Object> trash)
    {
        Debug.Log($"{Tag} === G SelectionLogic ===");

        BattleUnitState unit = NewUnit("CH0221", BattleCamp.Character,
            new BattleUnitStats(1000, 100, 20, 0.05f, 0.5f, 3.2f, 1.1f, 5.5f));
        var view = new GameObject("VerifyView");
        trash.Add(view);

        var selection = new BattleSelection();
        Check("G1 构造登记 Current", ReferenceEquals(BattleSelection.Current, selection)
            && BattleSelection.IsInBattle);

        int fired = 0;
        BattleUnitState lastEvent = null;
        selection.SelectionChanged += u => { fired++; lastEvent = u; };

        selection.Select(unit, view);
        Check("G2 选中语义", selection.HasSelection && ReferenceEquals(selection.SelectedUnit, unit)
            && ReferenceEquals(selection.SelectedView, view) && fired == 1 && ReferenceEquals(lastEvent, unit));

        selection.Select(unit, view); // 重复选同人幂等
        Check("G3 重复选中幂等", fired == 2 && selection.HasSelection);

        selection.Clear();
        Check("G4 清除语义", !selection.HasSelection && selection.SelectedUnit == null
            && selection.SelectedView == null && fired == 3 && lastEvent == null);

        bool threw = false;
        try { selection.Select(null, view); } catch (ArgumentNullException) { threw = true; }
        Check("G5 空单位入参拒绝", threw);

        selection.Dispose();
        Check("G6 Dispose 清 Current", BattleSelection.Current == null && !BattleSelection.IsInBattle);
    }

    // ---------- 基建 ----------

    // 构造含仅给定白值的 stat 数据（缺失键按 0 结算，见 A3 空条目 SO 的模型断言）
    private static StatRuntimeData NewStat(params (StatType type, float value)[] baseValues)
    {
        var dict = new Dictionary<StatType, float>();
        foreach ((StatType type, float value) in baseValues) dict[type] = value;
        return new StatRuntimeData(dict);
    }

    private static BattleUnitState NewUnit(string id, BattleCamp camp, BattleUnitStats stats)
    {
        return new BattleUnitState(id, camp, stats, Vector3.zero);
    }

    // 用 SerializedObject 填 SO 条目（等价 Inspector 编辑；逐槽显式赋值防 arraySize 复制尾元素）
    private static DisplayAbilitySO NewSo(params (string key, string label, DisplaySource source, StatType statType, DisplayStyle style)[] entries)
    {
        DisplayAbilitySO so = ScriptableObject.CreateInstance<DisplayAbilitySO>();
        var state = new SerializedObject(so);
        SerializedProperty list = state.FindProperty("fieldEntries");
        list.arraySize = entries.Length;
        for (int i = 0; i < entries.Length; i++)
        {
            SerializedProperty item = list.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("key").stringValue = entries[i].key;
            item.FindPropertyRelative("label").stringValue = entries[i].label;
            item.FindPropertyRelative("source").enumValueIndex = (int)entries[i].source;
            item.FindPropertyRelative("statType").enumValueIndex = (int)entries[i].statType;
            item.FindPropertyRelative("style").enumValueIndex = (int)entries[i].style;
        }
        state.ApplyModifiedPropertiesWithoutUndo();
        return so;
    }

    // 打开 buff 汇总段（默认关闸）
    private static void EnableBuffSection(DisplayAbilitySO so)
    {
        var state = new SerializedObject(so);
        state.FindProperty("buffSection").FindPropertyRelative("enabled").boolValue = true;
        state.ApplyModifiedPropertiesWithoutUndo();
    }

    // 直构显示数据并产模型（不经能力链路，确定性取数断言）
    private static DisplayModel Build(DisplayAbilitySO so, BattleUnitState unit, StatRuntimeData stat)
    {
        return new DisplayRuntimeData(so, unit, stat).BuildModel();
    }

    // 按稳定键取字段；缺失返回 null
    private static DisplayFieldValue Field(DisplayModel model, string key)
    {
        for (int i = 0; i < model.Fields.Count; i++)
        {
            if (model.Fields[i].Key == key) return model.Fields[i];
        }
        return null;
    }

    // 反射改当前生命（Hp internal setter；仅测试脚手架，不动公开 API）
    private static void SetHp(BattleUnitState unit, int hp)
    {
        typeof(BattleUnitState).GetProperty("Hp").SetValue(unit, hp);
    }

    // 反射改生命状态（Vital internal setter；仅测试脚手架）
    private static void SetVital(BattleUnitState unit, UnitVitalState vital)
    {
        typeof(BattleUnitState).GetProperty("Vital").SetValue(unit, vital);
    }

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
