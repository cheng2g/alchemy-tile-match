using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>Kết quả khi chạm một Herb để đưa vào ô pha chế.</summary>
    public enum AddIngredientResult
    {
        Added,
        WorkshopLocked,
        UnknownHerb,
        /// <summary>Không còn Herb này trong kho (tính cả số đã đặt vào ô) → popup Missing Ingredients.</summary>
        NotEnoughHerb,
        SlotsFull
    }

    /// <summary>Kết quả khi bấm Brew.</summary>
    public enum BrewOutcome
    {
        Brewed,
        WorkshopLocked,
        /// <summary>Cần ít nhất 2 nguyên liệu.</summary>
        TooFewIngredients,
        /// <summary>Tổ hợp không khớp công thức nào đã mở. Không trừ Herb.</summary>
        NoMatchingRecipe,
        /// <summary>Kho không còn đủ Herb (an toàn; bình thường đã chặn từ lúc đặt vào ô).</summary>
        NotEnoughHerb
    }

    /// <summary>Kết quả pha chế.</summary>
    public readonly struct BrewResult
    {
        public BrewOutcome Outcome { get; }
        public PotionDefinition Potion { get; }
        /// <summary>Lần đầu pha Potion này → hiện popup New Potion.</summary>
        public bool IsNewPotion { get; }

        public BrewResult(BrewOutcome outcome, PotionDefinition potion = null, bool isNewPotion = false)
        {
            Outcome = outcome;
            Potion = potion;
            IsNewPotion = isNewPotion;
        }
    }

    /// <summary>
    /// Logic Workshop (không dùng Unity object): mở khóa, đặt nguyên liệu vào ô, pha Potion, bán Potion.
    /// Quy tắc (xác nhận 30/11/2026):
    /// - Workshop mở sau khi thắng Level WorkshopUnlockLevel (5). Recipe "Level N" mở sau khi thắng Level N.
    /// - Mỗi lần chạm đặt 1 Herb vào ô; tối đa 3 ô; mỗi ô là 1 đơn vị Herb (Healing = Moon Mint, Moon Mint, Dawn Flower).
    /// - Brew: tổ hợp phải khớp đúng một công thức đã mở; sai thì không mất Herb.
    /// - Bán: chọn số lượng; Gold = giá × số lượng.
    /// </summary>
    public sealed class WorkshopService
    {
        public const int SlotCount = 3;
        public const int MinIngredients = 2;

        private readonly GameDatabase database;
        private readonly PlayerProgress progress;
        private readonly List<string> slots = new List<string>(SlotCount);

        public WorkshopService(GameDatabase database, PlayerProgress progress)
        {
            this.database = database ? database : throw new ArgumentNullException(nameof(database));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
        }

        /// <summary>Herb đang đặt trong các ô, theo thứ tự đặt.</summary>
        public IReadOnlyList<string> Slots => slots;

        /// <summary>Workshop đã mở (đã thắng Level mở khóa).</summary>
        public bool IsWorkshopUnlocked => progress.HighestCompletedLevel >= database.WorkshopUnlockLevel;

        /// <summary>Công thức đã mở: Workshop đã mở và đã thắng Level mở khóa của công thức.</summary>
        public bool IsRecipeUnlocked(PotionDefinition potion) =>
            potion != null && IsWorkshopUnlocked && progress.HighestCompletedLevel >= potion.unlockLevel;

        /// <summary>Herb đã xuất hiện với người chơi (đã tới Level mở khóa Herb) — hiện trong danh sách nguyên liệu.</summary>
        public bool IsHerbAvailable(HerbDefinition herb) => herb != null && progress.HasReachedLevel(herb.unlockLevel);

        /// <summary>Số Herb còn có thể đặt vào ô (số trong kho trừ số đã đặt).</summary>
        public int GetFreeHerbCount(string herbId)
        {
            int used = 0;
            foreach (string slot in slots) if (slot == herbId) used++;
            return Math.Max(0, progress.GetCount(ItemKind.Herb, herbId) - used);
        }

        /// <summary>Đặt 1 Herb vào ô trống tiếp theo.</summary>
        public AddIngredientResult TryAddIngredient(string herbId)
        {
            if (!IsWorkshopUnlocked) return AddIngredientResult.WorkshopLocked;
            if (database.GetHerb(herbId) == null) return AddIngredientResult.UnknownHerb;
            if (GetFreeHerbCount(herbId) <= 0) return AddIngredientResult.NotEnoughHerb;
            if (slots.Count >= SlotCount) return AddIngredientResult.SlotsFull;
            slots.Add(herbId);
            return AddIngredientResult.Added;
        }

        /// <summary>Bỏ Herb ở ô index ra (chạm vào ô đã có Herb). Herb chưa bị trừ nên không cần hoàn.</summary>
        public bool RemoveIngredientAt(int index)
        {
            if (index < 0 || index >= slots.Count) return false;
            slots.RemoveAt(index);
            return true;
        }

        /// <summary>Bỏ hết Herb khỏi các ô.</summary>
        public void ClearSlots() => slots.Clear();

        /// <summary>Công thức đã mở khớp đúng tổ hợp trong ô (không phân biệt thứ tự); null nếu không có.</summary>
        public PotionDefinition FindMatchingRecipe() => FindMatchingRecipe(slots);

        /// <summary>Tìm công thức đã mở có cùng tập nguyên liệu và số lượng với danh sách Herb cho trước.</summary>
        public PotionDefinition FindMatchingRecipe(IReadOnlyList<string> herbIds)
        {
            var wanted = CountHerbs(herbIds);
            foreach (PotionDefinition potion in database.Potions)
            {
                if (!IsRecipeUnlocked(potion) || potion.ingredients == null) continue;
                if (potion.ingredients.Count != wanted.Count) continue;
                bool same = true;
                foreach (IngredientAmount ingredient in potion.ingredients)
                    if (ingredient == null || !wanted.TryGetValue(ingredient.herbId, out int count) || count != ingredient.amount)
                    {
                        same = false;
                        break;
                    }
                if (same) return potion;
            }
            return null;
        }

        /// <summary>
        /// Pha Potion từ các ô. Thành công: trừ đúng nguyên liệu, +1 Potion, xóa các ô, đánh dấu khám phá.
        /// Thất bại: không thay đổi kho.
        /// </summary>
        public BrewResult Brew()
        {
            if (!IsWorkshopUnlocked) return new BrewResult(BrewOutcome.WorkshopLocked);
            if (slots.Count < MinIngredients) return new BrewResult(BrewOutcome.TooFewIngredients);

            PotionDefinition potion = FindMatchingRecipe();
            if (potion == null) return new BrewResult(BrewOutcome.NoMatchingRecipe);

            // Kiểm tra đủ toàn bộ trước rồi mới trừ, để không bao giờ trừ dở dang.
            foreach (IngredientAmount ingredient in potion.ingredients)
                if (progress.GetCount(ItemKind.Herb, ingredient.herbId) < ingredient.amount)
                    return new BrewResult(BrewOutcome.NotEnoughHerb, potion);

            foreach (IngredientAmount ingredient in potion.ingredients)
                progress.TrySpendItem(ItemKind.Herb, ingredient.herbId, ingredient.amount);
            progress.AddItem(ItemKind.Potion, potion.id, 1);
            bool isNew = progress.MarkPotionDiscovered(potion.id);
            slots.Clear();
            GameAnalytics.PotionBrew(potion.id, isNew);
            return new BrewResult(BrewOutcome.Brewed, potion, isNew);
        }

        /// <summary>Bán quantity chai Potion. Trả về số Gold nhận được, hoặc -1 nếu không hợp lệ (không thay đổi gì).</summary>
        public int Sell(string potionId, int quantity)
        {
            PotionDefinition potion = database.GetPotion(potionId);
            if (potion == null || quantity <= 0) return -1;
            if (progress.GetCount(ItemKind.Potion, potionId) < quantity) return -1;

            long total = (long)potion.sellPrice * quantity;
            if (total > int.MaxValue) return -1;
            if (!progress.TrySpendItem(ItemKind.Potion, potionId, quantity)) return -1;
            if (total > 0) progress.AddGold((int)total);
            GameAnalytics.PotionSell(potionId, quantity, (int)total);
            return (int)total;
        }

        private static Dictionary<string, int> CountHerbs(IReadOnlyList<string> herbIds)
        {
            var counts = new Dictionary<string, int>();
            if (herbIds == null) return counts;
            foreach (string id in herbIds)
                if (id != null) counts[id] = counts.TryGetValue(id, out int count) ? count + 1 : 1;
            return counts;
        }
    }
}
