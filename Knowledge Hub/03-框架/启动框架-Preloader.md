---
tags: [project, framework, preload]
created: 2026-12-19
updated: 2026-12-19
---

# 启动框架（Preloader）

`Assets/Scenes/Preload.unity` 是项目启动场景。它挂载 `Core/Base/Preload/PreloaderService.cs`，由该组件初始化公共依赖、按顺序运行启动步骤、汇总进度并进入大厅。

## 文件与职责

| 位置 | 职责 |
| --- | --- |
| `Core/Base/Preload/PreloaderService.cs` | 初始化 Addressables，执行启动步骤，协调开场动画，直接更新启动面板进度并完成大厅交接。 |
| `Core/Base/Preload/PreloadStepDefinitionSO.cs` | 定义启动步骤的 `RunAsync(Action<float>)` 契约。步骤自行计算局部进度，由启动器换算。 |
| `Core/Base/Preload/Steps/` | 放只在启动阶段执行的步骤。业务服务仍在其所属目录。 |
| `Assets/Configurations/Preload/` | 启动步骤的 SO 实例，按 `Preload` 场景的 `Steps` 字段顺序运行。 |
| `Business/UI/Panels/Control/PreloadPanel.cs` | 播放开场动画并通知启动器，按传入的总进度刷新百分比，忽略重复和回退值。 |

上述 C# 路径相对于 `Assets/Scripts/CSharp/`。

## 当前启动顺序

1. 初始化 Addressables。
2. 运行 `Steps Before Panel` 指定的前两项。依次执行 `PlayerDataPreload`（新号发放或已有账号的养成中断恢复）和 `PoolPrewarm`（调用对象池预热配置的实例）。
3. 打开提示面板和启动面板，运行 `ConfigPrewarm`、`LuaPrewarm`，同时等待启动面板开场动画。配置读取由 `ConfigLoader`、技能库和效果库处理，Lua 执行由 `LuaService` 处理。常用存档域由各自的管理器在首次访问时加载。
4. 开场和预热都结束后调用 Unity 原生接口加载 `Home`。启动器将面板显示期间的预热映射到 0% 至 20%，场景加载映射到 20% 至 100%，直接调用 `PreloadPanel.SetProgress`。确认大厅场景激活后补报 100%，关闭启动面板并打开 `HomePanel`。游戏内转场单独走 `LoadingPanel`。

新增步骤时继承 `PreloadStepDefinitionSO`，把实现放到 `Steps/`，创建对应资产并在场景中安排顺序。步骤可按自身工作量上报 0 到 1 的进度。未处理的异常由启动入口记录，流程停在失败处。

- [[04-模块/玩家数据中心]]
- [[03-框架/配置表-DataTable]]
- [[03-框架/UI框架-UISystem]]
