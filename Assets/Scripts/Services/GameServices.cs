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

        /// <summary>Login Reward 7 ngày (dùng cùng Save.Progress).</summary>
        public static LoginRewardService LoginReward { get; private set; }
        /// <summary>Daily Tasks theo tuần 7 ngày (dùng cùng Save.Progress).</summary>
        public static DailyTaskService DailyTasks { get; private set; }
        /// <summary>Bảng Ranking (người ảo + người thật), logic thuần.</summary>
        public static RankingService Ranking { get; private set; }
        /// <summary>Bảng xếp hạng online (Firebase Auth + Firestore); chỉ kết nối khi được gọi.</summary>
        public static OnlineLeaderboard Online { get; private set; }

        private static System.Func<System.DateTime> clock;

        /// <summary>Tạo lại hai dịch vụ gắn với Save/Progress hiện tại (gọi mỗi khi Save được thay).</summary>
        private static void BuildEngagementServices()
        {
            LoginReward = new LoginRewardService(Database, Progress, clock);
            DailyTasks = new DailyTaskService(Database, Progress, clock);
            Ranking = new RankingService(Database, Progress, clock);
            if (Online == null && Database != null) Online = new OnlineLeaderboard(Database.Ranking.leaderboardId);
        }

        /// <summary>Gửi số Level đã thắng lên bảng online (không chờ; lỗi chỉ ghi cảnh báo).</summary>
        public static void SubmitRankingScore()
        {
            if (Online == null || Progress == null || Progress.HighestCompletedLevel <= 0) return;
            _ = Online.SubmitAsync(Progress.HighestCompletedLevel);
        }

        /// <summary>CHỈ DÙNG CHO TEST: đặt đồng hồ giả (ngày hôm nay) cho Login Reward và Daily Tasks.</summary>
        public static void UseClockForTests(System.Func<System.DateTime> now)
        {
            EnsureInitialized();
            clock = now;
            BuildEngagementServices();
        }

        /// <summary>Xóa trạng thái tĩnh khi vào Play Mode (cần khi tắt Domain Reload).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsInitialized = false;
            Database = null;
            Save = null;
            Scenes = null;
            Audio = null;
            LoginReward = null;
            DailyTasks = null;
            Ranking = null;
            Online = null;
            clock = null;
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
            BuildEngagementServices();
            Scenes = new SceneLoader();
            _ = FirebaseServices.EnsureInitializedAsync(); // Analytics + Crashlytics; chưa cài Firebase thì bỏ qua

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
            OnlineLeaderboard.Enabled = false; // test tự động không gọi mạng
            FirebaseServices.Enabled = false; // không gửi Analytics từ test
            Save = new SaveService(storage, Database, true);
            BuildEngagementServices();
        }

#if UNITY_EDITOR
        /// <summary>CHỈ DÙNG CHO CÔNG CỤ CHỤP ẢNH TRONG EDITOR (Edit Mode): dựng dịch vụ với save trong bộ nhớ, không tạo GameObject.</summary>
        public static void InitializeForEditorSnapshot()
        {
            IsInitialized = true;
            LoadDatabase();
            Save = new SaveService(new MemorySaveStorage(), Database, true);
            BuildEngagementServices();
        }
#endif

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
