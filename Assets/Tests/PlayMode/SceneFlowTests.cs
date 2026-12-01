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
