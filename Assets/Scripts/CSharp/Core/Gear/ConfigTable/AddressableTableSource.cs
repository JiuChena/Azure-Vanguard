using System.Threading.Tasks;
using UnityEngine;

namespace Core.Gear
{
    /// <summary>
    /// 默认配置表来源：从 Addressables 读取 TextAsset(.bytes)，地址 = "ConfigTables/&lt;表名&gt;"。
    /// 复制表字节后关闭临时资源组。
    /// </summary>
    public sealed class AddressableTableSource : ITableSource
    {
        // 表文件所在的 Addressables 地址前缀
        private const string AddressPrefix = "ConfigTables/";

        /// <summary>
        /// 按表名复制二进制数据后关闭临时资源组。
        /// </summary>
        /// <param name="tableName">表名（不含扩展名）。</param>
        /// <returns>表二进制内容；加载失败时返回 null 并由上层报错。</returns>
        public async Task<byte[]> LoadTableBytesAsync(string tableName)
        {
            using var scope = new ResourceScope("ConfigTable");
            var handle = await AddressableManager.Instance.AcquireAssetAsync<TextAsset>(AddressPrefix + tableName, scope);
            return handle.Result.bytes;
        }
    }
}
