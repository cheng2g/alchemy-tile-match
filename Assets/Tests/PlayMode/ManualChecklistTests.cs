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
            // Canvas vừa đổi sang khung 1080 × 1920: đặt lại lớp hướng dẫn theo vị trí mới của Tile/nút.
            foreach (BoardTutorial tutorial in Object.FindObjectsByType<BoardTutorial>(FindObjectsSortMode.None)) tutorial.RefreshLayout();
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

        /// <summary>
        /// Popup mất Life (người dùng 03/12/2026): tim vỡ phóng to (cao hơn khung cũ 200 Figma), căn giữa ngang bảng,
        /// chữ nằm sát trên nút trên cùng (cách ≤ 30 Figma), tim không đè chữ.
        /// </summary>
        private static void AssertWarningLayout(MessagePopup popup, string id)
        {
            const float k = 1080f / 941f;
            Canvas.ForceUpdateCanvases();
            Transform panel = popup.transform.Find("PopupRoot/Panel");
            var icon = (RectTransform)panel.Find("Icon");
            var body = (RectTransform)panel.Find("Body");
            RectTransform topButton = Enumerable.Range(1, 3).Select(i => (RectTransform)panel.Find("Button_" + i))
                .First(r => r.gameObject.activeSelf);
            Rect Box(RectTransform r)
            {
                var c = new Vector3[4];
                r.GetWorldCorners(c);
                return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
            }
            Rect p = Box((RectTransform)panel), ic = Box(icon), bd = Box(body), bt = Box(topButton);
            float scale = ((RectTransform)panel).lossyScale.y;
            Assert.Greater(icon.rect.height, 200f * k + 1f, $"{id}: tim vỡ được phóng to");
            Assert.AreEqual(p.center.x, ic.center.x, 2f, $"{id}: tim căn giữa ngang bảng");
            float gap = bd.yMin - bt.yMax;
            Assert.That(gap, Is.InRange(0f, 30f * k * scale), $"{id}: chữ sát trên nút (khoảng cách {gap / scale / k:F0} Figma)");
            Assert.GreaterOrEqual(bd.yMax, 0f);
            Assert.LessOrEqual(bd.yMax, ic.yMin + 1f, $"{id}: tim không đè lên chữ");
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
            Assert.AreEqual("Hoàn thành màn", PopupTitle(popup));
            yield return Wait(0.7f);
            Shot("B7_LevelComplete");
            Assert.AreEqual(2, GameServices.Progress.CurrentLevel, "B8: Level 1 đã hoàn thành, Level kế là 2");
            Assert.Greater(GameServices.Progress.Gold, 0, "B7: nhận Gold");
            Assert.IsTrue(TapLabel("Tiếp tục"), "B7: nút Tiếp tục");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 6f);
            Assert.AreEqual(SceneNames.MainMenu, SceneManager.GetActiveScene().name, "B7: về Home");
            yield return Wait(0.3f);
            Assert.AreEqual("2", GameObject.Find("MainMenuCanvas/PlayButton/LevelText")?.GetComponent<Text>().text,
                "B8: nút Play hiện số 2, không chơi lại Level 1");
            Shot("B8_Home_Level2");
        }

        /// <summary>Thắng Level 5 (mở Workshop) lần đầu: "Tiếp tục" đưa thẳng vào Workshop và hướng dẫn pha chế chạy ngay.</summary>
        [UnityTest]
        public IEnumerator F_WinLevel5_ContinueOpensWorkshopWithBrewTutorial()
        {
            GameServices.Progress.SetCurrentLevelForDebug(5);
            // Người chơi thật có Herb từ Level 1–4; bot chỉ chơi Level 5 nên thêm sẵn Herb của Healing Potion.
            GameServices.Progress.AddItem(ItemKind.Herb, "moon_mint", 2);
            GameServices.Progress.AddItem(ItemKind.Herb, "dawn_flower", 1);
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            yield return PlayToEnd(controller, true);
            if (controller.Session.State != LevelState.Win)
                Assert.Inconclusive("Bot không thắng được Level 5 (bố cục hiện tại)");

            var popup = Object.FindFirstObjectByType<MessagePopup>();
            yield return WaitFor(() => popup.IsOpen, 5f);
            yield return Wait(0.7f);
            Assert.IsTrue(TapLabel("Tiếp tục"), "Nút Tiếp tục");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Workshop, 6f);
            Assert.AreEqual(SceneNames.Workshop, SceneManager.GetActiveScene().name, "Thắng Level 5 lần đầu thì vào thẳng Workshop");
            yield return Wait(0.3f);
            var workshop = Object.FindFirstObjectByType<WorkshopController>();
            Assert.AreEqual(WorkshopTab.Brew, workshop.CurrentTab);
            Assert.IsTrue(workshop.BrewTutorial.IsGuide, "Hướng dẫn pha chế chạy ngay");
            Assert.IsTrue(AnyText("Xưởng đã mở khóa!"), "Bong bóng báo Workshop đã mở");
            Shot("F_BrewTutorial");

            // Bấm theo các Herb được chỉ tới bước Brew, chụp lại để soát vầng sáng nằm đúng nút Brew.
            BoardTutorial tutorial = workshop.BrewTutorial;
            for (int guard = 0; guard < 4 && tutorial.IsGuide && tutorial.CurrentGuideTarget.name != "BrewButton"; guard++)
            {
                tutorial.CurrentGuideTarget.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
                yield return Wait(0.2f);
            }
            Assert.AreEqual("BrewButton", tutorial.CurrentGuideTarget?.name, "Bước cuối chỉ nút Brew");
            Shot("F_BrewTutorial_BrewStep");
            Assert.IsTrue(AnyText("Healing Potion"), "Hướng dẫn pha Healing Potion");
            tutorial.CurrentGuideTarget.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Wait(0.8f);
            Shot("F_BrewTutorial_NewPotion");
        }

        /// <summary>Đủ 10 Potion đều có icon (thêm ICO_P06–P10 ngày 03/12/2026); chụp Inventory > Potions, Recipes và màn bán để soát.</summary>
        [UnityTest]
        public IEnumerator F_AllPotionsHaveIcons_InventoryRecipesSell()
        {
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(8); // đã thắng Level 7: đủ 10 Recipe
            progress.MarkBrewTutorialDone();
            foreach (PotionDefinition potion in GameServices.Database.Potions)
            {
                Assert.IsNotNull(potion.icon, $"{potion.displayName} thiếu icon");
                Assert.IsNotNull(potion.fullIcon, $"{potion.displayName} thiếu icon toàn khung");
                progress.AddItem(ItemKind.Potion, potion.id, 2);
            }
            WorkshopNavigation.RequestedTab = WorkshopTab.Inventory;
            yield return Load(SceneNames.Workshop);
            var workshop = Object.FindFirstObjectByType<WorkshopController>();
            Assert.IsTrue(TapLabel("Potions"), "Tab Potions");
            yield return Wait(0.4f);
            Shot("F_AllPotions_Inventory");
            Object.FindObjectsByType<SellPotionPopup>(FindObjectsSortMode.None)[0]
                .Show(GameServices.Database.GetPotion("harmony_potion"), 2, (id, quantity) => 0);
            yield return Wait(0.6f);
            Shot("F_AllPotions_SellHarmony");
            // Popup bán gọn (08/12/2026): chỉ tên Potion, icon xu + số Gold, không có nút Hủy.
            var sellPopup = Object.FindObjectsByType<SellPotionPopup>(FindObjectsSortMode.None)[0];
            PotionDefinition harmony = GameServices.Database.GetPotion("harmony_potion");
            string[] sellTexts = sellPopup.GetComponentsInChildren<Text>().Select(text => text.text).ToArray();
            CollectionAssert.Contains(sellTexts, harmony.displayName);
            CollectionAssert.Contains(sellTexts, "+" + harmony.sellPrice);
            CollectionAssert.DoesNotContain(sellTexts, "Hủy");
            workshop.ShowTab(WorkshopTab.Brew);
            progress.SetCurrentLevelForDebug(6); // Focus Elixir, Harmony Potion chưa mở theo Level nhưng bảng vẫn hiện đủ (03/12/2026)
            workshop.OpenRecipes();
            yield return Wait(0.6f);
            Shot("F_AllPotions_Recipes");
            RecipeRowView[] rows = Object.FindObjectsByType<RecipeRowView>(FindObjectsSortMode.None);
            Assert.AreEqual(GameServices.Database.Potions.Count, rows.Count(r => r.gameObject.activeSelf), "Bảng Công thức hiện đủ công thức");
            foreach (RecipeRowView row in rows)
                foreach (Text text in row.GetComponentsInChildren<Text>())
                {
                    // Giá có dạng "50 Gold"; tên "Golden Tonic" chứa chữ Gold nên phải bắt theo số đứng trước.
                    Assert.IsFalse(System.Text.RegularExpressions.Regex.IsMatch(text.text, @"\d+\s*Gold"),
                        $"Bảng Công thức không hiện giá: '{text.text}'");
                    Assert.IsFalse(text.text.Contains("Chưa khám phá"), "Bản hiện tại không ẩn công thức");
                }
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
            GameServices.Progress.TrySpendGold(GameServices.Progress.Gold);
            Assert.IsTrue(TapLabel("Chơi tiếp · 250"), "B9: nút Chơi tiếp");
            yield return Wait(0.3f);
            Assert.AreEqual("Không đủ vàng", PopupTitle(popup), "B9: 0 vàng thì không chơi tiếp được");
            Assert.AreEqual(LevelState.Failed, controller.Session.State);
            Assert.IsTrue(TapLabel("Đã hiểu"));
            yield return Wait(0.3f);
            Assert.IsTrue(TapLabel("Bỏ cuộc"), "B9: nút Bỏ cuộc");
            yield return Wait(0.7f);
            Assert.AreEqual("Bạn chắc chứ?", PopupTitle(popup), "B9: hỏi xác nhận");
            AssertWarningLayout(popup, "B9");
            Shot("B9_ConfirmGiveUp");
            Assert.IsTrue(TapLabel("Rời đi"), "B9: nút Rời đi");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.MainMenu, 6f);
            Assert.AreEqual(livesBefore - 1, GameServices.Progress.Lives, "B9: Rời đi mất đúng 1 Life");
            Assert.AreEqual(2, GameServices.Progress.CurrentLevel, "B9: thua thì Level 2 vẫn chơi lại được");
        }

        /// <summary>
        /// Chơi tiếp (07/12/2026): Level 8 dùng Reserve trước, làm đầy Tray, trả 250 Gold → 3 Tile chồng lên Reserve,
        /// không mất Life; chỉ Tile trên cùng lấy về được; đầy lần nữa thì không còn nút Chơi tiếp.
        /// </summary>
        [UnityTest]
        public IEnumerator B_PlayOn_Costs250_StacksOnReserve_OnlyOnce()
        {
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(8);
            foreach (BoosterDefinition b in GameServices.Database.Boosters)
            {
                progress.MarkBoosterIntroduced(b.id);
                progress.MarkBoosterTutorialDone(b.id);
                progress.AddItem(ItemKind.Booster, b.id, 3);
            }
            progress.AddGold(1000);
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            LevelSession session = controller.Session;
            for (int i = 0; i < 3; i++)
            {
                controller.HandleTileClicked(WorstTile(session).Id);
                yield return WaitIdle(controller);
            }
            controller.UseBooster(BoosterIds.Reserve);
            yield return WaitIdle(controller);
            int reserved = session.Reserve.Count;
            Assert.Greater(reserved, 0, "Booster Reserve cất được Tile");

            yield return PlayToEnd(controller, false);
            if (session.State != LevelState.Failed || !session.CanPlayOn)
                Assert.Inconclusive("Bot không làm đầy được Tray ở Level 8; luật do EditMode BoosterSessionTests đảm nhiệm");
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            yield return WaitFor(() => popup.IsOpen, 6f);
            yield return Wait(0.5f);

            int gold = progress.Gold, lives = progress.Lives, tray = session.Tray.Count;
            Assert.IsTrue(TapLabel("Chơi tiếp · 250"), "Nút Chơi tiếp");
            yield return WaitIdle(controller);
            yield return Wait(0.4f);
            Assert.AreEqual(LevelState.Playing, session.State);
            Assert.AreEqual(gold - 250, progress.Gold, "Trừ 250 Gold");
            Assert.AreEqual(lives, progress.Lives, "Không mất Life");
            Assert.AreEqual(tray - 3, session.Tray.Count);
            Assert.AreEqual(reserved + 3, session.Reserve.Count);
            Assert.IsFalse(popup.IsOpen);
            Shot("B13_PlayOn_StackedReserve");

            BoardTile covered = session.Reserve.First(t => session.IsCoveredInReserve(t));
            controller.HandleTileClicked(covered.Id);
            yield return WaitIdle(controller);
            Assert.AreEqual(TileState.Reserved, covered.State, "Tile bị đè không lấy được");

            yield return PlayToEnd(controller, false);
            if (session.State == LevelState.Failed)
            {
                yield return WaitFor(() => popup.IsOpen, 6f);
                yield return Wait(0.5f);
                Assert.IsFalse(AnyText("Chơi tiếp · 250"), "Mỗi lượt chỉ chơi tiếp 1 lần");
            }
        }

        /// <summary>
        /// Chữ "MỚI" chỉ hiện trên Herb được đánh dấu mới, và không còn sót lại khi ô được dùng lại cho popup sau.
        /// </summary>
        [UnityTest]
        public IEnumerator B_WinPopup_NewHerb_ShowsTagOnlyOnThatHerb()
        {
            yield return Load(SceneNames.Gameplay);
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            var herbs = GameServices.Database.Herbs.Take(3).ToList();
            var items = herbs.Select((h, i) => new MessagePopup.Item(h.icon, 3, h.displayName, i == 1)).ToList();
            popup.ShowLevelReward("Level Complete", 10, "", items, new MessagePopup.ButtonSpec("Tiếp tục", () => { }));
            yield return Wait(0.7f);
            var grid = popup.transform.Find("PopupRoot/Panel/ItemGrid");
            bool[] Tags() => grid.Cast<Transform>().Where(t => t.gameObject.activeSelf)
                .Select(t => t.Find("NewTag") is Transform tag && tag.gameObject.activeSelf).ToArray();
            CollectionAssert.AreEqual(new[] { false, true, false }, Tags());
            Shot("B9_Win_NewHerb");

            items = herbs.Select(h => new MessagePopup.Item(h.icon, 3, h.displayName)).ToList();
            popup.ShowLevelReward("Level Complete", 10, "", items, new MessagePopup.ButtonSpec("Tiếp tục", () => { }));
            yield return Wait(0.7f);
            CollectionAssert.AreEqual(new[] { false, false, false }, Tags());
        }

        /// <summary>
        /// Popup thắng có nhiều Herb (người dùng 03/12/2026: 10 Herb bị tràn đè lên chữ): lưới tự thêm cột và thu nhỏ ô,
        /// nằm gọn giữa nhãn "Đã thu thập" và nút "Tiếp tục", các ô không chồng nhau.
        /// </summary>
        [UnityTest]
        public IEnumerator B_WinPopup_ManyHerbs_FitWithoutOverlap()
        {
            yield return Load(SceneNames.Gameplay);
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            var items = GameServices.Database.Herbs.Take(10)
                .Select(h => new MessagePopup.Item(h.icon, 1, h.displayName, h.unlockLevel == 6)).ToList(); // có chữ "MỚI" như thắng Level 6
            Assert.AreEqual(10, items.Count, "Cần đủ 10 Herb để thử");
            popup.ShowLevelReward("Level Complete", 10, "", items, new MessagePopup.ButtonSpec("Tiếp tục", () => { }));
            yield return Wait(0.7f);
            Canvas.ForceUpdateCanvases();
            Rect Box(Transform t)
            {
                var c = new Vector3[4];
                ((RectTransform)t).GetWorldCorners(c);
                return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
            }
            Transform panel = popup.transform.Find("PopupRoot/Panel");
            Rect caption = Box(panel.Find("ItemCaption"));
            Rect button = Box(Enumerable.Range(1, 3).Select(i => panel.Find("Button_" + i)).First(b => b.gameObject.activeSelf));
            Rect coinRow = Box(panel.Find("RewardGroup/CoinRow"));
            var cells = panel.Find("ItemGrid").Cast<Transform>().Where(t => t.gameObject.activeSelf).Select(Box).ToList();
            Assert.AreEqual(10, cells.Count);
            Assert.AreEqual(2, cells.Select(c => Mathf.Round(c.center.y)).Distinct().Count(), "10 Herb xếp 2 hàng (5 cột)");
            // Icon to lên 1,5 lần (người dùng 03/12/2026) mà phần hình vuông nhìn thấy không chạm Herb bên cạnh / hàng dưới.
            var icons = panel.Find("ItemGrid").Cast<Transform>().Where(t => t.gameObject.activeSelf)
                .Select(t => (RectTransform)t.Find("Icon")).ToList();
            Assert.AreEqual(1.5f, icons[0].localScale.x, 0.01f, "Icon Herb phóng 1,5 lần");
            float visible = icons.Select(r => { Rect b = Box(r); return Mathf.Min(b.width, b.height); }).Max();
            float pitchX = Mathf.Abs(cells[1].center.x - cells[0].center.x);
            float pitchY = Mathf.Abs(cells[5].center.y - cells[0].center.y);
            Assert.Less(visible, Mathf.Min(pitchX, pitchY), "Icon Herb phóng to không chạm nhau");
            Rect panelBox = Box(panel);
            foreach (Rect cell in cells)
            {
                Assert.GreaterOrEqual(cell.xMin, panelBox.xMin, "Herb không tràn khỏi bảng");
                Assert.LessOrEqual(cell.xMax, panelBox.xMax, "Herb không tràn khỏi bảng");
                Assert.LessOrEqual(cell.yMax, caption.yMin + 1f, "Herb không đè lên nhãn Đã thu thập");
                Assert.LessOrEqual(cell.yMax, coinRow.yMin + 1f, "Herb không đè lên hàng xu");
                Assert.GreaterOrEqual(cell.yMin, button.yMax - 1f, "Herb không đè lên nút Tiếp tục");
            }
            for (int i = 0; i < cells.Count; i++)
                for (int j = i + 1; j < cells.Count; j++)
                {
                    Rect a = cells[i], b = cells[j];
                    bool overlap = a.xMin < b.xMax - 1f && b.xMin < a.xMax - 1f && a.yMin < b.yMax - 1f && b.yMin < a.yMax - 1f;
                    Assert.IsFalse(overlap, $"Ô Herb {i + 1} và {j + 1} chồng nhau");
                }
            Shot("B8_Win_TenHerbs");
        }

        /// <summary>
        /// Popup có hình và chữ dài 3 dòng (ví dụ Reserve; người dùng 03/12/2026: hình bị lệch lên trên): hình lớn, căn giữa,
        /// chữ sát trên nút, hình không đè chữ — giống popup mất Life.
        /// </summary>
        [UnityTest]
        public IEnumerator B_IconPopup_LongText_IconCenteredAboveText()
        {
            yield return Load(SceneNames.Gameplay);
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            Sprite icon = GameServices.Database.GetBooster(BoosterIds.Reserve)?.icon;
            Assert.IsNotNull(icon, "Cần icon Reserve để thử");
            popup.ShowWithIcon("Reserve", "Reserve đang có Tile hoặc Tray đang trống. Lấy hết Tile trong Reserve về Tray trước.",
                icon, ("Đã hiểu", () => { }));
            yield return Wait(0.7f);
            AssertWarningLayout(popup, "B12");
            Shot("B12_IconPopup_Reserve");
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
            Assert.AreEqual("Rời màn?", PopupTitle(popup), "B11: popup xác nhận");
            AssertWarningLayout(popup, "B11");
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
            BoardTile partner = glued.GluePartner;
            controller.HandleTileClicked(glued.Id);
            // Kiểm tra ngay trong frame chạm (coroutine chạy tới lần chờ đầu tiên): một frame batchmode có thể dài hơn lượt bay.
            Assert.IsTrue(controller.GetView(glued.Id).IsMoving && controller.GetView(partner.Id).IsMoving,
                "B12: cả 2 Tile của cặp Glue rời Board cùng lúc (không bay lần lượt)");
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

        /// <summary>
        /// Hướng dẫn dùng thử Booster (người dùng 03/12/2026, theo game mẫu): Level 6 đóng màn mở khóa, chưa có Tile trong Tray thì chưa chỉ;
        /// chọn 1 Tile thì màn tối lại, bàn tay chỉ nút Undo, chạm Tile bị chặn; bấm Undo thì xong và không hiện lại.
        /// Level 7: Shuffle dùng được ngay nên chỉ ngay sau khi đóng màn mở khóa.
        /// </summary>
        [UnityTest]
        public IEnumerator C_BoosterTutorial_PointsAtNewBooster_UntilUsed()
        {
            PlayerProgress progress = GameServices.Progress;
            progress.SetCurrentLevelForDebug(6);
            yield return Load(SceneNames.Gameplay);
            var controller = Object.FindFirstObjectByType<GameplayController>();
            var tutorial = Object.FindFirstObjectByType<BoardTutorial>();
            var unlock = Object.FindFirstObjectByType<BoosterUnlockPopup>();
            yield return WaitFor(() => unlock.IsOpen, 3f);
            yield return Wait(0.6f);
            Assert.IsTrue(Tap("ShowMeButton"), "C11: nút Thử ngay");
            yield return Wait(0.6f);
            Assert.IsFalse(tutorial.IsActive, "C11: Tray trống, Undo chưa có tác dụng nên chưa chỉ");

            controller.HandleTileClicked(BestTile(controller.Session).Id);
            yield return WaitIdle(controller);
            yield return Wait(0.4f);
            Assert.IsTrue(tutorial.IsActive, "C11: có Tile trong Tray thì chỉ vào Undo");
            Assert.AreEqual(BoosterIds.Undo, tutorial.PointedBoosterId);
            Assert.IsTrue(AnyText("Chạm Undo"), "C11: lời nhắc cách dùng Undo");
            int trayBefore = controller.Session.Tray.Count;
            controller.HandleTileClicked(BestTile(controller.Session).Id);
            yield return Wait(0.3f);
            Assert.AreEqual(trayBefore, controller.Session.Tray.Count, "C11: đang chỉ Booster thì chạm Tile bị chặn");
            Shot("C11_BoosterTutorial_Undo");

            controller.UseBooster(BoosterIds.Undo);
            yield return WaitIdle(controller);
            yield return Wait(0.4f);
            Assert.IsFalse(tutorial.IsActive, "C11: bấm Undo thì xong hướng dẫn");
            Assert.AreEqual(0, controller.Session.Tray.Count, "C11: Undo đã chạy");
            Assert.IsTrue(progress.IsBoosterTutorialDone(BoosterIds.Undo), "C11: lưu đã xem hướng dẫn Undo");
            controller.HandleTileClicked(BestTile(controller.Session).Id);
            yield return WaitIdle(controller);
            yield return Wait(0.4f);
            Assert.IsFalse(tutorial.IsActive, "C11: không chỉ lại lần thứ hai");

            // Level 7: Shuffle chỉ ngay sau khi đóng màn mở khóa.
            progress.SetCurrentLevelForDebug(7);
            yield return Load(SceneNames.Gameplay);
            tutorial = Object.FindFirstObjectByType<BoardTutorial>();
            unlock = Object.FindFirstObjectByType<BoosterUnlockPopup>();
            yield return WaitFor(() => unlock.IsOpen, 3f);
            yield return Wait(0.6f);
            Assert.IsTrue(Tap("ShowMeButton"));
            yield return WaitFor(() => tutorial.IsActive, 2f);
            Assert.AreEqual(BoosterIds.Shuffle, tutorial.PointedBoosterId, "C12: Shuffle chỉ ngay khi vào Level 7");
            Object.FindFirstObjectByType<GameplayController>().UseBooster(BoosterIds.Undo);
            yield return Wait(0.3f);
            Assert.AreEqual(BoosterIds.Shuffle, tutorial.PointedBoosterId, "C12: bấm Booster khác bị chặn");
            Shot("C12_BoosterTutorial_Shuffle");
        }

        [UnityTest]
        public IEnumerator C_BoosterEffects_UndoShuffleReserveMagicExtra()
        {
            GameServices.Progress.SetCurrentLevelForDebug(10);
            foreach (BoosterDefinition b in GameServices.Database.Boosters) GameServices.Progress.MarkBoosterIntroduced(b.id);
            foreach (BoosterDefinition b in GameServices.Database.Boosters) GameServices.Progress.AddItem(ItemKind.Booster, b.id, 3);
            foreach (BoosterDefinition b in GameServices.Database.Boosters) GameServices.Progress.MarkBoosterTutorialDone(b.id);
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
            Assert.IsTrue(controller.IsEightSlotTrayShown, "C8: hiện ảnh Tray 8 ô (có \"+1\")");
            for (int i = 1; i < 8; i++)
                Assert.Greater(controller.GetTraySlotPosition(i).x, controller.GetTraySlotPosition(i - 1).x, $"C8: ô {i + 1} nằm bên phải ô {i}");
            for (int i = 0; i < session.Tray.Count; i++)
                Assert.Less(Vector2.Distance(controller.GetView(session.Tray[i].Id).Rect.anchoredPosition, controller.GetTraySlotPosition(i)), 0.5f,
                    $"C8: Tile ô {i + 1} nằm đúng ô sau khi Tray scale");
            Assert.LessOrEqual(controller.TrayTileScale, 1f, "C8: Tile trong Tray 8 ô không to hơn Tile Board");
            for (int i = 0; i < session.Tray.Count; i++)
                Assert.AreEqual(controller.TrayTileScale, controller.GetView(session.Tray[i].Id).transform.localScale.x, 0.001f,
                    $"C8: Tile ô {i + 1} thu nhỏ theo Tray 8 ô");
            Debug.Log($"[C8] Tỉ lệ Tile trong Tray 8 ô: {controller.TrayTileScale:0.000}, số Tile trong Tray: {session.Tray.Count}");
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
                        Assert.IsFalse(text.text.Contains("vàng"), $"D1: nút mua chỉ ghi số, đang là '{text.text}'");
            Shot("D1_Store");

            // D3 thiếu Gold
            var popup = Object.FindFirstObjectByType<MessagePopup>();
            Button buy = cards[0].GetComponentInChildren<Button>();
            GameServices.Progress.SetGoldForDebug(0);
            buy.onClick.Invoke();
            yield return Wait(0.6f);
            Assert.IsTrue(popup.IsOpen, "D3: thiếu Gold hiện popup");
            Assert.AreEqual("Không đủ vàng", PopupTitle(popup));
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
            Assert.AreEqual("Hết mạng", PopupTitle(popup));
            Shot("E2_OutOfLives");

            GameServices.Progress.SetLifeState(GameServices.Progress.MaxLives, 0);
            yield return Load(SceneNames.Gameplay);
            Assert.IsNull(Object.FindFirstObjectByType<HeaderBarView>(), "E1: trong Gameplay không hiện Life");
        }

        // ================= G. Thanh điều hướng =================

        [UnityTest]
        public IEnumerator G_Navigation_RankingOpensAfterLevelTen_ShowsLeaderboard()
        {
            GameServices.Progress.SetCurrentLevelForDebug(11);
            yield return Load(SceneNames.MainMenu);
            var nav = Object.FindFirstObjectByType<NavigationBarView>();
            Assert.IsTrue(NavigationBarView.IsUnlocked(NavigationBarView.Destination.Ranking), "G4: thắng Level 10 thì Ranking mở");
            Canvas.ForceUpdateCanvases();
            Transform play = GameObject.Find("MainMenuCanvas/PlayButton").transform;
            Text label = play.Find("Label").GetComponent<Text>();
            Assert.AreEqual(1, label.cachedTextGenerator.lineCount, $"Home đã qua hết Level: '{label.text}' phải nằm trên 1 dòng");
            Assert.AreEqual("", play.Find("LevelText").GetComponent<Text>().text, "Home đã qua hết Level: không còn số màn");
            Assert.IsTrue(play.Find("FinishedMark").gameObject.activeSelf, "Home đã qua hết Level: tam giác hiện dấu tích");
            Shot("G4_Navigation_AllUnlocked");
            nav.Go(NavigationBarView.Destination.Ranking);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == SceneNames.Ranking, 6f);
            Assert.AreEqual(SceneNames.Ranking, SceneManager.GetActiveScene().name, "G4: Ranking mở màn bảng xếp hạng");
            yield return null;
            var ranking = Object.FindFirstObjectByType<RankingController>();
            Assert.IsNotNull(ranking, "G4: màn Ranking có RankingController");
            Assert.IsNotNull(ranking.Entries, "G4: Ranking đã dựng bảng");
            Assert.AreEqual(1, ranking.Entries.Count, "G4: không có người chơi ảo, test không gọi mạng nên chỉ có You");
            Assert.IsFalse(GameObject.Find("RankingCanvas/RankingScroll/Content/Row_2") != null
                           && GameObject.Find("RankingCanvas/RankingScroll/Content/Row_2").activeSelf, "G4: dòng trống bị ẩn");

            // Giả lập dữ liệu online: 4 người chơi thật, một người đạt Lv 10 trước You.
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            ranking.Show(new List<OnlineScore>
            {
                new OnlineScore("a", "Alice#1", 10, now - 86400), new OnlineScore("b", "Bob#2", 8, now),
                new OnlineScore("c", "Cara#3", 5, now), new OnlineScore("d", "Dan#4", 2, now)
            }, "me");
            Canvas.ForceUpdateCanvases();
            Assert.AreEqual(5, ranking.Entries.Count, "G4: 4 người thật + You");
            RankingEntry player = ranking.Entries.First(e => e.IsPlayer);
            Assert.AreEqual(10, player.Level, "G4: dòng You hiện Lv. 10");
            Assert.AreEqual(2, player.Rank, "G4: Alice đạt Lv 10 trước nên đứng trên You");
            Transform pinned = GameObject.Find("RankingCanvas/PinnedPlayerRow").transform;
            Assert.AreEqual("Bạn", pinned.Find("Name").GetComponent<Text>().text, "G4: dòng ghim đáy là You");
            Assert.AreEqual(player.Rank.ToString(), pinned.Find("Rank").GetComponent<Text>().text, "G4: dòng ghim hiện đúng hạng");
            Transform first = GameObject.Find("RankingCanvas/RankingScroll/Content/Row_1").transform;
            Assert.AreEqual("Alice", first.Find("Name").GetComponent<Text>().text, "G4: hạng 1 là người thật Lv cao nhất");
            Assert.IsTrue(first.Find("Trophy").gameObject.activeSelf, "G4: top 3 có cúp");
            // Vùng cuộn kéo giãn tới thanh điều hướng (04/12/2026): dòng đầu vẫn nằm trong vùng cuộn và không bị RectMask2D cắt.
            yield return null;
            var viewportRect = (RectTransform)GameObject.Find("RankingCanvas/RankingScroll").transform;
            var viewportCorners = new Vector3[4];
            var rowCorners = new Vector3[4];
            viewportRect.GetWorldCorners(viewportCorners);
            ((RectTransform)first).GetWorldCorners(rowCorners);
            Assert.LessOrEqual(rowCorners[1].y, viewportCorners[1].y + 1f, "G4: dòng 1 không vượt mép trên vùng cuộn");
            Assert.Greater(rowCorners[0].y, viewportCorners[0].y, "G4: dòng 1 nằm trong vùng cuộn");
            Assert.IsFalse(first.Find("Name").GetComponent<Text>().canvasRenderer.cull, "G4: dòng 1 không bị cắt khỏi vùng cuộn");
            Assert.IsFalse(GameObject.Find("RankingCanvas/RankingScroll/Content/Row_4/Trophy") != null
                           && GameObject.Find("RankingCanvas/RankingScroll/Content/Row_4/Trophy").activeSelf, "G4: hạng 4 không có cúp");
            Assert.IsFalse(GameObject.Find("RankingCanvas/RankingScroll/Content/Row_6") != null
                           && GameObject.Find("RankingCanvas/RankingScroll/Content/Row_6").activeSelf, "G4: chỉ hiện 5 dòng");
            Shot("G4_Ranking");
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
            // Đo theo đơn vị thiết kế 1080 × 1920 (chia tỉ lệ Canvas), không theo pixel: Canvas Expand thu nhỏ theo cửa sổ test.
            float gap = ((b1.position.y - b2.position.y) - b1.rect.height * b1.lossyScale.y) / b1.lossyScale.y;
            Assert.Greater(gap, 10f, $"I5: 2 nút phải cách nhau rõ (cách {gap:0} đơn vị)");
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
