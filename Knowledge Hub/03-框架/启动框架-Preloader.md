---
tags: [project, framework, preload]
created: 2026-12-19
updated: 2026-12-19
---

# 启动框架（Preloader）

`Assets/Scenes/Preload.unity` 是项目启动场景。它挂载 `Core/Preload/PreloaderService.cs`，由该组件初始化公共依赖、按顺序运行启动步骤、汇总进度并进入大厅。

## 文件与职责

| 位置 | 职责 |
| --- | --- |
| `Core/Preload/PreloaderService.cs` | 初始化 Addressables 和消息注册，执行启动步骤，协调开场动画，加载大厅场景并打开大厅面板。 |
| `Core/Preload/PreloadStepDefinitionSO.cs` | 定义启动步骤的 `RunAsync(Action<float>)` 契约。步骤自行计算局部进度，由启动器换算。 |
| `Core/Preload/Steps/` | 放只在启动阶段执行的步骤。业务服务仍在其所属目录。 |
| `Assets/Configurations/Preload/` | 启动步骤的 SO 实例，按 `Preload` 场景的 `Steps` 字段顺序运行。 |
| `Bissness/UI/Panels/Control/PreloadPanel.cs` | 播放动画，展示加权进度，完成后请求关闭。 |

上述 C# 路径相对于 `Assets/Scripts/CSharp/`。

## 当前启动顺序

1. 初始化 Addressables 并注册消息类型。
2. 运行 `Steps Before Panel` 指定的前两项。依次执行 `PlayerDataPreload`（新号发放或已有账号的养成中断恢复）和 `PoolPrewarm`（调用对象池预热配置的实例）。
3. 打开提示面板和启动面板，运行 `ConfigPrewarm`、`LuaPrewarm`，同时等待启动面板开场动画。配置读取由 `ConfigLoader`、技能库和效果库处理，Lua 执行由 `LuaService` 处理。常用存档域由各自的管理器在首次访问时加载。
4. 开场和预热都结束后调用 Unity 原生接口加载 `Home`。预热、场景加载在总进度中分别占 20%、80%。大厅场景激活后补报完成并打开 `HomePanel`。

新增步骤时继承 `PreloadStepDefinitionSO`，把实现放到 `Steps/`，创建对应资产并在场景中安排顺序。步骤可按自身工作量上报 0 到 1 的进度。未处理的异常由启动入口记录，流程停在失败处。

- [[04-模块/玩家数据中心]]
- [[03-框架/配置表-DataTable]]
- [[03-框架/UI框架-UISystem]]
