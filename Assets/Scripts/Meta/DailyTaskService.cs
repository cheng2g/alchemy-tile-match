using System;
using System.Collections.Generic;
using System.Globalization;

namespace AlchemyTileMatch
{
    /// <summary>Một nhiệm vụ kèm tiến độ hiện tại để màn Daily Tasks hiển thị.</summary>
    public readonly struct DailyTaskView
    {
        public readonly DailyTaskDefinition Definition;
        public readonly int Progress;
        public readonly bool Claimed;

        public DailyTaskView(DailyTaskDefinition definition, int progress, bool claimed)
        {
            Definition = definition;
            Progress = progress;
            Claimed = claimed;
        }

        public int Target => Definition.target;
        /// <summary>Đã đủ tiến độ (nhận thưởng được nếu chưa nhận).</summary>
        public bool Completed => Progress >= Definition.target;
        public bool CanClaim => Completed && !Claimed;
    }

    /// <summary>Trạng thái tab ngày (1–7) của màn Daily Tasks (Figma: 1 2✓ 3✓ 4 DAY5 6🔒 7🔒).</summary>
    public enum TaskDayState
    {
        /// <summary>Ngày chưa tới: khóa, không mở xem được.</summary>
        Locked,
        /// <summary>Ngày hôm nay: nhiệm vụ đang đếm tiến độ.</summary>
        Current,
        /// <summary>Ngày đã qua, còn nhiệm vụ chưa nhận thưởng.</summary>
        PastOpen,
        /// <summary>Ngày đã qua, đã nhận hết thưởng (dấu tích).</summary>
        PastDone
    }

    /// <summary>
    /// Daily Tasks theo tuần 7 ngày (người dùng chốt 02/12/2026): mỗi ngày một bộ nhiệm vụ riêng, tiến độ chỉ cộng cho bộ
    /// của HÔM NAY; làm xong nhấn nhận thưởng (Hoa + vật phẩm); Hoa cộng dồn cả tuần để mở các mốc thưởng; hết 7 ngày
    /// thì sang tuần mới (reset Hoa, tiến độ, mốc). Ngày tính theo giờ máy, đổi ngày lúc 0h.
    /// Ngày đã qua vẫn nhận được thưởng của nhiệm vụ đã xong tới hết tuần. Trạng thái nằm trong PlayerProgress.Engagement.
    /// </summary>
    public sealed class DailyTaskService
    {
        public const int DaysPerWeek = 7;

        private readonly GameDatabase database;
        private readonly PlayerProgress progress;
        private readonly Func<DateTime> now;

        public DailyTaskService(GameDatabase database, PlayerProgress progress, Func<DateTime> now = null)
        {
            this.database = database ?? throw new ArgumentNullException(nameof(database));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            this.now = now ?? (() => DateTime.Now);
        }

        private EngagementData Data => progress.Engagement;
        private EngagementConfig Config => database.Engagement;

        private static string Key(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static bool TryParse(string text, out DateTime date) =>
            DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        /// <summary>
        /// Bắt đầu tuần mới nếu chưa có tuần hoặc tuần đã hết (hoặc đồng hồ máy bị chỉnh lùi): reset Hoa, tiến độ nhiệm vụ, mốc đã nhận.
        /// Gọi trước mọi thao tác đọc/ghi để ngày luôn đúng.
        /// </summary>
        public void EnsureWeek()
        {
            DateTime today = now().Date;
            if (TryParse(Data.dailyWeekStartDate, out DateTime start))
            {
                int dayIndex = (today - start.Date).Days;
                if (dayIndex >= 0 && dayIndex < DaysPerWeek) return;
            }
            Data.dailyWeekStartDate = Key(today);
            Data.dailyFlowers = 0;
            Data.dailyTasks.Clear();
            Data.claimedMilestones.Clear();
            progress.NotifyEngagementChanged();
        }

        /// <summary>Ngày hiện tại của tuần (1–7).</summary>
        public int CurrentDay
        {
            get
            {
                EnsureWeek();
                TryParse(Data.dailyWeekStartDate, out DateTime start);
                return (now().Date - start.Date).Days + 1;
            }
        }

        /// <summary>Thời gian còn lại tới hết tuần (0h ngày kế tiếp sau ngày 7), hiển thị dạng "2d 14h".</summary>
        public TimeSpan TimeLeftInWeek
        {
            get
            {
                EnsureWeek();
                TryParse(Data.dailyWeekStartDate, out DateTime start);
                TimeSpan left = start.Date.AddDays(DaysPerWeek) - now();
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        /// <summary>Điểm Hoa tích lũy trong tuần.</summary>
        public int Flowers
        {
            get { EnsureWeek(); return Data.dailyFlowers; }
        }

        // ---------- Nhiệm vụ ----------

        private IReadOnlyList<DailyTaskDefinition> Definitions(int day) =>
            day >= 1 && day <= Config.taskDays.Count && Config.taskDays[day - 1]?.tasks != null
                ? Config.taskDays[day - 1].tasks
                : new List<DailyTaskDefinition>();

        private DailyTaskProgress FindProgress(int day, string taskId) =>
            Data.dailyTasks.Find(t => t.day == day && t.taskId == taskId);

        /// <summary>Danh sách nhiệm vụ của một ngày kèm tiến độ và trạng thái đã nhận.</summary>
        public List<DailyTaskView> GetTasks(int day)
        {
            EnsureWeek();
            var views = new List<DailyTaskView>();
            foreach (DailyTaskDefinition definition in Definitions(day))
            {
                DailyTaskProgress saved = FindProgress(day, definition.id);
                int value = saved != null ? Math.Min(saved.progress, definition.target) : 0;
                views.Add(new DailyTaskView(definition, value, saved != null && saved.claimed));
            }
            return views;
        }

        /// <summary>Trạng thái tab của ngày day (1–7).</summary>
        public TaskDayState GetDayState(int day)
        {
            int current = CurrentDay;
            if (day > current) return TaskDayState.Locked;
            if (day == current) return TaskDayState.Current;
            List<DailyTaskView> tasks = GetTasks(day);
            return tasks.Count > 0 && tasks.TrueForAll(t => t.Claimed) ? TaskDayState.PastDone : TaskDayState.PastOpen;
        }

        /// <summary>
        /// Báo một sự kiện gameplay: cộng tiến độ cho các nhiệm vụ loại type của HÔM NAY (tối đa tới mục tiêu).
        /// Trả về true nếu có tiến độ thay đổi.
        /// </summary>
        public bool Report(DailyTaskType type, int amount = 1)
        {
            if (amount <= 0) return false;
            int day = CurrentDay;
            bool changed = false;
            foreach (DailyTaskDefinition definition in Definitions(day))
            {
                if (definition.type != type) continue;
                DailyTaskProgress saved = FindProgress(day, definition.id);
                if (saved == null)
                {
                    saved = new DailyTaskProgress { day = day, taskId = definition.id };
                    Data.dailyTasks.Add(saved);
                }
                if (saved.progress >= definition.target) continue;
                saved.progress = Math.Min(definition.target, saved.progress + amount);
                changed = true;
            }
            if (changed) progress.NotifyEngagementChanged();
            return changed;
        }

        /// <summary>
        /// Nhận thưởng một nhiệm vụ đã xong (chỉ ngày hôm nay hoặc đã qua; mỗi nhiệm vụ nhận 1 lần).
        /// Trả về false nếu chưa xong, đã nhận, hoặc ngày chưa tới.
        /// </summary>
        public bool TryClaimTask(int day, string taskId, out IReadOnlyList<RewardItem> rewards)
        {
            rewards = new List<RewardItem>();
            if (day < 1 || day > CurrentDay) return false;
            DailyTaskDefinition definition = null;
            foreach (DailyTaskDefinition candidate in Definitions(day))
                if (candidate.id == taskId) { definition = candidate; break; }
            if (definition == null) return false;
            DailyTaskProgress saved = FindProgress(day, taskId);
            if (saved == null || saved.claimed || saved.progress < definition.target) return false;

            saved.claimed = true;
            RewardGranter.GrantAll(progress, definition.rewards);
            progress.NotifyEngagementChanged();
            rewards = definition.rewards;
            return true;
        }

        // ---------- Mốc Hoa ----------

        public IReadOnlyList<FlowerMilestone> Milestones => Config.milestones;

        /// <summary>Đã đủ Hoa cho mốc index.</summary>
        public bool IsMilestoneReached(int index) => index >= 0 && index < Milestones.Count && Flowers >= Milestones[index].flowers;

        public bool IsMilestoneClaimed(int index) { EnsureWeek(); return Data.claimedMilestones.Contains(index); }

        /// <summary>Nhận thưởng mốc index khi đã đủ Hoa; mỗi mốc nhận 1 lần.</summary>
        public bool TryClaimMilestone(int index, out RewardItem reward)
        {
            reward = null;
            if (!IsMilestoneReached(index) || IsMilestoneClaimed(index)) return false;
            reward = Milestones[index].reward;
            Data.claimedMilestones.Add(index);
            RewardGranter.Grant(progress, reward);
            progress.NotifyEngagementChanged();
            return true;
        }

        /// <summary>Có thứ gì đang chờ nhận (nhiệm vụ xong chưa nhận hoặc mốc đủ Hoa chưa nhận), dùng cho chấm đỏ.</summary>
        public bool HasUnclaimed()
        {
            int current = CurrentDay;
            for (int day = 1; day <= current; day++)
                if (GetTasks(day).Exists(t => t.CanClaim)) return true;
            for (int i = 0; i < Milestones.Count; i++)
                if (IsMilestoneReached(i) && !IsMilestoneClaimed(i)) return true;
            return false;
        }
    }
}
