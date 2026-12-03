using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>Loại phần thưởng của Login Reward và Daily Tasks (Figma: đồng xu, icon Booster, đóa hoa).</summary>
    public enum RewardKind
    {
        Gold,
        Booster,
        /// <summary>Điểm Hoa của Daily Tasks (cộng dồn trong tuần để mở các mốc thưởng).</summary>
        Flower
    }

    /// <summary>Một phần thưởng: Gold, một Booster (boosterId) hoặc điểm Hoa.</summary>
    [Serializable]
    public sealed class RewardItem
    {
        public RewardKind kind;
        [UnityEngine.Tooltip("Mã Booster (chỉ dùng khi kind = Booster), ví dụ undo, magic_match.")]
        public string boosterId;
        public int amount = 1;

        public RewardItem() { }

        public RewardItem(RewardKind kind, int amount, string boosterId = null)
        {
            this.kind = kind;
            this.amount = amount;
            this.boosterId = boosterId;
        }
    }

    /// <summary>
    /// Loại sự kiện gameplay mà nhiệm vụ đếm (docs/DAILY_QUEST.md mục 4: MatchTile, WinLevel, UseBooster, PlayLevel, CraftPotion, SellPotion).
    /// Giữ thứ tự cũ vì số thứ tự được lưu trong GameDatabase; loại mới thêm ở cuối.
    /// </summary>
    public enum DailyTaskType
    {
        /// <summary>Số Tile đã ghép (mỗi lần ghép 3 = 3 Tile). Spec: MatchTile.</summary>
        MatchTiles,
        /// <summary>Số Level đã thắng. Spec: WinLevel.</summary>
        CompleteLevels,
        /// <summary>Số lần dùng Booster thành công.</summary>
        UseBooster,
        /// <summary>Số lần vào chơi một Level (tính lúc bắt đầu Level, thắng hay thua đều được, kể cả Chơi lại).</summary>
        PlayLevel,
        /// <summary>Số chai Potion đã pha thành công ở Workshop.</summary>
        CraftPotion,
        /// <summary>Số chai Potion đã bán.</summary>
        SellPotion
    }

    /// <summary>Một nhiệm vụ trong ngày.</summary>
    [Serializable]
    public sealed class DailyTaskDefinition
    {
        public string id;
        public DailyTaskType type;
        public int target = 1;
        public List<RewardItem> rewards = new List<RewardItem>();
    }

    /// <summary>Bộ nhiệm vụ của một ngày trong tuần (7 ngày, mỗi ngày một bộ riêng).</summary>
    [Serializable]
    public sealed class DailyTaskDay
    {
        public List<DailyTaskDefinition> tasks = new List<DailyTaskDefinition>();
    }

    /// <summary>Mốc điểm Hoa và phần thưởng mở ở mốc đó.</summary>
    [Serializable]
    public sealed class FlowerMilestone
    {
        public int flowers;
        public RewardItem reward;
    }

    /// <summary>Phần thưởng của một ngày trong Login Reward (Figma: DAY 1 → DAY 7).</summary>
    [Serializable]
    public sealed class LoginRewardDay
    {
        public List<RewardItem> rewards = new List<RewardItem>();
    }

    /// <summary>
    /// Số liệu Login Reward và Daily Tasks (người dùng chốt 02/12/2026 theo Figma "Login Reward" và "Daily Tasks").
    /// Nằm trong GameDatabase, tạo bởi GameDatabaseBuilder; sửa số trong Inspector hoặc trong builder, không hard-code trong logic.
    /// </summary>
    [Serializable]
    public sealed class EngagementConfig
    {
        public List<LoginRewardDay> loginDays = new List<LoginRewardDay>();
        public List<DailyTaskDay> taskDays = new List<DailyTaskDay>();
        public List<FlowerMilestone> milestones = new List<FlowerMilestone>();

        [UnityEngine.Tooltip("Nhiệm vụ thay thế khi loại gốc chưa làm được (Booster/Workshop chưa mở): loại và mục tiêu. Giữ nguyên điểm và thưởng.")]
        public DailyTaskType fallbackTaskType = DailyTaskType.MatchTiles;
        public int fallbackTaskTarget = 15;
    }
}
