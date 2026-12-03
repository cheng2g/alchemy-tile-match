using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>
    /// Ranking: chỉ người chơi thật (người dùng bỏ người chơi ảo 03/12/2026) + dòng "You"; điểm = số Level đã thắng;
    /// cùng Lv thì ai đạt trước đứng trên; bỏ dòng online của chính mình.
    /// </summary>
    public sealed class RankingServiceTests
    {
        private const long Day = 24L * 60L * 60L;
        private GameDatabase database;
        private PlayerProgress progress;
        private DateTime now;
        private RankingService ranking;

        [SetUp]
        public void SetUp()
        {
            database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            progress = new PlayerProgress(null, database);
            now = new DateTime(2026, 12, 3, 9, 0, 0, DateTimeKind.Utc);
            ranking = new RankingService(database, progress, () => now);
        }

        private long Unix(DateTime time) => new DateTimeOffset(time).ToUnixTimeSeconds();

        [Test]
        public void Database_HasLeaderboardId_AndAvatarsForRealPlayers()
        {
            RankingConfig config = database.Ranking;
            Assert.AreEqual("level_ranking", config.leaderboardId);
            Assert.AreEqual(30, config.rowCount);
            Assert.AreEqual(8, config.avatars.Count, "8 avatar có sẵn cho người chơi thật");
            Assert.IsTrue(config.avatars.All(a => a != null));
            Assert.IsNotNull(config.playerAvatar, "Avatar của You");
        }

        [Test]
        public void Offline_OnlyYou_NoFakePlayers()
        {
            List<RankingEntry> entries = ranking.Build();
            Assert.AreEqual(1, entries.Count, "Không có người chơi ảo");
            RankingEntry you = entries[0];
            Assert.IsTrue(you.IsPlayer);
            Assert.AreEqual(RankingService.PlayerDisplayName, you.Name);
            Assert.AreEqual(0, you.Level);
            Assert.AreEqual(1, you.Rank);
        }

        [Test]
        public void SameLevel_EarlierReachRanksHigher()
        {
            progress.SetCurrentLevelForDebug(database.FinalLevel + 1);
            progress.SetLevelReachedUtcForTests(Unix(now));
            var online = new List<OnlineScore>
            {
                new OnlineScore("early", "Early#1", 10, Unix(now) - Day),
                new OnlineScore("late", "Late#2", 10, Unix(now) + Day),
                new OnlineScore("low", "Low#3", 9, Unix(now) - 5 * Day),
            };
            List<RankingEntry> entries = ranking.Build(online, "me");
            Assert.AreEqual(new[] { "Early", RankingService.PlayerDisplayName, "Late", "Low" }, entries.Select(e => e.Name).ToArray());
            Assert.AreEqual(new[] { 1, 2, 3, 4 }, entries.Select(e => e.Rank).ToArray());
        }

        [Test]
        public void OnlinePlayers_AreShown_AndOwnOnlineRowIsSkipped()
        {
            var online = new List<OnlineScore>
            {
                new OnlineScore("me", "Me#1111", 3, Unix(now)),
                new OnlineScore("p1", "Alice#4821", 10, Unix(now) - 10 * Day),
                new OnlineScore("p2", "", 2, Unix(now)),
                new OnlineScore("p3", "Zero", 0, Unix(now)),                   // chưa thắng Level nào: không hiện
            };
            List<RankingEntry> entries = ranking.Build(online, "me");
            Assert.AreEqual(3, entries.Count, "2 người thật + You");
            Assert.AreEqual("Alice", entries[0].Name, "Bỏ '#số', Lv cao nhất đứng đầu");
            Assert.IsTrue(entries[0].IsOnline);
            Assert.IsNotNull(entries[0].Avatar, "Người thật dùng avatar có sẵn");
            Assert.IsTrue(entries.Any(e => e.IsOnline && e.Name == "Player"), "Tên trống hiện Player");
            Assert.AreEqual(1, entries.Count(e => e.IsPlayer), "Không lặp dòng của chính mình");
            Assert.IsFalse(entries.Any(e => e.Name == "Me" || e.Name == "Zero"));
        }

        [Test]
        public void CompleteLevel_StampsReachTime_AndSaveLoadKeepsIt()
        {
            Assert.AreEqual(0, progress.LevelReachedUtc);
            Assert.IsTrue(progress.CompleteLevel(1));
            Assert.Greater(progress.LevelReachedUtc, 0, "Thắng Level ghi mốc đạt Lv");
            progress.SetLevelReachedUtcForTests(1000);
            var loaded = new PlayerProgress(progress.CreateSnapshot(), database);
            Assert.AreEqual(1000, loaded.LevelReachedUtc);
        }

        [Test]
        public void CleanName_StripsUnityHashSuffix()
        {
            Assert.AreEqual("Brave Fox", RankingService.CleanName("Brave Fox#1234"));
            Assert.AreEqual("Player", RankingService.CleanName("  "));
            Assert.AreEqual("#7", RankingService.CleanName("#7"));
        }
    }
}
