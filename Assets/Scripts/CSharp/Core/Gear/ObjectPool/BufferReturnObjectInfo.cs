using UnityEngine;

namespace Core.Gear
{
    /// <summary>
    /// 延迟回池的缓冲数据。
    /// </summary>
    public readonly struct BufferReturnObjectInfo
    {
        public readonly string poolName;
        public readonly GameObject obj;
        public readonly double returnAt;
        public readonly ulong ticket;

        /// <summary>记录本次借用的到期时刻与票据。</summary>
        public BufferReturnObjectInfo(string poolName, GameObject obj, double returnAt, ulong ticket)
        {
            this.poolName = poolName;
            this.obj = obj;
            this.returnAt = returnAt;
            this.ticket = ticket;
        }
    }
}
