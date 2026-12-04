using System;
using System.Threading.Tasks;
using UnityEngine;
#if ATM_FIREBASE_APP
using Firebase;
#endif
#if ATM_FIREBASE_CRASHLYTICS
using Firebase.Crashlytics;
#endif

namespace AlchemyTileMatch
{
    /// <summary>
    /// Khởi tạo Firebase một lần cho cả game (Ranking, Analytics, Crashlytics dùng chung).
    /// Code Firebase chỉ được biên dịch khi đã cài gói Firebase qua Package Manager: các cờ ATM_FIREBASE_* do
    /// AlchemyTileMatch.asmdef (Version Defines) tự bật theo gói đã cài. Chưa cài thì mọi hàm là no-op, game vẫn chạy.
    /// </summary>
    public static class FirebaseServices
    {
        /// <summary>Tắt mọi gọi Firebase (test tự động bật cờ này qua GameServices.UseSaveStorageForTests).</summary>
        public static bool Enabled = true;

        /// <summary>Firebase đã khởi tạo xong và dùng được.</summary>
        public static bool IsReady { get; private set; }

        /// <summary>Gọi một lần (trên main thread) khi Firebase vừa sẵn sàng.</summary>
#pragma warning disable CS0067 // chỉ phát khi đã cài Firebase
        public static event Action Ready;
#pragma warning restore CS0067

        /// <summary>Đã cài gói Firebase App (core) chưa.</summary>
        public static bool SdkInstalled
        {
            get
            {
#if ATM_FIREBASE_APP
                return true;
#else
                return false;
#endif
            }
        }

        private static Task<bool> initTask;

        /// <summary>Khởi tạo Firebase (chỉ chạy một lần; thất bại thì lần gọi sau thử lại).</summary>
        public static Task<bool> EnsureInitializedAsync()
        {
            if (!Enabled || !SdkInstalled) return Task.FromResult(false);
            if (initTask == null || initTask.IsFaulted || (initTask.IsCompleted && !initTask.Result))
                initTask = InitializeAsync();
            return initTask;
        }

        private static async Task<bool> InitializeAsync()
        {
#if ATM_FIREBASE_APP
            try
            {
                DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
                if (status != DependencyStatus.Available)
                {
                    Debug.LogWarning($"[Firebase] Thiếu thư viện phụ thuộc ({status}); Ranking/Analytics/Crashlytics tạm tắt.");
                    return false;
                }
                _ = FirebaseApp.DefaultInstance;
#if ATM_FIREBASE_CRASHLYTICS
                // Lỗi C# không bắt được cũng tính là crash để hiện rõ trên Crashlytics.
                Crashlytics.ReportUncaughtExceptionsAsFatal = true;
#endif
                IsReady = true;
                Debug.Log("[Firebase] Đã khởi tạo.");
                Ready?.Invoke();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Firebase] Khởi tạo thất bại (thường do thiếu google-services.json): {e.Message}");
                return false;
            }
#else
            await Task.CompletedTask;
            return false;
#endif
        }

        /// <summary>Ghi khóa ngữ cảnh cho báo cáo Crashlytics (ví dụ Level đang chơi). Chưa sẵn sàng thì bỏ qua.</summary>
        public static void SetCrashKey(string key, string value)
        {
#if ATM_FIREBASE_CRASHLYTICS
            if (!Enabled || !IsReady) return;
            try { Crashlytics.SetCustomKey(key, value ?? ""); }
            catch (Exception e) { Debug.LogWarning($"[Firebase] Không ghi được khóa Crashlytics {key}: {e.Message}"); }
#endif
        }
    }
}
