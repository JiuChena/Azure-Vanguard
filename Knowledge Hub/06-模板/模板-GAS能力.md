---
tags: [project, template, gas, ability]
created: 2026-10-14
updated: 2026-12-19
---

# 模板-GAS能力

在项目能力目录中选择 `Tools/GAS/Create New Ability Scripts`。工具生成 SO、Runtime、RuntimeData 三个脚本。新增能力无需修改基础框架或登记全局枚举。参见 [[04-模块/GAS-能力与状态机]]。

## 接入示例

```csharp
using Core.Base.GAS;

namespace Framework.Gameplay.Abilities
{
    /// <summary>保存当前拥有者的示例数据。</summary>
    public sealed class ExampleAbilityRuntimeData : IAbilityRuntimeData
    {
        /// <summary>重置当前能力的临时数据。</summary>
        public void Reset() { }
    }

    /// <summary>演示数据注册与配对注销。</summary>
    public sealed class ExampleAbilityRuntime : AbilityRuntime
    {
        // 每个运行时独立持有自己的数据。
        private readonly ExampleAbilityRuntimeData data = new ExampleAbilityRuntimeData();

        /// <inheritdoc/>
        public override void AbilityInit(AbilityOwnerContext ownerContext)
        {
            base.AbilityInit(ownerContext);
            OwnerContext.Register(data);
        }

        /// <inheritdoc/>
        public override void AbilityDispose()
        {
            OwnerContext?.Unregister(data);
            base.AbilityDispose();
        }
    }
}
```

## 检查单

- [ ] SO 继承 `AbilityDefinitionSO`，`CreateRuntime()` 为每个拥有者构造新实例。项目配置资产类放在 `Framework.Gameplay.Abilities.Configuration`。
- [ ] 将 SO 添加到预制体 `GameplayAbilitySystem` 的配置列表，确认创建和更新顺序。
- [ ] 数据按同一种类型注册与查询。可选依赖用 `TryGet(out ExampleAbilityRuntimeData data)`，收到后再读取。
- [ ] 逆序释放时注销本实例，保留被借用数据的实际所有者。
- [ ] 项目数值走表，资产绑定留在 SO，具体技能表现由 BE 回调进入 Lua。
