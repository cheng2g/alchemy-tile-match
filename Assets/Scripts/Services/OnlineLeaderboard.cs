using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if ATM_FIREBASE_AUTH && ATM_FIREBASE_FIRESTORE
using Firebase.Auth;
using Firebase.Firestore;
#endif

namespace AlchemyTileMatch
{
    /// <summary>
    /// Bảng xếp hạng online trên Firebase (Authentication ẩn danh + Cloud Firestore).
    /// Mỗi người chơi là một document trong collection RankingConfig.leaderboardId, mã document = UID Firebase:
    /// { name: string, level: int (số Level đã thắng), reachedAt: thời điểm máy chủ lúc đạt level đó }.
    /// Chỉ ghi khi level tăng, nên reachedAt là mốc đạt Lv hiện tại (cùng Lv thì ai đạt trước đứng trên).
    /// Chỉ kết nối khi cần (thắng Level, mở màn Ranking). Lỗi mạng / chưa cài Firebase chỉ ghi cảnh báo, game vẫn chạy.
    /// Cấu hình phía Firebase Console (index, Security Rules): docs/RANKING.md.
    /// </summary>
    public sealed class OnlineLeaderboard
    {
        /// <summary>Tắt mọi gọi mạng (test tự động bật cờ này qua GameServices.UseSaveStorageForTests).</summary>
        public static bool Enabled = true;

        public const string FieldName = "name";
        public const string FieldLevel = "level";
        public const string FieldReachedAt = "reachedAt";

        /// <summary>Chờ máy chủ tối đa bấy nhiêu giây cho mỗi lần gọi (Firestore offline có thể chờ mãi).</summary>
        private const int TimeoutSeconds = 12;

        private readonly string collectionId;
        private Task<bool> signInTask;

        public OnlineLeaderboard(string collectionId) => this.collectionId = collectionId;

        /// <summary>Đã cài đủ gói Firebase Auth + Firestore chưa.</summary>
        public static bool SdkInstalled
        {
            get
            {
#if ATM_FIREBASE_AUTH && ATM_FIREBASE_FIRESTORE
                return true;
#else
                return false;
#endif
            }
        }

        /// <summary>UID Firebase của tài khoản ẩn danh (null nếu chưa đăng nhập).</summary>
        public string PlayerId { get; private set; }

        /// <summary>Lỗi gần nhất (null nếu lần gọi cuối thành công) để màn Ranking báo cho người chơi.</summary>
        public string LastError { get; private set; }

        /// <summary>Tên hiển thị tự sinh cho người chơi khác thấy (chưa có màn đổi tên trong Figma).</summary>
        public static string DefaultName(string playerId)
        {
            string tail = string.IsNullOrEmpty(playerId) ? "0000" : playerId.Substring(0, Math.Min(4, playerId.Length));
            return "Alchemist " + tail.ToUpperInvariant();
        }

        /// <summary>Khởi tạo Firebase và đăng nhập ẩn danh (chỉ chạy một lần; thất bại thì lần sau thử lại).</summary>
        public Task<bool> EnsureSignedInAsync()
        {
            if (!Enabled) return Task.FromResult(false);
            if (!SdkInstalled)
            {
                LastError = "Chưa cài Firebase (Auth + Firestore).";
                return Task.FromResult(false);
            }
            if (signInTask == null || signInTask.IsFaulted || (signInTask.IsCompleted && !signInTask.Result))
                signInTask = SignInAsync();
            return signInTask;
        }

#if ATM_FIREBASE_AUTH && ATM_FIREBASE_FIRESTORE
        private CollectionReference Collection => FirebaseFirestore.DefaultInstance.Collection(collectionId);

        private async Task<bool> SignInAsync()
        {
            if (!await FirebaseServices.EnsureInitializedAsync())
            {
                LastError = "Không khởi tạo được Firebase.";
                return false;
            }
            try
            {
                FirebaseAuth auth = FirebaseAuth.DefaultInstance;
                if (auth.CurrentUser == null) await WithTimeout(auth.SignInAnonymouslyAsync());
                PlayerId = auth.CurrentUser?.UserId;
                if (string.IsNullOrEmpty(PlayerId)) throw new InvalidOperationException("Không có UID sau khi đăng nhập.");
                LastError = null;
                Debug.Log($"[Ranking] Đã đăng nhập Firebase (UID {PlayerId}).");
                return true;
            }
            catch (Exception e)
            {
                LastError = "Không đăng nhập được máy chủ xếp hạng.";
                Debug.LogWarning($"[Ranking] Đăng nhập Firebase thất bại: {e.Message}");
                return false;
            }
        }

        /// <summary>Gửi số Level đã thắng. Chỉ ghi khi cao hơn điểm đang có, để giữ mốc thời gian đạt Lv cũ.</summary>
        public async Task<bool> SubmitAsync(int levelsWon)
        {
            if (levelsWon <= 0 || !await EnsureSignedInAsync()) return false;
            try
            {
                DocumentReference doc = Collection.Document(PlayerId);
                DocumentSnapshot snapshot = await WithTimeout(doc.GetSnapshotAsync());
                long current = 0;
                string name = null;
                if (snapshot.Exists)
                {
                    snapshot.TryGetValue(FieldLevel, out current);
                    snapshot.TryGetValue(FieldName, out name);
                }
                if (current >= levelsWon)
                {
                    LastError = null;
                    return true;
                }
                await WithTimeout(doc.SetAsync(new Dictionary<string, object>
                {
                    { FieldName, string.IsNullOrEmpty(name) ? DefaultName(PlayerId) : name },
                    { FieldLevel, (long)levelsWon },
                    { FieldReachedAt, FieldValue.ServerTimestamp }
                }));
                LastError = null;
                Debug.Log($"[Ranking] Đã gửi điểm Lv {levelsWon} (trước đó Lv {current}).");
                return true;
            }
            catch (Exception e)
            {
                LastError = "Không gửi được điểm lên máy chủ xếp hạng.";
                Debug.LogWarning($"[Ranking] Gửi điểm thất bại ({collectionId}): {e.Message}");
                return false;
            }
        }

        /// <summary>Lấy top người chơi thật (Lv giảm dần, cùng Lv ai đạt trước đứng trên). Null nếu không lấy được.</summary>
        public async Task<List<OnlineScore>> FetchTopAsync(int limit)
        {
            if (!await EnsureSignedInAsync()) return null;
            try
            {
                QuerySnapshot page = await WithTimeout(Collection
                    .OrderByDescending(FieldLevel)
                    .OrderBy(FieldReachedAt)
                    .Limit(Mathf.Clamp(limit, 1, 100))
                    .GetSnapshotAsync());
                var scores = new List<OnlineScore>();
                foreach (DocumentSnapshot entry in page.Documents)
                {
                    entry.TryGetValue(FieldLevel, out long level);
                    entry.TryGetValue(FieldName, out string name);
                    long reached = entry.TryGetValue(FieldReachedAt, out Timestamp time)
                        ? time.ToDateTimeOffset().ToUnixTimeSeconds()
                        : 0;
                    scores.Add(new OnlineScore(entry.Id, name, (int)level, reached));
                }
                LastError = null;
                Debug.Log($"[Ranking] Đã tải {scores.Count} người chơi online.");
                return scores;
            }
            catch (Exception e)
            {
                LastError = "Không tải được bảng xếp hạng online.";
                // Thiếu index ghép (level giảm dần + reachedAt tăng dần): lỗi có kèm link tạo index trên Console.
                Debug.LogWarning($"[Ranking] Tải bảng thất bại ({collectionId}): {e.Message}");
                return null;
            }
        }

        private static async Task<T> WithTimeout<T>(Task<T> task)
        {
            if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(TimeoutSeconds))) != task)
                throw new TimeoutException($"Máy chủ không trả lời sau {TimeoutSeconds} giây.");
            return await task;
        }

        private static async Task WithTimeout(Task task)
        {
            if (await Task.WhenAny(task, Task.Delay(TimeSpan.FromSeconds(TimeoutSeconds))) != task)
                throw new TimeoutException($"Máy chủ không trả lời sau {TimeoutSeconds} giây.");
            await task;
        }
#else
        private Task<bool> SignInAsync() => Task.FromResult(false);

        public Task<bool> SubmitAsync(int levelsWon) => EnsureSignedInAsync();

        public async Task<List<OnlineScore>> FetchTopAsync(int limit)
        {
            await EnsureSignedInAsync();
            return null;
        }
#endif
    }
}
