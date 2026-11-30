using System;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra hệ thống Life (quyết định 30/11/2026) với đồng hồ giả.</summary>
    public sealed class LifeServiceTests
    {
        private GameDatabase database;
        private PlayerProgress progress;
        private DateTime now;
        private LifeService lives;

        [SetUp]
        public void SetUp()
        {
            database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            progress = new PlayerProgress(null, database);
            now = new DateTime(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);
            lives = new LifeService(database, progress, () => now);
        }

        [Test]
        public void NewPlayer_HasFiveLives_Full()
        {
            Assert.AreEqual(5, lives.Lives);
            Assert.IsTrue(lives.IsFull);
            Assert.AreEqual(0, lives.SecondsUntilNextLife);
        }

        [Test]
        public void LoseLife_StartsThirtyMinuteTimer()
        {
            Assert.IsTrue(lives.TryLoseLife());
            Assert.AreEqual(4, lives.Lives);
            Assert.AreEqual(30 * 60, lives.SecondsUntilNextLife);
        }

        [Test]
        public void Regen_OneLifeEveryThirtyMinutes_KeepsRemainder()
        {
            lives.TryLoseLife();
            lives.TryLoseLife();
            lives.TryLoseLife(); // 2 Life
            now = now.AddMinutes(65);
            Assert.AreEqual(4, lives.Lives);
            Assert.AreEqual(25 * 60, lives.SecondsUntilNextLife, "5 phút lẻ được giữ cho Life tiếp theo");
            now = now.AddHours(5);
            Assert.AreEqual(5, lives.Lives);
            Assert.AreEqual(0, progress.LifeRegenStartUtc);
        }

        [Test]
        public void SecondLossDoesNotResetTimer()
        {
            lives.TryLoseLife();
            now = now.AddMinutes(10);
            lives.TryLoseLife();
            Assert.AreEqual(20 * 60, lives.SecondsUntilNextLife);
        }

        [Test]
        public void ZeroLives_CannotLoseMore()
        {
            for (int i = 0; i < 5; i++) lives.TryLoseLife();
            Assert.IsFalse(lives.HasLife);
            Assert.IsFalse(lives.TryLoseLife());
        }

        [Test]
        public void Refill_CostsGold_FillsToMax()
        {
            for (int i = 0; i < 5; i++) lives.TryLoseLife();
            Assert.AreEqual(LifeRefillResult.NotEnoughGold, lives.TryRefill());
            Assert.AreEqual(0, lives.Lives);

            progress.AddGold(300);
            Assert.AreEqual(LifeRefillResult.Refilled, lives.TryRefill());
            Assert.AreEqual(5, lives.Lives);
            Assert.AreEqual(50, progress.Gold);
            Assert.AreEqual(LifeRefillResult.AlreadyFull, lives.TryRefill());
            Assert.AreEqual(50, progress.Gold, "Đầy rồi thì không trừ Gold");
        }

        [Test]
        public void ClockMovedBackwards_RestartsTimerInsteadOfGivingLives()
        {
            lives.TryLoseLife();
            now = now.AddHours(-3);
            Assert.AreEqual(4, lives.Lives);
            Assert.AreEqual(30 * 60, lives.SecondsUntilNextLife);
        }

        [Test]
        public void Lives_AreSaved_AndOldSaveWithoutLivesIsFull()
        {
            lives.TryLoseLife();
            string json = SaveSerializer.ToJson(progress.CreateSnapshot());
            Assert.IsTrue(SaveSerializer.TryFromJson(json, out SaveData data, out _));
            var restored = new PlayerProgress(data, database);
            Assert.AreEqual(4, restored.Lives);
            Assert.AreEqual(progress.LifeRegenStartUtc, restored.LifeRegenStartUtc);

            Assert.IsTrue(SaveSerializer.TryFromJson("{\"saveVersion\":1,\"gold\":5}", out SaveData old, out _));
            Assert.AreEqual(5, new PlayerProgress(old, database).Lives);
        }

        [Test]
        public void Database_LifeSettingsMatchDecision()
        {
            Assert.AreEqual(5, database.MaxLives);
            Assert.AreEqual(30, database.LifeRegenMinutes);
            Assert.AreEqual(250, database.LifeRefillCost);
        }

        [Test]
        public void Countdown_Format()
        {
            Assert.AreEqual("29:05", LifeService.FormatCountdown(29 * 60 + 5));
            Assert.AreEqual("00:00", LifeService.FormatCountdown(-3));
        }
    }
}
