using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Mở scene Workshop với save trong bộ nhớ, pha và bán Potion qua controller.</summary>
    public sealed class WorkshopSceneTests
    {
        [SetUp]
        public void UseMemorySave() => GameServices.UseSaveStorageForTests(new MemorySaveStorage());

        [UnityTest]
        public IEnumerator Workshop_OpensRequestedTab_BrewsAndSells()
        {
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(6); // đã thắng Level 5
            progress.AddItem(ItemKind.Herb, "moon_mint", 2);
            progress.AddItem(ItemKind.Herb, "crystal_dew", 2);

            WorkshopNavigation.RequestedTab = WorkshopTab.Inventory;
            SceneManager.LoadScene(SceneNames.Workshop);
            yield return null;
            yield return null;

            var controller = Object.FindFirstObjectByType<WorkshopController>();
            Assert.IsNotNull(controller);
            Assert.AreEqual(WorkshopTab.Inventory, controller.CurrentTab);

            controller.ShowTab(WorkshopTab.Brew);
            WorkshopService workshop = controller.Workshop;
            workshop.TryAddIngredient("moon_mint");
            workshop.TryAddIngredient("crystal_dew");
            workshop.TryAddIngredient("crystal_dew");
            Assert.AreEqual(BrewOutcome.Brewed, workshop.Brew().Outcome);
            Assert.AreEqual(1, progress.GetCount(ItemKind.Potion, "cooling_potion"));

            Assert.AreEqual(60, workshop.Sell("cooling_potion", 1));
            Assert.AreEqual(60, progress.Gold);
            Assert.IsFalse(controller.IsRecipesOpen, "Recipes là popup, mặc định đóng");
            controller.OpenRecipes();
            Assert.IsTrue(controller.IsRecipesOpen);
            Assert.AreEqual(WorkshopTab.Brew, controller.CurrentTab, "Mở Recipes không đổi tab");
            yield return null;
            controller.CloseRecipes();
            Assert.IsFalse(controller.IsRecipesOpen);
        }
    }
}
