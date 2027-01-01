---
tags: [project, template, ui, mvc]
created: 2026-10-14
updated: 2026-12-19
---

# 模板-UI-MVC三件套

> 新 UI 面板的代码骨架。流程见 [[02-流程SOP/SOP-新加UI面板]]；先例实现：`Business/UI/Panels/` 下 CharacterListPanel（简）/ CultivatePanel（繁）/ HomePanel（中）。
> 面板、视图、模型和列表项均使用 `Business.UI`，基础面板类型引用 `Core.Base`。

## View（纯引用分区）

```csharp
// View/MyPanel/MyPanel_Status.cs —— 挂在对应分区根节点
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Business.UI
{
    /// <summary>状态栏分区引用。只存引用与写入，不含逻辑。</summary>
    public class MyPanel_Status : MonoBehaviour
    {
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text staminaText;
        [SerializeField] private Button moneyAddButton;
        [SerializeField] private Button settingsButton;

        public TMP_Text MoneyText => moneyText;
        public TMP_Text StaminaText => staminaText;
        public Button MoneyAddButton => moneyAddButton;
        public Button SettingsButton => settingsButton;

        /// <summary>只做文本/显隐写入。</summary>
        public void SetMoney(long value) => moneyText.SetText("{0}", value);
    }
}
```

要点：字段 private `[SerializeField]` + 只读属性暴露；一个分区一个 View；Set 方法只写文本/显隐/填充。

## Model（展示数据模型）

```csharp
// Module/MyPanelModel.cs
namespace Business.UI
{
    /// <summary>展示数据。Control 的唯一数据来源；数据源接入后只改这里。</summary>
    public class MyPanelModel
    {
        public long Money { get; set; }

        public string LevelText => $"Lv.{Level}";
        public int Level { get; set; } = 1;

        // 计算属性放这里，Control 不做算术
        public float ExpProgress => MaxExp <= 0 ? 0f : (float)Exp / MaxExp;
        public int Exp { get; set; }
        public int MaxExp { get; set; } = 1;
    }
}
```

## Control（PanelBase 子类）

```csharp
// Control/MyPanel.cs
using System;
using Core.Base;
using Business.Gameplay.Inventory;   // 引用背包业务
using UnityEngine;

namespace Business.UI
{
    /// <summary>XXX 面板。MVC 惯例见知识库 06-模板。</summary>
    public class MyPanel : PanelBase
    {
        [SerializeField] private MyPanel_Status status;   // View 分区引用
        [SerializeField] private string moneyItemId;
        private readonly MyPanelModel model = new MyPanelModel();

        #region 生命周期
        protected override void ComponentInit()
        {
            RefreshStatus();
        }

        protected override void EventInit()
        {
            status.MoneyAddButton.onClick.AddListener(OnMoneyAddClick);
            EventCenter.Instance.Register(EventNames.BagUpdated, RefreshStatus);
        }
        #endregion

        #region 数据绑定（Bind 双路径）
        /// <summary>OpenPanel 回调或已开面板补挂都走这里。</summary>
        public void Bind(string unitId)
        {
            // Start 前仅记录参数，InitAsync 再取数
        }

        private async void InitAsync()
        {
            // await 服务层数据 → 填 model → 刷新 View
            // 异步回包竞态：回包时校验绑定 id 未改绑再写 UI
        }
        #endregion

        #region 刷新
        private void RefreshStatus()
        {
            model.Money = InventoryManager.Instance.GetCount(moneyItemId);
            status.SetMoney(model.Money);
            // 玩家可见文本和正式配置文案默认英文。
        }
        #endregion

        private void OnMoneyAddClick()
        {
            // 调试期添加模式 / 正式走服务端请求
        }

        protected override void OnDestroy()
        {
            EventCenter.Instance.Unregister(EventNames.BagUpdated, RefreshStatus);
            status.MoneyAddButton.onClick.RemoveListener(OnMoneyAddClick);
            base.OnDestroy();   // base 释放 ResourceScope
        }
    }
}
```

## 动态列表与独立 Item

在 Inspector 给面板的 `itemPrefab` 字段拖入独立预制体，`content` 内保留布局。使用方式见 [[03-框架/对象池-ObjectsPool]]。

```csharp
namespace Business.UI
{
    public class MyListItem : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Button detailButton;
        private UnityAction openDetail;

        public string BoundId { get; private set; }

        public void Bind(string id, string name, Action<string> showDetail)
        {
            BoundId = id;
            nameText.SetText(name);
            openDetail = () => showDetail(id);
            detailButton.onClick.AddListener(openDetail);
        }

        public void Unbind()
        {
            if (openDetail != null) detailButton.onClick.RemoveListener(openDetail);
            openDetail = null;
            BoundId = null;
        }
    }
}
```

```csharp
// 面板 Control 片段。sortedRows 和 OpenDetail 来自对应业务。
private const string ItemPool = nameof(MyPanel) + "_MyListItem";

private void RefreshList()
{
    ReturnItems();
    foreach (var row in sortedRows)
    {
        var go = ObjectsPool.Instance.Get(ItemPool, itemPrefab, content, worldPositionStays: false);
        go.GetComponent<MyListItem>().Bind(row.Id, row.Name, OpenDetail);
    }
}

private void ReturnItems()
{
    for (int index = content.childCount - 1; index >= 0; index--)
    {
        if (!content.GetChild(index).TryGetComponent<MyListItem>(out var item)) continue;
        item.Unbind();
        ObjectsPool.Existing?.Put(ItemPool, item.gameObject, worldPositionStays: false);
    }
}

public override void HidePanel()
{
    ReturnItems();
    base.HidePanel();
}

protected override void OnDestroy()
{
    ReturnItems();
    ObjectsPool.Existing?.Clear(ItemPool);
    base.OnDestroy();
}
```

Item 脚本使用 `System`、`TMPro`、`UnityEngine`、`UnityEngine.Events` 和 `UnityEngine.UI`。有异步图标时，回包校验绑定及面板作用域，归还前清除已加载的引用。

## 面板专项检查

本节与 [[_规范/项目检验清单]] 的 A04、A05 配合使用。

- [ ] **using 按命名空间全量过**：每个用到的类型列 namespace（UnityEngine.UI / TMPro / UnityEngine.U2D / UnityEditor.AddressableAssets / Business.Gameplay.*）；Core 层类型先 grep `^namespace`
- [ ] View 零逻辑；Control 不做算术（计算属性在 Model）
- [ ] 玩家可见文本和配置文案默认英文，显式指定内容遵照约定。
- [ ] 事件注册/反注册成对（EventInit ↔ OnDestroy；组件 OnEnable ↔ OnDisable）
- [ ] 动态 Item 独立预制体、内容区无占位、取用和释放走公共池，保留控件原有事件。
- [ ] Bind 双路径（OpenPanel 回调 + GetPanel 探测补挂）
- [ ] 单图按面板复用 `LoadSpriteAsync`，图集切片使用 `GetAtlasSprite`。异步回包校验条目绑定，回池清除旧图。
- [ ] ResourceScope 传面板自己的 scope；不传时 Lease 手动 Dispose
- [ ] 热路径零分配（OnUpdate 不 new / 不 GetComponent / 不 Find；文本刷新做时间戳比较）
- [ ] 预制体引用已回读，节点由序列化引用持有。
- [ ] `TMP_Dropdown` 的模板项保持控件所需结构，音效由 Dropdown 自己触发一次。独立条目按普通控件接入交互扩展。
