# Core 独立编译与业务入口分离

2026-12-19，Unity 2022.3.55f1c1，Windows DX11。

## 规范复核

- P01 范围为整个 Assets/Scripts/CSharp/Core 及其调用方、适配层、测试、项目规范和配套文档。迁移目标是安装技术依赖后独立编译。
- P02 Core.Runtime 与 Core.Editor 不引用 Assembly-CSharp、Business 或 xLua。运行时引用回读仅见标准库、Unity 模块和包、Cinemachine、MessagePack。项目协议移到 Business/Dependencies，沿用已有的 CorePathDependencies 目录迁移。
- P03 GameStartup 注入共享 Canvas 地址，保留面板层级和返回逻辑。原场景组件 GUID 不变。
- P04 角色列表和关卡列表沿用原有独立条目及对象池。没有新模板。
- P05 启动初始化句柄在 finally 释放。时间事件和命中框共用单次播放回调，按播放生命周期释放。
- P06 账号和配置步骤由业务编排，原音频存档位置 PlayerData/Setting/GlobalAudio 保留，表及存档格式不变。新增说明使用中文。
- P07 xLua 适配层注册回调工厂和桥接类型。XLua/Generate Code 刷新 ObjectsPool 包装和 link.xml，保留工具输出。
- P08 无新增帧轮询。脚本适配器在首次回调时创建，按次播放复用。
- P09 手写改动使用原生补丁。保留原场景和已有资产。与本批无关的字体、Transform 整理、Lua 目录移动和旧日志不纳入。
- P10 同步框架总览、启动、UI、BE、事件、读表、查询地图、项目规范、检验清单与日志。
- P11 核对单独提交范围和目标 origin/main，选关滚动条另行提交。

## 检验复核

- A01 框架和项目入口分离，原游戏沿用已有资源地址、场景及预热资产。项目脚本与 xLua 生成代码不随 Core 迁移。
- A02 运行 Tools/VerifyCore.ps1，临时工程只复制 Core、MessagePack 和版本配置，按 manifest 安装技术包。独立生成 Core.Runtime.dll 和 Core.Editor.dll。原项目编译清单分别为 83 和 33 个源文件。
- A03 复用原账号从 Preload 启动，读取两名角色和十关，实际读取 Lua 地址 16/16。未清档测试新号。
- A04 GameStartup 四个步骤引用有效。六类轨道通过 MovedFrom 兼容旧程序集。49 份 BehaviorClip 共 87 条轨道，动画 49、事件 9、激活 12、音频 14、震屏 1、命中框 2。编辑器窗口默认输出目录均存在。
- A05 回归角色列表按等级排序、进入培养与回退。没有改条目绑定与回收策略。
- A06 两个空步骤报告 0.5 和 1，空区间报告 1，非法区间拒绝。对象池领取、归还、再次领取复用同一实例，最后清池。面板连续两次返回大厅。
- A07 Lua 使用随机 QA.Core 事件名订阅、发布、退订、再发布，只触发一次。UnityCLI 调用 XLua/Generate Code 后回读 link.xml，事件与池映射到 Core.Runtime。既有轨道内容未改，无需改写 BE 资产。
- A08 编译、导入和 Play 无新增错误。既有 ProGrids 过时 API、图集重名和光标等警告保留。VerifyBehaviorNativeTracks 40 通过，VerifyBehaviorUnitPicker 26 通过，均零失败。
- A09 从大厅进入第三关，部署 CH0209 和 CH0221。仅在测试运行内将首次 E 冷却清零。5.16 秒触发 20902，6.77 秒观察到 Soaked 区域高 0.05、半径 3，自动结算回选关。未跑 IL2CPP 构建或完整 VerifyEffectMigration 专项。
- A10 检查单次播放共享回调、池实例复用和战斗中区域生成。无新增每帧资源申请，未做目标机性能基准。
- A11 复查原生记录和手写差异。按 CRLF 检查手写文件无空白问题。两份 xLua 自动产物各含一处生成器空白行，未手工修改。
- A12 核对 Core、接入层、配套目录移动、生成物、测试、文档及本记录，排除已有无关改动。目标为 main。
