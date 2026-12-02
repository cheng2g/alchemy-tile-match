using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Login Reward 7 ngày và Daily Tasks theo tuần: luật nhận quà, giữ chuỗi, tiến độ, mốc Hoa, reset tuần, Save/Load.</summary>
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

        // ================= Daily Tasks =================

        private DailyTaskView Task(int day, DailyTaskType type) => tasks.GetTasks(day).First(t => t.Definition.type == type);

        [Test]
        public void Tasks_StartOnDayOne_WithTimerAndLockedFutureDays()
        {
            Assert.AreEqual(1, tasks.CurrentDay);
            Assert.AreEqual(TaskDayState.Current, tasks.GetDayState(1));
            for (int day = 2; day <= 7; day++) Assert.AreEqual(TaskDayState.Locked, tasks.GetDayState(day));
            Assert.AreEqual(4, tasks.GetTasks(1).Count);
            Assert.AreEqual(0, tasks.Flowers);
            // 9h sáng ngày 1: còn 6 ngày 15 giờ tới hết tuần.
            Assert.AreEqual(6, tasks.TimeLeftInWeek.Days);
            Assert.AreEqual(15, tasks.TimeLeftInWeek.Hours);
        }

        [Test]
        public void Tasks_ProgressCountsOnlyTodayAndStopsAtTarget()
        {
            Assert.IsTrue(tasks.Report(DailyTaskType.MatchTiles, 18));
            Assert.AreEqual(18, Task(1, DailyTaskType.MatchTiles).Progress);
            Assert.IsFalse(Task(1, DailyTaskType.MatchTiles).Completed);
            tasks.Report(DailyTaskType.MatchTiles, 100);
            Assert.AreEqual(30, Task(1, DailyTaskType.MatchTiles).Progress, "Tiến độ không vượt mục tiêu");
            Assert.IsTrue(Task(1, DailyTaskType.MatchTiles).Completed);
            Assert.IsFalse(tasks.Report(DailyTaskType.MatchTiles, 5), "Đã đủ thì không đổi nữa");

            NextDay();
            Assert.AreEqual(2, tasks.CurrentDay);
            tasks.Report(DailyTaskType.PlayLevel);
            Assert.AreEqual(1, Task(2, DailyTaskType.PlayLevel).Progress, "Tiến độ cộng cho bộ nhiệm vụ của hôm nay");
            Assert.AreEqual(0, Task(1, DailyTaskType.PlayLevel).Progress, "Ngày cũ không cộng thêm");
        }

        [Test]
        public void Tasks_ClaimOnceGivesFlowersAndItems_AndLockedDayCannotClaim()
        {
            tasks.Report(DailyTaskType.CompleteLevels, 2);
            string id = Task(1, DailyTaskType.CompleteLevels).Definition.id;
            Assert.IsFalse(tasks.TryClaimTask(1, "match_tiles", out _), "Chưa đủ tiến độ thì không nhận được");
            int gold = progress.Gold;
            Assert.IsTrue(tasks.TryClaimTask(1, id, out IReadOnlyList<RewardItem> rewards));
            Assert.AreEqual(20, tasks.Flowers, "Nhiệm vụ cho 20 Hoa");
            Assert.AreEqual(gold + 200, progress.Gold, "Và 200 Gold");
            Assert.IsTrue(Task(1, DailyTaskType.CompleteLevels).Claimed);
            Assert.IsFalse(tasks.TryClaimTask(1, id, out _), "Không nhận 2 lần");
            Assert.AreEqual(20, tasks.Flowers);
            Assert.IsFalse(tasks.TryClaimTask(3, id, out _), "Ngày chưa tới không nhận được");
        }

        [Test]
        public void Tasks_FlowerMilestones_ReachClaimOnce()
        {
            Assert.AreEqual(5, tasks.Milestones.Count);
            Assert.IsFalse(tasks.IsMilestoneReached(0));
            Assert.IsFalse(tasks.TryClaimMilestone(0, out _), "Chưa đủ Hoa");

            // 4 nhiệm vụ = 110 Hoa trong một ngày: đủ mốc 100.
            foreach (DailyTaskType type in Enum.GetValues(typeof(DailyTaskType))) tasks.Report(type, 100);
            foreach (DailyTaskView task in tasks.GetTasks(1)) Assert.IsTrue(tasks.TryClaimTask(1, task.Definition.id, out _));
            Assert.AreEqual(110, tasks.Flowers);
            Assert.IsTrue(tasks.IsMilestoneReached(0));
            Assert.IsTrue(tasks.HasUnclaimed(), "Có mốc đủ Hoa chưa nhận");

            int gold = progress.Gold;
            Assert.IsTrue(tasks.TryClaimMilestone(0, out RewardItem reward));
            Assert.AreEqual(RewardKind.Gold, reward.kind);
            Assert.AreEqual(gold + 200, progress.Gold, "Mốc 100 Hoa = 200 Gold");
            Assert.IsTrue(tasks.IsMilestoneClaimed(0));
            Assert.IsFalse(tasks.TryClaimMilestone(0, out _), "Mỗi mốc nhận 1 lần");
            Assert.IsFalse(tasks.IsMilestoneReached(1));
            Assert.IsFalse(tasks.HasUnclaimed());
        }

        [Test]
        public void Tasks_PastDayRewardStillClaimable_AndDayStatesFollowClaims()
        {
            tasks.Report(DailyTaskType.PlayLevel);
            NextDay();
            Assert.AreEqual(TaskDayState.PastOpen, tasks.GetDayState(1));
            Assert.IsTrue(tasks.TryClaimTask(1, "play_level", out _), "Ngày đã qua vẫn nhận được thưởng nhiệm vụ đã xong");
            Assert.AreEqual(TaskDayState.PastOpen, tasks.GetDayState(1), "Còn nhiệm vụ khác chưa nhận");

            foreach (DailyTaskDefinition task in database.Engagement.taskDays[1].tasks)
            {
                tasks.Report(task.type, task.target);
                Assert.IsTrue(tasks.TryClaimTask(2, task.id, out _));
            }
            NextDay();
            Assert.AreEqual(TaskDayState.PastDone, tasks.GetDayState(2), "Nhận hết thưởng thì tab có dấu tích");
        }

        [Test]
        public void Tasks_NewWeekResetsFlowersProgressAndMilestones()
        {
            foreach (DailyTaskDefinition task in database.Engagement.taskDays[0].tasks)
            {
                tasks.Report(task.type, task.target);
                tasks.TryClaimTask(1, task.id, out _);
            }
            tasks.TryClaimMilestone(0, out _);
            Assert.Greater(tasks.Flowers, 0);

            NextDay(7); // hết tuần: ngày thứ 8 mở tuần mới
            Assert.AreEqual(1, tasks.CurrentDay, "Tuần mới bắt đầu từ ngày 1");
            Assert.AreEqual(0, tasks.Flowers, "Hoa reset");
            Assert.IsFalse(tasks.IsMilestoneClaimed(0), "Mốc đã nhận được reset");
            Assert.IsTrue(tasks.GetTasks(1).All(t => t.Progress == 0 && !t.Claimed), "Tiến độ nhiệm vụ reset");
        }

        // ================= Save / Load =================

        [Test]
        public void Engagement_SurvivesSaveAndLoad_AndOldSaveStartsFresh()
        {
            login.TryClaim(out _);
            tasks.Report(DailyTaskType.MatchTiles, 12);
            tasks.Report(DailyTaskType.PlayLevel);
            tasks.TryClaimTask(1, "play_level", out _);

            Assert.IsTrue(SaveSerializer.TryFromJson(SaveSerializer.ToJson(progress.CreateSnapshot()), out SaveData data, out string error), error);
            var loaded = new PlayerProgress(data, database);
            var loadedLogin = new LoginRewardService(database, loaded, () => now);
            var loadedTasks = new DailyTaskService(database, loaded, () => now);
            Assert.IsTrue(loadedLogin.ClaimedToday, "Login Reward: hôm nay đã nhận được lưu");
            Assert.AreEqual(12, loadedTasks.GetTasks(1).First(t => t.Definition.type == DailyTaskType.MatchTiles).Progress);
            Assert.IsTrue(loadedTasks.GetTasks(1).First(t => t.Definition.id == "play_level").Claimed);
            Assert.AreEqual(30, loadedTasks.Flowers, "Hoa của nhiệm vụ đã nhận được lưu");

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
