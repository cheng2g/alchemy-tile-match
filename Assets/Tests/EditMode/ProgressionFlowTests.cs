using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>
    /// Chơi "thắng" lần lượt Level 1 → 10 qua các dịch vụ (không cần Scene) và kiểm tra mọi thứ mở khóa đúng Level:
    /// Booster (CLAUDE.md mục 6), Workshop và Recipe (mục 7), Level không chơi lại được, Save/Load giữ nguyên tiến trình.
    /// Kèm báo cáo bot chơi thử từng file level.
    /// </summary>
    public sealed class ProgressionFlowTests
    {
        private GameDatabase database;

        [SetUp]
        public void SetUp() => database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);

        private int UnlockedRecipes(WorkshopService workshop) =>
            database.Potions.Count(workshop.IsRecipeUnlocked);

        [Test]
        public void PlayThroughAllTenLevels_UnlocksContentInOrder()
        {
            var progress = new PlayerProgress(null, database);
            var boosters = new BoosterService(database, progress);
            var workshop = new WorkshopService(database, progress);
            Assert.AreEqual(1, progress.CurrentLevel, "Người chơi mới bắt đầu ở Level 1");
            Assert.IsFalse(workshop.IsWorkshopUnlocked);

            var introducedSoFar = new HashSet<string>();
            for (int level = 1; level <= 10; level++)
            {
                Assert.AreEqual(level, progress.CurrentLevel);
                Assert.IsTrue(progress.IsLevelPlayable(level), $"Level {level} chơi được");
                Assert.IsFalse(progress.IsLevelPlayable(level + 1), "Level sau chưa mở (mở tuần tự)");

                // Vào Level: Booster có unlockLevel <= level được mở và hiện popup giới thiệu đúng 1 lần.
                string[] expectedPending = database.Boosters
                    .Where(b => b.unlockLevel <= level && !introducedSoFar.Contains(b.id))
                    .Select(b => b.id).ToArray();
                CollectionAssert.AreEquivalent(expectedPending, boosters.GetPendingIntroductions().Select(b => b.id).ToArray(),
                    $"Level {level}: Booster cần giới thiệu");
                foreach (BoosterDefinition booster in database.Boosters)
                    Assert.AreEqual(booster.unlockLevel <= level, boosters.IsUnlocked(booster), $"Level {level}: {booster.id} mở khóa");
                foreach (string id in expectedPending)
                {
                    Assert.IsTrue(boosters.Introduce(id), $"Giới thiệu {id}");
                    Assert.AreEqual(1, boosters.GetCount(id), $"{id} được tặng 1 lượt dùng thử");
                    introducedSoFar.Add(id);
                }
                Assert.AreEqual(0, boosters.GetPendingIntroductions().Count, "Giới thiệu xong thì hết chờ");

                // Thắng Level: Herb ghi vào kho, Level hoàn thành không chơi lại được.
                progress.AddItem(ItemKind.Herb, "moon_mint", 3);
                Assert.IsTrue(progress.CompleteLevel(level), $"Hoàn thành Level {level}");
                Assert.IsFalse(progress.IsLevelPlayable(level), $"Level {level} đã hoàn thành không chơi lại");
                Assert.IsFalse(progress.CompleteLevel(level), "Hoàn thành lần hai bị từ chối");

                Assert.AreEqual(level >= 5, workshop.IsWorkshopUnlocked, $"Sau Level {level}: Workshop");
                int expectedRecipes = level >= 7 ? 10 : level == 6 ? 8 : level == 5 ? 6 : 0;
                Assert.AreEqual(expectedRecipes, UnlockedRecipes(workshop), $"Sau Level {level}: số Recipe đã mở");
                Assert.AreEqual(level == 10, progress.IsFinished, "Chỉ qua Level 10 mới hết game");
            }
            Assert.AreEqual(30, progress.GetCount(ItemKind.Herb, "moon_mint"), "Herb nhận qua 10 Level còn nguyên");
        }

        [Test]
        public void SaveAndLoad_AfterEachLevel_KeepsProgress()
        {
            var progress = new PlayerProgress(null, database);
            var boosters = new BoosterService(database, progress);
            for (int level = 1; level <= 10; level++)
            {
                foreach (BoosterDefinition booster in boosters.GetPendingIntroductions())
                    boosters.Introduce(booster.id);
                progress.AddItem(ItemKind.Herb, "dawn_flower", 2);
                progress.AddGold(10);
                Assert.IsTrue(progress.CompleteLevel(level));

                string json = SaveSerializer.ToJson(progress.CreateSnapshot());
                Assert.IsTrue(SaveSerializer.TryFromJson(json, out SaveData data, out string error), $"Level {level}: {error}");
                var loaded = new PlayerProgress(data, database);
                Assert.AreEqual(progress.HighestCompletedLevel, loaded.HighestCompletedLevel, $"Level {level}: Level đã qua");
                Assert.AreEqual(progress.CurrentLevel, loaded.CurrentLevel);
                Assert.AreEqual(progress.Gold, loaded.Gold, "Gold");
                Assert.AreEqual(progress.GetCount(ItemKind.Herb, "dawn_flower"), loaded.GetCount(ItemKind.Herb, "dawn_flower"), "Herb");
                foreach (BoosterDefinition booster in database.Boosters)
                {
                    Assert.AreEqual(progress.GetCount(ItemKind.Booster, booster.id), loaded.GetCount(ItemKind.Booster, booster.id),
                        $"Booster {booster.id}");
                    Assert.AreEqual(progress.IsBoosterIntroduced(booster.id), loaded.IsBoosterIntroduced(booster.id),
                        $"Đã giới thiệu {booster.id}");
                }
                Assert.AreEqual(progress.Lives, loaded.Lives, "Life");
            }
        }

        [Test]
        public void EveryLevelFile_PlaysToAnEnd_AndReportsBotResult()
        {
            var report = new List<string>();
            for (int level = 1; level <= 10; level++)
            {
                var errors = new List<string>();
                Assert.IsTrue(LevelLoader.TryLoad(level, database, out LevelDefinition definition, errors),
                    $"Level {level}:\n" + string.Join("\n", errors));
                var session = new LevelSession(definition);
                // Mỗi loại Herb phải ghép được hết: số Tile chia hết 3 (LevelParser đã chặn), tổng Tile > 0.
                Assert.AreEqual(0, definition.Tiles.Count % 3, $"Level {level}: tổng Tile chia hết 3");
                LevelState result = LevelDataTests.GreedyPlay(definition);
                Assert.That(result == LevelState.Win || result == LevelState.Failed, $"Level {level}: bot phải chơi tới lúc kết thúc, ra {result}");
                int herbTypes = definition.Tiles.Select(t => t.HerbId).Distinct().Count();
                int glue = session.Tiles.Count(t => t.GluePartner != null);
                report.Add($"Level {level}: {definition.Tiles.Count} Tile, {herbTypes} loại Herb, {glue} Tile Glue → bot đơn giản {(result == LevelState.Win ? "THẮNG" : "THUA")}");
            }
            Debug.Log("[LevelReport] Bot tham lam chơi từng file level (chỉ để tham khảo, không phải độ khó thật):\n" + string.Join("\n", report));
        }
    }
}
