using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra asset GameDatabase thật khớp với docs (HERB_AND_POTION.md, BOOSTER_SYSTEM.md).</summary>
    public sealed class GameDatabaseTests
    {
        private GameDatabase database;

        [OneTimeSetUp]
        public void Load()
        {
            database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            Assert.IsNotNull(database, "Thiếu Resources/GameDatabase.asset");
        }

        [Test]
        public void HasExpectedCounts()
        {
            Assert.AreEqual(10, database.Herbs.Count);
            Assert.AreEqual(10, database.Potions.Count);
            Assert.AreEqual(5, database.Boosters.Count);
            Assert.AreEqual(10, database.FinalLevel);
            Assert.AreEqual(5, database.WorkshopUnlockLevel);
        }

        [Test]
        public void ValidatesWithoutErrors()
        {
            var errors = new List<string>();
            bool valid = database.Validate(errors, new List<string>());
            Assert.IsTrue(valid, string.Join("\n", errors));
        }

        [Test]
        public void BoostersMatchDocs()
        {
            string[] ids = { "undo", "shuffle", "reserve", "magic_match", "extra_slot" };
            int[] unlock = { 6, 7, 8, 9, 10 };
            int[] price = { 60, 120, 300, 240, 450 };
            for (int i = 0; i < ids.Length; i++)
            {
                BoosterDefinition booster = database.GetBooster(ids[i]);
                Assert.IsNotNull(booster, ids[i]);
                Assert.AreEqual(unlock[i], booster.unlockLevel, ids[i]);
                Assert.AreEqual(price[i], booster.price, ids[i]);
                Assert.AreEqual(3, booster.amountPerPurchase, ids[i]);
            }
        }

        [Test]
        public void PotionPricesMatchDocs()
        {
            var expected = new Dictionary<string, int>
            {
                { "healing_potion", 50 }, { "cooling_potion", 60 }, { "vitality_potion", 80 }, { "energy_potion", 100 },
                { "focus_elixir", 130 }, { "calming_potion", 60 }, { "golden_tonic", 90 }, { "warming_potion", 70 },
                { "rose_elixir", 120 }, { "harmony_potion", 150 }
            };
            foreach (KeyValuePair<string, int> pair in expected)
                Assert.AreEqual(pair.Value, database.GetPotion(pair.Key)?.sellPrice, pair.Key);
        }

        [Test]
        public void RecipeUnlockLevelsMatchDocs()
        {
            var expected = new Dictionary<string, int>
            {
                { "healing_potion", 5 }, { "cooling_potion", 5 }, { "vitality_potion", 5 }, { "calming_potion", 5 },
                { "golden_tonic", 5 }, { "warming_potion", 5 }, { "energy_potion", 6 }, { "rose_elixir", 6 },
                { "focus_elixir", 7 }, { "harmony_potion", 7 }
            };
            foreach (KeyValuePair<string, int> pair in expected)
                Assert.AreEqual(pair.Value, database.GetPotion(pair.Key)?.unlockLevel, pair.Key);
        }

        [Test]
        public void RecipeNeverUnlocksBeforeItsHerbs()
        {
            foreach (PotionDefinition potion in database.Potions)
                foreach (IngredientAmount ingredient in potion.ingredients)
                    Assert.LessOrEqual(database.GetHerb(ingredient.herbId).unlockLevel, potion.unlockLevel,
                        $"{potion.id} cần {ingredient.herbId}");
        }

        [Test]
        public void HerbIconsUseWholeImage_NotATinySlice()
        {
            foreach (HerbDefinition herb in database.Herbs)
            {
                Assert.IsNotNull(herb.icon, herb.id);
                Assert.GreaterOrEqual(herb.icon.rect.width, 512f, $"{herb.id} đang dùng mảnh Sprite '{herb.icon.name}' quá nhỏ");
                Assert.GreaterOrEqual(herb.icon.rect.height, 512f, herb.id);
            }
        }

        [Test]
        public void LevelWinGoldIsTen() => Assert.AreEqual(10, database.LevelWinGold);

        [Test]
        public void FindHerbId_AcceptsDisplayNameOrId()
        {
            Assert.AreEqual("moon_mint", database.FindHerbId("Moon Mint"));
            Assert.AreEqual("moon_mint", database.FindHerbId("moon_mint"));
            Assert.AreEqual("ember_mushroom", database.FindHerbId("ember mushroom"));
            Assert.IsNull(database.FindHerbId("Licorice Root"));
        }

        [Test]
        public void LevelOneHerbsAreMoonMintAndDawnFlower()
        {
            string[] levelOne = database.Herbs.Where(h => h.unlockLevel == 1).Select(h => h.id).ToArray();
            CollectionAssert.AreEquivalent(new[] { "moon_mint", "dawn_flower" }, levelOne);
        }

        [Test]
        public void ValidatorCatchesBadRecipe()
        {
            var bad = ScriptableObject.CreateInstance<GameDatabase>();
            try
            {
#if UNITY_EDITOR
                bad.EditorSetData(10, 5, 0, 0,
                    new List<HerbDefinition> { new HerbDefinition { id = "a", unlockLevel = 1 } },
                    new List<PotionDefinition>
                    {
                        new PotionDefinition
                        {
                            id = "p", sellPrice = 10, unlockLevel = 5,
                            ingredients = new List<IngredientAmount> { new IngredientAmount { herbId = "missing", amount = 1 } }
                        }
                    },
                    new List<BoosterDefinition>());
#endif
                var errors = new List<string>();
                Assert.IsFalse(bad.Validate(errors, new List<string>()));
                Assert.IsTrue(errors.Any(e => e.Contains("missing")));
                Assert.IsTrue(errors.Any(e => e.Contains("2–3")));
            }
            finally
            {
                Object.DestroyImmediate(bad);
            }
        }
    }
}
