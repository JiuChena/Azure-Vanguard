using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BehaviorEditor;
using Core.Gear;
using Framework.Gameplay.Abilities;
using Framework.Gameplay.Abilities.Buff;
using Framework.Gameplay.Abilities.Stat;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Unit;
using UnityEditor;
using UnityEngine;
using XLua;

/// <summary>验证新效果容器、内容资源所有权及真实C#结算闭环，不改玩家存档。</summary>
public static class VerifyEffectMigration
{
    // 断言通过数。
    private static int passed;
    // 断言失败数。
    private static int failed;

    /// <summary>运行纯容器与实际配置链回归。</summary>
    /// <returns>完整PASS或FAIL统计。</returns>
    public static string Run()
    {
        passed = failed = 0;
        FieldInfo sourceField = typeof(DataTableManager).GetField("_source", BindingFlags.Instance | BindingFlags.NonPublic);
        object originalSource = sourceField.GetValue(DataTableManager.Instance);
        var prepared = (HashSet<string>)typeof(EffectContentCatalog).GetField("prepared", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var originalPrepared = new List<string>(prepared);
        FieldInfo luaModulesField = typeof(EffectContentCatalog).GetField("luaModules", BindingFlags.Static | BindingFlags.NonPublic);
        object originalLuaModules = luaModulesField.GetValue(null);
        var luaEnvironment = new LuaEnv();
        var luaModules = new LuaEffectModuleStore(luaEnvironment, key => Task.FromResult(File.ReadAllBytes(
            Path.Combine(Application.dataPath, "LuaScripts/Combat/" + key + ".lua.txt"))));
        try
        {
            VerifyLifecycle();
            VerifyReentrancyAndCleanup();
            DataTableManager.Instance.SetSource(new LocalSource());
            EffectDataLibrary.EnsureLoadedAsync().GetAwaiter().GetResult();
            SkillDataLibrary.EnsureLoadedAsync().GetAwaiter().GetResult();
            luaModules.PrepareAsync(new[] { "Effects/CH0209/2090401", "Effects/CH0209/2090202", "Effects/CH0221/2210201",
                "Effects/CH0221/2210202", "Effects/CH0221/2210203", "Effects/CH0221/2210301", "Effects/CH0221/2210101",
                "Effects/CH0209/2090101", "Effects/CH0209/2090201", "Effects/CH0209/2090302", "Effects/Common/MeleeDamage",
                "Effects/CH0209/2090301", "Effects/CH0221/2210204", "Effects/CH0221/2210303", "Effects/CH0221/RandomChordBuff",
                "Effects/CH0221/OfferTalent", "Effects/CH0221/2210401", "Effects/CH0221/2211101" }).GetAwaiter().GetResult();
            luaModulesField.SetValue(null, luaModules);
            EffectContentCatalog.Prepare(new[] { 2210101, 2210200, 2210201, 2210202, 2210203, 2210204,
                2210301, 2210303, 2210400, 2210401, 2211101, 2090101, 2090201, 2090202, 2090301, 2090302, 2090401 });
            VerifyConfiguredContents();
            VerifyCharacterBehaviorEvents();
            VerifyServiceReentrancy();
            VerifyDelayedHitAndCleanup();
            VerifyLuaEventFailure(luaEnvironment);
        }
        catch (Exception exception)
        {
            failed++;
            Debug.LogError($"[EffectMigration] 未完成：{exception}");
        }
        finally
        {
            // 每个BattleScope负责清理实例；归还临时表来源与模块准备集合。
            sourceField.SetValue(DataTableManager.Instance, originalSource);
            EffectContentCatalog.ClearBattle();
            foreach (string key in originalPrepared) prepared.Add(key);
            luaModulesField.SetValue(null, originalLuaModules);
            luaModules.Dispose();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            luaEnvironment.Tick();
            luaEnvironment.Dispose();
        }
        string result = $"EFFECT-MIGRATION {(failed == 0 ? "PASS" : "FAIL")} {passed}/{passed + failed}";
        Debug.Log(result);
        return result;
    }

    #region Container

    private static void VerifyLuaEventFailure(LuaEnv environment)
    {
        using (var scope = new BattleScope())
        using (var module = (LuaTable)environment.DoString(@"return {create=function() return {
            initialize=function() end,
            damageDealt=function() error('intentional event failure') end,
            dispose=function() error('intentional dispose failure') end
        } end}")[0])
        {
            BuffRuntimeData host = scope.Battle.Effects.GetOrCreate(scope.Caster);
            FieldInfo eventField = typeof(CombatService).GetField("DamageDealt", BindingFlags.Instance | BindingFlags.NonPublic);
            int before = (eventField.GetValue(scope.Battle) as Delegate)?.GetInvocationList().Length ?? 0;
            EffectInstance created = host.RegisterDefinition(Definition(99001, "Permanent", "Ignore"), scope.Caster, 1,
                () => new LuaEffectContent(module));
            int after = (eventField.GetValue(scope.Battle) as Delegate)?.GetInvocationList().Length ?? 0;
            Check("Lua事件订阅由实例持有", created != null && after == before + 1);
            int hp = scope.Enemy.Hp;
            scope.Battle.Effects.Execute(2210101, scope.Caster, scope.Enemy, 1);
            int remaining = (eventField.GetValue(scope.Battle) as Delegate)?.GetInvocationList().Length ?? 0;
            Check("Lua事件和注销均异常仍注销效果并退订", scope.Enemy.Hp < hp && !host.TryGet(99001, out _) && remaining == before);
        }
    }

    /// <summary>验证单位隔离、重复策略、共享时长和模拟Tick。</summary>
    private static void VerifyLifecycle()
    {
        BattleUnitState a = Unit("same"), b = Unit("same");
        var host = new BuffRuntimeData(a);
        var other = new BuffRuntimeData(b);
        var definition = Definition(1, "Timed", "Refresh", 10f);
        var probe = new Probe();
        int factories = 0;
        EffectInstance first = host.RegisterDefinition(definition, a, 1, () => { factories++; return probe; });
        host.Tick(3f);
        EffectInstance second = host.RegisterDefinition(definition, b, 9, () => { factories++; return new Probe(); });
        Check("同单位同ID单实例，重施加不重建不改来源等级", ReferenceEquals(first, second) && factories == 1
            && probe.Initialized == 1 && first.Source == a && first.Level == 1);
        Check("刷新恢复全部共享时长", Near(first.RemainingTime, 10f));
        other.RegisterDefinition(definition, b, 1, () => new Probe());
        other.TryGet(1, out EffectInstance independent);
        Check("同UnitId的两个具体单位仍独立", !ReferenceEquals(first, independent) && first.ResourceId != independent.ResourceId);
        host.Tick(10f);
        Check("到期帧先注销且不再Tick", host.EffectCount == 0 && probe.Disposed == 1 && probe.Ticked == 1);
        host.Reset(); host.Unregister(1);
        Check("重复清理幂等并释放实例持有引用", probe.Disposed == 1 && first.IsDisposed && first.Host == null && first.Source == null);
        other.Reset();

        definition = Definition(2, "Timed", "StackAndRefresh", 5f, 3);
        var stackProbe = new Probe { ModifyAtk = true };
        EffectInstance stacked = host.RegisterDefinition(definition, a, 1, () => stackProbe);
        host.RegisterDefinition(definition, a, 1, () => throw new Exception("不得二次创建"));
        host.RegisterDefinition(definition, b, 5, () => throw new Exception("不得二次创建"));
        Check("叠层保留一个内容实例并通知层数", stacked.Stacks == 3 && stackProbe.Initialized == 1 && stackProbe.StackChanges == 2);
        Check("层数驱动GAS修正，无增量漂移", Near(a.GetStat(StatType.Atk), 130f));
        host.Tick(4f);
        host.RegisterDefinition(definition, b, 5, () => throw new Exception("不得二次创建"));
        Check("满层仍刷新时长且不触发伪层数变化", stacked.Stacks == 3 && Near(stacked.RemainingTime, 5f) && stackProbe.StackChanges == 2);
        host.Unregister(2);
        Check("注销只撤当前实例资源", Near(a.GetStat(StatType.Atk), 100f));

        definition = Definition(3, "Permanent", "Ignore");
        var ignored = new Probe();
        EffectInstance permanent = host.RegisterDefinition(definition, a, 1, () => ignored);
        host.Tick(1000f);
        host.RegisterDefinition(definition, b, 7, () => throw new Exception("Ignore不建实例"));
        Check("永久Ignore不刷新、不换来源、不自动到期", host.EffectCount == 1 && permanent.Source == a && permanent.RemainingTime < 0f);
        host.Reset();

        var instant = Definition(4, "Instant", "Ignore");
        var instantA = new Probe(); var instantB = new Probe();
        host.RegisterDefinition(instant, a, 1, () => instantA);
        host.RegisterDefinition(instant, a, 1, () => instantB);
        Check("瞬时每次独立执行并注销，无同名拦截", instantA.Initialized == 1 && instantB.Initialized == 1
            && instantA.Disposed == 1 && instantB.Disposed == 1 && host.EffectCount == 0);

        var interval = Definition(5, "Permanent", "Ignore"); interval.TickInterval = 0.5f;
        var intervalProbe = new Probe();
        host.RegisterDefinition(interval, a, 1, () => intervalProbe);
        host.Tick(0.2f); host.Tick(0.2f);
        Check("间隔未到不调用内容", intervalProbe.Ticked == 0);
        host.Tick(0.2f);
        Check("间隔到达一次交付全部累计模拟时间", intervalProbe.Ticked == 1 && Near(intervalProbe.LastDelta, 0.6f));
        host.Tick(-1f); host.Tick(float.NaN); host.Tick(float.PositiveInfinity);
        Check("无效时间不推进", intervalProbe.Ticked == 1);
        host.Reset();

        var noTick = Definition(6, "Timed", "Refresh", 2f); noTick.TickInterval = 0f;
        var noTickProbe = new Probe();
        host.RegisterDefinition(noTick, a, 1, () => noTickProbe);
        host.Tick(1f);
        Check("零间隔不调度内容但持续时间正常减少", noTickProbe.Ticked == 0 && host.TryGet(6, out EffectInstance pending)
            && Near(pending.RemainingTime, 1f));
        host.Tick(1f);
        Check("无Tick效果仍正常到期并清理", noTickProbe.Ticked == 0 && noTickProbe.Disposed == 1 && host.EffectCount == 0);
    }

    /// <summary>验证回调重入、异常和清理后可回收性。</summary>
    private static void VerifyReentrancyAndCleanup()
    {
        var unit = Unit("reentrant"); var host = new BuffRuntimeData(unit);
        var definition = Definition(11, "Permanent", "Ignore");
        var recursive = new Probe();
        recursive.OnInitialize = instance => host.RegisterDefinition(definition, unit, 1, () => throw new Exception("初始化重入不得创建"));
        host.RegisterDefinition(definition, unit, 1, () => recursive);
        Check("初始化重入命中占位实例", recursive.Initialized == 1 && host.EffectCount == 1);
        host.Reset();

        var one = new Probe(); var two = new Probe(); var added = new Probe();
        var d1 = Definition(12, "Permanent", "Ignore"); var d2 = Definition(13, "Permanent", "Ignore"); var d3 = Definition(14, "Permanent", "Ignore");
        one.OnTick = () => { host.Unregister(13); host.RegisterDefinition(d3, unit, 1, () => added); };
        host.RegisterDefinition(d1, unit, 1, () => one); host.RegisterDefinition(d2, unit, 1, () => two);
        host.Tick(0.1f);
        Check("Tick中移除后续效果不漏检且新增下拍才执行", two.Disposed == 1 && two.Ticked == 0 && added.Ticked == 0 && host.EffectCount == 2);
        host.Tick(0.1f);
        Check("下一拍新效果收到Tick", added.Ticked == 1);
        host.Reset();

        var readded = new Probe { ModifyAtk = true };
        var removing = new Probe { ModifyAtk = true };
        removing.OnDispose = () => host.RegisterDefinition(d1, unit, 1, () => readded);
        EffectInstance old = host.RegisterDefinition(d1, unit, 1, () => removing);
        host.Unregister(12);
        Check("注销重入可创建后继且旧清理不误撤新资源", host.EffectCount == 1 && Near(unit.GetStat(StatType.Atk), 110f)
            && readded.Initialized == 1 && old.IsDisposed);
        host.Reset();

        // 只对预期注入异常暂时关闭日志；状态与资源断言仍完整执行。
        bool logEnabled = Debug.unityLogger.logEnabled;
        var brokenInit = new Probe { ModifyAtk = true, ThrowInitialize = true };
        var brokenDispose = new Probe { ModifyAtk = true, ThrowDispose = true };
        int released = 0;
        brokenInit.OnInitialize = instance => instance.Own(() => released++);
        brokenDispose.OnInitialize = instance => instance.Own(() => released++);
        try
        {
            Debug.unityLogger.logEnabled = false;
            host.RegisterDefinition(d1, unit, 1, () => brokenInit);
            host.RegisterDefinition(d2, unit, 1, () => brokenDispose);
            host.Unregister(13);
        }
        finally { Debug.unityLogger.logEnabled = logEnabled; }
        Check("初始化失败仍注销且撤属性", brokenInit.Disposed == 1 && host.EffectCount == 0 && Near(unit.GetStat(StatType.Atk), 100f));
        Check("内容注销异常仍释放全部资源", brokenDispose.Disposed == 1 && released == 2 && Near(unit.GetStat(StatType.Atk), 100f));

        var resetter = new Probe();
        resetter.OnDispose = () => host.RegisterDefinition(d3, unit, 1, () => throw new Exception("Reset禁止重生"));
        host.RegisterDefinition(d1, unit, 1, () => resetter);
        host.RegisterDefinition(d2, unit, 1, () => new Probe());
        host.Reset();
        Check("Reset回调不能重新生成效果", host.EffectCount == 0 && host.Effects.Count == 0 && resetter.Disposed == 1);
        var retained = ReleasedContent(out WeakReference weak);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        Check("容器保留时已注销内容仍可被GC回收", retained.EffectCount == 0 && !weak.IsAlive);
    }

    #endregion

    #region Integration

    /// <summary>验证内容回调移除单位或结束战斗，不破坏服务层的容器遍历。</summary>
    private static void VerifyServiceReentrancy()
    {
        using (var scope = new BattleScope())
        {
            var caster = new Probe(); var ally = new Probe(); var enemy = new Probe();
            caster.OnTick = () => scope.Battle.Roster.RemoveEnemyAt(2);
            scope.Battle.Effects.GetOrCreate(scope.Caster).RegisterDefinition(Definition(101, "Permanent", "Ignore"), scope.Caster, 1, () => caster);
            scope.Battle.Effects.GetOrCreate(scope.Ally).RegisterDefinition(Definition(102, "Permanent", "Ignore"), scope.Ally, 1, () => ally);
            scope.Battle.Effects.GetOrCreate(scope.Enemy).RegisterDefinition(Definition(103, "Permanent", "Ignore"), scope.Enemy, 1, () => enemy);
            scope.Battle.Effects.Tick(0.1f);
            Check("Tick中移除其他单位容器不越界、不跳过存续容器", caster.Ticked == 1 && ally.Ticked == 1
                && enemy.Ticked == 0 && enemy.Disposed == 1 && scope.Battle.Effects.ContainerCount == 2);
        }
        using (var scope = new BattleScope())
        {
            var caster = new Probe(); var ally = new Probe();
            caster.OnTick = () => scope.Battle.Reset();
            scope.Battle.Effects.GetOrCreate(scope.Caster).RegisterDefinition(Definition(104, "Permanent", "Ignore"), scope.Caster, 1, () => caster);
            scope.Battle.Effects.GetOrCreate(scope.Ally).RegisterDefinition(Definition(105, "Permanent", "Ignore"), scope.Ally, 1, () => ally);
            scope.Battle.Step(0.1f);
            Check("Tick中结束战斗停止后续容器并完整清理", caster.Ticked == 1 && caster.Disposed == 1
                && ally.Ticked == 0 && ally.Disposed == 1 && scope.Battle.Effects.ContainerCount == 0);
        }
    }

    /// <summary>通过导出的 CH0221 片段验证时间事件、Lua 入口与效果结算。</summary>
    private static void VerifyCharacterBehaviorEvents()
    {
        var view = new GameObject("EffectMigration_CH0221");
        try
        {
            using var scope = new BattleScope();
            var owner = new AbilityOwnerContext(view);
            owner.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(scope.Caster));
            owner.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(scope.Battle));
            var casterEffects = scope.Battle.Effects.GetOrCreate(scope.Caster);
            var allyEffects = scope.Battle.Effects.GetOrCreate(scope.Ally);

            // 用实际导出数据触发两个 E 事件，检查增益登记和生命变化。
            SetHp(scope.Caster, 500);
            SetHp(scope.Ally, 400);
            scope.Caster.CastingSkillId = 22102;
            TickExportedEventTrack("Skill", view, owner);
            Check("CH0221 E 的 Lua 事件施加随机增益", casterEffects.TryGet(2210201, out _));
            Check("CH0221 E 的 Lua 事件治疗自己和最低血量友方", scope.Caster.Hp == 650 && scope.Ally.Hp == 550);

            // 将友方置于低血线，验证 EX 两个事件和天赋提供事件。
            SetHp(scope.Ally, 200);
            scope.Caster.CastingSkillId = 22103;
            TickExportedEventTrack("EX", view, owner);
            Check("CH0221 EX 的 Lua 事件施加范围增益", casterEffects.TryGet(2210301, out _) && allyEffects.TryGet(2210301, out _));
            Check("CH0221 EX 的 Lua 事件治疗低血量友方", scope.Ally.Hp == 260);

            scope.Caster.CastingSkillId = 22104;
            TickExportedEventTrack("Talent", view, owner);
            Check("CH0221 天赋的 Lua 事件为队伍提供 Harmony 与追奏", allyEffects.TryGet(2210401, out _) && allyEffects.TryGet(2211101, out _));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(view);
        }
    }

    /// <summary>播放指定导出片段的时间事件，不需要动画或单位视图。</summary>
    private static void TickExportedEventTrack(string name, GameObject view, AbilityOwnerContext owner)
    {
        const string root = "Assets/Prefabs/Unit/Character/Combat/CH0221/BehaviorClips/";
        var clip = AssetDatabase.LoadAssetAtPath<BehaviorClip>(root + name + ".asset");
        var playback = new BehaviorExecutionContext(view, 1f, owner);
        var track = clip.GetTrackData<EventTrackData>().CreateExecutor(playback);
        try
        {
            track.Begin();
            track.Tick(float.MaxValue);
        }
        finally
        {
            track.Stop();
            typeof(BehaviorExecutionContext).GetMethod("ReleaseLua", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(playback, null);
        }
    }

    /// <summary>验证发射等级与回收引用，不修改角色存档或常驻预制体。</summary>
    private static void VerifyDelayedHitAndCleanup()
    {
        GameObject view = null;
        try
        {
            using (var scope = new BattleScope(normalLevel: 3, eLevel: 7))
            {
                view = new GameObject("EffectMigration_Bullet");
                SimpleBullet bullet = view.AddComponent<SimpleBullet>();
                Collider collider = view.AddComponent<BoxCollider>();
                const int effectId = 2210101;
                scope.Caster.CastingSkillId = 0;
                bullet.Init(Vector3.forward, new[] { collider }, shooter: scope.Caster, hitEffectId: effectId, controller: scope.Battle);
                FieldInfo levelField = typeof(CombatBullet).GetField("effectLevel", BindingFlags.Instance | BindingFlags.NonPublic);
                int level = (int)levelField.GetValue(bullet);
                scope.Caster.CastingSkillId = 22102;
                int currentLevel = new EffectActivationContext(2210101, scope.Battle, scope.Caster, scope.Enemy).Level;
                Check("普攻发射快照3级，切E后当前施法等级为7级", level == 3 && currentLevel == 7);
                int hp = scope.Enemy.Hp;
                scope.Battle.Effects.Execute(effectId, scope.Caster, scope.Enemy, level);
                Check("延迟命中使用发射时倍率和附伤", hp - scope.Enemy.Hp == 196);

                // 显式执行失活回调验证池中持有引用，不把测试物体放入全局对象池。
                typeof(CombatBullet).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bullet, null);
                bool released = true;
                foreach (string field in new[] { "attacker", "controller", "ignoredColliders" })
                    released &= typeof(CombatBullet).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bullet) == null;
                var hitIdField = typeof(CombatBullet).GetField("hitEffectId", BindingFlags.Instance | BindingFlags.NonPublic);
                Check("池化失活清除来源、战场、碰撞体与效果快照", released && (int)levelField.GetValue(bullet) == 0 && (int)hitIdField.GetValue(bullet) == 0);
            }
        }
        finally
        {
            if (view != null) UnityEngine.Object.DestroyImmediate(view);
        }
    }

    /// <summary>使用正式配置验证伤害、治疗、天赋、GAS与状态清理。</summary>
    private static void VerifyConfiguredContents()
    {
        Check("新参数按精确等级读取", Near(EffectDataLibrary.GetParameter(2210201, "atkFlat", 3), 36f));
        Check("固定参数仅回退level0", Near(EffectDataLibrary.GetParameter(2210204, "healRatio", 8), 0.15f));
        bool missingRejected = false;
        try { EffectDataLibrary.GetParameter(2210201, "doesNotExist", 1); }
        catch (InvalidOperationException) { missingRejected = true; }
        Check("参数缺失明确拒绝", missingRejected);
        using (var scope = new BattleScope())
        {
            CombatService battle = scope.Battle;
            BattleUnitState caster = scope.Caster, ally = scope.Ally, enemy = scope.Enemy;
            var host = battle.Effects.GetOrCreate(caster);
            host.Register(2210201, caster, 1);
            Check("正式效果只存在一个并增加最终攻击", host.EffectCount == 1 && Near(caster.GetStat(StatType.Atk), 130f));
            int hp = enemy.Hp;
            battle.Effects.Execute(2210101, caster, enemy, 1);
            Check("真实伤害读取增益后的GAS最终值", hp - enemy.Hp == 170);
            battle.Effects.Execute(2210101, caster, enemy, 1);
            Check("多次命中瞬时伤害不被同名效果挡住", hp - enemy.Hp == 340 && battle.Effects.GetOrCreate(enemy).EffectCount == 0);
            host.Register(2210201, ally, 9);
            Check("Refresh沿用初始内容参数来源与等级", Near(caster.GetStat(StatType.Atk), 130f) && host.EffectCount == 1);
            battle.Effects.Tick(10f);
            Check("到期后结算属性正确回落", Near(caster.GetStat(StatType.Atk), 100f));

            SetHp(caster, 500); SetHp(ally, 400);
            battle.Effects.Execute(2210204, caster, null, 1);
            Check("和弦治疗自身与最低队友", caster.Hp == 650 && ally.Hp == 550);
            battle.Effects.Execute(2210303, caster, null, 1);
            Check("超过低血线目标不治疗", ally.Hp == 550);
            SetHp(ally, 200);
            battle.Effects.Execute(2210303, caster, null, 1);
            Check("低血线治疗读取命名参数", ally.Hp == 260);
            battle.Effects.Execute(2210303, caster, null, 1);
            Check("濒危治疗内容自身管理触发冷却", ally.Hp == 260);
            battle.Effects.Tick(5f);
            battle.Effects.Execute(2210303, caster, null, 1);
            Check("模拟时钟推进后允许再次治疗", ally.Hp == 320);

            battle.Effects.Execute(2210200, caster, null, 1);
            Check("随机编排注册实际增益，不保留瞬时编排实例", host.TryGet(2210201, out _) && !host.TryGet(2210200, out _));
            battle.Effects.Execute(2210301, caster, null, 1);
            Check("范围编排给友方独立实例", host.TryGet(2210301, out var selfCrit)
                && battle.Effects.GetOrCreate(ally).TryGet(2210301, out var allyCrit) && !ReferenceEquals(selfCrit, allyCrit));
            host.Reset(); battle.Effects.GetOrCreate(ally).Reset();

            battle.Effects.Execute(2210401, caster, null, 1);
            battle.Effects.Execute(2211101, caster, null, 1);
            Check("天赋分发到各单位统一容器", host.TryGet(2210401, out _) && host.TryGet(2211101, out _)
                && battle.Effects.GetOrCreate(ally).TryGet(2210401, out _) && battle.Effects.GetOrCreate(ally).TryGet(2211101, out _));
            Check("天赋直接作用统一属性，面板与结算无双份光环", Near(ally.GetStat(StatType.EnergyRecharge), 1.05f)
                && Near(ally.GetStat(StatType.DamageBonus), 0.1f));
            battle.Resources.AddEnergy(caster, 20);
            Check("能量结算消费同份最终充能", caster.Energy == 21);
            int damageEvents = 0, followEvents = 0;
            Action<BattleDamageEvent> callback = e => { damageEvents++; if (e.Kind == BattleDamageKind.FollowUp) followEvents++; };
            battle.DamageDealt += callback;
            hp = enemy.Hp;
            battle.Effects.Execute(2210101, ally, enemy, 1);
            battle.DamageDealt -= callback;
            Check("追奏一次触发且不递归", damageEvents == 2 && followEvents == 1);
            Check("追奏归属实际持有者", enemy.LastHitBy == ally.UnitId && enemy.Hp < hp);
            SetHp(caster, 0);
            battle.Step(0.1f);
            Check("来源倒地撤回全部分发效果与属性", caster.IsDowned && host.EffectCount == 0
                && battle.Effects.GetOrCreate(ally).EffectCount == 0 && Near(ally.GetStat(StatType.DamageBonus), 0f));
            int before = enemy.Hp;
            battle.Effects.Execute(2210101, ally, enemy, 1);
            Check("根内容释放后追奏订阅已撤销", before - enemy.Hp == 140);
            Check("复活可重新请求同一天赋入口", battle.Commands.SubmitRevive(caster.UnitId));
            battle.Effects.Execute(2210401, caster, null, 1);
            Check("复活重新注册独立天赋内容", Near(ally.GetStat(StatType.DamageBonus), 0.1f));

            VerifyGasBorrowing(battle, ally);
            var effectsReference = battle.Effects;
            battle.Reset();
            Check("战斗清理解除容器与单位持有", effectsReference.ContainerCount == 0 && Near(ally.GetStat(StatType.DamageBonus), 0f));
        }
        using (var scope = new BattleScope())
        {
            scope.Battle.Effects.Execute(9010101, scope.Enemy, scope.Caster, 1);
            Check("通用敌人伤害走同一内容与结算", scope.Caster.Hp == 920);
            scope.Battle.Effects.Execute(2090202, scope.Ally, scope.Enemy, 1);
            Check("减速通过最终移动属性生效", Near(scope.Enemy.GetStat(StatType.MoveSpeed), 1.4f));
            scope.Battle.Effects.Tick(2f);
            Check("减速结束通过同一容器恢复速度", Near(scope.Enemy.GetStat(StatType.MoveSpeed), 2f));
            SetHp(scope.Ally, 400);
            scope.Battle.Effects.Execute(2090401, scope.Ally, null, 1);
            Check("条件天赋可使用百分比运算器", Near(scope.Ally.GetStat(StatType.Def), 11.5f));
            SetHp(scope.Ally, 800); scope.Battle.Effects.Tick(0.1f);
            Check("条件消失撤回防御修正", Near(scope.Ally.GetStat(StatType.Def), 10f));
        }
    }

    /// <summary>验证GAS借用同一容器，渲染更新不推进效果。</summary>
    /// <param name="battle">战斗。</param>
    /// <param name="unit">单位。</param>
    private static void VerifyGasBorrowing(CombatService battle, BattleUnitState unit)
    {
        var context = new AbilityOwnerContext(null);
        context.Register(AbilityRuntimeDataType.BattleUnit, new BattleUnitRuntimeData(unit));
        context.Register(AbilityRuntimeDataType.BattleWorld, new BattleWorldRuntimeData(battle));
        var stat = new StatAbilityRuntime(null); stat.AbilityInit(context); stat.AbilityUpdate(0.01f);
        var effect = new BuffAbilityRuntime(); effect.AbilityInit(context); effect.AbilityUpdate(0.01f);
        context.TryGet(AbilityRuntimeDataType.Stat, out StatRuntimeData statData);
        context.TryGet(AbilityRuntimeDataType.Buff, out BuffRuntimeData effectData);
        Check("GAS和模拟借用同份属性与容器", ReferenceEquals(unit.StatData, statData) && ReferenceEquals(battle.Effects.GetOrCreate(unit), effectData));
        EffectInstance timed = effectData.Register(2210202, unit, 1);
        effect.AbilityUpdate(5f);
        Check("渲染帧不重复驱动模拟计时", Near(timed.RemainingTime, 10f));
        effect.AbilityDispose(); stat.AbilityDispose();
        Check("GAS借用释放不销毁模拟存续效果", effectData.TryGet(2210202, out _) && !context.TryGet<BuffRuntimeData>(AbilityRuntimeDataType.Buff, out _));
    }

    #endregion

    #region Helpers

    /// <summary>建立不触碰配置或存档的单位。</summary>
    /// <param name="id">身份。</param>
    /// <returns>测试单位。</returns>
    private static BattleUnitState Unit(string id) => new BattleUnitState(id, BattleCamp.Character,
        new BattleUnitStats(1000, 100, 10, 0f, 0.5f, 2f, 0f, 3f, maxEnergy: 80), Vector3.zero);

    /// <summary>建立独立的容器测试定义。</summary>
    /// <param name="id">ID。</param>
    /// <param name="life">生命周期。</param>
    /// <param name="reapply">重施加策略。</param>
    /// <param name="duration">时长。</param>
    /// <param name="maxStacks">叠层上限。</param>
    /// <returns>定义。</returns>
    private static EffectRow Definition(int id, string life, string reapply, float duration = 0f, int maxStacks = 1)
        => new EffectRow { EffectId = id, LifetimeType = life, ReapplyPolicy = reapply, Duration = duration, MaxStacks = maxStacks, TickInterval = 0.01f };

    /// <summary>跨程序集仅在测试中写内部生命结算属性。</summary>
    /// <param name="unit">单位。</param>
    /// <param name="value">生命。</param>
    private static void SetHp(BattleUnitState unit, int value) => typeof(BattleUnitState).GetProperty("Hp").SetValue(unit, value);

    /// <summary>判断浮点结果。</summary>
    /// <param name="a">实际值。</param>
    /// <param name="b">预期值。</param>
    /// <returns>误差足够小。</returns>
    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.001f;

    /// <summary>登记独立预期断言。</summary>
    /// <param name="label">用途。</param>
    /// <param name="condition">结果。</param>
    private static void Check(string label, bool condition)
    {
        if (condition) passed++; else failed++;
        Debug.Log($"[EffectMigration] {(condition ? "PASS" : "FAIL")} {label}");
    }

    /// <summary>使被注销内容退出JIT局部变量存活范围。</summary>
    /// <param name="weak">已注销内容弱引用。</param>
    /// <returns>仍保留的宿主。</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuffRuntimeData ReleasedContent(out WeakReference weak)
    {
        var unit = Unit("gc"); var host = new BuffRuntimeData(unit); var content = new Probe();
        weak = new WeakReference(content);
        host.RegisterDefinition(Definition(99, "Permanent", "Ignore"), unit, 1, () => content);
        host.Reset();
        return host;
    }

    /// <summary>可注入重入与异常的测试内容。</summary>
    private sealed class Probe : IEffectContent
    {
        // 所属实例。
        private EffectInstance instance;
        // 调用计数与最后Tick时间。
        public int Initialized, Disposed, Ticked, StackChanges;
        // 末次Tick时长。
        public float LastDelta;
        // 是否写属性修正。
        public bool ModifyAtk;
        // 是否注入初始化或注销异常。
        public bool ThrowInitialize, ThrowDispose;
        // 回调重入探针。
        public Action<EffectInstance> OnInitialize;
        // Tick探针。
        public Action OnTick;
        // 注销探针。
        public Action OnDispose;
        /// <inheritdoc/>
        public void Initialize(EffectInstance value)
        {
            instance = value; Initialized++;
            if (ModifyAtk) value.AddModifier(StatType.Atk, StatModifier.ModifierType.Flat, 10f * value.Stacks);
            OnInitialize?.Invoke(value);
            if (ThrowInitialize) throw new InvalidOperationException("预期初始化异常");
        }
        /// <inheritdoc/>
        public void StacksChanged(int previousStacks)
        {
            StackChanges++;
            if (!ModifyAtk) return;
            instance.Host.StatData.RemoveBySource(instance.ResourceId);
            instance.AddModifier(StatType.Atk, StatModifier.ModifierType.Flat, 10f * instance.Stacks);
        }
        /// <inheritdoc/>
        public void Tick(float deltaTime) { Ticked++; LastDelta = deltaTime; OnTick?.Invoke(); }
        /// <inheritdoc/>
        public void Dispose()
        {
            Disposed++; OnDispose?.Invoke(); instance = null;
            if (ThrowDispose) throw new InvalidOperationException("预期注销异常");
        }
    }

    /// <summary>正式表的同步本地来源，避免主线程阻塞冷Addressables。</summary>
    private sealed class LocalSource : ITableSource
    {
        /// <summary>同步读取唯一正式输出目录中的数据。</summary>
        /// <param name="tableName">表名。</param>
        /// <returns>已完成任务。</returns>
        public Task<byte[]> LoadTableBytesAsync(string tableName)
        {
            foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "Module"), tableName + ".bytes", SearchOption.AllDirectories))
                if (file.Replace('\\', '/').Contains("/ConfigTables/")) return Task.FromResult(File.ReadAllBytes(file));
            return Task.FromResult<byte[]>(null);
        }
    }

    /// <summary>无需视图、存档与地址资源的真实模拟服务夹具。</summary>
    private sealed class BattleScope : IDisposable
    {
        // 本夹具战斗实例。
        public readonly CombatService Battle;
        // 施放者。
        public readonly BattleUnitState Caster;
        // 接受效果的友方。
        public readonly BattleUnitState Ally;
        // 实际伤害目标。
        public readonly BattleUnitState Enemy;
        /// <summary>用固定数值与确定随机源组装场景。</summary>
        public BattleScope(int normalLevel = 1, int eLevel = 1)
        {
            var pack = new BattleDataPack();
            pack.Stats["CH0221"] = new BattleUnitStats(1000, 100, 10, 0f, 0.5f, 2f, 0f, 4f, maxEnergy: 80,
                skillEId: 22102, skillQId: 22103, normalAtkId: 22101, talentSkillId: 22104,
                normalSkillLevel: normalLevel, skillELevel: eLevel, talentSkillLevel: 1);
            pack.Stats["CH0209"] = new BattleUnitStats(1000, 100, 10, 0f, 0.5f, 2f, 0f, 4f, maxEnergy: 80);
            pack.Stats["EN@1"] = new BattleUnitStats(10000, 60, 10, 0f, 0.5f, 2f, 0f, 3f);
            pack.DeployCosts["CH0221"] = 1; pack.DeployCosts["CH0209"] = 1;
            Battle = CombatService.CreateForSimulation(new GuardPointState(99), Vector3.zero,
                new PointLedger(999, 1f, 1, 999), new IdleWaves(), pack, new GuardPointEvaluator(), new FixedRandom());
            Battle.Commands.SubmitDeploy("CH0221", Vector3.zero); Battle.Commands.SubmitDeploy("CH0209", new Vector3(2f, 0f, 0f));
            Caster = Battle.Roster.FindCharacter("CH0221"); Ally = Battle.Roster.FindCharacter("CH0209");
            Battle.Roster.SpawnEnemy("EN", 1, new Vector3(20f, 0f, 0f), null);
            Enemy = Battle.Roster.Enemies[0];
        }
        /// <inheritdoc/>
        public void Dispose() => Battle.Dispose();
    }

    /// <summary>固定概率结果，确保追奏触发测试可重复。</summary>
    private sealed class FixedRandom : System.Random
    {
        /// <inheritdoc/>
        public override double NextDouble() => 0d;
        /// <inheritdoc/>
        public override int Next(int maxValue) => 0;
    }

    /// <summary>保持未结束状态的波次夹具。</summary>
    private sealed class IdleWaves : IBattleWaveDriver
    {
        public int CurrentWaveNumber => 1;
        public bool AllSpawned => false;
        public int TotalWaves => 1;
        /// <inheritdoc/>
        public void Tick(float dt, Action<string, int, Vector3, IReadOnlyList<Vector3>> spawn) { }
    }

    #endregion
}
