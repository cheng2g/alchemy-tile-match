using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>Kết quả mua Booster ở Store.</summary>
    public enum BoosterPurchaseResult
    {
        Bought,
        UnknownBooster,
        Locked,
        NotEnoughGold
    }

    /// <summary>
    /// Kho Booster của người chơi (không dùng Unity object): mở khóa, mua, tặng lượt khi mở khóa, trừ lượt khi dùng.
    /// Quy tắc (BOOSTER_SYSTEM.md, xác nhận 30/11/2026):
    /// - Booster mở khóa khi người chơi VÀO chơi Level mở khóa (đã tới Level đó); lúc đó hiện popup và tặng 1 lượt (1 lần).
    /// - Người chơi mới có 0 lượt (GameDatabase.StartingBoosterCount).
    /// - Mua bằng Gold, mỗi lần nhận amountPerPurchase (3) lượt.
    /// - Retry không hoàn lượt đã dùng.
    /// </summary>
    public sealed class BoosterService
    {
        public const int IntroductionGift = 1;

        private readonly GameDatabase database;
        private readonly PlayerProgress progress;

        public BoosterService(GameDatabase database, PlayerProgress progress)
        {
            this.database = database ? database : throw new ArgumentNullException(nameof(database));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
        }

        /// <summary>Booster đã mở khóa (người chơi đã tới Level mở khóa).</summary>
        public bool IsUnlocked(BoosterDefinition booster) => booster != null && progress.HasReachedLevel(booster.unlockLevel);

        public bool IsUnlocked(string boosterId) => IsUnlocked(database.GetBooster(boosterId));

        /// <summary>Số lượt Booster đang có.</summary>
        public int GetCount(string boosterId) => progress.GetCount(ItemKind.Booster, boosterId);

        /// <summary>Mua 1 gói Booster bằng Gold. Không đủ Gold hoặc chưa mở khóa thì không thay đổi gì.</summary>
        public BoosterPurchaseResult TryBuy(string boosterId)
        {
            BoosterDefinition booster = database.GetBooster(boosterId);
            if (booster == null) return BoosterPurchaseResult.UnknownBooster;
            if (!IsUnlocked(booster)) return BoosterPurchaseResult.Locked;
            if (!progress.TrySpendGold(booster.price)) return BoosterPurchaseResult.NotEnoughGold;
            progress.AddItem(ItemKind.Booster, booster.id, booster.amountPerPurchase);
            GameAnalytics.BoosterBuy(booster.id, booster.price);
            return BoosterPurchaseResult.Bought;
        }

        /// <summary>Trừ 1 lượt sau khi Booster đã được dùng thành công trong Level.</summary>
        public bool TryConsume(string boosterId) => IsUnlocked(boosterId) && progress.TrySpendItem(ItemKind.Booster, boosterId, 1);

        /// <summary>Booster đã mở khóa nhưng chưa giới thiệu (theo thứ tự trong bảng dữ liệu).</summary>
        public List<BoosterDefinition> GetPendingIntroductions()
        {
            var result = new List<BoosterDefinition>();
            foreach (BoosterDefinition booster in database.Boosters)
                if (IsUnlocked(booster) && !progress.IsBoosterIntroduced(booster.id)) result.Add(booster);
            return result;
        }

        /// <summary>
        /// Booster cần hướng dẫn dùng thử: đã mở khóa, đã giới thiệu (đã tặng lượt), chưa xem hướng dẫn và còn lượt để dùng.
        /// Hết lượt thì không chỉ (không có gì để bấm); mua thêm sau đó vẫn được hướng dẫn 1 lần.
        /// </summary>
        public bool NeedsTutorial(BoosterDefinition booster) =>
            booster != null && IsUnlocked(booster) && progress.IsBoosterIntroduced(booster.id) &&
            !progress.IsBoosterTutorialDone(booster.id) && GetCount(booster.id) > 0;

        /// <summary>Đánh dấu đã xem xong hướng dẫn dùng thử (sau khi người chơi bấm đúng nút Booster được chỉ).</summary>
        public bool CompleteTutorial(string boosterId) => progress.MarkBoosterTutorialDone(boosterId);

        /// <summary>Giới thiệu Booster: đánh dấu đã giới thiệu và tặng 1 lượt dùng thử. Gọi lại lần sau không tặng thêm.</summary>
        public bool Introduce(string boosterId)
        {
            BoosterDefinition booster = database.GetBooster(boosterId);
            if (!IsUnlocked(booster)) return false;
            if (!progress.MarkBoosterIntroduced(booster.id)) return false;
            progress.AddItem(ItemKind.Booster, booster.id, IntroductionGift);
            return true;
        }
    }
}
