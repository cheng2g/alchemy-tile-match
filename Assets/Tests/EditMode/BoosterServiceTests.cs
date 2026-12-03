using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra mua Booster, mở khóa, tặng lượt khi giới thiệu.</summary>
    public sealed class BoosterServiceTests
    {
        private GameDatabase database;
        private PlayerProgress progress;
        private BoosterService boosters;

        [SetUp]
        public void SetUp()
        {
            database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            progress = new PlayerProgress(null, database);
            boosters = new BoosterService(database, progress);
        }

        [Test]
        public void NewPlayer_HasZeroBoosters()
        {
            foreach (BoosterDefinition booster in database.Boosters)
                Assert.AreEqual(0, boosters.GetCount(booster.id), booster.id);
        }

        [Test]
        public void Unlock_WhenEnteringUnlockLevel()
        {
            progress.SetCurrentLevelForDebug(5);
            Assert.IsFalse(boosters.IsUnlocked(BoosterIds.Undo));
            progress.SetCurrentLevelForDebug(6); // đang chơi Level 6
            Assert.IsTrue(boosters.IsUnlocked(BoosterIds.Undo));
            Assert.IsFalse(boosters.IsUnlocked(BoosterIds.Shuffle));
        }

        [Test]
        public void Introduce_GivesOneUseOnlyOnce()
        {
            progress.SetCurrentLevelForDebug(7);
            CollectionAssert.AreEqual(new[] { "undo", "shuffle" },
                boosters.GetPendingIntroductions().ConvertAll(b => b.id));
            Assert.IsTrue(boosters.Introduce(BoosterIds.Undo));
            Assert.IsFalse(boosters.Introduce(BoosterIds.Undo));
            Assert.AreEqual(1, boosters.GetCount(BoosterIds.Undo));
            Assert.AreEqual(1, boosters.GetPendingIntroductions().Count);
        }

        [Test]
        public void Buy_SpendsGold_GivesThree()
        {
            progress.SetCurrentLevelForDebug(6);
            progress.AddGold(100);
            Assert.AreEqual(BoosterPurchaseResult.Bought, boosters.TryBuy(BoosterIds.Undo));
            Assert.AreEqual(40, progress.Gold);
            Assert.AreEqual(3, boosters.GetCount(BoosterIds.Undo));
        }

        [Test]
        public void Buy_NotEnoughGoldOrLocked_ChangesNothing()
        {
            progress.SetCurrentLevelForDebug(6);
            progress.AddGold(50);
            Assert.AreEqual(BoosterPurchaseResult.NotEnoughGold, boosters.TryBuy(BoosterIds.Undo));
            Assert.AreEqual(BoosterPurchaseResult.Locked, boosters.TryBuy(BoosterIds.ExtraSlot));
            Assert.AreEqual(50, progress.Gold);
            Assert.AreEqual(0, boosters.GetCount(BoosterIds.Undo));
        }

        [Test]
        public void Consume_NeedsCount()
        {
            progress.SetCurrentLevelForDebug(6);
            Assert.IsFalse(boosters.TryConsume(BoosterIds.Undo));
            boosters.Introduce(BoosterIds.Undo);
            Assert.IsTrue(boosters.TryConsume(BoosterIds.Undo));
            Assert.AreEqual(0, boosters.GetCount(BoosterIds.Undo));
        }

        [Test]
        public void IntroducedBoosters_AreSaved()
        {
            progress.SetCurrentLevelForDebug(6);
            boosters.Introduce(BoosterIds.Undo);
            Assert.IsTrue(SaveSerializer.TryFromJson(SaveSerializer.ToJson(progress.CreateSnapshot()), out SaveData data, out _));
            Assert.IsTrue(new PlayerProgress(data, database).IsBoosterIntroduced(BoosterIds.Undo));
        }

        [Test]
        public void Tutorial_NeededAfterIntroduction_UntilCompleted_AndSaved()
        {
            progress.SetCurrentLevelForDebug(6);
            BoosterDefinition undo = database.GetBooster(BoosterIds.Undo);
            Assert.IsFalse(boosters.NeedsTutorial(undo), "Chưa giới thiệu (chưa tặng lượt) thì chưa hướng dẫn");
            boosters.Introduce(BoosterIds.Undo);
            Assert.IsTrue(boosters.NeedsTutorial(undo), "Có lượt tặng thì cần hướng dẫn");
            Assert.IsTrue(boosters.CompleteTutorial(BoosterIds.Undo));
            Assert.IsFalse(boosters.NeedsTutorial(undo), "Xong rồi thì không hướng dẫn lại");
            Assert.IsTrue(SaveSerializer.TryFromJson(SaveSerializer.ToJson(progress.CreateSnapshot()), out SaveData data, out _));
            Assert.IsTrue(new PlayerProgress(data, database).IsBoosterTutorialDone(BoosterIds.Undo), "Lưu vào save");
        }

        [Test]
        public void Tutorial_NotNeededWithoutUses()
        {
            progress.SetCurrentLevelForDebug(6);
            boosters.Introduce(BoosterIds.Undo);
            boosters.TryConsume(BoosterIds.Undo);
            Assert.IsFalse(boosters.NeedsTutorial(database.GetBooster(BoosterIds.Undo)), "Hết lượt thì không có gì để chỉ");
        }

        [Test]
        public void EveryBoosterHasSymbolOnlyIcon()
        {
            foreach (BoosterDefinition booster in database.Boosters)
            {
                Assert.IsNotNull(booster.icon, booster.id);
                StringAssert.StartsWith("ICO_Booster_", booster.icon.name, $"{booster.id} phải dùng icon chỉ có ký hiệu, không dùng ảnh nút có số 3");
            }
        }

        [Test]
        public void EveryBoosterHasDescription()
        {
            foreach (BoosterDefinition booster in database.Boosters)
                Assert.IsFalse(string.IsNullOrWhiteSpace(booster.description), booster.id);
        }
    }
}
