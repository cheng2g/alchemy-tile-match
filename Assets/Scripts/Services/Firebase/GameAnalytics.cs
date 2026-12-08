using System;
using System.Collections.Generic;
using UnityEngine;
#if ATM_FIREBASE_ANALYTICS
using Firebase.Analytics;
#endif

namespace AlchemyTileMatch
{
    /// <summary>
    /// Ghi sự kiện Firebase Analytics. Mọi tên sự kiện / tham số nằm ở đây để dễ đối chiếu với Firebase Console.
    /// Sự kiện phát ra trước khi Firebase sẵn sàng được giữ lại (tối đa MaxPending) rồi gửi khi sẵn sàng.
    /// Chưa cài gói Analytics hoặc FirebaseServices.Enabled = false thì không làm gì.
    /// </summary>
    public static class GameAnalytics
    {
        private const int MaxPending = 100;

        private readonly struct PendingEvent
        {
            public readonly string Name;
            public readonly (string key, object value)[] Parameters;
            public PendingEvent(string name, (string, object)[] parameters) { Name = name; Parameters = parameters; }
        }

        private static readonly Queue<PendingEvent> pending = new Queue<PendingEvent>();
#pragma warning disable CS0414 // chỉ đọc khi đã cài Firebase Analytics
        private static bool waitingForReady;
#pragma warning restore CS0414

        // ---------- Level ----------

        /// <summary>Vào Level (cả Chơi lại).</summary>
        public static void LevelStart(int level)
        {
            FirebaseServices.SetCrashKey("level", level.ToString());
            Log("level_start", ("level", level));
        }

        /// <summary>Kết thúc Level: result = "win", "fail" hoặc "quit" (rời giữa chừng).</summary>
        public static void LevelEnd(int level, string result) => Log("level_end", ("level", level), ("result", result));

        // ---------- Booster / Life ----------

        public static void BoosterUse(string boosterId, int level) =>
            Log("booster_use", ("booster_id", boosterId), ("level", level));

        public static void BoosterBuy(string boosterId, int gold) =>
            Log("booster_buy", ("booster_id", boosterId), ("gold", gold));

        public static void LifeRefill(int gold) => Log("life_refill", ("gold", gold));

        /// <summary>Mua "Chơi tiếp" sau khi Tray đầy (level_end "fail" đã ghi trước đó).</summary>
        public static void PlayOn(int level, int gold) => Log("play_on", ("level", level), ("gold", gold));

        // ---------- Workshop ----------

        public static void PotionBrew(string potionId, bool isNew) =>
            Log("potion_brew", ("potion_id", potionId), ("is_new", isNew ? 1 : 0));

        public static void PotionSell(string potionId, int quantity, int gold) =>
            Log("potion_sell", ("potion_id", potionId), ("quantity", quantity), ("gold", gold));

        // ---------- Điểm danh / Nhiệm vụ ----------

        public static void LoginRewardClaim(int day) => Log("login_reward_claim", ("day", day));

        public static void DailyQuestClaim(int day, string taskId) =>
            Log("daily_quest_claim", ("day", day), ("task_id", taskId));

        public static void DailyMilestoneClaim(int index) => Log("daily_milestone_claim", ("milestone", index + 1));

        // ---------- Gửi ----------

        private static void Log(string name, params (string key, object value)[] parameters)
        {
#if ATM_FIREBASE_ANALYTICS
            if (!FirebaseServices.Enabled) return;
            if (FirebaseServices.IsReady)
            {
                Send(name, parameters);
                return;
            }
            if (pending.Count < MaxPending) pending.Enqueue(new PendingEvent(name, parameters));
            if (!waitingForReady)
            {
                waitingForReady = true;
                FirebaseServices.Ready += Flush;
            }
#endif
        }

        private static void Flush()
        {
            FirebaseServices.Ready -= Flush;
            waitingForReady = false;
            while (pending.Count > 0)
            {
                PendingEvent item = pending.Dequeue();
                Send(item.Name, item.Parameters);
            }
        }

        private static void Send(string name, (string key, object value)[] parameters)
        {
#if ATM_FIREBASE_ANALYTICS
            try
            {
                var list = new Parameter[parameters.Length];
                for (int i = 0; i < parameters.Length; i++)
                {
                    (string key, object value) = parameters[i];
                    list[i] = value switch
                    {
                        int number => new Parameter(key, (long)number),
                        long number => new Parameter(key, number),
                        double number => new Parameter(key, number),
                        _ => new Parameter(key, value?.ToString() ?? "")
                    };
                }
                FirebaseAnalytics.LogEvent(name, list);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"[Analytics] {name} {Describe(parameters)}");
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Analytics] Không gửi được sự kiện {name}: {e.Message}");
            }
#endif
        }

        private static string Describe((string key, object value)[] parameters)
        {
            var parts = new List<string>(parameters.Length);
            foreach ((string key, object value) in parameters) parts.Add($"{key}={value}");
            return string.Join(", ", parts);
        }
    }
}
