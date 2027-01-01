using System.IO;
using UnityEngine;

namespace Core.Base
{
    /// <summary>
    /// 区分未找到文件、读取成功和无法安全恢复三种结果。
    /// </summary>
    public enum BinaryLoadStatus
    {
        // 正式档与备份均不存在
        Missing,

        // 读取成功（含正式档损坏后回退备份成功的情形）
        Ok,

        // 文件损坏或读写失败
        Corrupt,
    }

    /// <summary>
    /// 二进制数据管理器，基于 MessagePack 实现持久化数据的序列化与反序列化。
    /// 写入采用 临时文件 → File.Replace 原子替换（旧档自动写为 .bak） 两步提交：
    /// 任一步被中断，正式档要么是完整的旧数据要么是完整的新数据，不会留下半截文件。
    /// </summary>
    public class BinaryDataManager
    {
        // 单例实例
        private static readonly BinaryDataManager _instance = new BinaryDataManager();
        public static BinaryDataManager Instance => _instance;

        // 数据存储根目录：Application.persistentDataPath/Data/
        private readonly string dataPath = Path.Combine(Application.persistentDataPath, "Data");

        // MessagePack 序列化运行时
        private readonly MessagePackRuntime _runtime = new MessagePackRuntime();

        private BinaryDataManager() { }

        /// <summary>
        /// 将对象序列化为 MessagePack 二进制并持久化。
        /// 两步提交：写 .tmp → File.Replace 原子替换（旧档自动写为 .bak 保留上一代）。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <param name="fileName">文件名（不含扩展名）</param>
        /// <param name="data">要保存的数据对象</param>
        public void Save<T>(string path, string fileName, T data)
        {
            string filePath = GetFilePath(path, fileName);
            byte[] bytes = _runtime.Serialize(data);
            Directory.CreateDirectory(GetDirectoryPath(path));
            WriteAtomic(filePath, bytes, filePath + ".bak");
        }

        /// <summary>在调用方持有事务日志期间，将同一份数据写入正式档和备份。</summary>
        internal void SaveCheckpoint<T>(string path, string fileName, T data)
        {
            string filePath = GetFilePath(path, fileName);
            byte[] bytes = _runtime.Serialize(data);
            Directory.CreateDirectory(GetDirectoryPath(path));
            WriteAtomic(filePath, bytes);
            WriteAtomic(filePath + ".bak", bytes);
        }

        /// <summary>先写同目录临时文件。修复正式档时不把损坏内容轮换进备份。</summary>
        private static void WriteAtomic(string filePath, byte[] bytes, string backupPath = null)
        {
            string tempPath = filePath + ".tmp";
            File.WriteAllBytes(tempPath, bytes);
            if (File.Exists(filePath)) File.Replace(tempPath, filePath, backupPath);
            else File.Move(tempPath, filePath);
        }

        /// <summary>只读取当前日志，缺失或损坏直接抛错，绝不重放旧操作。</summary>
        internal T LoadJournal<T>(string path, string fileName) where T : class
        {
            string filePath = GetFilePath(path, fileName);
            return _runtime.DeserializeOrThrow<T>(File.ReadAllBytes(filePath))
                ?? throw new InvalidDataException($"日志内容为空：{filePath}");
        }

        /// <summary>
        /// 仅两份文件均不存在时允许调用方初始化默认数据。恢复失败中止读档。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <param name="fileName">文件名（不含扩展名）</param>
        /// <returns>正式档或修复后的数据，首次创建返回空。</returns>
        public T Load<T>(string path, string fileName) where T : class
        {
            if (TryLoad(path, fileName, out T data, out BinaryLoadStatus status)) return data;
            if (status == BinaryLoadStatus.Missing) return null;
            throw new InvalidDataException($"存档无法安全恢复，已停止加载：{GetFilePath(path, fileName)}");
        }

        /// <summary>
        /// 区分缺档、读取成功和恢复失败。正式档丢失或内容损坏时尝试用备份修复。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <param name="fileName">文件名（不含扩展名）</param>
        /// <param name="data">读取成功时的数据对象；未命中或损坏为 default。</param>
        /// <param name="status">读取结果状态。</param>
        /// <returns>读取成功（含备份回退成功）返回 true。</returns>
        public bool TryLoad<T>(string path, string fileName, out T data, out BinaryLoadStatus status)
            where T : class => TryLoad(path, fileName, out data, out status, out _);

        /// <summary>仅格式不兼容且没有可用备份时提供原始字节，供业务核对旧版结构。</summary>
        internal bool TryLoad<T>(string path, string fileName, out T data, out BinaryLoadStatus status,
            out byte[] unrecognized) where T : class
        {
            data = default;
            unrecognized = null;
            status = BinaryLoadStatus.Corrupt;
            string filePath = GetFilePath(path, fileName);
            byte[] bytes = ReadBytes(filePath, out bool missing);
            // 主档临时被占用时不得用较旧的备份覆盖它。
            if (bytes == null && !missing) return false;
            if (bytes != null) data = _runtime.Deserialize<T>(bytes);
            if (data != null)
            {
                status = BinaryLoadStatus.Ok;
                return true;
            }

            byte[] backup = ReadBytes(filePath + ".bak", out bool backupMissing);
            if (missing && backupMissing)
            {
                status = BinaryLoadStatus.Missing;
                return false;
            }

            T recovered = backup == null ? null : _runtime.Deserialize<T>(backup);
            if (recovered == null)
            {
                if (backupMissing || backup != null) unrecognized = bytes;
                return false;
            }
            try
            {
                WriteAtomic(filePath, backup);
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                Debug.LogWarning($"[BinaryDataManager] 修复失败：{filePath}，{e.Message}");
                return false;
            }
            Debug.LogWarning($"[BinaryDataManager] 已从备份修复：{filePath}");
            data = recovered;
            status = BinaryLoadStatus.Ok;
            return true;
        }

        /// <summary>只有明确的文件或目录缺失才算未建档，权限和占用错误不能当成新档。</summary>
        private static byte[] ReadBytes(string path, out bool missing)
        {
            missing = false;
            try { return File.ReadAllBytes(path); }
            catch (FileNotFoundException) { missing = true; }
            catch (DirectoryNotFoundException) { missing = true; }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException)
            {
                Debug.LogWarning($"[BinaryDataManager] 读取失败：{path}，{e.Message}");
            }
            return null;
        }

        /// <summary>
        /// 删除 Data/ 下的指定存档文件（含遗留临时/备份文件）；文件不存在时静默返回。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <param name="fileName">文件名（不含扩展名）</param>
        public void Delete(string path, string fileName)
        {
            string filePath = GetFilePath(path, fileName);
            try
            {
                File.Delete(filePath + ".tmp");
                File.Delete(filePath + ".bak.tmp");
                File.Delete(filePath + ".bak");
                File.Delete(filePath);
            }
            catch (DirectoryNotFoundException) { } // 首次清档可能还没有创建对应目录。
        }

        /// <summary>
        /// 删除 Data/ 下的指定子目录及其全部内容（调试用；目录不存在时静默返回）。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        public void WipeFolder(string path)
        {
            string directoryPath = GetDirectoryPath(path);
            if (Directory.Exists(directoryPath)) Directory.Delete(directoryPath, true);
        }

        /// <summary>
        /// 检查 Data/ 根目录下指定文件是否存在。
        /// </summary>
        /// <param name="fileName">文件名（不含扩展名）</param>
        /// <returns>文件存在时返回 true。</returns>
        public bool FileExists(string fileName)
        {
            return FileExists(string.Empty, fileName);
        }

        /// <summary>
        /// 检查指定路径和名称的文件是否存在。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <param name="fileName">文件名（不含扩展名）</param>
        /// <returns>文件存在时返回 true。</returns>
        public bool FileExists(string path, string fileName)
        {
            // 事务日志只有确实不存在时才能略过。File.Exists 会把访问异常也归为不存在。
            try { File.GetAttributes(GetFilePath(path, fileName)); return true; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        /// <summary>
        /// 检查 Data/ 下的指定子目录是否存在。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <returns>目录存在时返回 true。</returns>
        public bool FolderExists(string path)
        {
            // 新账号判定依赖此结果，访问失败不能触发清档发放。
            try { return (File.GetAttributes(GetDirectoryPath(path)) & FileAttributes.Directory) != 0; }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
        }

        /// <summary>
        /// 规范化子目录路径并拼接为 Data/ 下的完整目录。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <returns>Data/ 下的完整目录路径。</returns>
        private string GetDirectoryPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return dataPath;

            string normalizedPath = path.Replace("\\", "/").Trim('/');
            return string.IsNullOrEmpty(normalizedPath) ? dataPath : Path.Combine(dataPath, normalizedPath);
        }

        /// <summary>
        /// 拼接目录与文件名，生成带 .bin 扩展名的完整文件路径。
        /// </summary>
        /// <param name="path">子目录路径（相对于 Data/）</param>
        /// <param name="fileName">文件名（不含扩展名）</param>
        /// <returns>完整文件路径。</returns>
        private string GetFilePath(string path, string fileName)
        {
            return Path.Combine(GetDirectoryPath(path), fileName + ".bin");
        }
    }
}
