using System;
using System.Collections.Generic;
using System.Globalization;

namespace AlchemyTileMatch
{
    /// <summary>Một nhiệm vụ kèm tiến độ hiện tại để màn Daily Quest hiển thị.</summary>
    public readonly struct DailyTaskView
    {
        /// <summary>Nhiệm vụ đang áp dụng (đã thay bằng "Ghép 15 Tile" nếu loại gốc chưa làm được).</summary>
        public readonly DailyTaskDefinition Definition;
        public readonly int Progress;
        public readonly bool Claimed;
        /// <summary>Phần thưởng thực nhận (Booster chưa mở khóa đã quy ra Gold).</summary>
        public readonly IReadOnlyList<RewardItem> Rewards;

        public DailyTaskView(DailyTaskDefinition definition, int progress, bool claimed, IReadOnlyList<RewardItem> rewards)
        {
            Definition = definition;
            Progress = progress;
            Claimed = claimed;
            Rewards = rewards;
        }

        public int Target => Definition.target;
        /// <summary>Đã đủ tiến độ (nhận thưởng được nếu chưa nhận).</summary>
        public bool Completed => Progress >= Definition.target;
        public bool CanClaim => Completed && !Claimed;
    }

    /// <summary>Trạng thái tab ngày (1–7) của màn Daily Quest.</summary>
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
    /// Daily Quest theo docs/DAILY_QUEST.md (người dùng duyệt 03/12/2026). Đây là "DailyQuestManager" của spec: dùng lại
    /// GameServices (sống suốt game, không bị hủy khi đổi scene) và file save có sẵn, không tạo hệ thống thứ hai.
    /// Luật chính:
    /// - Sự kiện 7 ngày bắt đầu lần đầu mở popup (StartIfNeeded). Ngày hiện tại = số ngày lịch (giờ máy, 0h) kể từ ngày bắt đầu + 1, tối đa 7.
    /// - Tiến độ (Report) chỉ cộng cho ngày hiện tại; ngày đã qua không làm thêm, nhưng nhiệm vụ đã xong vẫn nhận được.
    /// - Nhận nhiệm vụ = cộng Điểm (Hoa) + thưởng. Điểm dồn lại để mở 5 mốc.
    /// - Hết Ngày 7: sự kiện dừng, không lặp lại; thưởng chưa nhận vẫn nhận được.
    /// - Thưởng Booster chưa mở khóa quy ra Gold theo giá 1 lượt (giá mua ÷ số lượt mỗi lần mua).
    /// - Nhiệm vụ Dùng Booster (chưa mở Booster nào) hoặc Chế/Bán Potion (chưa mở Workshop) đổi thành Ghép 15 Tile,
    ///   chốt lúc ngày đó mở, giữ nguyên điểm và thưởng.
    /// </summary>
    public sealed class DailyTaskService
    {
        public const int DaysPerWeek = 7;
        /// <summary>Tăng khi đổi bộ nhiệm vụ để xóa tiến độ cũ không còn khớp. 2 = bộ 7 ngày theo DAILY_QUEST.md.</summary>
        public const int EventVersion = 2;

        private readonly GameDatabase database;
        private readonly PlayerProgress progress;
        private readonly Func<DateTime> now;

        public DailyTaskService(GameDatabase database, PlayerProgress progress, Func<DateTime> now = null)
        {
            this.database = database ?? throw new ArgumentNullException(nameof(database));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            this.now = now ?? (() => DateTime.Now);
        }

        private EngagementData Data
        {
            get
            {
                EngagementData data = progress.Engagement;
                if (data.dailyEventVersion != EventVersion) ResetEvent(data);
                return data;
            }
        }

        private EngagementConfig Config => database.Engagement;

        private static string Key(DateTime date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static bool TryParse(string text, out DateTime date) =>
            DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        /// <summary>Xóa toàn bộ dữ liệu Daily Quest (dùng khi đổi phiên bản bộ nhiệm vụ). Sự kiện sẽ bắt đầu lại ở lần mở popup kế tiếp.</summary>
        private void ResetEvent(EngagementData data)
        {
            data.dailyEventVersion = EventVersion;
            data.dailyWeekStartDate = "";
            data.dailyFlowers = 0;
            data.dailyTasks.Clear();
            data.claimedMilestones.Clear();
            data.dailyResolvedDays.Clear();
            data.dailySubstitutedTasks.Clear();
            progress.NotifyEngagementChanged();
        }

        // ---------- Ngày của sự kiện ----------

        /// <summary>Sự kiện đã bắt đầu (đã mở popup lần đầu).</summary>
        public bool IsStarted => TryParse(Data.dailyWeekStartDate, out _);

        /// <summary>Bắt đầu sự kiện nếu chưa bắt đầu: ngày bắt đầu = hôm nay. Gọi khi mở popup Daily Quest.</summary>
        public void StartIfNeeded()
        {
            if (IsStarted) return;
            Data.dailyWeekStartDate = Key(now().Date);
            progress.NotifyEngagementChanged();
            ResolveCurrentDay();
        }

        /// <summary>Số ngày đã trôi qua từ ngày bắt đầu (0 = ngày đầu). Chưa bắt đầu hoặc đồng hồ máy bị chỉnh lùi thì 0.</summary>
        private int DaysSinceStart
        {
            get
            {
                if (!TryParse(Data.dailyWeekStartDate, out DateTime start)) return 0;
                return Math.Max(0, (now().Date - start.Date).Days);
            }
        }

        /// <summary>Hết Ngày 7: sự kiện dừng, không cộng tiến độ nữa (không lặp lại).</summary>
        public bool IsEventOver => IsStarted && DaysSinceStart >= DaysPerWeek;

        /// <summary>Ngày hiện tại của sự kiện (1–7). Chưa bắt đầu thì là 1; sau Ngày 7 giữ ở 7.</summary>
        public int CurrentDay => Math.Min(DaysPerWeek, DaysSinceStart + 1);

        /// <summary>Thời gian còn lại đến hết Ngày 7 (7 × 24h từ 0h ngày bắt đầu). Chưa bắt đầu thì tính như bắt đầu hôm nay.</summary>
        public TimeSpan TimeLeftInWeek
        {
            get
            {
                DateTime start = TryParse(Data.dailyWeekStartDate, out DateTime saved) ? saved.Date : now().Date;
                TimeSpan left = start.AddDays(DaysPerWeek) - now();
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        /// <summary>Tổng Điểm nhiệm vụ (Hoa) đã nhận.</summary>
        public int Flowers => Data.dailyFlowers;

        /// <summary>
        /// Chỉ dùng để test (nút debug trong Editor/development build): lùi ngày bắt đầu 1 ngày để sang ngày kế tiếp.
        /// </summary>
        public void DebugAdvanceDay()
        {
            StartIfNeeded();
            TryParse(Data.dailyWeekStartDate, out DateTime start);
            Data.dailyWeekStartDate = Key(start.AddDays(-1));
            progress.NotifyEngagementChanged();
            ResolveCurrentDay();
        }

        // ---------- Nhiệm vụ ----------

        private IReadOnlyList<DailyTaskDefinition> Definitions(int day) =>
            day >= 1 && day <= Config.taskDays.Count && Config.taskDays[day - 1]?.tasks != null
                ? Config.taskDays[day - 1].tasks
                : new List<DailyTaskDefinition>();

        private DailyTaskProgress FindProgress(int day, string taskId) =>
            Data.dailyTasks.Find(t => t.day == day && t.taskId == taskId);

        private static string SubstituteKey(int day, string taskId) => day + ":" + taskId;

        /// <summary>Đã mở khóa ít nhất một Booster (Booster đầu tiên mở ở Level 6).</summary>
        private bool AnyBoosterUnlocked()
        {
            foreach (BoosterDefinition booster in database.Boosters)
                if (booster != null && progress.HasReachedLevel(booster.unlockLevel)) return true;
            return false;
        }

        private bool IsWorkshopUnlocked => progress.HighestCompletedLevel >= database.WorkshopUnlockLevel;

        /// <summary>Loại nhiệm vụ này hiện chưa làm được (cần đổi sang nhiệm vụ thay thế)?</summary>
        private bool NeedsSubstitute(DailyTaskType type)
        {
            switch (type)
            {
                case DailyTaskType.UseBooster: return !AnyBoosterUnlocked();
                case DailyTaskType.CraftPotion:
                case DailyTaskType.SellPotion: return !IsWorkshopUnlocked;
                default: return false;
            }
        }

        /// <summary>
        /// Chốt việc thay nhiệm vụ cho ngày hiện tại (một lần, lúc ngày đó mở), để nhiệm vụ không đổi loại giữa chừng
        /// khi người chơi mở khóa Booster/Workshop trong ngày.
        /// </summary>
        private void ResolveCurrentDay()
        {
            if (!IsStarted || IsEventOver) return;
            int day = CurrentDay;
            if (Data.dailyResolvedDays.Contains(day)) return;
            Data.dailyResolvedDays.Add(day);
            foreach (DailyTaskDefinition definition in Definitions(day))
                if (NeedsSubstitute(definition.type))
                    Data.dailySubstitutedTasks.Add(SubstituteKey(day, definition.id));
            progress.NotifyEngagementChanged();
        }

        /// <summary>
        /// Nhiệm vụ áp dụng thực tế. Ngày đã chốt: theo danh sách đã lưu. Ngày chưa chốt (chưa tới, hoặc bị bỏ lỡ): tính theo
        /// trạng thái mở khóa hiện tại. Bản thay thế giữ nguyên id, điểm và thưởng; chỉ đổi loại và mục tiêu.
        /// </summary>
        private DailyTaskDefinition Effective(int day, DailyTaskDefinition definition)
        {
            bool substitute = Data.dailyResolvedDays.Contains(day)
                ? Data.dailySubstitutedTasks.Contains(SubstituteKey(day, definition.id))
                : NeedsSubstitute(definition.type);
            if (!substitute) return definition;
            return new DailyTaskDefinition
            {
                id = definition.id,
                type = Config.fallbackTaskType,
                target = Math.Max(1, Config.fallbackTaskTarget),
                rewards = definition.rewards
            };
        }

        /// <summary>Danh sách nhiệm vụ của một ngày kèm tiến độ, trạng thái đã nhận và thưởng thực nhận.</summary>
        public List<DailyTaskView> GetTasks(int day)
        {
            ResolveCurrentDay();
            var views = new List<DailyTaskView>();
            foreach (DailyTaskDefinition original in Definitions(day))
            {
                DailyTaskDefinition definition = Effective(day, original);
                DailyTaskProgress saved = FindProgress(day, definition.id);
                int value = saved != null ? Math.Min(saved.progress, definition.target) : 0;
                views.Add(new DailyTaskView(definition, value, saved != null && saved.claimed, ResolveRewards(definition.rewards)));
            }
            return views;
        }

        /// <summary>Trạng thái tab của ngày day (1–7).</summary>
        public TaskDayState GetDayState(int day)
        {
            // Hết sự kiện thì mọi ngày đều là "đã qua".
            int current = IsEventOver ? DaysPerWeek + 1 : CurrentDay;
            if (day > current) return TaskDayState.Locked;
            if (day == current) return TaskDayState.Current;
            List<DailyTaskView> tasks = GetTasks(day);
            return tasks.Count > 0 && tasks.TrueForAll(t => t.Claimed) ? TaskDayState.PastDone : TaskDayState.PastOpen;
        }

        /// <summary>
        /// Báo một sự kiện gameplay: cộng tiến độ cho các nhiệm vụ loại type của HÔM NAY (tối đa tới mục tiêu).
        /// Không tính khi sự kiện chưa bắt đầu hoặc đã hết Ngày 7. Trả về true nếu có tiến độ thay đổi.
        /// </summary>
        public bool Report(DailyTaskType type, int amount = 1)
        {
            if (amount <= 0 || !IsStarted || IsEventOver) return false;
            ResolveCurrentDay();
            int day = CurrentDay;
            bool changed = false;
            foreach (DailyTaskDefinition original in Definitions(day))
            {
                DailyTaskDefinition definition = Effective(day, original);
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
        /// Nhận thưởng một nhiệm vụ đã xong (ngày hôm nay hoặc đã qua; mỗi nhiệm vụ nhận 1 lần): cộng Điểm và phần thưởng.
        /// Trả về false nếu chưa xong, đã nhận, hoặc ngày chưa tới. (Spec: ClaimQuest.)
        /// </summary>
        public bool TryClaimTask(int day, string taskId, out IReadOnlyList<RewardItem> rewards)
        {
            rewards = new List<RewardItem>();
            if (!IsStarted || day < 1 || day > CurrentDay) return false;
            DailyTaskView? task = null;
            foreach (DailyTaskView candidate in GetTasks(day))
                if (candidate.Definition.id == taskId) { task = candidate; break; }
            if (task == null || !task.Value.CanClaim) return false;

            FindProgress(day, taskId).claimed = true;
            RewardGranter.GrantAll(progress, task.Value.Rewards);
            progress.NotifyEngagementChanged();
            GameAnalytics.DailyQuestClaim(day, taskId);
            rewards = task.Value.Rewards;
            return true;
        }

        // ---------- Thưởng ----------

        /// <summary>
        /// Đổi phần thưởng Booster chưa mở khóa ra Gold theo giá 1 lượt (giá mua ÷ số lượt mỗi lần mua: Undo 20, Shuffle 40,
        /// Reserve 100, Magic Match 80, Extra Slot 150). Các phần thưởng khác giữ nguyên.
        /// </summary>
        public RewardItem ResolveReward(RewardItem reward)
        {
            if (reward == null || reward.kind != RewardKind.Booster) return reward;
            BoosterDefinition booster = database.GetBooster(reward.boosterId);
            if (booster == null || progress.HasReachedLevel(booster.unlockLevel)) return reward;
            int goldPerUse = booster.price / Math.Max(1, booster.amountPerPurchase);
            return new RewardItem(RewardKind.Gold, goldPerUse * reward.amount);
        }

        private List<RewardItem> ResolveRewards(IReadOnlyList<RewardItem> rewards)
        {
            var resolved = new List<RewardItem>();
            if (rewards != null)
                foreach (RewardItem reward in rewards) resolved.Add(ResolveReward(reward));
            return resolved;
        }

        // ---------- Mốc điểm ----------

        public IReadOnlyList<FlowerMilestone> Milestones => Config.milestones;

        /// <summary>Phần thưởng thực nhận của mốc index (Booster chưa mở khóa đã quy ra Gold).</summary>
        public RewardItem GetMilestoneReward(int index) =>
            index >= 0 && index < Milestones.Count ? ResolveReward(Milestones[index].reward) : null;

        /// <summary>Đã đủ điểm cho mốc index.</summary>
        public bool IsMilestoneReached(int index) => index >= 0 && index < Milestones.Count && Flowers >= Milestones[index].flowers;

        public bool IsMilestoneClaimed(int index) => Data.claimedMilestones.Contains(index);

        /// <summary>Nhận thưởng mốc index khi đã đủ điểm; mỗi mốc nhận 1 lần. (Spec: ClaimMilestone.)</summary>
        public bool TryClaimMilestone(int index, out RewardItem reward)
        {
            reward = null;
            if (!IsMilestoneReached(index) || IsMilestoneClaimed(index)) return false;
            reward = GetMilestoneReward(index);
            Data.claimedMilestones.Add(index);
            RewardGranter.Grant(progress, reward);
            progress.NotifyEngagementChanged();
            GameAnalytics.DailyMilestoneClaim(index);
            return true;
        }

        /// <summary>Có thứ gì đang chờ nhận (nhiệm vụ xong chưa nhận hoặc mốc đủ điểm chưa nhận), dùng cho chấm đỏ.</summary>
        public bool HasUnclaimed()
        {
            if (!IsStarted) return false;
            int current = CurrentDay;
            for (int day = 1; day <= current; day++)
                if (GetTasks(day).Exists(t => t.CanClaim)) return true;
            for (int i = 0; i < Milestones.Count; i++)
                if (IsMilestoneReached(i) && !IsMilestoneClaimed(i)) return true;
            return false;
        }
    }
}
