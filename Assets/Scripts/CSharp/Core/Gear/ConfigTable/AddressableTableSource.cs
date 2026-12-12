using System.Threading.Tasks;
using UnityEngine;

namespace Core.Gear
{
    /// <summary>
    /// 默认配置表来源：从 Addressables 读取 TextAsset(.bytes)，地址 = "ConfigTables/&lt;表名&gt;"。
    /// 读完 bytes 立即归还 lease（bytes 是托管副本），表数据反序列化后不依赖资源常驻。
    /// </summary>
    public sealed class AddressableTableSource : ITableSource
    {
        // 表文件所在的 Addressables 地址前缀
        private const string AddressPrefix = "ConfigTables/";

        /// <summary>
        /// 按表名从 Addressables 加载表二进制。Lease 挂 Persistent 作用域，表随进程常驻。
        /// </summary>
        /// <param name="tableName">表名（不含扩展名）。</param>
        /// <returns>表二进制内容；加载失败时返回 null 并由上层报错。</returns>
        public async Task<byte[]> LoadTableBytesAsync(string tableName)
        {
            using ResourceLease<TextAsset> lease = await AddressableManager.Instance
                .AcquirePersistentAssetAsync<TextAsset>(AddressPrefix + tableName);

            // TextAsset.bytes 返回托管副本；离开 using 即归还引用，引用归零后资源可被卸载
            return lease.Asset != null ? lease.Asset.bytes : null;
        }
    }
}
