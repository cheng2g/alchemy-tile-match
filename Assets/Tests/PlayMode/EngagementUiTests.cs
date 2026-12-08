using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AlchemyTileMatch.Tests
{
    /// <summary>
    /// Điểm danh (Login Reward) và Nhiệm vụ hằng ngày (Daily Tasks) trong Play Mode thật: mở từ nút tắt ở Home,
    /// nhận quà bằng cách bấm nút, kiểm tra số Gold / Booster / Hoa và chụp ảnh vào Library/ChecklistShots.
    /// </summary>
    public sealed class EngagementUiTests
    {
        private static readonly string ShotFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "ChecklistShots"));

        [SetUp]
        public void NewPlayer()
        {
            GameServices.UseSaveStorageForTests(new MemorySaveStorage());
            GameServices.UseClockForTests(() => new DateTime(2026, 12, 2, 10, 0, 0));
            GameServices.Progress.MarkTutorialDone();
            Directory.CreateDirectory(ShotFolder);
        }

        [TearDown]
        public void RestoreClock() => GameServices.UseClockForTests(null);

        private static IEnumerator LoadHome()
        {
            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return null;
            yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static Button Find(string path)
        {
            GameObject target = Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Select(b => b.gameObject).FirstOrDefault(g => PathOf(g).EndsWith(path));
            return target != null ? target.GetComponent<Button>() : null;
        }

        private static string PathOf(GameObject go)
        {
            string path = go.name;
            for (Transform t = go.transform.parent; t != null; t = t.parent) path = t.name + "/" + path;
            return path;
        }

        private static bool DotOn(string shortcut) =>
            GameObject.Find("Shortcuts/" + shortcut).transform.Find("RewardDot").gameObject.activeSelf;

        [UnityTest]
        public IEnumerator L0_RewardDots_ShowOnlyWhenSomethingToClaim()
        {
            yield return LoadHome();
            Assert.IsTrue(DotOn("LoginReward"), "L0: chưa điểm danh hôm nay thì có chấm đỏ");
            Assert.IsFalse(DotOn("DailyTasks"), "L0: chưa có nhiệm vụ xong thì không có chấm");

            GameServices.DailyTasks.StartIfNeeded();
            GameServices.DailyTasks.Report(DailyTaskType.MatchTiles, 15);
            yield return null;
            Assert.IsTrue(DotOn("DailyTasks"), "L0: nhiệm vụ xong chưa nhận thì có chấm");
            Shot("L0_Home_RewardDots");

            Assert.IsTrue(GameServices.LoginReward.TryClaim(out _));
            var ready = GameServices.DailyTasks.GetTasks(1).Where(t => t.CanClaim).Select(t => t.Definition.id).ToList();
            for (int i = 0; i < ready.Count; i++)
            {
                Assert.IsTrue(DotOn("DailyTasks"), "L0: còn nhiệm vụ chưa nhận thì vẫn có chấm");
                Assert.IsTrue(GameServices.DailyTasks.TryClaimTask(1, ready[i], out _));
            }
            yield return null;
            Assert.IsFalse(DotOn("LoginReward"), "L0: nhận điểm danh thì mất chấm");
            Assert.IsFalse(DotOn("DailyTasks"), "L0: nhận hết thì mất chấm");

            // Mốc điểm đủ mà chưa nhận cũng hiện chấm.
            GameServices.Progress.Engagement.dailyFlowers = 100;
            GameServices.Progress.NotifyEngagementChanged();
            Assert.IsTrue(DotOn("DailyTasks"), "L0: mốc quà chờ nhận thì có chấm");

            // Sang ngày mới khi đang ở Home: chấm điểm danh hiện lại sau tối đa 1 giây.
            GameServices.UseClockForTests(() => new DateTime(2026, 12, 3, 0, 5, 0));
            yield return LoadHome();
            Assert.IsTrue(DotOn("LoginReward"), "L0: ngày mới có chấm điểm danh");
        }

        /// <summary>Nội dung popup phải neo giữa màn hình, để máy dài hơn 9:16 không bị dồn lên trên (08/12/2026).</summary>
        private static void AssertCentered(Component popup, string step)
        {
            var content = (RectTransform)popup.transform.Find("Root/Content");
            var center = new Vector2(0.5f, 0.5f);
            Assert.AreEqual(center, content.anchorMin, step + ": nội dung popup neo giữa (anchorMin)");
            Assert.AreEqual(center, content.anchorMax, step + ": nội dung popup neo giữa (anchorMax)");
            Assert.Less(content.anchoredPosition.magnitude, 1f, step + ": nội dung popup không lệch khỏi tâm");
        }

        private static void Shot(string name)
        {
            Camera camera = Object.FindFirstObjectByType<Camera>();
            if (camera == null) return;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToArray();
            var texture = new RenderTexture(1080, 1920, 24);
            foreach (Canvas canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
            }
            camera.targetTexture = texture;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes(Path.Combine(ShotFolder, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
            texture.Release();
        }

        [UnityTest]
        public IEnumerator L1_LoginReward_OpensFromHome_ClaimsOncePerDay()
        {
            yield return LoadHome();
            int gold = GameServices.Progress.Gold;
            var popup = Object.FindFirstObjectByType<LoginRewardPopup>(FindObjectsInactive.Include);
            Assert.IsNotNull(popup, "L1: màn Home có popup Điểm danh");
            Assert.IsFalse(popup.IsOpen, "L1: ban đầu đóng");

            Button open = Find("LoginReward");
            Assert.IsNotNull(open, "L1: nút tắt Điểm danh ở Home");
            open.onClick.Invoke();
            yield return Wait(0.8f);
            Assert.IsTrue(popup.IsOpen, "L1: bấm nút tắt mở popup Điểm danh");
            Image dim = popup.transform.Find("Root").GetComponent<Image>();
            Assert.Greater(dim.color.a, 0.3f, "L1: lớp phủ tối phía sau popup đủ đậm (alpha " + dim.color.a + ")");
            Assert.IsTrue(dim.enabled && dim.canvasRenderer.GetAlpha() > 0.9f, "L1: lớp phủ đang hiển thị");
            Shot("L1_LoginReward_Open");
            AssertCentered(popup, "L1");

            Button claim = Find("LoginRewardPopup/Root/Content/ClaimButton");
            Assert.IsNotNull(claim, "L1: có nút NHẬN");
            Assert.IsTrue(claim.interactable, "L1: ngày 1 nhận được");
            claim.onClick.Invoke();
            yield return null;
            Assert.AreEqual(gold + 100, GameServices.Progress.Gold, "L1: Ngày 1 tặng 100 Gold");
            Assert.IsFalse(claim.interactable, "L1: nhận rồi nút khoá trong ngày");
            Assert.IsTrue(GameServices.LoginReward.ClaimedToday, "L1: ghi nhận đã nhận hôm nay");
            Shot("L1_LoginReward_Claimed");

            Find("LoginRewardPopup/Root/Content/CloseButton")?.onClick.Invoke();
            yield return Wait(0.8f);
            Assert.IsFalse(popup.IsOpen, "L1: nút X đóng popup");
        }

        [UnityTest]
        public IEnumerator L2_DailyTasks_ClaimTask_AndFlowerMilestone()
        {
            yield return LoadHome();
            var popup = Object.FindFirstObjectByType<DailyTasksPopup>(FindObjectsInactive.Include);
            Assert.IsNotNull(popup, "L2: màn Home có popup Nhiệm vụ");

            Find("DailyTasks")?.onClick.Invoke();
            yield return Wait(0.8f);
            Assert.IsTrue(popup.IsOpen, "L2: bấm nút tắt mở popup Nhiệm vụ");
            Shot("L2_Daily_Open");

            Assert.IsTrue(GameServices.DailyTasks.IsStarted, "L2: mở popup lần đầu = bắt đầu sự kiện 7 ngày");
            AssertCentered(popup, "L2");
            // Xong nhiệm vụ Ngày 1 "Ghép 15 Tile" rồi bấm vào dòng để nhận: 15 điểm + 25 Gold.
            GameServices.DailyTasks.Report(DailyTaskType.MatchTiles, 15);
            popup.Refresh();
            int goldBefore = GameServices.Progress.Gold;
            Button row = Find("DailyTasksPopup/Root/Content/Quest0/ClaimButton");
            Assert.IsNotNull(row, "L2: dòng nhiệm vụ 1 bấm được");
            row.onClick.Invoke();
            yield return null;
            Assert.AreEqual(15, GameServices.DailyTasks.Flowers, "L2: nhận 15 điểm");
            Assert.AreEqual(goldBefore + 25, GameServices.Progress.Gold, "L2: nhận 25 Gold");
            Shot("L2_Daily_TaskClaimed");

            // Mốc 100 Hoa: cộng thêm Hoa bằng 4 nhiệm vụ còn lại ở dịch vụ rồi nhận mốc đầu (200 Gold).
            GameServices.Progress.Engagement.dailyFlowers = 100;
            popup.Refresh();
            int gold = GameServices.Progress.Gold;
            Button milestone = Find("DailyTasksPopup/Root/Content/MilestoneButton0");
            Assert.IsNotNull(milestone, "L2: mốc 100 Hoa bấm được");
            milestone.onClick.Invoke();
            yield return null;
            Assert.AreEqual(gold + 100, GameServices.Progress.Gold, "L2: mốc 100 điểm tặng 100 Gold");
            Shot("L2_Daily_MilestoneClaimed");

            // Nút debug "Qua ngày kế tiếp" (Editor): sang Ngày 2, Ngày 3 vẫn khóa.
            Button nextDay = Find("DailyTasksPopup/Root/Content/DebugNextDay");
            Assert.IsNotNull(nextDay, "L2: có nút debug Qua ngày kế tiếp trong Editor");
            nextDay.onClick.Invoke();
            yield return null;
            Assert.AreEqual(2, GameServices.DailyTasks.CurrentDay, "L2: sang Ngày 2");
            Assert.AreEqual(2, popup.ViewDay, "L2: popup xem Ngày 2");
            Assert.AreEqual(TaskDayState.Locked, GameServices.DailyTasks.GetDayState(3));
            Shot("L2_Daily_Day2");
        }
    }
}
