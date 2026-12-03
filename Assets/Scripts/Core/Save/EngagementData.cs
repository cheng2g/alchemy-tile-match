using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>Tiến độ một nhiệm vụ trong một ngày của tuần Daily Tasks.</summary>
    [Serializable]
    public sealed class DailyTaskProgress
    {
        /// <summary>Ngày trong tuần, 1–7.</summary>
        public int day;
        public string taskId;
        public int progress;
        public bool claimed;
    }

    /// <summary>
    /// Trạng thái lưu của Login Reward và Daily Tasks (thêm ở save v3, 02/12/2026). Chỉ chứa dữ liệu;
    /// logic nằm trong LoginRewardService và DailyTaskService. Ngày lưu dạng "yyyy-MM-dd" theo giờ máy.
    /// </summary>
    [Serializable]
    public sealed class EngagementData
    {
        // ----- Login Reward -----
        /// <summary>Tổng số lần đã nhận quà đăng nhập (vòng 7 ngày lấy theo số dư khi chia cho 7).</summary>
        public int loginClaimedTotal;
        /// <summary>Ngày nhận quà gần nhất ("" = chưa nhận lần nào).</summary>
        public string loginLastClaimDate = "";

        // ----- Daily Tasks (Daily Quest, docs/DAILY_QUEST.md) -----
        /// <summary>Ngày bắt đầu sự kiện 7 ngày = ngày đầu tiên mở popup Daily Quest ("" = chưa bắt đầu).</summary>
        public string dailyWeekStartDate = "";
        /// <summary>Phiên bản dữ liệu nhiệm vụ đã lưu; khác DailyTaskService.EventVersion thì xóa tiến độ cũ (bộ nhiệm vụ tạm trước 03/12/2026).</summary>
        public int dailyEventVersion;
        /// <summary>Các ngày đã chốt việc thay nhiệm vụ (chốt lúc ngày đó mở).</summary>
        public List<int> dailyResolvedDays = new List<int>();
        /// <summary>Nhiệm vụ đã bị thay bằng "Ghép 15 Tile", dạng "ngày:id" (ví dụ "1:d1q4").</summary>
        public List<string> dailySubstitutedTasks = new List<string>();
        /// <summary>Điểm Hoa tích lũy trong tuần.</summary>
        public int dailyFlowers;
        public List<DailyTaskProgress> dailyTasks = new List<DailyTaskProgress>();
        /// <summary>Chỉ số các mốc Hoa đã nhận thưởng.</summary>
        public List<int> claimedMilestones = new List<int>();

        /// <summary>Bản sao độc lập (để Save không dùng chung đối tượng với PlayerProgress).</summary>
        public EngagementData Clone()
        {
            var copy = new EngagementData
            {
                loginClaimedTotal = loginClaimedTotal,
                loginLastClaimDate = loginLastClaimDate ?? "",
                dailyWeekStartDate = dailyWeekStartDate ?? "",
                dailyFlowers = dailyFlowers,
                dailyEventVersion = dailyEventVersion,
                dailyResolvedDays = new List<int>(dailyResolvedDays ?? new List<int>()),
                dailySubstitutedTasks = new List<string>(dailySubstitutedTasks ?? new List<string>()),
                claimedMilestones = new List<int>(claimedMilestones ?? new List<int>())
            };
            if (dailyTasks != null)
                foreach (DailyTaskProgress task in dailyTasks)
                    if (task != null)
                        copy.dailyTasks.Add(new DailyTaskProgress { day = task.day, taskId = task.taskId, progress = task.progress, claimed = task.claimed });
            return copy;
        }

        /// <summary>Làm sạch dữ liệu đọc từ file: số âm, danh sách null, chuỗi null.</summary>
        public EngagementData Sanitized()
        {
            EngagementData copy = Clone();
            copy.loginClaimedTotal = Math.Max(0, copy.loginClaimedTotal);
            copy.dailyFlowers = Math.Max(0, copy.dailyFlowers);
            copy.dailyTasks.RemoveAll(t => t.day < 1 || t.day > 7 || string.IsNullOrEmpty(t.taskId));
            foreach (DailyTaskProgress task in copy.dailyTasks) task.progress = Math.Max(0, task.progress);
            copy.claimedMilestones.RemoveAll(i => i < 0);
            copy.dailyResolvedDays.RemoveAll(d => d < 1 || d > 7);
            copy.dailySubstitutedTasks.RemoveAll(string.IsNullOrEmpty);
            return copy;
        }
    }
}
