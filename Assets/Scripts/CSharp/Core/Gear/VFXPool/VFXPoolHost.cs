using UnityEngine;

namespace Core.Gear
{
    /// <summary>每帧驱动特效池的到期回收。</summary>
    public class VFXPoolHost : MonoBehaviour
    {
        /// <summary>让特效池处理活跃实例。</summary>
        private void Update() => VFXPool.Instance.Tick();
    }
}
