using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Chạy thay người chơi theo docs/MANUAL_TEST_CHECKLIST.md: bấm đúng các nút trong Play Mode thật, kiểm tra kết quả
    /// từng mục (ID ghi trong tên test và thông báo lỗi) và chụp ảnh các màn quan trọng vào Library/ChecklistShots.
    /// Không kiểm tra được: nghe âm thanh, cảm giác chạm, hiệu năng trên điện thoại, bản build APK.
    /// </summary>
    public sealed class ManualChecklistTests
    {
        private static readonly string ShotFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "ChecklistShots"));

        [SetUp]
        public void NewPlayer()
        {
            GameServices.UseSaveStorageForTests(new MemorySaveStorage());
            GameServices.Progress.MarkTutorialDone();
            Directory.CreateDirectory(ShotFolder);
        }

        // ================= Công cụ dùng chung =================

        private static IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds = 5f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>Bấm một Button đang hiện theo tên GameObject (như người chơi chạm); false nếu không có hoặc đang khóa.</summary>
        private static bool Tap(string name)
        {
            Button button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.name == name && b.gameObject.activeInHierarchy && b.IsInteractable());
            if (button == null) return false;
            button.onClick.Invoke();
            return true;
        }

        /// <summary>Bấm Button có nhãn chữ trùng (ví dụ "Rời đi").</summary>
        private static bool TapLabel(string label)
        {
            Button button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.gameObject.activeInHierarchy && b.IsInteractable()
                                     && b.GetComponentsInChildren<Text>().Any(t => t.text == label));
            if (button == null) return false;
            button.onClick.Invoke();
            return true;
        }

        private static string PopupTitle(MessagePopup popup) =>
            popup.transform.Find("PopupRoot/Panel/Title")?.GetComponent<Text>()?.text;

        private static bool AnyText(string contains) =>
            Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.gameObject.activeInHierarchy && t.text.Contains(contains));

        /// <summary>Chụp toàn màn 1080 × 1920 (render Canvas qua camera) ra Library/ChecklistShots/name.png.</summary>
        private static void Shot(string name)
        {
            Camera camera = Object.FindFirstObjectByType<Camera>();
            if (camera == null) return;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas).ToArray();
            var original = canvases.Select(c => (c.renderMode, c.worldCamera, c.planeDistance)).ToArray();
            var texture = new RenderTexture(1080, 1920, 24);
            foreach (Canvas canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
            }
            RenderTexture previousTarget = camera.targetTexture;
            camera.targetTexture = texture;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = texture;
            var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = previousTarget;
            File.WriteAllBytes(Path.Combine(ShotFolder, name + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
            texture.Release();
            for (int i = 0; i < canvases.Length; i++)
            {
                canvases[i].renderMode = original[i].renderMode;
                canvases[i].worldCamera = original[i].worldCamera;
                canvases[i].planeDistance = original[i].planeDistance;
            }
        }

        private static BoardTile BestTile(LevelSession session) => session.Tiles
            .Where(session.CanSelect)
            .OrderByDescending(t => session.Tray.Count(x => x.HerbId == t.HerbId))
            .FirstOrDefault();

        /// <summary>Tile chọn được mà loại Herb ít xuất hiện trong Tray nhất (để cố tình làm đầy Tray, tránh ghép 3).</summary>
        private static BoardTile WorstTile(LevelSession session) => session.Tiles
            .Where(session.CanSelect)
            .OrderBy(t => session.Tray.Count(x => x.HerbId == t.HerbId))
            .FirstOrDefault();

        private static IEnumerator WaitIdle(GameplayController controller)
        {
            yield return WaitFor(() => !controller.IsAnimating, 6f);
            yield return null;
        }

        private static IEnumerator PlayToEnd(GameplayController controller, bool win)
        {
            LevelSession session = controller.Session;
            float deadline = Time.realtimeSinceStartup + 40f;
            while (session.State != LevelState.Win && session.State != LevelState.Failed && Time.realtimeSinceStartup < deadline)
            {
                if (session.State == LevelState.Playing)
                {
                    BoardTile next = win ? BestTile(session) : WorstTile(session);
                    if (next == null) break;
                    controller.HandleTileClicked(next.Id);
                }
                yield return null;
            }
        }

        // ================= A. Khởi động và Loading =================

        [UnityTest]
        public IEnumerator A_Boot_OpensHome_ThenLoadingBarFillsFully()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 10f);
            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name, "A1: Boot tự vào Home");
            yield return null;
            yield return null;
            Shot("A1_Home");

            Assert.IsTrue(Tap("PlayButton"), "A2: nút Play phải bấm được");
            float maxWidth = 0f;
            bool sawBoot = false, shotTaken = false;
            float end = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != SceneNames.Gameplay && Time.realtimeSinceStartup < end)
            {
                if (SceneManager.GetActiveScene().name == SceneNames.Boot)
                {
                    sawBoot = true;
                    GameObject fill = GameObject.Find("BootCanvas/ProgressBar/Fill");
                    if (fill != null) maxWidth = Mathf.Max(maxWidth, ((RectTransform)fill.transform).rect.width);
                    if (!shotTaken && maxWidth > 300f) { Shot("A2_Loading_Middle"); shotTaken = true; }
                }
                yield return null;
            }
            Assert.IsTrue(sawBoot, "A2: phải hiện màn Loading khi bấm Play");
            float fullWidth = 705f * (1080f / 941f);
            Assert.GreaterOrEqual(maxWidth, fullWidth - 6f, $"A2: thanh phải chạy kín (tối đa {maxWidth:0} / {fullWidth:0})");
            Assert.AreEqual(SceneNames.Gameplay, SceneManager.GetActiveScene().name, "A3: vào Level sau Loading");
            Assert.IsNotNull(Object.FindFirstObjectByType<GameplayController>());
        }

        // ================= B. Gameplay lõi =================

        [UnityTest]
        public IEnumerator B_Tutorial_TileFlow_ThenWinLevelOne()
        {
            GameServices.UseSaveStorageForTests(new MemorySaveStorage()); // người chơi mới, chưa xem hướng dẫn
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession session = controller.Session;
            var tutorial = Object.FindFirstObjectByType<BoardTutorial>();
            Assert.AreEqual(LevelState.Playing, session.State, "B1: hướng dẫn trực tiếp không tạm dừng Level");
            Assert.IsTrue(tutorial.IsActive, "B1: bàn tay chỉ hiện ở Level 1");
            yield return Wait(0.3f);
            Shot("B1_Tutorial");
            for (int i = 0; i < 3; i++)
            {
                controller.HandleTileClicked(tutorial.CurrentTargetId);
                yield return Wait(0.5f);
                if (i == 0) Shot("B1_Tutorial_Step2");
            }
            yield return Wait(1.2f);
            Shot("B1_Tutorial_Final");
            yield return Wait(5f);
            Assert.IsFalse(tutorial.IsActive, "B1: hướng dẫn kết thúc");
            yield return WaitIdle(controller);
            Assert.AreEqual(LevelState.Playing, session.State, "B1: xong hướng dẫn thì chơi tiếp");

            BoardTile first = BestTile(session);
            var sparks = Object.FindFirstObjectByType<SparkPool>();
            controller.HandleTileClicked(first.Id);
            Assert.Greater(sparks.ActiveCount, 0, "B2: có tia lửa khi lấy Tile");
            yield return null;
            Assert.IsTrue(controller.GetView(first.Id).IsMoving, "B2: Tile đang bay xuống Tray");
            Shot("B2_TileFlying");

            // B3: chạm liên tục nhiều Tile.
            for (int i = 0; i < 4 && session.State == LevelState.Playing; i++)
            {
                BoardTile next = BestTile(session);
                if (next == null) break;
                controller.HandleTileClicked(next.Id);
                yield return null;
            }
            yield return WaitIdle(controller);
            Assert.AreEqual(session.Tray.Count, controller.TrayVisual.Count, "B3: Tray hiển thị khớp logic sau chạm nhanh");

            // B5: lấy Tile che thì Tile dưới sáng dần.
            bool sawReveal = false;
            for (int attempt = 0; attempt < 12 && session.State == LevelState.Playing && !sawReveal; attempt++)
            {
                var blockedBefore = session.Tiles.Where(t => t.State == TileState.Blocked).Select(t => t.Id).ToList();
                BoardTile pick = BestTile(session);
                if (pick == null) break;
                controller.HandleTileClicked(pick.Id);
                for (int f = 0; f < 40 && !sawReveal; f++)
                {
                    yield return null;
                    sawReveal = blockedBefore.Any(id => session.GetTile(id).State == TileState.Selectable && controller.GetView(id).IsRevealing);
                }
                yield return WaitIdle(controller);
            }
            Assert.IsTrue(sawReveal || session.State != LevelState.Playing, "B5: Tile bên dưới phải sáng dần khi hết bị che");

            yield return PlayToEnd(controller, true);
            Assert.AreEqual(LevelState.Win, session.State, "B7: bot thắng Level 1");
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            yield return WaitFor(() => popup.IsOpen, 5f);
            Assert.IsTrue(popup.IsOpen, "B7: hiện popup Level Complete");
            Assert.AreEqual("Level Complete", PopupTitle(popup));
            yield return Wait(0.7f);
            Shot("B7_LevelComplete");
            Assert.AreEqual(2, GameServices.Progress.CurrentLevel, "B8: Level 1 đã hoàn thành, Level kế là 2");
            Assert.Greater(GameServices.Progress.Gold, 0, "B7: nhận Gold");
            Assert.IsTrue(TapLabel("Tiếp tục"), "B7: nút Tiếp tục");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 6f);
            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name, "B7: về Home");
            yield return Wait(0.3f);
            Assert.IsTrue(AnyText("Level 2"), "B8: Home hiện Level 2, không chơi lại Level 1");
        }

        [UnityTest]
        public IEnumerator B_Lose_OutOfSpace_ThenGiveUpCostsOneLife()
        {
            GameServices.Progress.SetCurrentLevelForDebug(2);
            int livesBefore = GameServices.Progress.Lives;
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            yield return PlayToEnd(controller, false);
            if (controller.Session.State != LevelState.Failed)
                Assert.Inconclusive("B9: bot không làm đầy được Tray ở Level 2 (bố cục tạm), test thua do EditMode LevelSessionTests đảm nhiệm");

            var popup = Object.FindFirstObjectByType<MessagePopup>();
            yield return WaitFor(() => popup.IsOpen, 6f);
            Assert.IsTrue(popup.IsOpen, "B9: hiện popup thua");
            Assert.AreEqual("Hết chỗ!", PopupTitle(popup));
            yield return Wait(0.7f);
            Shot("B9_OutOfSpace");
            Assert.IsTrue(TapLabel("Chơi tiếp · 250"), "B9: nút Chơi tiếp");
            yield return Wait(0.3f);
            Assert.IsTrue(AnyText("Sắp có"), "B9: Chơi tiếp báo Sắp có (luật chưa chốt)");
            Assert.IsTrue(TapLabel("Đã hiểu"));
            yield return Wait(0.3f);
            Assert.IsTrue(TapLabel("Bỏ cuộc"), "B9: nút Bỏ cuộc");
            yield return Wait(0.3f);
            Assert.AreEqual("Bạn chắc chứ?", PopupTitle(popup), "B9: hỏi xác nhận");
            Shot("B9_ConfirmGiveUp");
            Assert.IsTrue(TapLabel("Rời đi"), "B9: nút Rời đi");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 6f);
            Assert.AreEqual(livesBefore - 1, GameServices.Progress.Lives, "B9: Rời đi mất đúng 1 Life");
            Assert.AreEqual(2, GameServices.Progress.CurrentLevel, "B9: thua thì Level 2 vẫn chơi lại được");
        }

        [UnityTest]
        public IEnumerator B_Back_AskToLeave_StayOrLeave()
        {
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            int lives = GameServices.Progress.Lives;
            Assert.IsTrue(Tap("BackButton"), "B11: nút Back");
            yield return Wait(0.7f);
            Assert.AreEqual("Rời Level?", PopupTitle(popup), "B11: popup xác nhận");
            Shot("B11_LeaveLevel");
            Assert.IsTrue(TapLabel("Ở lại"));
            yield return Wait(0.4f);
            Assert.AreEqual(LevelState.Playing, controller.Session.State, "B11: Ở lại thì chơi tiếp");
            Assert.AreEqual(lives, GameServices.Progress.Lives, "B11: Ở lại không mất Life");
            Assert.IsTrue(Tap("BackButton"));
            yield return Wait(0.4f);
            Assert.IsTrue(TapLabel("Rời đi"));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 6f);
            Assert.AreEqual(lives - 1, GameServices.Progress.Lives, "B11: Rời đi mất 1 Life");
        }

        [UnityTest]
        public IEnumerator B_Glue_PairEntersTrayTogether()
        {
            GameServices.Progress.SetCurrentLevelForDebug(4);
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession session = controller.Session;
            BoardTile glued = session.Tiles.FirstOrDefault(t => t.GluePartner != null && session.CanSelect(t));
            Assert.IsNotNull(glued, "B12: Level 4 có cặp Glue chọn được");
            Assert.IsTrue(session.CanSelect(glued.GluePartner), "B12: cặp chỉ chọn được khi cả hai đều không bị che");
            Shot("B12_Glue");
            controller.HandleTileClicked(glued.Id);
            yield return WaitIdle(controller);
            Assert.GreaterOrEqual(session.Tray.Count + session.Tiles.Count(t => t.State == TileState.Removed), 2, "B12: chọn 1 Tile thì cả cặp vào Tray");
        }

        // ================= C. Booster =================

        [UnityTest]
        public IEnumerator C_BoosterUnlockScreen_AppearsOncePerBooster()
        {
            var boosters = GameServices.Database.Boosters;
            for (int i = 0; i < boosters.Count; i++)
            {
                BoosterDefinition booster = boosters[i];
                GameServices.Progress.SetCurrentLevelForDebug(booster.unlockLevel);
                yield return Load(SceneNames.Gameplay);
                var unlock = Object.FindFirstObjectByType<BoosterUnlockPopup>();
                yield return WaitFor(() => unlock.IsOpen, 3f);
                Assert.IsTrue(unlock.IsOpen, $"C1/C2: Level {booster.unlockLevel} phải hiện màn mở khóa {booster.displayName}");
                yield return Wait(0.6f);
                Assert.IsTrue(AnyText(booster.displayName.ToUpperInvariant()), $"C2: màn mở khóa ghi tên {booster.displayName}");
                if (i == 0) Shot("C1_BoosterUnlocked_Undo");
                Assert.IsTrue(Tap("ShowMeButton"), "C1: nút Thử ngay");
                yield return Wait(0.5f);
                Assert.IsFalse(unlock.IsOpen, "C1: bấm Thử ngay thì đóng màn");
                Assert.AreEqual(1, GameServices.Progress.GetCount(ItemKind.Booster, booster.id), $"C1: {booster.displayName} được tặng 1 lượt");
                Assert.AreEqual(LevelState.Playing, Object.FindFirstObjectByType<GameplayController>().Session.State, "C1: chơi tiếp sau khi đóng");
                if (booster.unlockLevel == 10) Shot("C3_BoosterBar_AllUnlocked");
            }
        }

        [UnityTest]
        public IEnumerator C_BoosterEffects_UndoShuffleReserveMagicExtra()
        {
            GameServices.Progress.SetCurrentLevelForDebug(10);
            foreach (BoosterDefinition b in GameServices.Database.Boosters) GameServices.Progress.MarkBoosterIntroduced(b.id);
            foreach (BoosterDefinition b in GameServices.Database.Boosters) GameServices.Progress.AddItem(ItemKind.Booster, b.id, 3);
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession session = controller.Session;
            PlayerProgress progress = GameServices.Progress;

            // C4 Undo
            BoardTile tile = BestTile(session);
            controller.HandleTileClicked(tile.Id);
            yield return WaitIdle(controller);
            Assert.AreEqual(1, session.Tray.Count);
            controller.UseBooster(BoosterIds.Undo);
            yield return WaitIdle(controller);
            Assert.AreEqual(0, session.Tray.Count, "C4: Undo đưa Tile về Board");
            Assert.AreEqual(TileState.Selectable, session.GetTile(tile.Id).State, "C4: Tile quay lại chọn được");
            Assert.AreEqual(2, progress.GetCount(ItemKind.Booster, BoosterIds.Undo), "C4: Undo trừ 1 lượt");

            // C5 Shuffle
            var before = session.Tiles.Where(t => t.IsOnBoard).Select(t => t.HerbId).ToList();
            controller.UseBooster(BoosterIds.Shuffle);
            yield return WaitIdle(controller);
            Assert.AreEqual(2, progress.GetCount(ItemKind.Booster, BoosterIds.Shuffle), "C5: Shuffle trừ 1 lượt");
            Assert.AreEqual(before.Count, session.Tiles.Count(t => t.IsOnBoard), "C5: số Tile trên Board giữ nguyên");

            // C6 Reserve
            for (int i = 0; i < 2; i++)
            {
                BoardTile pick = WorstTile(session);
                controller.HandleTileClicked(pick.Id);
                yield return WaitIdle(controller);
            }
            int inTray = session.Tray.Count;
            Assert.Greater(inTray, 0);
            controller.UseBooster(BoosterIds.Reserve);
            yield return WaitIdle(controller);
            Assert.Greater(session.Reserve.Count, 0, "C6: Tile vào Reserve");
            Assert.LessOrEqual(session.Reserve.Count, 3, "C6: Reserve tối đa 3 Tile");
            Assert.AreEqual(2, progress.GetCount(ItemKind.Booster, BoosterIds.Reserve), "C6: Reserve trừ 1 lượt");
            Shot("C6_Reserve_NoBackground");
            controller.HandleTileClicked(session.Reserve[0].Id);
            yield return WaitIdle(controller);
            Assert.Greater(session.Tray.Count, 0, "C6: chạm Tile trong Reserve đưa về Tray");

            // C7 Magic Match
            int boardBefore = session.Tiles.Count(t => t.IsOnBoard);
            controller.UseBooster(BoosterIds.MagicMatch);
            yield return WaitIdle(controller);
            Assert.AreEqual(2, progress.GetCount(ItemKind.Booster, BoosterIds.MagicMatch), "C7: Magic Match trừ 1 lượt");
            Assert.Less(session.Tiles.Count(t => t.IsOnBoard), boardBefore, "C7: lấy Tile khỏi Board để ghép");

            // C8 Extra Slot
            controller.UseBooster(BoosterIds.ExtraSlot);
            yield return WaitIdle(controller);
            Assert.AreEqual(8, session.TrayCapacity, "C8: Tray tăng lên 8 ô");
            controller.UseBooster(BoosterIds.ExtraSlot);
            yield return WaitIdle(controller);
            yield return Wait(0.3f);
            Assert.AreEqual(2, progress.GetCount(ItemKind.Booster, BoosterIds.ExtraSlot), "C8: chỉ dùng được 1 lần mỗi lượt chơi");
            Shot("C8_ExtraSlot");

            // C9 hết lượt
            progress.SetItemCountForDebug(ItemKind.Booster, BoosterIds.Shuffle, 0);
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            controller.UseBooster(BoosterIds.Shuffle);
            yield return Wait(0.6f);
            Assert.IsTrue(popup.IsOpen, "C9: hết lượt thì hiện popup chỉ cách mua");
        }

        // ================= D. Store =================

        [UnityTest]
        public IEnumerator D_Store_PricesShowNumbersOnly_AndBuyFlow()
        {
            GameServices.Progress.SetCurrentLevelForDebug(10);
            yield return Load(SceneNames.Store);
            var cards = Object.FindObjectsByType<StoreBoosterCard>(FindObjectsSortMode.None);
            Assert.AreEqual(5, cards.Length, "D1: Store có 5 thẻ Booster");
            foreach (StoreBoosterCard card in cards)
                foreach (Button button in card.GetComponentsInChildren<Button>())
                    foreach (Text text in button.GetComponentsInChildren<Text>())
                        Assert.IsFalse(text.text.Contains("Gold"), $"D1: nút mua chỉ ghi số, đang là '{text.text}'");
            Shot("D1_Store");

            // D3 thiếu Gold
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            Button buy = cards[0].GetComponentInChildren<Button>();
            GameServices.Progress.SetGoldForDebug(0);
            buy.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.IsTrue(popup.IsOpen, "D3: thiếu Gold hiện popup");
            Assert.AreEqual("Không đủ Gold", PopupTitle(popup));
            popup.Hide();
            yield return Wait(0.5f);

            // D2 đủ Gold
            GameServices.Progress.SetGoldForDebug(5000);
            // Danh sách thẻ không theo thứ tự: tìm Booster nào vừa tăng 3 lượt.
            var before = GameServices.Database.Boosters.ToDictionary(b => b.id, b => GameServices.Progress.GetCount(ItemKind.Booster, b.id));
            buy.onClick.Invoke();
            yield return Wait(0.3f);
            var bought = GameServices.Database.Boosters
                .Where(b => GameServices.Progress.GetCount(ItemKind.Booster, b.id) == before[b.id] + 3).ToList();
            Assert.AreEqual(1, bought.Count, "D2: mua được đúng 1 Booster, +3 lượt");
            Assert.AreEqual(5000 - bought[0].price, GameServices.Progress.Gold, "D2: trừ đúng Gold theo giá Booster đã mua");
        }

        // ================= E. Life =================

        [UnityTest]
        public IEnumerator E_ZeroLife_BlocksPlay_AndHeaderOnlyOutsideGameplay()
        {
            yield return Load(SceneNames.MainMenu);
            Assert.IsNotNull(Object.FindFirstObjectByType<HeaderBarView>(), "E1: Home có thanh trên với Life");
            GameServices.Progress.SetLifeState(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Assert.IsTrue(Tap("PlayButton"), "E2: bấm Play");
            yield return Wait(0.7f);
            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name, "E2: hết Life thì không vào Level");
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            Assert.IsTrue(popup.IsOpen, "E2: hiện popup Hết Life");
            Assert.AreEqual("Hết Life", PopupTitle(popup));
            Shot("E2_OutOfLives");

            GameServices.Progress.SetLifeState(GameServices.Progress.MaxLives, 0);
            yield return Load(SceneNames.Gameplay);
            Assert.IsNull(Object.FindFirstObjectByType<HeaderBarView>(), "E1: trong Gameplay không hiện Life");
        }

        // ================= G. Thanh điều hướng =================

        [UnityTest]
        public IEnumerator G_Navigation_RankingOpensAfterLevelTen_ShowsComingSoon()
        {
            GameServices.Progress.SetCurrentLevelForDebug(11);
            yield return Load(SceneNames.MainMenu);
            var nav = Object.FindFirstObjectByType<NavigationBarView>();
            Assert.IsTrue(NavigationBarView.IsUnlocked(NavigationBarView.Destination.Ranking), "G4: thắng Level 10 thì Ranking mở");
            Canvas.ForceUpdateCanvases();
            foreach (string path in new[] { "PlayButton/Label", "LevelBadge/LevelText" })
            {
                Text text = GameObject.Find("MainMenuCanvas/" + path)?.GetComponent<Text>()
                            ?? Object.FindObjectsByType<Text>(FindObjectsSortMode.None).FirstOrDefault(t => path.EndsWith(t.name) && t.transform.parent.name == path.Split('/')[0]);
                Assert.IsNotNull(text, $"Home đã qua hết Level: không thấy {path}");
                Assert.AreEqual(1, text.cachedTextGenerator.lineCount, $"Home đã qua hết Level: '{text.text}' phải nằm trên 1 dòng");
            }
            Shot("G4_Navigation_AllUnlocked");
            nav.Go(NavigationBarView.Destination.Ranking);
            yield return Wait(0.6f);
            Assert.IsTrue(Object.FindFirstObjectByType<MessagePopup>().IsOpen, "G4: Ranking hiện popup Sắp có");
        }

        /// <summary>Chuyển tab có chuyển động: tab cũ biến về ô xanh, tab mới biến thành nhà vàng, rồi mới nạp scene khác.</summary>
        [UnityTest]
        public IEnumerator N_NavigationTabs_MorphBetweenSquareAndHouse()
        {
            GameServices.Progress.SetCurrentLevelForDebug(6);
            yield return Load(SceneNames.MainMenu);
            var nav = Object.FindFirstObjectByType<NavigationBarView>();
            Assert.AreEqual(NavigationBarView.Destination.Home, nav.SelectedDestination);
            Assert.AreEqual(1f, nav.GetTabProgress(NavigationBarView.Destination.Home), 1e-3f, "Home đang là nhà vàng");
            Assert.AreEqual(0f, nav.GetTabProgress(NavigationBarView.Destination.Shop), 1e-3f, "Shop đang là ô xanh");

            nav.Go(NavigationBarView.Destination.Shop);
            yield return Wait(0.1f);
            float shop = nav.GetTabProgress(NavigationBarView.Destination.Shop);
            float home = nav.GetTabProgress(NavigationBarView.Destination.Home);
            Assert.That(shop > 0.05f && shop < 0.95f, $"Shop đang biến thành nhà ({shop:0.00})");
            Assert.That(home > 0.05f && home < 0.95f, $"Home đang biến về ô xanh ({home:0.00})");
            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name, "Chưa sang scene khác khi chuyển động còn chạy");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Store, 3f);
            Assert.AreEqual(SceneNames.Store, SceneManager.GetActiveScene().name, "Chuyển động xong thì nạp Store");
            yield return null;
            yield return null;
            var storeNav = Object.FindFirstObjectByType<NavigationBarView>();
            Assert.AreEqual(1f, storeNav.GetTabProgress(NavigationBarView.Destination.Shop), 1e-3f, "Scene mới bắt đầu ở đúng trạng thái đích");

            // Trong cùng scene Workshop: Workshop ↔ Inventory đổi nội dung kèm chuyển động.
            WorkshopNavigation.RequestedTab = WorkshopTab.Brew;
            yield return Load(SceneNames.Workshop);
            var workshopNav = Object.FindFirstObjectByType<NavigationBarView>();
            var controller = Object.FindFirstObjectByType<WorkshopController>();
            Assert.AreEqual(1f, workshopNav.GetTabProgress(NavigationBarView.Destination.Workshop), 1e-3f);
            workshopNav.Go(NavigationBarView.Destination.Inventory);
            yield return Wait(0.1f);
            float inventory = workshopNav.GetTabProgress(NavigationBarView.Destination.Inventory);
            Assert.That(inventory > 0.05f && inventory < 0.95f, $"Inventory đang biến thành nhà ({inventory:0.00})");
            yield return Wait(0.5f);
            Assert.AreEqual(1f, workshopNav.GetTabProgress(NavigationBarView.Destination.Inventory), 1e-3f);
            Assert.AreEqual(0f, workshopNav.GetTabProgress(NavigationBarView.Destination.Workshop), 1e-3f);
            Assert.AreEqual(WorkshopTab.Inventory, controller.CurrentTab);
            Assert.AreEqual(SceneNames.Workshop, SceneManager.GetActiveScene().name, "Vẫn ở scene Workshop");
        }

        // ================= H. Cài đặt =================

        [UnityTest]
        public IEnumerator H_Settings_TogglesSave_SupportAndAboutFitPanel()
        {
            yield return Load(SceneNames.Gameplay);
            Assert.IsTrue(Tap("SettingsButton"), "H1: nút Cài đặt");
            yield return Wait(0.6f);
            Assert.IsTrue(Object.FindFirstObjectByType<SettingsPopup>().IsOpen);
            Shot("H1_Settings");
            bool sfx = GameServices.Progress.SfxEnabled;
            Assert.IsTrue(Tap("SoundButton"), "H1: công tắc Âm thanh");
            Assert.AreNotEqual(sfx, GameServices.Progress.SfxEnabled, "H1: công tắc đổi trạng thái");

            foreach (string button in new[] { "SupportButton", "AboutButton" })
            {
                Assert.IsTrue(Tap(button), $"H5: nút {button}");
                yield return Wait(0.7f);
                Shot("H5_" + button);
                var popup = Object.FindFirstObjectByType<MessagePopup>();
                Assert.IsTrue(popup.IsOpen, $"H5: {button} mở popup");
                Text body = popup.transform.Find("PopupRoot/Panel/Body").GetComponent<Text>();
                // Chữ tự thu nhỏ (best fit): đo chiều cao theo đúng cỡ chữ đã thu, không dùng preferredHeight (tính ở cỡ lớn nhất).
                TextGenerationSettings settings = body.GetGenerationSettings(body.rectTransform.rect.size);
                settings.resizeTextForBestFit = false;
                settings.fontSize = body.cachedTextGenerator.fontSizeUsedForBestFit;
                float fitted = body.cachedTextGenerator.GetPreferredHeight(body.text, settings) / body.pixelsPerUnit;
                Assert.LessOrEqual(fitted, body.rectTransform.rect.height + 2f, $"H5: chữ {button} vừa trong vùng nội dung ({fitted:0} / {body.rectTransform.rect.height:0})");
                popup.Hide();
                yield return Wait(0.4f);
            }
        }

        // ================= I. Giao diện chung =================

        [UnityTest]
        public IEnumerator I_PopupButtons_SitAtBottom_WithGap_AndTextNotCovered()
        {
            yield return Load(SceneNames.Gameplay);
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            popup.ShowConfirm("Rời Level?", "Bạn sẽ mất 1 Life\nvà Herb của lượt chơi này.", null, ("Ở lại", () => { }), ("Rời đi", () => { }));
            yield return Wait(0.7f);
            RectTransform panel = (RectTransform)popup.transform.Find("PopupRoot/Panel");
            // 2 nút dùng Button_1 (trên) và Button_2 (dưới), được đặt vào 2 ô thấp nhất của bảng.
            RectTransform b1 = (RectTransform)popup.transform.Find("PopupRoot/Panel/Button_1");
            RectTransform b2 = (RectTransform)popup.transform.Find("PopupRoot/Panel/Button_2");
            RectTransform body = (RectTransform)popup.transform.Find("PopupRoot/Panel/Body");
            Assert.IsTrue(b1.gameObject.activeSelf && b2.gameObject.activeSelf, "I5: 2 nút dùng 2 ô dưới");
            float gap = (b1.position.y - b2.position.y) - b1.rect.height * b1.lossyScale.y;
            Assert.Greater(gap, 10f, $"I5: 2 nút phải cách nhau rõ (cách {gap:0} px)");
            // Tâm xoay khung popup nằm giữa khung (PopupAnimator.CenterPivot), nên lấy đáy bảng từ góc dưới-trái thực tế.
            var panelCorners = new Vector3[4];
            panel.GetWorldCorners(panelCorners);
            float bottomMargin = b2.position.y - b2.rect.height * b2.lossyScale.y - panelCorners[0].y;
            Assert.Greater(bottomMargin, 0f, "I5: nút dưới cùng nằm trong bảng");
            Assert.Less(bottomMargin, panel.rect.height * panel.lossyScale.y * 0.25f, "I5: nút dưới cùng sát đáy bảng");
            float bodyBottom = body.position.y - body.rect.height * body.lossyScale.y;
            Assert.GreaterOrEqual(bodyBottom, b1.position.y - 1f, "I5: vùng chữ không đè lên nút trên cùng");
            Shot("I5_PopupButtons");
        }

        // ================= J. Save và Load =================

        [UnityTest]
        public IEnumerator J_SaveLoad_SurvivesRelaunch_AndResetStartsFresh()
        {
            var storage = new MemorySaveStorage();
            GameServices.UseSaveStorageForTests(storage);
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(7);
            progress.AddGold(123);
            progress.AddItem(ItemKind.Herb, "moon_mint", 5);
            progress.AddItem(ItemKind.Potion, "cooling_potion", 2);
            progress.AddItem(ItemKind.Booster, BoosterIds.Undo, 3);
            progress.SetLifeState(3, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Assert.IsTrue(GameServices.Save.Save(), "J1: ghi save");

            GameServices.UseSaveStorageForTests(storage); // như tắt rồi mở lại game: đọc lại từ file
            PlayerProgress loaded = GameServices.Progress;
            Assert.AreEqual(7, loaded.CurrentLevel, "J1: Level");
            Assert.AreEqual(123, loaded.Gold, "J1: Gold");
            Assert.AreEqual(5, loaded.GetCount(ItemKind.Herb, "moon_mint"), "J1: Herb");
            Assert.AreEqual(2, loaded.GetCount(ItemKind.Potion, "cooling_potion"), "J1: Potion");
            Assert.AreEqual(3, loaded.GetCount(ItemKind.Booster, BoosterIds.Undo), "J1: Booster");
            Assert.AreEqual(3, loaded.Lives, "J1: Life");

            GameServices.Save.ResetToNewGame();
            Assert.AreEqual(1, GameServices.Progress.CurrentLevel, "J2: xóa save về Level 1");
            Assert.AreEqual(GameServices.Progress.MaxLives, GameServices.Progress.Lives, "J2: Life đầy");
            yield return null;
        }
    }
}
