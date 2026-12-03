using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Login Reward 7 ngày và Daily Quest 7 ngày (docs/DAILY_QUEST.md): nhận quà, tiến độ, thay nhiệm vụ, quy đổi Gold, mốc điểm, Save/Load.</summary>
    public sealed class EngagementServicesTests
    {
        private GameDatabase database;
        private PlayerProgress progress;
        private DateTime now;
        private LoginRewardService login;
        private DailyTaskService tasks;

        [SetUp]
        public void SetUp()
        {
            database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            progress = new PlayerProgress(null, database);
            now = new DateTime(2026, 12, 2, 9, 0, 0);
            login = new LoginRewardService(database, progress, () => now);
            tasks = new DailyTaskService(database, progress, () => now);
        }

        private void NextDay(int days = 1) => now = now.Date.AddDays(days).AddHours(9);

        // ================= Login Reward =================

        [Test]
        public void Login_NewPlayer_DayOneIsToday_AndClaimGivesItsReward()
        {
            Assert.AreEqual(7, login.DayCount);
            Assert.IsTrue(login.CanClaim);
            Assert.AreEqual(LoginDayState.Today, login.GetState(1));
            Assert.AreEqual(LoginDayState.Locked, login.GetState(2));

            int gold = progress.Gold;
            Assert.IsTrue(login.TryClaim(out IReadOnlyList<RewardItem> rewards));
            Assert.AreEqual(RewardKind.Gold, rewards[0].kind);
            Assert.AreEqual(gold + rewards[0].amount, progress.Gold, "Day 1 cộng Gold");
            Assert.IsTrue(login.ClaimedToday);
            Assert.IsFalse(login.CanClaim);
            Assert.IsFalse(login.TryClaim(out _), "Mỗi ngày chỉ nhận 1 lần");
            Assert.AreEqual(LoginDayState.Claimed, login.GetState(1));
            Assert.AreEqual(LoginDayState.Locked, login.GetState(2), "Hôm nay đã nhận thì ngày sau chưa mở");
        }

        [Test]
        public void Login_NextDayOpensDayTwo_AndMissedDaysKeepTheStreak()
        {
            Assert.IsTrue(login.TryClaim(out _));
            NextDay();
            Assert.IsTrue(login.CanClaim);
            Assert.AreEqual(LoginDayState.Claimed, login.GetState(1));
            Assert.AreEqual(LoginDayState.Today, login.GetState(2));
            Assert.IsTrue(login.TryClaim(out IReadOnlyList<RewardItem> day2));
            Assert.AreEqual(BoosterIds.Undo, day2[0].boosterId, "Day 2 = Undo (Figma)");
            Assert.AreEqual(1, progress.GetCount(ItemKind.Booster, BoosterIds.Undo), "Booster vào kho dù chưa tới Level mở khóa");

            NextDay(5); // bỏ lỡ 4 ngày: giữ chuỗi, ngày kế vẫn là Day 3
            Assert.AreEqual(LoginDayState.Today, login.GetState(3), "Bỏ lỡ ngày không reset chuỗi");
            Assert.IsTrue(login.TryClaim(out IReadOnlyList<RewardItem> day3));
            Assert.AreEqual(BoosterIds.Shuffle, day3[0].boosterId);
        }

        [Test]
        public void Login_AfterDaySeven_CycleRestartsFromDayOne()
        {
            for (int day = 1; day <= 7; day++)
            {
                Assert.IsTrue(login.TryClaim(out IReadOnlyList<RewardItem> rewards), $"Day {day}");
                if (day == 7)
                {
                    Assert.AreEqual(2, rewards.Count, "Day 7 có 2 phần thưởng (Gold + Magic Match)");
                    Assert.AreEqual(500, rewards.First(r => r.kind == RewardKind.Gold).amount);
                }
                if (day < 7) NextDay();
            }
            for (int day = 1; day <= 7; day++)
                Assert.AreEqual(LoginDayState.Claimed, login.GetState(day), "Nhận xong Day 7 thì hiện đủ 7 ô đã nhận trong hôm đó");
            Assert.IsFalse(login.CanClaim);

            NextDay();
            Assert.IsTrue(login.CanClaim);
            Assert.AreEqual(LoginDayState.Today, login.GetState(1), "Vòng mới bắt đầu lại từ Day 1");
            for (int day = 2; day <= 7; day++) Assert.AreEqual(LoginDayState.Locked, login.GetState(day));
        }

        // ================= Daily Quest (docs/DAILY_QUEST.md) =================

        private DailyTaskView Quest(int day, string id) => tasks.GetTasks(day).First(t => t.Definition.id == id);

        /// <summary>Hoàn thành mọi nhiệm vụ của hôm nay bằng cách báo đủ tiến độ cho từng loại.</summary>
        private void CompleteAllToday()
        {
            foreach (DailyTaskView task in tasks.GetTasks(tasks.CurrentDay)) tasks.Report(task.Definition.type, task.Target);
        }

        [Test]
        public void Quest_StartsOnFirstOpen_DayOneWithTimerAndLockedFutureDays()
        {
            Assert.IsFalse(tasks.IsStarted, "Chưa mở popup thì sự kiện chưa bắt đầu");
            Assert.IsFalse(tasks.Report(DailyTaskType.MatchTiles, 3), "Chưa bắt đầu thì không cộng tiến độ");

            tasks.StartIfNeeded();
            Assert.IsTrue(tasks.IsStarted);
            Assert.AreEqual(1, tasks.CurrentDay);
            Assert.AreEqual(TaskDayState.Current, tasks.GetDayState(1));
            for (int day = 2; day <= 7; day++) Assert.AreEqual(TaskDayState.Locked, tasks.GetDayState(day));
            Assert.AreEqual(4, tasks.GetTasks(1).Count);
            Assert.AreEqual(0, tasks.Flowers);
            // 9h sáng ngày 1: còn 6 ngày 15 giờ tới hết Ngày 7.
            Assert.AreEqual(6, tasks.TimeLeftInWeek.Days);
            Assert.AreEqual(15, tasks.TimeLeftInWeek.Hours);
        }

        [Test]
        public void Quest_MatchAddsThreeTiles_PlayLevelCountsRetry_OnlyToday()
        {
            tasks.StartIfNeeded();
            for (int i = 0; i < 4; i++) tasks.Report(DailyTaskType.MatchTiles, 3); // 4 lần ghép 3
            Assert.AreEqual(12, Quest(1, "d1q1").Progress, "Mỗi lần ghép 3 cộng 3 Tile");
            tasks.Report(DailyTaskType.MatchTiles, 30);
            Assert.AreEqual(15, Quest(1, "d1q1").Progress, "Tiến độ không vượt mục tiêu");

            tasks.Report(DailyTaskType.PlayLevel); // vào Level
            tasks.Report(DailyTaskType.PlayLevel); // Chơi lại sau khi thua
            Assert.IsTrue(Quest(1, "d1q2").Completed);

            NextDay();
            Assert.AreEqual(2, tasks.CurrentDay);
            tasks.Report(DailyTaskType.PlayLevel);
            Assert.AreEqual(1, Quest(2, "d2q4").Progress, "Tiến độ cộng cho nhiệm vụ của hôm nay");
            Assert.AreEqual(0, Quest(1, "d1q3").Progress, "Ngày cũ không cộng thêm");
        }

        [Test]
        public void Quest_PointsOnlyAfterClaim_AndClaimOnce()
        {
            tasks.StartIfNeeded();
            tasks.Report(DailyTaskType.CompleteLevels);
            Assert.AreEqual(0, tasks.Flowers, "Xong nhiệm vụ chưa cộng điểm khi chưa bấm Nhận");
            Assert.IsFalse(tasks.TryClaimTask(1, "d1q1", out _), "Chưa đủ tiến độ thì không nhận được");

            int gold = progress.Gold;
            Assert.IsTrue(tasks.TryClaimTask(1, "d1q3", out _));
            Assert.AreEqual(25, tasks.Flowers, "Hoàn thành 1 Level = 25 điểm");
            Assert.AreEqual(gold + 50, progress.Gold, "và 50 Gold");
            Assert.IsTrue(Quest(1, "d1q3").Claimed);
            Assert.IsFalse(tasks.TryClaimTask(1, "d1q3", out _), "Không nhận 2 lần");
            Assert.AreEqual(25, tasks.Flowers);
            Assert.IsFalse(tasks.TryClaimTask(3, "d3q3", out _), "Ngày chưa tới không nhận được");
        }

        [Test]
        public void Quest_LockedBoosterReward_IsPaidInGold()
        {
            tasks.StartIfNeeded();
            // Người chơi mới: d2q1 thưởng Magic Match (mở ở Level 9) → 80 Gold.
            NextDay();
            tasks.Report(DailyTaskType.MatchTiles, 30);
            DailyTaskView quest = Quest(2, "d2q1");
            RewardItem item = quest.Rewards.First(r => r.kind != RewardKind.Flower);
            Assert.AreEqual(RewardKind.Gold, item.kind, "Booster chưa mở khóa hiện và trao dưới dạng Gold");
            Assert.AreEqual(80, item.amount, "Magic Match 1 lượt = 80 Gold");
            int gold = progress.Gold;
            int magic = progress.GetCount(ItemKind.Booster, BoosterIds.MagicMatch);
            Assert.IsTrue(tasks.TryClaimTask(2, "d2q1", out _));
            Assert.AreEqual(gold + 80, progress.Gold);
            Assert.AreEqual(magic, progress.GetCount(ItemKind.Booster, BoosterIds.MagicMatch), "Không thêm lượt Booster chưa mở");

            // Giá 1 lượt của cả 5 Booster theo bảng mục 1.
            var expected = new Dictionary<string, int>
            {
                { BoosterIds.Undo, 20 }, { BoosterIds.Shuffle, 40 }, { BoosterIds.Reserve, 100 },
                { BoosterIds.MagicMatch, 80 }, { BoosterIds.ExtraSlot, 150 }
            };
            foreach (KeyValuePair<string, int> pair in expected)
                Assert.AreEqual(pair.Value, tasks.ResolveReward(new RewardItem(RewardKind.Booster, 1, pair.Key)).amount, pair.Key);

            // Đã mở khóa (đang ở Level 10) thì nhận đúng lượt Booster.
            progress.SetCurrentLevelForDebug(10);
            RewardItem unlocked = tasks.ResolveReward(new RewardItem(RewardKind.Booster, 1, BoosterIds.MagicMatch));
            Assert.AreEqual(RewardKind.Booster, unlocked.kind);
        }

        [Test]
        public void Quest_UseBoosterBeforeLevelSix_BecomesMatch15_SamePointsAndReward()
        {
            tasks.StartIfNeeded();
            DailyTaskView quest = Quest(1, "d1q4");
            Assert.AreEqual(DailyTaskType.MatchTiles, quest.Definition.type, "Chưa mở Booster nào: Dùng Booster → Ghép Tile");
            Assert.AreEqual(15, quest.Target);
            Assert.AreEqual(40, quest.Rewards.First(r => r.kind == RewardKind.Flower).amount, "Giữ nguyên điểm");

            // Mở khóa giữa ngày: nhiệm vụ đã chốt lúc mở ngày, không đổi loại.
            progress.SetCurrentLevelForDebug(6);
            Assert.AreEqual(DailyTaskType.MatchTiles, Quest(1, "d1q4").Definition.type);

            // Ngày kế tiếp mở sau khi đã có Booster: giữ nhiệm vụ gốc.
            NextDay();
            Assert.AreEqual(DailyTaskType.UseBooster, Quest(2, "d2q3").Definition.type);
        }

        [Test]
        public void Quest_PotionQuestsBeforeWorkshop_BecomeMatch15()
        {
            tasks.StartIfNeeded();
            NextDay(3); // Ngày 4: Chế 1 Potion
            Assert.AreEqual(DailyTaskType.MatchTiles, Quest(4, "d4q3").Definition.type, "Chưa mở Workshop: Chế Potion → Ghép Tile");

            progress.SetCurrentLevelForDebug(6); // đã thắng Level 5: Workshop mở
            NextDay(); // Ngày 5: Bán 2 Potion
            DailyTaskView sell = Quest(5, "d5q3");
            Assert.AreEqual(DailyTaskType.SellPotion, sell.Definition.type);
            Assert.AreEqual(2, sell.Target);
            tasks.Report(DailyTaskType.SellPotion, 2);
            Assert.IsTrue(Quest(5, "d5q3").Completed);
        }

        [Test]
        public void Quest_Milestones_OpenAtThresholds_ClaimOnce()
        {
            tasks.StartIfNeeded();
            CollectionAssert.AreEqual(new[] { 100, 285, 590, 810, 1100 }, tasks.Milestones.Select(m => m.flowers).ToArray());
            Assert.IsFalse(tasks.TryClaimMilestone(0, out _), "Chưa đủ điểm");

            CompleteAllToday();
            foreach (DailyTaskView task in tasks.GetTasks(1)) Assert.IsTrue(tasks.TryClaimTask(1, task.Definition.id, out _));
            Assert.AreEqual(100, tasks.Flowers, "Ngày 1 đủ 100 điểm");
            Assert.IsTrue(tasks.HasUnclaimed(), "Có mốc đủ điểm chưa nhận");

            int gold = progress.Gold;
            Assert.IsTrue(tasks.TryClaimMilestone(0, out RewardItem reward));
            Assert.AreEqual(gold + 100, progress.Gold, "Mốc 100 = 100 Gold");
            Assert.AreEqual(RewardKind.Gold, reward.kind);
            Assert.IsFalse(tasks.TryClaimMilestone(0, out _), "Mỗi mốc nhận 1 lần");
            Assert.IsFalse(tasks.IsMilestoneReached(1));

            progress.Engagement.dailyFlowers = 1100;
            for (int i = 1; i < 5; i++) Assert.IsTrue(tasks.TryClaimMilestone(i, out _), "Mốc " + i);
        }

        [Test]
        public void Quest_PastDayStillClaimable_NextDayHasNewQuests()
        {
            tasks.StartIfNeeded();
            tasks.Report(DailyTaskType.PlayLevel);
            tasks.DebugAdvanceDay(); // nút debug "Qua ngày kế tiếp"
            Assert.AreEqual(2, tasks.CurrentDay);
            Assert.AreEqual("d2q1", tasks.GetTasks(2)[0].Definition.id, "Ngày sau có bộ nhiệm vụ mới");
            Assert.AreEqual(TaskDayState.Locked, tasks.GetDayState(3), "Ngày chưa tới vẫn khóa");
            Assert.AreEqual(TaskDayState.PastOpen, tasks.GetDayState(1));
            Assert.IsTrue(tasks.TryClaimTask(1, "d1q2", out _), "Ngày đã qua vẫn nhận được nhiệm vụ đã xong");
        }

        [Test]
        public void Quest_AfterDaySeven_EventStops_AndDoesNotRepeat()
        {
            tasks.StartIfNeeded();
            NextDay(6);
            Assert.AreEqual(7, tasks.CurrentDay);
            tasks.Report(DailyTaskType.CompleteLevels);

            NextDay(); // ngày thứ 8
            Assert.IsTrue(tasks.IsEventOver);
            Assert.AreEqual(7, tasks.CurrentDay, "Không quay lại Ngày 1");
            Assert.AreEqual(TimeSpan.Zero, tasks.TimeLeftInWeek);
            Assert.IsFalse(tasks.Report(DailyTaskType.MatchTiles, 9), "Hết sự kiện không cộng tiến độ");
            for (int day = 1; day <= 7; day++) Assert.AreNotEqual(TaskDayState.Locked, tasks.GetDayState(day));
            Assert.IsTrue(tasks.TryClaimTask(7, "d7q2", out _), "Thưởng chưa nhận vẫn nhận được");
        }

        [Test]
        public void Database_DailyQuest_SevenDaysOf4_Total1130Points()
        {
            Assert.AreEqual(7, database.Engagement.taskDays.Count);
            int total = 0;
            foreach (DailyTaskDay day in database.Engagement.taskDays)
            {
                Assert.AreEqual(4, day.tasks.Count);
                total += day.tasks.Sum(t => t.rewards.Where(r => r.kind == RewardKind.Flower).Sum(r => r.amount));
            }
            Assert.AreEqual(1130, total);
        }

        // ================= Save / Load =================

        [Test]
        public void Engagement_SurvivesSaveAndLoad_AndOldSaveStartsFresh()
        {
            login.TryClaim(out _);
            tasks.StartIfNeeded();
            tasks.Report(DailyTaskType.MatchTiles, 12);
            tasks.Report(DailyTaskType.PlayLevel);
            tasks.TryClaimTask(1, "d1q2", out _);

            Assert.IsTrue(SaveSerializer.TryFromJson(SaveSerializer.ToJson(progress.CreateSnapshot()), out SaveData data, out string error), error);
            var loaded = new PlayerProgress(data, database);
            var loadedLogin = new LoginRewardService(database, loaded, () => now);
            var loadedTasks = new DailyTaskService(database, loaded, () => now);
            Assert.IsTrue(loadedLogin.ClaimedToday, "Login Reward: hôm nay đã nhận được lưu");
            Assert.AreEqual(12, loadedTasks.GetTasks(1).First(t => t.Definition.id == "d1q1").Progress);
            Assert.IsTrue(loadedTasks.GetTasks(1).First(t => t.Definition.id == "d1q2").Claimed, "Đã nhận được lưu");
            Assert.IsFalse(loadedTasks.TryClaimTask(1, "d1q2", out _), "Mở lại game cũng không nhận 2 lần");
            Assert.AreEqual(20, loadedTasks.Flowers, "Điểm của nhiệm vụ đã nhận được lưu");
            Assert.IsTrue(loadedTasks.IsStarted, "Ngày bắt đầu được lưu");

            Assert.IsTrue(SaveSerializer.TryFromJson("{\"saveVersion\":2,\"gold\":7}", out SaveData old, out _));
            Assert.AreEqual(SaveData.CurrentVersion, old.saveVersion, "Save v2 được nâng lên v3");
            var fresh = new PlayerProgress(old, database);
            Assert.IsTrue(new LoginRewardService(database, fresh, () => now).CanClaim, "Save cũ chưa có dữ liệu thì nhận được quà ngay");
            Assert.AreEqual(7, fresh.Gold - fresh.Gold + 7, "Dữ liệu cũ (Gold) giữ nguyên");
            Assert.AreEqual(7, fresh.Gold);
        }

        [Test]
        public void Database_EngagementConfig_IsValid()
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            Assert.IsTrue(database.Validate(errors, warnings), string.Join("\n", errors));
            Assert.AreEqual(7, database.Engagement.loginDays.Count);
            Assert.AreEqual(7, database.Engagement.taskDays.Count);
            CollectionAssert.AreEqual(new[] { 100, 285, 590, 810, 1100 }, database.Engagement.milestones.Select(m => m.flowers).ToArray());
        }
    }
}
