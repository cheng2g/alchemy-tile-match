using System;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Nạp và ghi tiến trình người chơi. Tự ghi save mỗi khi PlayerProgress thay đổi.
    /// Thứ tự nạp: save chính → bản sao lưu → save mới.
    /// </summary>
    public sealed class SaveService
    {
        private readonly ISaveStorage storage;
        private readonly IGameCatalog catalog;

        /// <summary>Tiến trình hiện tại. Luôn khác null sau khi tạo SaveService.</summary>
        public PlayerProgress Progress { get; }

        /// <summary>Tắt khi dữ liệu game bị thiếu, để không ghi đè save thật bằng dữ liệu rỗng.</summary>
        public bool WritingEnabled { get; set; } = true;

        /// <summary>Tạo service và nạp save ngay.</summary>
        public SaveService(ISaveStorage storage, IGameCatalog catalog, bool writingEnabled = true)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            WritingEnabled = writingEnabled;
            Progress = new PlayerProgress(LoadData(), catalog);
            Progress.Changed += HandleProgressChanged;
        }

        /// <summary>Ghi tiến trình hiện tại xuống storage. Trả về false nếu ghi thất bại hoặc đang tắt ghi.</summary>
        public bool Save()
        {
            if (!WritingEnabled) return false;
            try
            {
                storage.Write(SaveSerializer.ToJson(Progress.CreateSnapshot()));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Save] Ghi save thất bại ({storage.Description}): {exception.Message}");
                return false;
            }
        }

        /// <summary>Xóa save và đưa tiến trình về trạng thái của người chơi mới.</summary>
        public void ResetToNewGame()
        {
            if (WritingEnabled)
            {
                try { storage.Delete(); }
                catch (Exception exception) { Debug.LogError($"[Save] Xóa save thất bại: {exception.Message}"); }
            }
            Progress.ReplaceAll(SaveData.CreateNew(catalog));
            Debug.Log("[Save] Đã xóa save, bắt đầu lại từ đầu.");
        }

        /// <summary>Đọc dữ liệu save; dùng bản sao lưu nếu bản chính hỏng; tạo save mới nếu không có gì.</summary>
        private SaveData LoadData()
        {
            if (storage.TryRead(out string json))
            {
                if (SaveSerializer.TryFromJson(json, out SaveData data, out string error)) return data;

                Debug.LogError($"[Save] Save chính bị hỏng ({error}). Đã giữ bản sao và thử bản sao lưu.");
                storage.KeepBrokenCopy();
            }

            if (storage.TryReadBackup(out string backupJson))
            {
                if (SaveSerializer.TryFromJson(backupJson, out SaveData backup, out string backupError))
                {
                    Debug.LogWarning("[Save] Đã nạp từ bản sao lưu.");
                    return backup;
                }
                Debug.LogError($"[Save] Bản sao lưu cũng hỏng ({backupError}). Tạo save mới.");
            }

            return SaveData.CreateNew(catalog);
        }

        /// <summary>Ghi save mỗi khi tiến trình thay đổi.</summary>
        private void HandleProgressChanged() => Save();
    }
}
