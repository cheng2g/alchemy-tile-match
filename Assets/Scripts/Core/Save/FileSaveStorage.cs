using System;
using System.IO;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Lưu save thành file JSON trong Application.persistentDataPath.
    /// Ghi qua file tạm rồi mới thay file chính, để tắt game giữa chừng không làm hỏng save.
    /// </summary>
    public sealed class FileSaveStorage : ISaveStorage
    {
        public const string DefaultFileName = "save.json";

        private readonly string mainPath;
        private readonly string backupPath;
        private readonly string tempPath;
        private readonly string brokenPath;

        /// <summary>Tạo storage trong thư mục chỉ định (mặc định persistentDataPath).</summary>
        public FileSaveStorage(string directory = null, string fileName = DefaultFileName)
        {
            directory = string.IsNullOrEmpty(directory) ? Application.persistentDataPath : directory;
            mainPath = Path.Combine(directory, fileName);
            backupPath = mainPath + ".bak";
            tempPath = mainPath + ".tmp";
            brokenPath = mainPath + ".broken";
        }

        /// <summary>Đường dẫn file save chính.</summary>
        public string MainPath => mainPath;

        public string Description => mainPath;

        /// <inheritdoc />
        public bool TryRead(out string json) => TryReadFile(mainPath, out json);

        /// <inheritdoc />
        public bool TryReadBackup(out string json) => TryReadFile(backupPath, out json);

        /// <inheritdoc />
        public void Write(string json)
        {
            string directory = Path.GetDirectoryName(mainPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            File.WriteAllText(tempPath, json ?? string.Empty);
            if (File.Exists(mainPath))
            {
                File.Copy(mainPath, backupPath, true);
                File.Delete(mainPath);
            }
            File.Move(tempPath, mainPath);
        }

        /// <inheritdoc />
        public void KeepBrokenCopy()
        {
            try
            {
                if (File.Exists(mainPath)) File.Copy(mainPath, brokenPath, true);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Save] Không sao chép được file save hỏng: {exception.Message}");
            }
        }

        /// <inheritdoc />
        public void Delete()
        {
            DeleteIfExists(mainPath);
            DeleteIfExists(backupPath);
            DeleteIfExists(tempPath);
        }

        /// <summary>Đọc toàn bộ file; trả về false nếu file không có hoặc lỗi IO.</summary>
        private static bool TryReadFile(string path, out string json)
        {
            json = null;
            try
            {
                if (!File.Exists(path)) return false;
                json = File.ReadAllText(path);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Không đọc được '{path}': {exception.Message}");
                return false;
            }
        }

        /// <summary>Xóa file nếu tồn tại.</summary>
        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
