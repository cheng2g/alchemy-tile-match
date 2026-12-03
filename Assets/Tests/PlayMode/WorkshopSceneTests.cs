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
            progress.MarkBrewTutorialDone();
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

        /// <summary>Bấm Brew: Potion pha lần đầu hiện màn "NEW POTION", pha lại Potion đó hiện màn "POTION BREWED!".</summary>
        [UnityTest]
        public IEnumerator Brew_FirstTimeShowsNewPotion_ThenPotionBrewed()
        {
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(6);
            progress.MarkBrewTutorialDone();
            progress.AddItem(ItemKind.Herb, "moon_mint", 2);
            progress.AddItem(ItemKind.Herb, "crystal_dew", 4);
            WorkshopNavigation.RequestedTab = WorkshopTab.Brew;
            SceneManager.LoadScene(SceneNames.Workshop);
            yield return null;
            yield return null;

            var controller = Object.FindFirstObjectByType<WorkshopController>();
            var popup = Object.FindFirstObjectByType<NewPotionPopup>();
            Assert.IsNotNull(popup, "Workshop phải có màn NewPotionPopup");
            var brewButton = GameObject.Find("BrewButton")?.GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(brewButton, "Không tìm thấy nút Brew");

            for (int round = 0; round < 2; round++)
            {
                controller.Workshop.TryAddIngredient("moon_mint");
                controller.Workshop.TryAddIngredient("crystal_dew");
                controller.Workshop.TryAddIngredient("crystal_dew");
                brewButton.onClick.Invoke();
                yield return null;
                Assert.IsTrue(popup.IsOpen, $"Lần pha {round + 1} phải hiện màn nhận Potion");
                Assert.AreEqual(round == 1, popup.IsBrewedMode, round == 0 ? "Lần đầu là NEW POTION" : "Lần sau là POTION BREWED!");
                float end = Time.realtimeSinceStartup + 1f; // chờ hiệu ứng pha 0.6 s
                while (Time.realtimeSinceStartup < end) yield return null;
                popup.GetComponentInChildren<UnityEngine.UI.Button>(true).onClick.Invoke(); // Claim
                yield return null;
            }
            Assert.AreEqual(2, progress.GetCount(ItemKind.Potion, "cooling_potion"));
        }

        /// <summary>
        /// Lần đầu vào Workshop: bàn tay chỉ lần lượt từng Herb của một công thức rồi nút Brew; lớp phủ tối chặn chạm chỗ khác.
        /// Bấm đúng từng bước thì pha ra Potion, hướng dẫn tắt và không hiện lại.
        /// </summary>
        [UnityTest]
        public IEnumerator BrewTutorial_GuidesHerbsThenBrew_Once()
        {
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(6);
            progress.AddItem(ItemKind.Herb, "moon_mint", 2);
            progress.AddItem(ItemKind.Herb, "dawn_flower", 1);
            progress.AddItem(ItemKind.Herb, "crystal_dew", 4);
            WorkshopNavigation.RequestedTab = WorkshopTab.Brew;
            SceneManager.LoadScene(SceneNames.Workshop);
            yield return null;
            yield return null;

            var controller = Object.FindFirstObjectByType<WorkshopController>();
            BoardTutorial tutorial = controller.BrewTutorial;
            Assert.IsNotNull(tutorial, "Workshop phải có lớp hướng dẫn pha chế");
            Assert.IsTrue(tutorial.IsGuide, "Lần đầu vào Workshop phải hiện hướng dẫn pha chế");
            var dim = tutorial.transform.Find("DimTop").GetComponent<UnityEngine.UI.Image>();
            Assert.IsTrue(dim.raycastTarget, "Lớp phủ tối phải chặn chạm ngoài nút được chỉ");

            int guard = 0;
            while (tutorial.IsGuide && guard++ < 5)
            {
                RectTransform target = tutorial.CurrentGuideTarget;
                Assert.IsNotNull(target, $"Bước {tutorial.GuideStep} phải chỉ vào một nút");
                yield return null; // để vầng sáng bám theo nút
                Vector3 center = target.TransformPoint(target.rect.center);
                Vector3 ringPos = tutorial.transform.Find("Ring").position;
                Assert.Less(Vector2.Distance(center, ringPos), 0.5f * target.rect.height * target.lossyScale.y * 0.1f,
                    $"Bước {tutorial.GuideStep}: vầng sáng phải nằm đúng tâm nút {target.name}");
                target.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
            }
            Assert.IsFalse(tutorial.IsActive, "Pha xong thì hướng dẫn tắt");
            Assert.IsTrue(progress.BrewTutorialDone);
            Assert.IsFalse(dim.raycastTarget, "Xong hướng dẫn thì lớp phủ không chặn chạm nữa");
            int potions = 0;
            foreach (PotionDefinition potion in GameServices.Database.Potions) potions += progress.GetCount(ItemKind.Potion, potion.id);
            Assert.AreEqual(1, potions, "Hướng dẫn phải pha ra đúng 1 Potion");
            Assert.AreEqual(1, progress.GetCount(ItemKind.Potion, WorkshopController.TutorialPotionId), "Hướng dẫn pha Healing Potion");

            controller.ShowTab(WorkshopTab.Brew);
            Assert.IsFalse(tutorial.IsActive, "Hướng dẫn chỉ hiện một lần");
        }
    }
}
