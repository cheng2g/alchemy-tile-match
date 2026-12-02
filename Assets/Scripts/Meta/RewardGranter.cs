using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Trao phần thưởng của Login Reward và Daily Tasks vào kho người chơi: Gold, lượt Booster, điểm Hoa.
    /// Booster nhận trước Level mở khóa vẫn được giữ trong kho và dùng được khi Booster đó mở (người dùng chốt 02/12/2026).
    /// </summary>
    public static class RewardGranter
    {
        /// <summary>Trao một phần thưởng. Trả về false nếu phần thưởng không hợp lệ (số lượng ≤ 0, Booster không tồn tại).</summary>
        public static bool Grant(PlayerProgress progress, RewardItem reward)
        {
            if (progress == null || reward == null || reward.amount <= 0) return false;
            switch (reward.kind)
            {
                case RewardKind.Gold:
                    return progress.AddGold(reward.amount);
                case RewardKind.Booster:
                    return progress.AddItem(ItemKind.Booster, reward.boosterId, reward.amount);
                case RewardKind.Flower:
                    progress.Engagement.dailyFlowers += reward.amount;
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Trao danh sách phần thưởng; trả về số phần thưởng đã trao được.</summary>
        public static int GrantAll(PlayerProgress progress, IEnumerable<RewardItem> rewards)
        {
            int granted = 0;
            if (rewards == null) return 0;
            foreach (RewardItem reward in rewards)
                if (Grant(progress, reward)) granted++;
            return granted;
        }
    }
}
