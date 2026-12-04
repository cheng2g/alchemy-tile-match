using System;
using System.Collections.Generic;
using System.Globalization;

namespace AlchemyTileMatch
{
    /// <summary>Trạng thái một ngày trong màn Login Reward (Figma "Login Reward / Day 2 — Day 1 claimed").</summary>
    public enum LoginDayState
    {
        /// <summary>Chưa tới: thẻ xanh mặc định.</summary>
        Locked,
        /// <summary>Hôm nay nhận được: tiêu đề vàng + vầng sáng, nút CLAIM bật.</summary>
        Today,
        /// <summary>Đã nhận: thẻ mờ + dấu tích xanh.</summary>
        Claimed
    }

    /// <summary>
    /// Login Reward 7 ngày (người dùng chốt 02/12/2026): mỗi ngày dương lịch (theo giờ máy, đổi ngày lúc 0h) nhận 1 lần,
    /// bấm CLAIM nhận quà của ngày hiện tại. Bỏ lỡ ngày vẫn GIỮ chuỗi (hôm sau nhận tiếp ngày kế tiếp); nhận xong Day 7
    /// thì vòng sau quay lại Day 1. Trạng thái nằm trong PlayerProgress.Engagement (lưu ở save v3).
    /// </summary>
    public sealed class LoginRewardService
    {
        private readonly GameDatabase database;
        private readonly PlayerProgress progress;
        private readonly Func<DateTime> now;

        public LoginRewardService(GameDatabase database, PlayerProgress progress, Func<DateTime> now = null)
        {
            this.database = database ?? throw new ArgumentNullException(nameof(database));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            this.now = now ?? (() => DateTime.Now);
        }

        private EngagementData Data => progress.Engagement;
        private IReadOnlyList<LoginRewardDay> Days => database.Engagement.loginDays;

        /// <summary>Số ngày của một vòng (7).</summary>
        public int DayCount => Days.Count;

        /// <summary>Ngày hôm nay dạng "yyyy-MM-dd" (giờ máy).</summary>
        public string TodayKey => now().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Hôm nay đã nhận quà rồi.</summary>
        public bool ClaimedToday => Data.loginLastClaimDate == TodayKey;

        /// <summary>Hôm nay còn nhận được quà.</summary>
        public bool CanClaim => DayCount > 0 && !ClaimedToday;

        /// <summary>Số ngày đã nhận trong vòng đang hiển thị (0–7). Nhận xong Day 7 thì hiện đủ 7 cho tới ngày hôm sau.</summary>
        public int ClaimedInCycle
        {
            get
            {
                if (DayCount == 0) return 0;
                int inCycle = Data.loginClaimedTotal % DayCount;
                if (inCycle == 0 && Data.loginClaimedTotal > 0 && ClaimedToday) inCycle = DayCount;
                return inCycle;
            }
        }

        /// <summary>Ngày (1–7) sẽ nhận ở lần Claim kế tiếp (hiện cả khi hôm nay đã nhận: là ngày của hôm sau).</summary>
        public int NextDay => DayCount == 0 ? 0 : ClaimedInCycle % DayCount + 1;

        /// <summary>Trạng thái hiển thị của ngày day (1–7).</summary>
        public LoginDayState GetState(int day)
        {
            if (day <= ClaimedInCycle) return LoginDayState.Claimed;
            if (day == NextDay && CanClaim) return LoginDayState.Today;
            return LoginDayState.Locked;
        }

        /// <summary>Phần thưởng của ngày day (1–7).</summary>
        public IReadOnlyList<RewardItem> GetRewards(int day) =>
            day >= 1 && day <= DayCount && Days[day - 1]?.rewards != null ? Days[day - 1].rewards : new List<RewardItem>();

        /// <summary>
        /// Nhận quà của ngày hiện tại. Trả về false nếu hôm nay đã nhận hoặc không có dữ liệu.
        /// Thành công thì trao quà, ghi nhớ ngày nhận và phát sự kiện Changed của PlayerProgress.
        /// </summary>
        public bool TryClaim(out IReadOnlyList<RewardItem> rewards)
        {
            rewards = new List<RewardItem>();
            if (!CanClaim) return false;
            int day = NextDay;
            IReadOnlyList<RewardItem> given = GetRewards(day);
            if (given.Count == 0) return false;

            RewardGranter.GrantAll(progress, given);
            Data.loginClaimedTotal++;
            Data.loginLastClaimDate = TodayKey;
            progress.NotifyEngagementChanged();
            GameAnalytics.LoginRewardClaim(day);
            rewards = given;
            return true;
        }
    }
}
