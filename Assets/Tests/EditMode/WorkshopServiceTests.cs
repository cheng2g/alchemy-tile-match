using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra WorkshopService với GameDatabase thật và tiến trình trong bộ nhớ.</summary>
    public sealed class WorkshopServiceTests
    {
        private GameDatabase database;
        private PlayerProgress progress;
        private WorkshopService workshop;

        [SetUp]
        public void SetUp()
        {
            database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            progress = new PlayerProgress(null, database);
            workshop = new WorkshopService(database, progress);
        }

        private void CompleteUpTo(int level) => progress.SetCurrentLevelForDebug(level + 1);

        [Test]
        public void Workshop_OpensOnlyAfterWinningLevelFive()
        {
            CompleteUpTo(4);
            Assert.IsFalse(workshop.IsWorkshopUnlocked);
            Assert.AreEqual(AddIngredientResult.WorkshopLocked, workshop.TryAddIngredient("moon_mint"));
            CompleteUpTo(5);
            Assert.IsTrue(workshop.IsWorkshopUnlocked);
        }

        [Test]
        public void RecipeUnlock_FollowsCompletedLevel()
        {
            CompleteUpTo(5);
            Assert.IsTrue(workshop.IsRecipeUnlocked(database.GetPotion("healing_potion")));
            Assert.IsFalse(workshop.IsRecipeUnlocked(database.GetPotion("energy_potion")));
            CompleteUpTo(6);
            Assert.IsTrue(workshop.IsRecipeUnlocked(database.GetPotion("energy_potion")));
            Assert.IsFalse(workshop.IsRecipeUnlocked(database.GetPotion("focus_elixir")));
        }

        [Test]
        public void Brew_Healing_SpendsExactIngredients_AndIsNewOnlyOnce()
        {
            CompleteUpTo(5);
            progress.AddItem(ItemKind.Herb, "moon_mint", 5);
            progress.AddItem(ItemKind.Herb, "dawn_flower", 2);

            workshop.TryAddIngredient("dawn_flower");
            workshop.TryAddIngredient("moon_mint");
            workshop.TryAddIngredient("moon_mint");
            BrewResult first = workshop.Brew();
            Assert.AreEqual(BrewOutcome.Brewed, first.Outcome);
            Assert.AreEqual("healing_potion", first.Potion.id);
            Assert.IsTrue(first.IsNewPotion);
            Assert.AreEqual(3, progress.GetCount(ItemKind.Herb, "moon_mint"));
            Assert.AreEqual(1, progress.GetCount(ItemKind.Herb, "dawn_flower"));
            Assert.AreEqual(1, progress.GetCount(ItemKind.Potion, "healing_potion"));
            Assert.AreEqual(0, workshop.Slots.Count);

            workshop.TryAddIngredient("moon_mint");
            workshop.TryAddIngredient("moon_mint");
            workshop.TryAddIngredient("dawn_flower");
            BrewResult second = workshop.Brew();
            Assert.AreEqual(BrewOutcome.Brewed, second.Outcome);
            Assert.IsFalse(second.IsNewPotion);
        }

        [Test]
        public void Brew_TwoIngredientRecipe()
        {
            CompleteUpTo(5);
            progress.AddItem(ItemKind.Herb, "chamomile", 1);
            progress.AddItem(ItemKind.Herb, "dawn_flower", 1);
            workshop.TryAddIngredient("chamomile");
            workshop.TryAddIngredient("dawn_flower");
            Assert.AreEqual("calming_potion", workshop.Brew().Potion?.id);
        }

        [Test]
        public void Brew_WrongCombination_KeepsHerbs()
        {
            CompleteUpTo(5);
            progress.AddItem(ItemKind.Herb, "moon_mint", 3);
            for (int i = 0; i < 3; i++) workshop.TryAddIngredient("moon_mint");
            BrewResult result = workshop.Brew();
            Assert.AreEqual(BrewOutcome.NoMatchingRecipe, result.Outcome);
            Assert.AreEqual(3, progress.GetCount(ItemKind.Herb, "moon_mint"));
            Assert.AreEqual(3, workshop.Slots.Count, "Ô vẫn giữ để người chơi sửa");
        }

        [Test]
        public void Brew_LockedRecipe_DoesNotMatch()
        {
            CompleteUpTo(5);
            progress.AddItem(ItemKind.Herb, "vital_root", 2);
            progress.AddItem(ItemKind.Herb, "ember_mushroom", 1);
            workshop.TryAddIngredient("vital_root");
            workshop.TryAddIngredient("vital_root");
            workshop.TryAddIngredient("ember_mushroom");
            Assert.AreEqual(BrewOutcome.NoMatchingRecipe, workshop.Brew().Outcome, "Energy Potion mở sau khi thắng Level 6");
        }

        [Test]
        public void AddIngredient_CountsHerbsAlreadyInSlots()
        {
            CompleteUpTo(5);
            progress.AddItem(ItemKind.Herb, "rose", 1);
            Assert.AreEqual(AddIngredientResult.Added, workshop.TryAddIngredient("rose"));
            Assert.AreEqual(AddIngredientResult.NotEnoughHerb, workshop.TryAddIngredient("rose"));
            Assert.AreEqual(AddIngredientResult.NotEnoughHerb, workshop.TryAddIngredient("ginger"));
            Assert.IsTrue(workshop.RemoveIngredientAt(0));
            Assert.AreEqual(1, workshop.GetFreeHerbCount("rose"));
        }

        [Test]
        public void AddIngredient_MaxThreeSlots()
        {
            CompleteUpTo(5);
            progress.AddItem(ItemKind.Herb, "moon_mint", 10);
            for (int i = 0; i < 3; i++) workshop.TryAddIngredient("moon_mint");
            Assert.AreEqual(AddIngredientResult.SlotsFull, workshop.TryAddIngredient("moon_mint"));
            workshop.ClearSlots();
            Assert.AreEqual(AddIngredientResult.Added, workshop.TryAddIngredient("moon_mint"));
            Assert.AreEqual(BrewOutcome.TooFewIngredients, workshop.Brew().Outcome);
        }

        [Test]
        public void Sell_ChosenQuantity_GivesPriceTimesQuantity()
        {
            progress.AddItem(ItemKind.Potion, "cooling_potion", 5);
            Assert.AreEqual(180, workshop.Sell("cooling_potion", 3));
            Assert.AreEqual(2, progress.GetCount(ItemKind.Potion, "cooling_potion"));
            Assert.AreEqual(180, progress.Gold);
        }

        [Test]
        public void Sell_InvalidQuantity_ChangesNothing()
        {
            progress.AddItem(ItemKind.Potion, "cooling_potion", 2);
            Assert.AreEqual(-1, workshop.Sell("cooling_potion", 3));
            Assert.AreEqual(-1, workshop.Sell("cooling_potion", 0));
            Assert.AreEqual(-1, workshop.Sell("unknown", 1));
            Assert.AreEqual(2, progress.GetCount(ItemKind.Potion, "cooling_potion"));
            Assert.AreEqual(0, progress.Gold);
        }

        [Test]
        public void DiscoveredPotions_AreSaved()
        {
            progress.MarkPotionDiscovered("rose_elixir");
            string json = SaveSerializer.ToJson(progress.CreateSnapshot());
            Assert.IsTrue(SaveSerializer.TryFromJson(json, out SaveData data, out _));
            var restored = new PlayerProgress(data, database);
            Assert.IsTrue(restored.IsPotionDiscovered("rose_elixir"));
            Assert.IsFalse(restored.IsPotionDiscovered("healing_potion"));
        }

        [Test]
        public void EveryRecipeTotalFitsThreeSlots()
        {
            foreach (PotionDefinition potion in database.Potions)
            {
                int total = 0;
                foreach (IngredientAmount ingredient in potion.ingredients) total += ingredient.amount;
                Assert.That(total, Is.InRange(WorkshopService.MinIngredients, WorkshopService.SlotCount), potion.id);
            }
        }
    }
}
