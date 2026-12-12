# LuaService 验收记录

范围为项目运行时的 Lua 入口、脚本资源租约和环境生命周期。环境为 Unity 2022.3.55f1c1。通过 UnityCLI 复用现有回归脚本，并在 Play Mode 验证组件、BE、实际 Addressables 资源和关卡流程。

## 项目规范

| 条目 | 结果 | 依据 |
|---|---|---|
| P01 | 通过 | BE 时间事件、HitBox、LuaBehaviour 和战斗效果接入同一个运行时。脚本入口字段和 Lua 模块协议沿用现有定义。 |
| P02 | 通过 | 扩展既有 LuaScriptRuntime，复用 PublicMono、AddressableManager、ResourceScope 和效果仓库。Gear 不引用战斗类型。 |
| P03 | 不涉及 | 本批没有面板或预制体改动。 |
| P04 | 不涉及 | 本批没有列表和 Item 改动。 |
| P05 | 通过 | 短租约与批次作用域测试通过。批次取消立即清未发布模块，迟到结果被拒。现有效果实例按战斗生命周期退出。 |
| P06 | 通过 | `LV_0001` 使用正式表，脚本通过原地址读取。配置结构、存档和游戏文案无变更。 |
| P07 | 通过 | 现有 BE 和效果 API 签名及生成绑定保持原样。回归执行了 CH0221 的实际 BE/效果链路。 |
| P08 | 通过 | 服务复用单个虚拟机，定时回调门槛用实时时钟，停战和暂停期间仍能处理延迟释放。 |
| P09 | 通过 | 代码、元文件及文档通过原生补丁编辑。LuaService 继承原脚本 GUID，未保存 Preload 场景。 |
| P10 | 通过 | 现有基建、BE、效果文档与批次日志同步。复验入口见下。 |
| P11 | 通过 | 目标为当前分支的上游 `origin/main`。暂存和远端状态在交付时核对。 |

## 检验清单

| 条目 | 结果 | 依据 |
|---|---|---|
| A01 | 通过 | 差异范围限共享 Lua 服务、四处 Lua 接入、效果仓库清理及配套文档。工作区的 UI、渲染及其他文档批次独立。 |
| A02 | 通过 | 全仓扫描项目脚本，生产入口只有 LuaService 中的 `new LuaEnv()`。`AgentScripts` 的本地环境用于隔离验证。 |
| A03 | 通过 | 正式效果表、关卡表与已有脚本地址成功读出。 |
| A04 | 通过 | 项目原脚本 GUID 在移动后保持一致，Unity 导入完成。涉及 Lua 的 Inspector 字段和资源文件均沿用。 |
| A05 | 不涉及 | 没有动态列表相关差异。 |
| A06 | 通过 | 无作用域加载完成即归还租约，批次作用域持有到释放。已释放作用域拒绝请求。模拟第一个模块已编译、第二个源仍在途时关闭仓库和环境，迟到结果正确取消。 |
| A07 | 不涉及 | 未改变 BE 资产结构、绑定配置或跨语言签名，本批无需重导出或重新生成 xLua 桥。 |
| A08 | 通过 | 最终代码在 UnityCLI `recompile_status` 返回 completed、failed=false、errors=[]。 |
| A09 | 通过 | 组件与 BE 独立状态、三类共享同一环境、两轮角色专属模块释放与重载通过。真实 `LV_0001` 进战并退出，效果容器归零。原有回归结果见下。 |
| A10 | 通过 | Play Mode 验证 `timeScale = 0` 时 Tick 继续运行。每帧只比较一次实时时刻，达到周期才调用 xLua。预加载租约覆盖整个批次。 |
| A11 | 通过 | Lua 入口、资源释放与模块生命周期已同步至三个框架文档，日志索引已登记。任务中的原生变更记录用于核对文件范围。 |
| A12 | 通过 | 提交前审阅本批暂存范围和工作区差异。推送结果记录在任务交付。 |

## 复验入口

- `AgentScripts/VerifyEffectMigration.cs` 的 `VerifyEffectMigration.Run` 得到 69/69。
- `AgentScripts/VerifyLuaEffectModuleStore.cs` 的 `VerifyLuaEffectModuleStore.Run` 得到 15/15。
- `AgentScripts/VerifyLuaEffectContent.cs` 的 `VerifyLuaEffectContent.Run` 得到 7/7。
- Play Mode 通过真实 Addressables 地址 `Effects/Common/MeleeDamage` 读取脚本和核对租约，随后两次准备 `2210202` 并在中间清场，检查虚拟机、通用模块与角色模块的持有关系。
- 编辑器补测了共享环境的释放与重新访问，确认旧环境已关闭，后续加载按需创建新环境。
- 用 `CombatService.EnterSceneBattleAsync`、`StartSceneBattle` 和 `EndBattle` 走 `LV_0001` 的场景入口，观测到战斗激活以及退出后效果容器清空。这次未复测 Player 打包，也未切换项目的 Domain Reload 设置。
