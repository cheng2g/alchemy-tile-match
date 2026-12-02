using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra nhanh luồng scene: Boot tự vào MainMenu, mọi scene mở được và dịch vụ luôn sẵn sàng.</summary>
    public sealed class SceneFlowTests
    {
        [UnityTest]
        public IEnumerator Boot_InitializesServices_AndOpensMainMenu()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return WaitForScene(SceneNames.MainMenu);

            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name);
            Assert.IsTrue(GameServices.IsInitialized);
            Assert.IsNotNull(GameServices.Progress);
            Assert.IsTrue(GameServices.Save.WritingEnabled, "GameDatabase phải nạp được để Save hoạt động.");
            Assert.AreEqual(1, Object.FindObjectsByType<GameServicesHost>(FindObjectsSortMode.None).Length,
                "Chỉ được có một [GameServices].");
        }

        [UnityTest]
        public IEnumerator LoadWithLoadingScreen_ShowsBoot_ThenOpensTarget()
        {
            GameServices.EnsureInitialized();
            GameServices.Progress.MarkTutorialDone();
            Assert.IsTrue(GameServices.Scenes.LoadWithLoadingScreen(SceneNames.Gameplay));
            yield return WaitForScene(SceneNames.Boot);
            Assert.IsNotNull(Object.FindFirstObjectByType<BootController>(), "Phải đi qua màn Loading");
            yield return WaitForScene(SceneNames.Gameplay);
            Assert.AreEqual(SceneNames.Gameplay, SceneManager.GetActiveScene().name);
            Assert.AreEqual(1, Object.FindObjectsByType<GameServicesHost>(FindObjectsSortMode.None).Length,
                "Qua lại màn Loading không được tạo thêm [GameServices].");
            Assert.IsNull(GameServices.Scenes.TakeSceneAfterLoading(), "Scene đích chỉ dùng một lần");
        }

        [UnityTest]
        public IEnumerator EveryScene_LoadsThroughSceneLoader()
        {
            GameServices.EnsureInitialized();
            foreach (string sceneName in new[] { SceneNames.Gameplay, SceneNames.Workshop, SceneNames.Store, SceneNames.MainMenu })
            {
                Assert.IsTrue(GameServices.Scenes.Load(sceneName), sceneName);
                yield return WaitForScene(sceneName);
                Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
                if (sceneName == SceneNames.Gameplay)
                    Assert.IsNotNull(Object.FindFirstObjectByType<GameplayController>(), sceneName);
                else if (sceneName == SceneNames.Workshop)
                    Assert.IsNotNull(Object.FindFirstObjectByType<WorkshopController>(), sceneName);
                else if (sceneName == SceneNames.MainMenu)
                    Assert.IsNotNull(Object.FindFirstObjectByType<MainMenuController>(), sceneName);
                else if (sceneName == SceneNames.Store)
                    Assert.IsNotNull(Object.FindFirstObjectByType<StoreController>(), sceneName);
                else
                    Assert.IsNotNull(Object.FindFirstObjectByType<PlaceholderScreen>(), sceneName);
            }
            Assert.AreEqual(1, Object.FindObjectsByType<GameServicesHost>(FindObjectsSortMode.None).Length);
        }

        /// <summary>
        /// Thanh điều hướng: thứ tự Shop, Inventory, Home, Workshop, Ranking; Workshop khóa đến khi thắng Level 5,
        /// Ranking khóa đến khi thắng Level 10 (không bấm được, hiện ổ khóa).
        /// </summary>
        [UnityTest]
        public IEnumerator NavigationBar_OrderAndLocks()
        {
            GameServices.UseSaveStorageForTests(new MemorySaveStorage());
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return null;
            yield return null;
            var nav = Object.FindFirstObjectByType<NavigationBarView>();
            Transform bar = nav.transform;
            string[] expected = { "ShopTab", "InventoryTab", "HomeTab", "WorkshopTab", "RankingTab" };
            float lastX = float.MinValue;
            foreach (string tabName in expected)
            {
                var tab = (RectTransform)bar.Find(tabName);
                Assert.IsNotNull(tab, tabName);
                Assert.Greater(tab.anchoredPosition.x, lastX, $"{tabName} nằm bên phải tab trước");
                lastX = tab.anchoredPosition.x;
            }

            void AssertLocked(string tabName, bool locked)
            {
                Transform tab = bar.Find(tabName);
                Assert.AreEqual(!locked, tab.GetComponent<UnityEngine.UI.Button>().interactable, $"{tabName} bấm được");
                Assert.AreEqual(locked, tab.Find("Lock").gameObject.activeSelf, $"{tabName} hiện ổ khóa");
                Assert.AreEqual(!locked, tab.Find("Icon").gameObject.activeSelf, $"{tabName}: khóa thì ẩn icon");
            }

            AssertLocked("WorkshopTab", true);
            AssertLocked("RankingTab", true);
            AssertLocked("InventoryTab", false);

            GameServices.Progress.SetCurrentLevelForDebug(6); // đã thắng Level 5
            nav.RefreshLocks();
            AssertLocked("WorkshopTab", false);
            AssertLocked("RankingTab", true);

            GameServices.Progress.SetCurrentLevelForDebug(11); // đã thắng Level 10
            nav.RefreshLocks();
            AssertLocked("RankingTab", false);
        }

        /// <summary>Chờ tới khi scene chỉ định được kích hoạt (tối đa 10 giây).</summary>
        private static IEnumerator WaitForScene(string sceneName)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while ((SceneManager.GetActiveScene().name != sceneName || GameServices.Scenes.IsLoading)
                   && Time.realtimeSinceStartup < deadline)
                yield return null;
        }
    }
}
