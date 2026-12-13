# 本机 Addressables 内容更新验证

- 环境：Unity 2022.3.55f1c1，Addressables 1.22.3；独立临时工程，Windows 编辑器，HTTP 服务绑定 127.0.0.1。
- 初始内容：远程 Catalog、可更新组、地址为 `Effects/Common/Version` 的 v1 文本资源。
- 流程：构建初始内容并经 HTTP 加载 v1；修改内容为 v2，基于原始 `addressables_content_state.bin` 执行 `BuildContentUpdate`；调用 `CheckForCatalogUpdates` 和 `UpdateCatalogs`，再加载同一地址并断言 v2。
- 结果：`ISOLATED_CATALOG_UPDATE PASS`。测试后关闭临时服务；日志在 `C:/Users/jiiuc/AppData/Local/Temp/azure-addressables-update.log`，临时工程在 `C:/Users/jiiuc/AppData/Local/Temp/azure-addressables-isolated`。
- 范围：验证 Addressables 本机内容更新机制，不证明正式工程组配置、战斗互斥、Lua 实例切换或 Player 网络更新已经接入。

## 项目副本 IL2CPP 验证

- 复制实际工程的 Assets、Packages 和 ProjectSettings，在副本设置开发版允许 HTTP，使用真实 `LuaScripts-Combat-Effects` 远程组和真实 Addressables 构建。初始内容构建 `PROJECT_REMOTE_CONTENT PASS`，生成 Catalog 与效果 bundle。
- 副本构建 Windows IL2CPP Development Player，使用独立 companyName 隔离玩家数据。构建后修改副本中的 `MeleeDamage.lua.txt`，以原始 content state 构建内容更新 `PROJECT_CONTENT_UPDATE PASS`，通过本机 HTTP 发布。
- Player 启动后从更新 Catalog 加载相同地址，校验新版文本标记，并通过项目的 `LuaEffectModuleStore` 装载该模块，结果 `PROJECT_PLAYER_REMOTE_UPDATE PASS`。临时 HTTP 服务已停止；日志 `C:/Users/jiiuc/AppData/Local/Temp/azure-project-player-run.log`。
- 测试在项目副本和 Development Player 中完成，原项目 PlayerSettings 禁止 HTTP；这不证明原工程的正式 Player 已能访问本机 HTTP，也不证明进程内热切换或真实战斗视觉表现。Player 批处理关闭时 Unity 报告 JobTempAlloc 残留；该测试没有覆盖长期运行内存表现。
- 同一副本 Player 去掉探针参数后启动，隔离数据目录生成默认存档，日志未见 Preloader 初始化失败；无图形批处理报不支持的 Shader 和视频播放警告，无法验证加载动画与主城画面。测试进程和 HTTP 服务均已停止。
- 删除副本探针源码后再次构建 Development Player，`Build Finished, Result: Success`；Unity 增量编译中曾出现被删除源码找不到的 CS2001，之后自动恢复并完成构建。该结果仍是启用 HTTP 的项目副本构建，不是原工程正式配置的发布包。
- 模块协议校验改为 `LuaFunction` 后，将该变更复制至副本，重新构建 IL2CPP Development Player 并通过本机 Addressables 加载效果模块，结果 `PLAYER_LUAFUNCTION_MODULE PASS`；此探针验证模块可加载，不测试 LuaEnv 关闭或长期内存。
- 拆分组后的项目副本 Development Player 加载 Common 与 CH0209 模块，输出 `PLAYER_GROUP_LOAD PASS`；本机 HTTP 日志只出现 Common 和 CH0209 两个效果 bundle 请求，没有 CH0221 请求。日志：`C:/Users/jiiuc/AppData/Local/Temp/azure-group-http.log`。之后用户授权原项目将 HTTP 政策设为 Development Only，编辑器回读确认。
- 删除副本测试探针并移除脚本测试标记后，按三组配置重新构建 Development IL2CPP Player，`Build Finished, Result: Success`。副本的 Preloader、LuaEffectModuleStore、Addressables 设置及 18 个 Lua 脚本与原项目逐文件 SHA-256 一致。Unity 增量编译仍先报告已删除探针的 CS2001，随后自动恢复并完成构建；这是副本构建，不覆盖原工程尚未保存的场景。
