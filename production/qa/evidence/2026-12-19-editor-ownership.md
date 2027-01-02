# 编辑器扩展按所属模块归档

2026-12-19，Unity 2022.3.55f1c1，Windows DX11。

## 规范复核

- P01 覆盖原 Assets/Editor 下 15 个 C# 文件及其元数据。移除不再符合现有目录的 Gameplay/README，归属规则写入框架总览。
- P02 路径、图集、字体、法线工具在 Core/Gear。GAS 模板和 BE 测试归各自的 Editor。依赖 HaloHelper、StatPanel 及具体着色器的工具跟随目标模块。
- P03 保留八个原有菜单项，未改游戏面板与预制体。
- P04 本批无运行时列表及模板变更。
- P05 移动脚本与对应 .meta，保持脚本 GUID。测试按需创建独立资源，结束清理。
- P06 未变更配置表、存档或玩家文案。新增代码说明使用中文。
- P07 没有新增 Lua 业务入口或更改轨道格式。生成能力脚本时可指定命名空间，配置类保留 Configuration 子命名空间。
- P08 测试用临时静音片段代替扫描原游戏音频，运行时无逐帧改动。
- P09 原生补丁保留移动记录，不包含此前的 Transform、实验目录、字体和旧日志改动。
- P10 同步工具路径、框架总览、BE 测试、图集文档和依赖说明。
- P11 单独提交到 origin/main。

## 检验复核

- A01 从原目录清单逐一核对 15 个脚本。空目录已清理，所有目标仍在 Editor 目录下。
- A02 Core 无业务命名空间引用。GAS 模板默认取已有具体能力最常用命名空间，本项目为 Business.Gameplay.GAS，空工程回退 Gameplay.GAS。独立验证增加现有 TextMeshPro 3.0.7。
- A03 真实 UnitConfig 列表经 BehaviorUnitAssetCollection 读取到测试片段。选关预制体只读扫描得到 60 个 Sprite 引用、15 个 TMP 文本，路径回读正确。
- A04 AssetDatabase 回读 15 个 GUID 和脚本路径一致，全部属于 Assembly-CSharp-Editor.dll，Player 编译清单无命中。核对两个 ShaderGUI 类型、光环自定义 Inspector 声明及菜单反射结果。平滑工具计算三角网格返回三个法线。
- A05 无列表生产或复用改动。Play 通过现有关卡入口进入战备。
- A06 VerifyBehaviorNativeTracks 与 VerifyBehaviorUnitPicker 使用独立临时目录，执行后无残余。生成器拒绝关键字、空串和路径分隔符。
- A07 用 Test.Abilities 命名空间调用三份 GAS 模板，Roslyn 引用项目运行时程序集编译，三份脚本零错误。未向正式工程写入样例。未新增业务 key。
- A08 Tools/VerifyCore.ps1 在无业务工程生成 xLua 桥，运行时与编辑器均编译通过。UnityCLI 刷新后 Console 1793 至 1817 无新增错误。已有警告保留。
- A09 原项目 BE 原生轨道 40 通过，单位选择 26 通过。Play 从启动至大厅、选关、第三关战备。未对实际图集、字体、材质或预制体执行覆盖保存，未实机打包。
- A10 15 个脚本均只用于编辑器，无新增运行时分配。未做性能基准。
- A11 核对项目规范和文档路径、Git 差异、原生文件变更记录。
- A12 暂存范围限定上述编辑器迁移、迁移脚本、文档与验收，目标 main。
