using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Core.Gear
{
    /// <summary>
    /// 配置表管理器：按表名加载并缓存 <see cref="DataTable{TRow,TKey}"/>，数据来源可替换。
    /// </summary>
    public sealed class ConfigLoader
    {
        // 单例实例
        private static readonly ConfigLoader _instance = new ConfigLoader();
        public static ConfigLoader Instance => _instance;

        // 同一张表在首读期间保存构建任务，成功后替换为成表，失败后允许重试。
        private readonly Dictionary<string, object> _tables = new Dictionary<string, object>();

        // 表二进制数据来源；未注入时默认走 Addressables
        private ITableSource _source;

        // MessagePack 反序列化封装，与存档共用统一选项
        private readonly MessagePackRuntime _runtime = new MessagePackRuntime();

        // 当前工具导出的文件格式版本约定
        private const int CurrentFileVersion = 1;

        private ConfigLoader() { }

        /// <summary>
        /// 注入表数据来源；不注入时默认使用 Addressables。应在首次加载前调用。
        /// </summary>
        /// <param name="source">新的数据来源，不允许为 null。</param>
        public void SetSource(ITableSource source)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
        }

        /// <summary>
        /// 加载配置表；已加载过的表直接返回缓存。
        /// </summary>
        /// <typeparam name="TRow">行类型，需与导出工具的列一一对应。</typeparam>
        /// <typeparam name="TKey">主键类型。</typeparam>
        /// <param name="tableName">表名（不含扩展名，与 Excel 页签名一致）。</param>
        /// <returns>已加载的配置表。</returns>
        /// <exception cref="InvalidOperationException">读取、解码、建索引失败或请求类型不一致。</exception>
        public async Task<DataTable<TRow, TKey>> LoadTableAsync<TRow, TKey>(string tableName)
            where TRow : class, IConfigTableRow<TKey>
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException("表名不能为空。", nameof(tableName));
            }

            // 命中缓存：类型一致直接返回，不一致说明调用方行类型写错
            if (_tables.TryGetValue(tableName, out object cached))
            {
                if (cached is DataTable<TRow, TKey> typed) return typed;
                if (cached is Task<DataTable<TRow, TKey>> pending) return await pending;
                throw new InvalidOperationException(
                    $"配置表 '{tableName}' 已按 {cached.GetType().Name} 加载，与请求的行类型 {typeof(TRow).Name} 不符。");
            }

            Task<DataTable<TRow, TKey>> loading = BuildTableAsync<TRow, TKey>(tableName);
            _tables.Add(tableName, loading);
            try
            {
                DataTable<TRow, TKey> table = await loading;
                _tables[tableName] = table;
                return table;
            }
            finally
            {
                if (_tables.TryGetValue(tableName, out object current) && ReferenceEquals(current, loading))
                    _tables.Remove(tableName);
            }
        }

        // 首读者负责读取、解码和建索引，其他调用者等待同一结果。
        private async Task<DataTable<TRow, TKey>> BuildTableAsync<TRow, TKey>(string tableName)
            where TRow : class, IConfigTableRow<TKey>
        {
            ConfigTableFile<TRow> file = await ReadTableFileAsync<TRow>(tableName);
            try
            {
                return new DataTable<TRow, TKey>(file.Rows, tableName, file.Version);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"配置表 '{tableName}' 无法建立主键索引。", exception);
            }
        }

        /// <summary>
        /// 按表名一次性读取行列表：不建主键索引、不写缓存、不与其他调用共享实例。
        /// 适用于"打开面板遍历构造 / 进战斗读一份"的短生命周期表（如 StageTable、章波次表）——
        /// 用完丢引用即可，不占 <see cref="ConfigLoader"/> 缓存。
        /// </summary>
        /// <typeparam name="TRow">行类型，需与导出工具的列一一对应。</typeparam>
        /// <param name="tableName">表名（不含扩展名，与 Excel 页签名一致）。</param>
        /// <returns>表内原始顺序的行列表，合法空表返回空列表。</returns>
        /// <exception cref="InvalidOperationException">读取或解码失败。</exception>
        public async Task<IReadOnlyList<TRow>> LoadRowsAsync<TRow>(string tableName)
        {
            if (string.IsNullOrWhiteSpace(tableName))
            {
                throw new ArgumentException("表名不能为空。", nameof(tableName));
            }

            ConfigTableFile<TRow> file = await ReadTableFileAsync<TRow>(tableName);
            return file.Rows;
        }

        /// <summary>读取并解码两种加载入口共用的表文件。</summary>
        private async Task<ConfigTableFile<TRow>> ReadTableFileAsync<TRow>(string tableName)
        {
            _source ??= new AddressableTableSource();
            byte[] bytes;
            try
            {
                bytes = await _source.LoadTableBytesAsync(tableName);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"配置表 '{tableName}' 读取失败。", exception);
            }

            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException($"配置表 '{tableName}' 没有可解码的数据。");

            ConfigTableFile<TRow> file;
            try
            {
                file = _runtime.DeserializeOrThrow<ConfigTableFile<TRow>>(bytes);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException($"配置表 '{tableName}' 反序列化失败。", exception);
            }
            if (file?.Rows == null)
                throw new InvalidOperationException($"配置表 '{tableName}' 缺少行列表。");

            if (file.Version > CurrentFileVersion)
            {
                Debug.LogWarning($"配置表 '{tableName}' 文件版本 {file.Version} 高于运行时约定的 {CurrentFileVersion}，可能需要更新客户端。");
            }
            return file;
        }
    }
}
