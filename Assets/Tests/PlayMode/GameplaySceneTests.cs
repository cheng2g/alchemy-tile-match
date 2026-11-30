using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Chơi Level 1 qua GameplayController (bấm Tile như người chơi) với save trong bộ nhớ.</summary>
    public sealed class GameplaySceneTests
    {
        [SetUp]
        public void UseMemorySave() => GameServices.UseSaveStorageForTests(new MemorySaveStorage());

        [UnityTest]
        public IEnumerator LevelOne_PlayToWin_GrantsHerbsAndGold()
        {
            Assert.AreEqual(1, GameServices.Progress.CurrentLevel);
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;

            var controller = Object.FindFirstObjectByType<GameplayController>();
            Assert.IsNotNull(controller);
            LevelSession session = controller.Session;
            Assert.IsNotNull(session, "Level 1 phải nạp được");
            Assert.AreEqual(session.Tiles.Count, Object.FindObjectsByType<TileView>(FindObjectsSortMode.None).Length);

            float deadline = Time.realtimeSinceStartup + 30f;
            while (session.State != LevelState.Win && session.State != LevelState.Failed && Time.realtimeSinceStartup < deadline)
            {
                if (session.State == LevelState.Playing)
                {
                    BoardTile next = session.Tiles
                        .Where(session.CanSelect)
                        .OrderByDescending(t => session.Tray.Count(x => x.HerbId == t.HerbId))
                        .First();
                    controller.HandleTileClicked(next.Id);
                }
                yield return null;
            }

            Assert.AreEqual(LevelState.Win, session.State);
            PlayerProgress progress = GameServices.Progress;
            Assert.AreEqual(2, progress.CurrentLevel, "Level 1 đã hoàn thành");
            Assert.AreEqual(GameServices.Database.LevelWinGold, progress.Gold);
            Assert.AreEqual(2, progress.GetCount(ItemKind.Herb, "moon_mint"));
            Assert.AreEqual(2, progress.GetCount(ItemKind.Herb, "dawn_flower"));
        }

        [UnityTest]
        public IEnumerator LeavingLevel_GivesNoReward_AndReloadStartsFresh()
        {
            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession first = controller.Session;

            // Level 1 chỉ có 2 loại Herb nên không thể làm đầy Tray để thua; kiểm tra rời Level giữa chừng:
            // không nhận thưởng, vào lại thì bắt đầu lượt mới.
            controller.HandleTileClicked(first.Tiles.First(first.CanSelect).Id);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, first.Tray.Count);

            SceneManager.LoadScene(SceneNames.Gameplay);
            yield return null;
            yield return null;
            LevelSession second = Object.FindFirstObjectByType<GameplayController>().Session;
            Assert.AreEqual(0, second.Tray.Count);
            Assert.AreEqual(1, GameServices.Progress.CurrentLevel);
            Assert.AreEqual(0, GameServices.Progress.GetCount(ItemKind.Herb, "moon_mint"));
        }
    }
}
