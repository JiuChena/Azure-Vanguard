---
tags: [project, framework, preload]
created: 2026-12-19
updated: 2026-12-19
---

# 启动框架（Preloader）

`Assets/Scenes/Preload.unity` 是项目启动场景。原名为 `PreloaderService` 的场景物体挂载 `Business/Startup/GameStartup.cs`，保留原脚本 GUID 和步骤引用。`PreloaderService` 现在是由入口创建的普通 C# 类。

## 文件与职责

| 位置 | 职责 |
| --- | --- |
| `Core/Base/Preload/PreloaderService.cs` | 初始化 Addressables，按左闭右开区间依次调用步骤，区间内按项等分进度。空项跳过并计入进度，空区间报告完成。 |
| `Business/Startup/GameStartup.cs` | 注入项目参数，划分步骤区间，协调面板、动画和大厅场景切换。 |
| `Core/Base/Preload/PreloadStepDefinitionSO.cs` | 定义启动步骤的 `RunAsync(Action<float>)` 契约。步骤自行计算局部进度，由启动器换算。 |
| `Core/Base/Preload/Steps/` | 通用对象池预热。 |
| `Business/Startup/` | 账号、配置表预热步骤。 |
| `Core/Base/Preload/Steps/LuaPrewarmStepSO.cs` | 调用 `LuaService` 预热脚本。 |
| `Assets/Configurations/Preload/` | 启动步骤的 SO 实例，按 `Preload` 场景的 `Steps` 字段顺序运行。 |
| `Business/UI/Panels/Control/PreloadPanel.cs` | 播放开场动画并通知启动器，按传入的总进度刷新百分比，忽略重复和回退值。 |

上述 C# 路径相对于 `Assets/Scripts/CSharp/`。

## 当前启动顺序

1. `GameStartup` 先用 `PanelManager.ConfigureCanvas` 配置共享画布地址，用 `AudioDataManager.ConfigureStorage` 指定音频存档目录和文件名，再初始化 Addressables。
2. 运行 `Steps Before Panel` 指定的前两项。依次执行 `PlayerDataPreload`（新号发放或已有账号的养成中断恢复）和 `PoolPrewarm`（调用对象池预热配置的实例）。
3. 打开提示面板和启动面板，运行 `ConfigPrewarm`、`LuaPrewarm`，同时等待启动面板开场动画。配置读取由 `ConfigLoader`、技能库和效果库处理，Lua 执行由 `LuaService` 处理。常用存档域由各自的管理器在首次访问时加载。
4. 开场和预热都结束后调用 Unity 原生接口加载 `Home`。启动器将面板显示期间的预热映射到 0% 至 20%，场景加载映射到 20% 至 100%，直接调用 `PreloadPanel.SetProgress`。确认大厅场景激活后补报 100%，关闭启动面板并打开 `HomePanel`。游戏内转场单独走 `LoadingPanel`。

新增步骤时继承 `PreloadStepDefinitionSO`，按职责归入框架或业务层，创建对应资产并在场景中安排顺序。步骤可按自身工作量上报 0 到 1 的进度。未处理的异常由启动入口记录，流程停在失败处。

- [[04-模块/玩家数据中心]]
- [[03-框架/配置表-DataTable]]
- [[03-框架/UI框架-UISystem]]
