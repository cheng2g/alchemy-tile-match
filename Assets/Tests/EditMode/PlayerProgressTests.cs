using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    public sealed class PlayerProgressTests
    {
        private FakeCatalog catalog;

        [SetUp]
        public void SetUp() => catalog = new FakeCatalog();

        [Test]
        public void NewProgress_StartsAtLevelOneWithStartingValues()
        {
            catalog.StartingGold = 25;
            catalog.StartingBoosterCount = 2;
            var progress = new PlayerProgress(null, catalog);

            Assert.AreEqual(1, progress.CurrentLevel);
            Assert.AreEqual(25, progress.Gold);
            Assert.AreEqual(2, progress.GetCount(ItemKind.Booster, "undo"));
            Assert.AreEqual(0, progress.GetCount(ItemKind.Herb, "moon_mint"));
        }

        [Test]
        public void CompleteLevel_OnlyCurrentLevel_AndCompletedLevelIsNotReplayable()
        {
            var progress = new PlayerProgress(null, catalog);
            LogAssert.Expect(LogType.Warning, new Regex("Không thể hoàn thành Level 2"));
            Assert.IsFalse(progress.CompleteLevel(2));

            Assert.IsTrue(progress.CompleteLevel(1));
            Assert.AreEqual(2, progress.CurrentLevel);
            Assert.IsTrue(progress.IsLevelCompleted(1));
            Assert.IsFalse(progress.IsLevelPlayable(1));
            Assert.IsTrue(progress.IsLevelPlayable(2));
        }

        [Test]
        public void FinishingLastLevel_MarksFinished()
        {
            var progress = new PlayerProgress(null, catalog);
            progress.SetCurrentLevelForDebug(10);
            Assert.IsTrue(progress.CompleteLevel(10));
            Assert.IsTrue(progress.IsFinished);
            Assert.IsFalse(progress.IsLevelPlayable(11));
        }

        [Test]
        public void HasReachedLevel_CountsCurrentLevel()
        {
            var progress = new PlayerProgress(null, catalog);
            progress.SetCurrentLevelForDebug(5);
            Assert.IsTrue(progress.HasReachedLevel(5));
            Assert.IsFalse(progress.HasReachedLevel(6));
        }

        [Test]
        public void TrySpend_NotEnough_ReturnsFalseAndKeepsValues()
        {
            var progress = new PlayerProgress(null, catalog);
            progress.AddGold(50);
            progress.AddItem(ItemKind.Herb, "moon_mint", 1);

            Assert.IsFalse(progress.TrySpendGold(60));
            Assert.IsFalse(progress.TrySpendItem(ItemKind.Herb, "moon_mint", 2));
            Assert.AreEqual(50, progress.Gold);
            Assert.AreEqual(1, progress.GetCount(ItemKind.Herb, "moon_mint"));

            Assert.IsTrue(progress.TrySpendGold(50));
            Assert.AreEqual(0, progress.Gold);
        }

        [Test]
        public void InvalidChanges_AreRejected()
        {
            var progress = new PlayerProgress(null, catalog);
            LogAssert.Expect(LogType.Warning, new Regex("không có trong dữ liệu"));
            Assert.IsFalse(progress.AddItem(ItemKind.Herb, "unknown_herb", 1));
            LogAssert.Expect(LogType.Warning, new Regex("không hợp lệ"));
            Assert.IsFalse(progress.AddItem(ItemKind.Herb, "moon_mint", -3));
            LogAssert.Expect(LogType.Warning, new Regex("không hợp lệ"));
            Assert.IsFalse(progress.AddGold(0));
            Assert.AreEqual(0, progress.GetCount(ItemKind.Herb, "moon_mint"));
        }

        [Test]
        public void AddGold_DoesNotOverflow()
        {
            var progress = new PlayerProgress(null, catalog);
            progress.SetGoldForDebug(int.MaxValue - 1);
            progress.AddGold(100);
            Assert.AreEqual(int.MaxValue, progress.Gold);
        }

        [Test]
        public void LoadingDirtySave_IsSanitized()
        {
            var data = new SaveData
            {
                saveVersion = 1,
                highestCompletedLevel = 99,
                gold = -5,
                herbs = new List<ItemCount>
                {
                    new ItemCount("moon_mint", 2), new ItemCount("moon_mint", 3),
                    new ItemCount("dawn_flower", -4), new ItemCount("removed_herb", 7), null
                },
                potions = null,
                audio = new AudioSettingsData { musicVolume = 3f, sfxVolume = -1f }
            };

            LogAssert.Expect(LogType.Warning, new Regex("Level trong save không hợp lệ"));
            LogAssert.Expect(LogType.Warning, new Regex("removed_herb"));
            var progress = new PlayerProgress(data, catalog);

            Assert.AreEqual(10, progress.HighestCompletedLevel);
            Assert.AreEqual(0, progress.Gold);
            Assert.AreEqual(5, progress.GetCount(ItemKind.Herb, "moon_mint"));
            Assert.AreEqual(0, progress.GetCount(ItemKind.Herb, "dawn_flower"));
            Assert.AreEqual(1f, progress.MusicVolume);
            Assert.AreEqual(0f, progress.SfxVolume);
        }

        [Test]
        public void Changed_IsRaisedOnValidChangeOnly()
        {
            var progress = new PlayerProgress(null, catalog);
            int calls = 0;
            progress.Changed += () => calls++;

            progress.AddGold(10);
            progress.TrySpendGold(100);
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void Snapshot_RoundTripsThroughSerializer()
        {
            var progress = new PlayerProgress(null, catalog);
            progress.CompleteLevel(1);
            progress.AddGold(120);
            progress.AddItem(ItemKind.Potion, "healing_potion", 2);
            progress.AddItem(ItemKind.Booster, "shuffle", 3);
            progress.SetAudioSettings(false, true, 0.2f, 0.9f);

            string json = SaveSerializer.ToJson(progress.CreateSnapshot());
            Assert.IsTrue(SaveSerializer.TryFromJson(json, out SaveData loaded, out _));
            var restored = new PlayerProgress(loaded, catalog);

            Assert.AreEqual(2, restored.CurrentLevel);
            Assert.AreEqual(120, restored.Gold);
            Assert.AreEqual(2, restored.GetCount(ItemKind.Potion, "healing_potion"));
            Assert.AreEqual(3, restored.GetCount(ItemKind.Booster, "shuffle"));
            Assert.IsFalse(restored.MusicEnabled);
            Assert.AreEqual(0.9f, restored.SfxVolume, 0.0001f);
        }
    }
}
