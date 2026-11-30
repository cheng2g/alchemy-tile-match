using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Điểm truy cập các dịch vụ dùng chung: dữ liệu game, Save/tiến trình, chuyển scene.
    /// Tự khởi tạo trước khi scene đầu tiên được nạp, nên nhấn Play ở bất kỳ scene nào cũng chạy được.
    /// </summary>
    public static class GameServices
    {
        public static bool IsInitialized { get; private set; }
        public static GameDatabase Database { get; private set; }
        public static SaveService Save { get; private set; }
        public static SceneLoader Scenes { get; private set; }
        /// <summary>Audio Manager (null trước khi khởi tạo xong).</summary>
        public static AudioManager Audio { get; private set; }

        /// <summary>Tiến trình người chơi (lối tắt tới Save.Progress).</summary>
        public static PlayerProgress Progress => Save?.Progress;

        /// <summary>Xóa trạng thái tĩnh khi vào Play Mode (cần khi tắt Domain Reload).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsInitialized = false;
            Database = null;
            Save = null;
            Scenes = null;
            Audio = null;
        }

        /// <summary>Unity tự gọi trước khi nạp scene đầu tiên.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad() => EnsureInitialized();

        /// <summary>Khởi tạo dịch vụ nếu chưa có. Gọi nhiều lần vẫn an toàn.</summary>
        public static void EnsureInitialized()
        {
            if (IsInitialized) return;
            IsInitialized = true;

            bool databaseReady = LoadDatabase();
            // Khi thiếu dữ liệu game, vẫn chạy để không văng lỗi null nhưng không ghi save,
            // tránh xóa mất vật phẩm trong save thật.
            Save = new SaveService(new FileSaveStorage(), Database, databaseReady);
            Scenes = new SceneLoader();

            var host = new GameObject("[GameServices]");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<GameServicesHost>();
            Audio = host.AddComponent<AudioManager>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            host.AddComponent<DebugPanel>();
#endif
            Debug.Log($"[GameServices] Đã khởi tạo. Save: {(databaseReady ? "bật" : "TẮT")}, " +
                      $"Level hiện tại: {Progress.CurrentLevel}, Gold: {Progress.Gold}.");
        }

        /// <summary>
        /// CHỈ DÙNG CHO TEST: thay Save bằng storage khác (ví dụ MemorySaveStorage) để test không ghi vào save thật.
        /// </summary>
        public static void UseSaveStorageForTests(ISaveStorage storage)
        {
            EnsureInitialized();
            Save = new SaveService(storage, Database, true);
        }

        /// <summary>Nạp GameDatabase từ Resources và kiểm tra dữ liệu. Trả về false nếu không dùng được.</summary>
        private static bool LoadDatabase()
        {
            Database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            if (Database == null)
            {
                Debug.LogError("[GameServices] Không tìm thấy Resources/GameDatabase.asset. " +
                               "Chạy menu Tools > Alchemy Tile Match > Create Game Database. Save sẽ không được ghi.");
                Database = ScriptableObject.CreateInstance<GameDatabase>();
                return false;
            }

            var errors = new List<string>();
            var warnings = new List<string>();
            bool valid = Database.Validate(errors, warnings);
            foreach (string error in errors) Debug.LogError("[GameDatabase] " + error);
            if (warnings.Count > 0)
                Debug.LogWarning($"[GameDatabase] {warnings.Count} cảnh báo:\n- " + string.Join("\n- ", warnings));
            if (!valid) Debug.LogError("[GameDatabase] Dữ liệu có lỗi, cần sửa trước khi chơi.");
            return true;
        }
    }
}
