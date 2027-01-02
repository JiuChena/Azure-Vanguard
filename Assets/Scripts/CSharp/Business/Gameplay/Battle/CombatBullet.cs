using Core.Base.GAS;
using System.Collections.Generic;
using Core.Base;
using Business.Gameplay.GAS;
using UnityEngine;

namespace Business.Gameplay.Battle
{
    /// <summary>
    /// 战斗子弹表现基类：默认直线飞行（轨迹可重写），帧间线段扫描命中检测，命中特效查表生成，回池时机由子类决定并带保底计时。
    /// </summary>
    public abstract class CombatBullet : MonoBehaviour
    {
        /// <summary>
        /// 层级命中特效条目：命中层与掩码有交集时，在命中点生成特效并在时长到后自动回池。
        /// </summary>
        [System.Serializable]
        public class HitFxEntry
        {
            [Tooltip("匹配的目标层级；实际命中层与该掩码有交集即视为匹配")]
            public LayerMask mask;

            [Tooltip("命中特效预制体；走对象池生成，时长到自动回池")]
            public GameObject fxPrefab;

            [Tooltip("特效存活时长，单位：秒，到时自动回池")]
            [Min(0.05f)]
            public float duration = 1f;
        }

        [Header("飞行")]
        [Tooltip("默认飞行速度，单位：米/秒；Init 传入正数速度时覆盖该值")]
        [Min(0.01f)]
        [SerializeField] private float moveSpeed = 10f;

        [Header("回收")]
        [Tooltip("回收保底时长，单位：秒；命中提前回收会取消该计时，超时未回收则自动回池兜底")]
        [Min(0.1f)]
        [SerializeField] private float maxLifetime = 5f;

        [Header("命中")]
        [Tooltip("可命中层级总掩码；线段扫描只检测这些层级上的碰撞体")]
        [SerializeField] private LayerMask hitMask;

        [Tooltip("层级命中特效表；按顺序取第一条与命中层有交集的条目，无匹配则不出特效")]
        [SerializeField] private List<HitFxEntry> hitFxTable = new List<HitFxEntry>();

        // 当前飞行方向（世界空间单位向量），Init 时由生成方写入
        protected Vector3 flightDirection = Vector3.forward;
        // 当前飞行速度，单位：米/秒；Init 时取覆盖值或默认值
        protected float currentSpeed;
        // 发射方碰撞体列表；命中结果过滤这些碰撞体，避免子弹刚出膛即命中发射者
        protected Collider[] ignoredColliders;
        // 发射者单位（命中回能归属；Init 由生成方传入，null = 无攻击者不回能）
        private BattleUnitState attacker;
        // 命中效果 ID，0 表示只做表现。
        private int hitEffectId;
        private bool grantsAttackEnergy;
        // 同一枪的弹丸独立飞行，只由首个有效命中播放命中音、回能。
        private sealed class Volley { public bool Confirmed; }
        private Volley volley;
        // 共用子弹预制体时，命中音效只借用本次发射者的配置。
        private AudioClip[] hitSounds;
        private float hitVolume;
        private string poolName;
        // 发射者所属战斗，命中时交给统一效果服务。
        private CombatService controller;
        // 发射时固定的效果参数等级，不随飞行期间切换技能改变。
        private int effectLevel;
        // 发射时所属效果战斗代次，阻止旧弹跨战斗命中。
        private int effectEpoch;

        // 是否已初始化并允许飞行；防止出池激活后 Init 前的空跑
        private bool armed;
        // 防止同一活性周期内重复回池（子类回收与保底计时可能同时到达）
        private bool recycled;
        // 上一帧位置；帧间线段扫描的起点，Init 时对齐出膛点
        private Vector3 prevPosition;
        // 保底回收计时组件；Awake 时确保存在
        // 仅手工创建的非池化子弹自行检查存活期限。
        private double standaloneExpiry;
        // 线段扫描复用缓冲，避免每帧分配；单帧命中数超过容量时截断（16 个足够）
        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];

        #region Init

        /// <summary>从对象池获取子弹，按枪口位姿和发射者当前目标初始化。</summary>
        /// <param name="prefab">角色配置指定的子弹预制体。</param>
        /// <param name="owner">发射者物体。</param>
        /// <param name="ownerContext">发射者的能力上下文。</param>
        /// <param name="position">枪口的世界位置。</param>
        /// <param name="rotation">枪口的世界旋转。</param>
        /// <param name="scale">发射缩放，单位缩放时使用预制体尺寸。</param>
        /// <param name="hitEffectId">子弹命中单位时触发的效果 ID。</param>
        /// <param name="hitSounds">命中敌方单位时可选的音效。</param>
        /// <param name="hitVolume">命中音量倍率。</param>
        /// <param name="pelletCount">同一枪的独立弹丸数量。</param>
        internal static void Spawn(GameObject prefab, GameObject owner, AbilityOwnerContext ownerContext,
            Vector3 position, Quaternion rotation, Vector3 scale, int hitEffectId, AudioClip[] hitSounds, float hitVolume,
            int pelletCount = 1)
        {
            string sourcePool = nameof(CombatBullet) + "_" + prefab.name;
            Volley group = pelletCount > 1 ? new Volley() : null;
            Collider[] ownerColliders = owner != null ? owner.GetComponentsInChildren<Collider>(true) : null;
            void Launch(GameObject instance)
            {
                // 散射只采样一次。让曳光的局部 +Z 沿实际弹道，保留枪口绕轴旋转。
                Vector3 direction = ResolveAimDirection(owner, position, rotation);
                Quaternion facing = Quaternion.FromToRotation(rotation * Vector3.forward, direction) * rotation;
                instance.transform.SetPositionAndRotation(position, facing);
                instance.transform.localScale = scale == Vector3.one ? prefab.transform.localScale : scale;

                // 保留发射者和战斗归属，供子弹命中时结算。
                BattleUnitState shooter = ownerContext != null
                    && ownerContext.TryGet(out BattleUnitRuntimeData shooterData)
                        ? shooterData.Unit : null;
                CombatService controller = ownerContext != null
                    && ownerContext.TryGet(out BattleWorldRuntimeData worldData)
                        ? worldData.Controller : null;
                CombatBullet bullet = instance.GetComponent<CombatBullet>();
                bullet.poolName = sourcePool;
                bullet.Init(direction, ownerColliders, shooter: shooter,
                    hitEffectId: hitEffectId, controller: controller);
                bullet.hitSounds = hitSounds;
                bullet.hitVolume = hitVolume;
                bullet.volley = group;
            }
            UnityEngine.Events.UnityAction<GameObject> launch = Launch;
            for (int i = 0; i < pelletCount; i++)
                ObjectsPool.Instance.Get(sourcePool, prefab, callback: launch);
        }

        /// <summary>按守点、目标实例和目标 ID 查找瞄准点，缺失时沿发射旋转正向飞行。</summary>
        private static Vector3 ResolveAimDirection(GameObject owner, Vector3 position, Quaternion rotation)
        {
            if (owner != null && owner.TryGetComponent(out GameplayAbilitySystem gas) && gas.OwnerContext != null
                && gas.OwnerContext.TryGet(out BattleUnitRuntimeData unitData))
            {
                BattleUnitState unit = unitData.Unit;
                if (unit.TargetIsGuardPoint && FieldUnitRegistry.TryGetHead(FieldUnitRegistry.GuardPointKey, out Transform guardHead))
                    return BattleAimMath.ResolveDirection(position, guardHead.position, unit.Stats.BulletSpread);
                if (unit.TargetUnit != null && FieldUnitRegistry.TryGetHead(unit.TargetUnit, out Transform instanceHead))
                    return BattleAimMath.ResolveDirection(position, instanceHead.position, unit.Stats.BulletSpread);
                if (unit.TargetUnitId != null && FieldUnitRegistry.TryGetHead(unit.TargetUnitId, out Transform targetHead))
                    return BattleAimMath.ResolveDirection(position, targetHead.position, unit.Stats.BulletSpread);
            }

            return rotation * Vector3.forward;
        }

        /// <summary>
        /// 初始化子弹并进入飞行状态；由生成方在摆放完位姿后调用。
        /// </summary>
        /// <param name="direction">飞行方向（世界空间）；零向量时回退为正前方。</param>
        /// <param name="ownerColliders">发射方全部碰撞体，命中结果将过滤；可为 null 表示无过滤。</param>
        /// <param name="speedOverride">飞行速度覆盖，单位：米/秒；非正数时使用预制体默认速度。</param>
        /// <param name="shooter">发射者单位（命中回能归属）；可为 null 表示无攻击者。</param>
        /// <param name="hitEffectId">命中时触发的效果 ID，0 表示只做表现。</param>
        /// <param name="controller">发射者所属战斗。</param>
        public void Init(Vector3 direction, Collider[] ownerColliders, float speedOverride = 0f,
            BattleUnitState shooter = null, int hitEffectId = 0, CombatService controller = null)
        {
            // 方向归一化；零向量回退正前方，避免除零与原地不动
            Vector3 normalized = direction.normalized;
            flightDirection = normalized == Vector3.zero ? Vector3.forward : normalized;
            ignoredColliders = ownerColliders;
            currentSpeed = speedOverride > 0f ? speedOverride : moveSpeed;
            attacker = shooter;
            this.hitEffectId = hitEffectId;
            // 角色沿用原先的命中回能。敌方技能也用实弹，必须在出膛时区分，避免技能额外回能。
            grantsAttackEnergy = shooter != null && (shooter.Camp == BattleCamp.Character || shooter.CastingSkillId == 0);
            this.controller = controller;
            effectLevel = hitEffectId > 0 && shooter != null
                ? new EffectActivationContext(hitEffectId, controller, shooter, null).Level : 1;
            effectEpoch = controller?.Effects.Epoch ?? 0;

            // 防御性复位：覆盖出池可能残留的上一轮状态
            recycled = false;
            armed = true;
            prevPosition = transform.position;

            // 池统一管理这一轮借用的回收期限，提前归还会取消。
            if (string.IsNullOrEmpty(poolName))
                standaloneExpiry = maxLifetime > 0f ? Time.timeAsDouble + maxLifetime : double.PositiveInfinity;
            else if (maxLifetime > 0f)
                ObjectsPool.Instance.TimerPut(poolName, gameObject, maxLifetime);
        }

        #endregion

        #region Lifecycle


        /// <summary>
        /// 每帧推进：飞行一步 → 帧间线段扫描命中 → 记录本帧位置作为下帧扫描起点。
        /// </summary>
        private void Update()
        {
            if (!armed) return;
            if (string.IsNullOrEmpty(poolName) && Time.timeAsDouble >= standaloneExpiry)
            {
                Recycle();
                return;
            }
            // 场次已结束或重建时，旧子弹不能向新场次提交效果或回能。
            if (controller != null && (!controller.IsBattleActive || controller.Effects.Epoch != effectEpoch))
            {
                Recycle();
                return;
            }

            float deltaTime = Time.deltaTime;
            FlyStep(deltaTime);
            SweepHits();
            prevPosition = transform.position;
        }

        /// <summary>
        /// 失活时清掉计时任务并解除飞行状态，为下次出池留干净状态。
        /// </summary>
        private void OnDisable()
        {
            armed = false;
            // 池中常驻子弹不得保活来源单位、GAS、战斗或命中目标。
            attacker = null;
            hitEffectId = 0;
            grantsAttackEnergy = false;
            volley = null;
            hitSounds = null;
            hitVolume = 0f;
            controller = null;
            ignoredColliders = null;
            effectLevel = 0;
            effectEpoch = 0;
            System.Array.Clear(hitBuffer, 0, hitBuffer.Length);
        }

        #endregion

        #region Hit

        /// <summary>
        /// 单个子弹命中时的处理；特效生成、穿透计数与回收时机全部由子类决定。
        /// </summary>
        /// <param name="hit">本次命中的物理结果；按命中距离升序逐个回调。</param>
        protected abstract void OnBulletHit(RaycastHit hit);

        /// <summary>
        /// 帧间线段扫描：从上一帧位置到当前帧位置做射线检测，按距离升序逐个上报命中。
        /// </summary>
        private void SweepHits()
        {
            Vector3 from = prevPosition;
            Vector3 offset = transform.position - from;
            float distance = offset.magnitude;
            if (distance < 1e-5f) return;

            // 用带距离上限的射线等价实现线段检测；起点在碰撞体内部时不命中该碰撞体（射线语义）
            int count = Physics.RaycastNonAlloc(from, offset / distance, hitBuffer, distance, hitMask, QueryTriggerInteraction.Collide);

            // 按命中距离升序排序，保证子类按穿透顺序消费
            if (count > 1) System.Array.Sort(hitBuffer, 0, count, HitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                // 已回收（不可穿透子类命中即回收）则终止本帧剩余命中的派发
                if (recycled) break;
                if (IsIgnored(hitBuffer[i].collider)) continue;
                BattleUnitState target = ResolveHitUnit(hitBuffer[i]);
                bool hostile = attacker != null && target != null && target.IsAlive && target.Camp != attacker.Camp;
                bool feedback = volley == null || (!volley.Confirmed && hostile);
                if (feedback && volley != null) volley.Confirmed = true;
                if (feedback && hostile && hitVolume > 0f && hitSounds != null && hitSounds.Length > 0)
                {
                    // 不挂在即将回池的子弹上，音源由音频管理器播完回收。选音不消耗战斗随机序列。
                    AudioClip clip = hitSounds[Random.Range(0, hitSounds.Length)];
                    AudioManager.Instance.AudioPlay(clip, Core.Base.AudioType.Sound, null, volumeMultiplier: hitVolume);
                }
                // 命中回能（表驱动 2026-10-28：攻击者普攻技能行 energyGain，配 0 不回能）+ 击杀归属
                if (feedback && grantsAttackEnergy && attacker != null && attacker.IsAlive && attacker.MaxEnergy > 0 &&
                    (attacker.Camp == BattleCamp.Character || (target != null && target.IsAlive && target.Camp != attacker.Camp)))
                {
                    int hitGain = attacker.Stats.NormalAtkId > 0
                        && BattleDataModule.TryGetSkillEnergyGain(attacker.Stats.NormalAtkId, out int gain) ? gain : 0;
                    if (hitGain > 0 && controller != null && controller.IsBattleActive)
                        controller.Resources.AddEnergy(attacker, hitGain);
                }
                // 命中效果（2026-11-04）：把实际命中单位作为显式目标结算伤害/效果
                if (hitEffectId > 0 && target != null && attacker != null && target.Camp != attacker.Camp)
                {
                    controller?.Effects.Execute(hitEffectId, attacker, target, effectLevel);
                }
                OnBulletHit(hitBuffer[i]);
            }
        }

        /// <summary>
        /// 判断碰撞体是否属于发射方需要过滤的碰撞体。
        /// </summary>
        /// <param name="collider">待判断的碰撞体。</param>
        /// <returns>属于发射方返回 true；未配置过滤列表或不在列表中返回 false。</returns>
        private bool IsIgnored(Collider collider)
        {
            if (collider == null || ignoredColliders == null) return false;

            for (int i = 0; i < ignoredColliders.Length; i++)
            {
                if (ignoredColliders[i] == collider) return true;
            }

            return false;
        }

        /// <summary>
        /// 在命中点生成层级匹配的第一条命中特效，并在配置时长到后自动回池。
        /// </summary>
        /// <param name="hit">本次命中的物理结果；特效挂在命中点、y 轴对齐命中面法线。</param>
        protected void SpawnHitFx(RaycastHit hit)
        {
            // 查表取第一条与命中层有交集的条目
            HitFxEntry entry = null;
            int layerBit = 1 << hit.collider.gameObject.layer;
            for (int i = 0; i < hitFxTable.Count; i++)
            {
                if ((hitFxTable[i].mask.value & layerBit) != 0)
                {
                    entry = hitFxTable[i];
                    break;
                }
            }

            if (entry == null || entry.fxPrefab == null) return;

            string fxPool = nameof(CombatBullet) + "_Fx_" + entry.fxPrefab.name;
            GameObject fx = ObjectsPool.Instance.Get(fxPool, entry.fxPrefab);
            if (fx == null) return;

            // y 轴对齐命中面法线（最短弧旋转）：命中特效喷发轴一般为 +Y，LookRotation(normal) 只对齐 +Z 会歪
            fx.transform.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(Vector3.up, hit.normal));
            ObjectsPool.Instance.TimerPut(fxPool, fx, entry.duration);
        }

        #endregion

        #region Flight

        /// <summary>
        /// 推进一帧飞行；默认沿当前方向匀速直线，子类可重写实现抛物线、追踪等轨迹。
        /// </summary>
        /// <param name="deltaTime">本帧时长，单位：秒。</param>
        protected virtual void FlyStep(float deltaTime)
        {
            transform.position += flightDirection * (currentSpeed * deltaTime);
        }

        #endregion

        #region Recycle

        /// <summary>
        /// 回收子弹回对象池；只在子类判定该回收时调用（普通弹命中即调，穿透弹累计后调），保底计时兜底遗漏。
        /// </summary>
        protected void Recycle()
        {
            if (recycled) return;

            recycled = true;
            if (string.IsNullOrEmpty(poolName)) Destroy(gameObject);
            else ObjectsPool.Instance.Put(poolName, gameObject);
        }

        #endregion

        #region Private

        /// <summary>
        /// 命中结果按距离升序排序用的比较器；静态单例避免排序分配。
        /// </summary>
        private sealed class HitDistanceComparer : IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();

            /// <summary>
            /// 按命中距离升序比较两个命中结果。
            /// </summary>
            /// <param name="a">左操作数。</param>
            /// <param name="b">右操作数。</param>
            /// <returns>距离差的标准比较结果。</returns>
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        // 命中目标模拟单位（从命中视图上溯 GAS → BattleUnit 键；null = 命中非单位/未注册——击杀归属/回能忽略）
        private BattleUnitState ResolveHitUnit(RaycastHit hit)
        {
            GameplayAbilitySystem gas = hit.collider.gameObject.GetComponentInParent<GameplayAbilitySystem>();
            if (gas != null && gas.OwnerContext != null
                && gas.OwnerContext.TryGet(out BattleUnitRuntimeData unitData))
            {
                return unitData.Unit;
            }
            return null;
        }

        #endregion
    }
}
