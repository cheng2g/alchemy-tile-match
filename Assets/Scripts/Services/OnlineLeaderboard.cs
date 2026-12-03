using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Bảng xếp hạng online (Unity Gaming Services: Core + Authentication ẩn danh + Leaderboards).
    /// Chỉ khởi động khi cần (gửi điểm lúc thắng Level, mở màn Ranking). Lỗi mạng / chưa cấu hình chỉ ghi cảnh báo,
    /// game vẫn chạy và màn Ranking hiện người chơi ảo + dòng "You".
    /// Cần trên Unity Dashboard: bảng Leaderboards có mã RankingConfig.leaderboardId, Sort = Descending, Update = Keep best.
    /// </summary>
    public sealed class OnlineLeaderboard
    {
        /// <summary>Tắt mọi gọi mạng (test tự động bật cờ này qua GameServices.UseSaveStorageForTests).</summary>
        public static bool Enabled = true;

        private readonly string leaderboardId;
        private Task<bool> signInTask;

        public OnlineLeaderboard(string leaderboardId) => this.leaderboardId = leaderboardId;

        /// <summary>PlayerId của tài khoản ẩn danh (null nếu chưa đăng nhập).</summary>
        public string PlayerId { get; private set; }

        /// <summary>Lỗi gần nhất (null nếu lần gọi cuối thành công) để màn Ranking báo cho người chơi.</summary>
        public string LastError { get; private set; }

        /// <summary>Khởi tạo UGS và đăng nhập ẩn danh (chỉ chạy một lần; lần sau dùng lại kết quả nếu thành công).</summary>
        public Task<bool> EnsureSignedInAsync()
        {
            if (!Enabled) return Task.FromResult(false);
            if (signInTask == null || signInTask.IsFaulted || (signInTask.IsCompleted && !signInTask.Result))
                signInTask = SignInAsync();
            return signInTask;
        }

        private async Task<bool> SignInAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                PlayerId = AuthenticationService.Instance.PlayerId;
                LastError = null;
                Debug.Log($"[Ranking] Đã đăng nhập Unity Services (PlayerId {PlayerId}).");
                return true;
            }
            catch (Exception e)
            {
                LastError = "Không đăng nhập được máy chủ xếp hạng.";
                Debug.LogWarning($"[Ranking] Đăng nhập Unity Services thất bại: {e.Message}");
                return false;
            }
        }

        /// <summary>Gửi số Level đã thắng (bảng Keep best nên gửi lại số cũ không làm đổi mốc thời gian).</summary>
        public async Task<bool> SubmitAsync(int levelsWon)
        {
            if (levelsWon <= 0 || !await EnsureSignedInAsync()) return false;
            try
            {
                LeaderboardEntry entry = await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardId, levelsWon);
                LastError = null;
                Debug.Log($"[Ranking] Đã gửi điểm Lv {levelsWon}; hạng online {entry.Rank + 1}.");
                return true;
            }
            catch (Exception e)
            {
                LastError = "Không gửi được điểm lên máy chủ xếp hạng.";
                Debug.LogWarning($"[Ranking] Gửi điểm thất bại ({leaderboardId}): {e.Message}");
                return false;
            }
        }

        /// <summary>Lấy top người chơi thật. Trả về null nếu không lấy được (mất mạng, chưa tạo bảng...).</summary>
        public async Task<List<OnlineScore>> FetchTopAsync(int limit)
        {
            if (!await EnsureSignedInAsync()) return null;
            try
            {
                LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(leaderboardId,
                    new GetScoresOptions { Offset = 0, Limit = Mathf.Clamp(limit, 1, 100) });
                var scores = new List<OnlineScore>();
                if (page?.Results != null)
                    foreach (LeaderboardEntry entry in page.Results)
                    {
                        long updated = entry.UpdatedTime == default
                            ? 0
                            : new DateTimeOffset(DateTime.SpecifyKind(entry.UpdatedTime, DateTimeKind.Utc)).ToUnixTimeSeconds();
                        scores.Add(new OnlineScore(entry.PlayerId, entry.PlayerName, (int)Math.Round(entry.Score), updated));
                    }
                LastError = null;
                Debug.Log($"[Ranking] Đã tải {scores.Count} người chơi online.");
                return scores;
            }
            catch (Exception e)
            {
                LastError = "Không tải được bảng xếp hạng online.";
                Debug.LogWarning($"[Ranking] Tải bảng thất bại ({leaderboardId}): {e.Message}");
                return null;
            }
        }
    }
}
