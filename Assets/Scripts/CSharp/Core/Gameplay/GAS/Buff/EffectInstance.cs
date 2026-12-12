using System;
using System.Collections.Generic;
using Framework.Gameplay.Abilities.Stat;
using Framework.Gameplay.Battle;
using Framework.Gameplay.Unit;
using UnityEngine;

namespace Framework.Gameplay.Abilities.Buff
{
    /// <summary>一个单位持有的一种效果及其资源所有权。</summary>
    public sealed class EffectInstance
    {
        // 运行期唯一来源序号，避免重施加效果误撤资源。
        private static long nextIdentity;
        // 内容申请的退订、释放动作，按逆序释放。
        private readonly List<Action> releases = new List<Action>();
        // 每个实例独立创建的业务内容。
        internal IEffectContent Content;
        // 终止流程标记。
        private bool disposed;
        // 当前周期累计时间。
        internal float TickElapsed;

        public EffectRow Definition { get; }
        public BuffRuntimeData Host { get; private set; }
        public BattleUnitState Target => Host?.Unit;
        public BattleUnitState Source { get; private set; }
        public CombatService Battle => Host?.Battle;
        public int Level { get; }
        public int EffectId => Definition.EffectId;
        public string ResourceId { get; }
        public int Stacks { get; internal set; } = 1;
        public float RemainingTime { get; internal set; }
        public bool IsDisposed => disposed;
        /// <summary>持久效果已成功初始化并登记到单位效果容器。</summary>
        public bool IsRegistered { get; internal set; }

        /// <summary>建立独立实例与资源来源。</summary>
        /// <param name="host">所属容器。</param>
        /// <param name="definition">效果定义。</param>
        /// <param name="source">施加来源。</param>
        /// <param name="level">参数等级。</param>
        internal EffectInstance(BuffRuntimeData host, EffectRow definition, BattleUnitState source, int level)
        {
            Host = host;
            Definition = definition;
            Source = source;
            Level = Math.Max(1, level);
            ResourceId = $"effect_{++nextIdentity}_{definition.EffectId}";
            RemainingTime = definition.LifetimeType == "Timed" ? definition.Duration : -1f;
        }

        /// <summary>查询精确等级或固定参数，缺失立即报错。</summary>
        /// <param name="key">参数键。</param>
        /// <returns>配置值。</returns>
        public float Parameter(string key) => EffectDataLibrary.GetParameter(EffectId, key, Level);

        /// <summary>登记实例拥有的清理动作，已销毁时立即清理。</summary>
        /// <param name="release">退订或释放操作。</param>
        public void Own(Action release)
        {
            if (release == null) return;
            if (disposed) release();
            else releases.Add(release);
        }

        /// <summary>增加由实例统一撤销的属性修正。</summary>
        /// <param name="type">属性。</param>
        /// <param name="kind">运算类型。</param>
        /// <param name="value">修正值。</param>
        public void AddModifier(StatType type, StatModifier.ModifierType kind, float value)
        {
            if (disposed) throw new ObjectDisposedException(nameof(EffectInstance));
            Host.StatData.AddModifier(new StatModifier(ResourceId, type, kind, value));
        }

        /// <summary>终止内容并始终撤销所属修正和持有引用。</summary>
        internal void Release()
        {
            if (disposed) return;
            disposed = true;
            try { Content?.Dispose(); }
            catch (Exception exception) { Debug.LogError($"[Effect] {EffectId} 注销失败：{exception}"); }
            finally
            {
                for (int i = releases.Count - 1; i >= 0; i--)
                {
                    try { releases[i](); }
                    catch (Exception exception) { Debug.LogError($"[Effect] {EffectId} 资源清理失败：{exception}"); }
                }
                releases.Clear();
                Host.StatData.RemoveBySource(ResourceId);
                Content = null;
                Source = null;
                Host = null;
            }
        }
    }
}
