using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Chụp ảnh bố cục các scene (1080 × 1920) để so với Figma, không lưu thay đổi vào scene.
    /// Ảnh lưu ở Library/SceneSnapshots (không vào git). Dùng khi soát giao diện sau mỗi lần dựng lại scene.
    /// </summary>
    public static class SceneSnapshot
    {
        private const string OutputFolder = "Library/SceneSnapshots";

        [MenuItem("Tools/Alchemy Tile Match/Debug/Chụp ảnh các scene", priority = 90)]
        public static void CaptureAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(OutputFolder);
            Capture(SceneNames.Boot);
            Capture(SceneNames.Boot, "Full", null, null, () => SetBootProgress(1f));
            // Logo Loading trên màn dài hơn 9:16 (9:19.5, 9:21): không bị cắt, không đè nhân vật ở nền.
            Capture(SceneNames.Boot, "Ratio9x19_5", null, null, null, 1080, 2340);
            Capture(SceneNames.Boot, "Ratio9x21", null, null, null, 1080, 2520);
            Capture(SceneNames.MainMenu);
            // Người chơi mới: Workshop và Ranking đang khóa (không có save trong Editor = chưa thắng Level nào).
            Capture(SceneNames.MainMenu, "NavLocked", null, null,
                () => Object.FindFirstObjectByType<NavigationBarView>()?.RefreshLocks());
            // Chuyển động đổi tab (Home → Shop) ở 5 khoảnh khắc: ô xanh ↔ nhà vàng.
            for (int step = 0; step <= 4; step++)
            {
                float t = step / 4f;
                Capture(SceneNames.MainMenu, "NavMorph" + step, null, null, () =>
                    Object.FindFirstObjectByType<NavigationBarView>()
                        ?.PreviewTransition(NavigationBarView.Destination.Home, NavigationBarView.Destination.Shop, t));
            }
            // Điểm danh / Nhiệm vụ hằng ngày (popup từ nút tắt ở Home); GameServices dùng save trống trong Editor.
            Capture(SceneNames.MainMenu, "Login", null, null, () =>
            {
                GameServices.InitializeForEditorSnapshot();
                Object.FindFirstObjectByType<LoginRewardPopup>(FindObjectsInactive.Include)?.Show();
            });
            Capture(SceneNames.MainMenu, "LoginClaimed", null, null, () =>
            {
                GameServices.InitializeForEditorSnapshot();
                GameServices.LoginReward.TryClaim(out _);
                Object.FindFirstObjectByType<LoginRewardPopup>(FindObjectsInactive.Include)?.Show();
            });
            Capture(SceneNames.MainMenu, "Daily", null, null, () =>
            {
                GameServices.InitializeForEditorSnapshot();
                GameServices.DailyTasks.StartIfNeeded(); // sự kiện bắt đầu khi mở popup; bắt đầu trước để Report được tính
                GameServices.DailyTasks.Report(DailyTaskType.MatchTiles, 30);
                GameServices.DailyTasks.Report(DailyTaskType.PlayLevel, 1);
                GameServices.DailyTasks.Report(DailyTaskType.CompleteLevels, 1);
                Object.FindFirstObjectByType<DailyTasksPopup>(FindObjectsInactive.Include)?.Show();
            });
            Capture(SceneNames.Store);
            // Ranking: người chơi đã thắng Level 10 (Edit Mode không gọi mạng nên chỉ có dòng You).
            Capture(SceneNames.Ranking, "Leaderboard", null, null, () =>
            {
                GameServices.InitializeForEditorSnapshot();
                GameServices.Progress.SetCurrentLevelForDebug(GameServices.Progress.FinalLevel + 1);
                Object.FindFirstObjectByType<RankingController>()?.Show(null, null);
            });
            Capture(SceneNames.Workshop, "Brew", "WorkshopCanvas/InventoryPanel");
            Capture(SceneNames.Workshop, "Inventory", "WorkshopCanvas/BrewPanel", "WorkshopCanvas/InventoryPanel");
            Capture(SceneNames.Workshop, "Recipes", "WorkshopCanvas/InventoryPanel", "WorkshopCanvas/RecipesPopup");
            Capture(SceneNames.Workshop, "NewPotion", "WorkshopCanvas/InventoryPanel", null, () => ShowSamplePotion(false));
            Capture(SceneNames.Workshop, "PotionBrewed", "WorkshopCanvas/InventoryPanel", null, () => ShowSamplePotion(true));
            // Vầng sáng xoay 60°: vẫn phải nằm giữa lọ (kiểm tra tâm xoay).
            Capture(SceneNames.Workshop, "NewPotionRotated", "WorkshopCanvas/InventoryPanel", null, () =>
            {
                ShowSamplePotion(false);
                GameObject aura = GameObject.Find("WorkshopCanvas/NewPotionPopup/Root/Content/Aura");
                if (aura != null) aura.transform.Rotate(0f, 0f, -60f);
            });
            Capture(SceneNames.Gameplay);
            Capture(SceneNames.Gameplay, "Settings", null, "GameplayCanvas/SettingsPopup/PopupRoot");
            Capture(SceneNames.Gameplay, "Popup", null, "GameplayCanvas/Popup/PopupRoot");
            Capture(SceneNames.Gameplay, "Win", null, null, ShowSampleWin);
            Capture(SceneNames.Gameplay, "About", null, null, () => ShowSampleMessage("Giới thiệu",
                "Alchemy Tile Match\n\nGhép. Thu thập. Pha chế.\nMột cuộc phiêu lưu giải đố giả kim ấm áp.\n\n" +
                "Ghép ba ô giống nhau,\nthu thập thảo mộc và pha\nnhững lọ thuốc phép của riêng bạn.", "Đã hiểu"));
            Capture(SceneNames.Gameplay, "Support", null, null, () => ShowSampleMessage("Hỗ trợ",
                "Làm sao để có Herb?\nGhép 3 ô giống nhau rồi hoàn thành màn.\n\n" +
                "Làm sao để pha Potion?\nChọn 2–3 nguyên liệu ở Xưởng\nrồi bấm Pha chế.\n\n" +
                "Làm sao để có thêm mạng?\nChờ mạng tự hồi, hoặc hồi đầy bằng vàng.", "Đã hiểu"));
            Capture(SceneNames.Gameplay, "BoosterUnlock", null, null, () =>
            {
                var database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
                Object.FindFirstObjectByType<BoosterUnlockPopup>(FindObjectsInactive.Include)
                    ?.Show(database != null ? database.GetBooster(BoosterIds.Undo) : null, null);
            });
            Capture(SceneNames.Gameplay, "LeaveLevel", null, null, () =>
            {
                MessagePopup popup = Object.FindFirstObjectByType<MessagePopup>(FindObjectsInactive.Include);
                popup?.ShowConfirm("Rời màn?", "Bạn sẽ mất 1 mạng\nvà Herb của lượt chơi này.",
                    GameDatabaseBuilder.FindSprite("ICO_Life_Broken"), ("Ở lại", () => { }), ("Rời đi", () => { }));
            });
            Capture(SceneNames.Gameplay, "RefillLife", null, null, () => ShowSampleMessage("Hồi đầy mạng",
                "4 / 5\nMạng tiếp theo sau 25:19\nHồi đầy 5 mạng", "Hồi đầy · 250", "Chờ"));
            Capture(SceneNames.Gameplay, "OutOfSpace", null, null, () => ShowSampleMessage("Hết chỗ!",
                "Khay đã đầy.\nHerb trong lượt này sẽ không được nhận.", "Chơi tiếp · 250", "Bỏ cuộc"));
            CaptureScreenRatios();
            Debug.Log($"[SceneSnapshot] Đã chụp vào {Path.GetFullPath(OutputFolder)}");
        }

        /// <summary>
        /// Các màn chính trên điện thoại dài 20:9 (1080 × 2400, BlueStacks và đa số máy mới) và máy tính bảng 3:4 (1536 × 2048):
        /// không được cắt mép (04/12/2026: thanh trên và tab Ranking bị cắt trên BlueStacks).
        /// </summary>
        public static void CaptureScreenRatios()
        {
            Directory.CreateDirectory(OutputFolder);
            // Notch20x9: giả lập tai thỏ / camera đục lỗ lẹm 130 đơn vị ở mép trên (SafeAreaFitter).
            foreach ((string suffix, int width, int height, float notch) in new[]
                         { ("Ratio20x9", 1080, 2400, 0f), ("Tablet3x4", 1536, 2048, 0f), ("Notch20x9", 1080, 2400, 130f) })
            {
                System.Action safeArea = () =>
                {
                    foreach (SafeAreaFitter fitter in Object.FindObjectsByType<SafeAreaFitter>(FindObjectsSortMode.None))
                        fitter.ApplyInsets(notch, 0f);
                };
                Capture(SceneNames.Boot, suffix, null, null, safeArea, width, height);
                Capture(SceneNames.MainMenu, suffix, null, null, safeArea, width, height);
                Capture(SceneNames.Store, suffix, null, null, safeArea, width, height);
                Capture(SceneNames.Workshop, "Brew" + suffix, "WorkshopCanvas/InventoryPanel", null, safeArea, width, height);
                Capture(SceneNames.Workshop, "Inventory" + suffix, "WorkshopCanvas/BrewPanel", "WorkshopCanvas/InventoryPanel", safeArea, width, height);
                Capture(SceneNames.Gameplay, suffix, null, null, safeArea, width, height);
                Capture(SceneNames.Ranking, suffix, null, null, () =>
                {
                    safeArea();
                    GameServices.InitializeForEditorSnapshot();
                    Object.FindFirstObjectByType<RankingController>()?.Show(null, null);
                }, width, height);
            }
        }

        /// <summary>Lối vào dòng lệnh: neo Level/Play ở Home và khu pha chế ở Workshop theo mép dưới rồi chụp các tỉ lệ màn hình.</summary>
        public static void BatchFixBottomAnchorsAndCapture()
        {
            MetaSceneBuilder.FixBottomAnchors();
            CaptureScreenRatios();
        }

        /// <summary>Lối vào dòng lệnh: gắn Safe Area vào 6 scene rồi chụp các tỉ lệ màn hình.</summary>
        public static void BatchInstallSafeAreaAndCapture()
        {
            SceneBuilder.InstallSafeArea();
            CaptureScreenRatios();
        }

        /// <summary>Mở scene, ẩn/hiện đối tượng theo đường dẫn, render Canvas qua camera ra PNG.</summary>
        private static void Capture(string sceneName, string suffix = null, string hide = null, string show = null,
            System.Action prepare = null, int width = 1080, int height = 1920)
        {
            EditorSceneManager.OpenScene(SceneBuilder.GetScenePath(sceneName), OpenSceneMode.Single);
            if (hide != null) GameObject.Find(hide)?.SetActive(false);
            if (show != null) FindIncludingInactive(show)?.SetActive(true);
            prepare?.Invoke();

            Camera camera = Object.FindFirstObjectByType<Camera>();
            var texture = new RenderTexture(width, height, 24);
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
                // Canvas Scaler không tự chạy khi chụp trong Editor: tính tỉ lệ như Scale With Screen Size cho kích thước chụp.
                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && canvas.isRootCanvas)
                {
                    float scaleW = width / scaler.referenceResolution.x;
                    float scaleH = height / scaler.referenceResolution.y;
                    canvas.scaleFactor = scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand
                        ? Mathf.Min(scaleW, scaleH)
                        : Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(scaleW, 2f), Mathf.Log(scaleH, 2f), scaler.matchWidthOrHeight));
                }
            }
            camera.targetTexture = texture;
            Canvas.ForceUpdateCanvases();
            // Vùng cắt RectMask2D được tính theo bố cục trước khi đổi tỉ lệ chụp: tính lại để không cắt nhầm nội dung cuộn.
            foreach (RectMask2D mask in Object.FindObjectsByType<RectMask2D>(FindObjectsSortMode.None)) mask.PerformClipping();
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture.active = texture;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            string file = Path.Combine(OutputFolder, sceneName + (suffix != null ? "_" + suffix : "") + ".png");
            File.WriteAllBytes(file, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            texture.Release();
        }

        /// <summary>Popup Level Complete mẫu với 5 Herb ×3 (giống lúc thắng), không có lọ trang trí.</summary>
        /// <summary>Đặt thanh Loading về mức value (0–1) để chụp; gọi hàm SetProgress riêng của BootController.</summary>
        private static void SetBootProgress(float value)
        {
            var boot = Object.FindFirstObjectByType<BootController>();
            typeof(BootController).GetMethod("SetProgress",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.Invoke(boot, new object[] { value });
        }

        /// <summary>Màn nhận Potion mẫu (Cooling Potion): brewed = màn "POTION BREWED!", không thì "NEW POTION".</summary>
        private static void ShowSamplePotion(bool brewed)
        {
            var database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            NewPotionPopup popup = Object.FindFirstObjectByType<NewPotionPopup>(FindObjectsInactive.Include);
            if (database == null || popup == null || database.Potions.Count == 0) return;
            PotionDefinition potion = database.Potions[0];
            if (brewed) popup.ShowBrewed(potion);
            else popup.Show(potion);
        }

        /// <summary>Popup thông báo mẫu với các nút cho sẵn (kiểm tra nút nằm sát đáy bảng).</summary>
        private static void ShowSampleMessage(string title, string body, params string[] buttons)
        {
            MessagePopup popup = Object.FindFirstObjectByType<MessagePopup>(FindObjectsInactive.Include);
            if (popup == null) return;
            var specs = new MessagePopup.ButtonSpec[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
                specs[i] = new MessagePopup.ButtonSpec(buttons[i], null, i == 1 ? MessagePopup.ButtonStyle.Red : MessagePopup.ButtonStyle.Teal);
            popup.Present(title, body, null, null, null, specs, () => { });
        }

        private static void ShowSampleWin()
        {
            MessagePopup popup = Object.FindFirstObjectByType<MessagePopup>(FindObjectsInactive.Include);
            var database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);
            if (popup == null || database == null) return;
            var items = new System.Collections.Generic.List<MessagePopup.Item>();
            foreach (string id in new[] { "crystal_dew", "moon_mint", "dawn_flower", "vital_root", "ember_mushroom" })
            {
                HerbDefinition herb = database.GetHerb(id);
                items.Add(new MessagePopup.Item(herb?.icon, 3, herb?.displayName ?? id, id == "ember_mushroom"));
            }
            popup.ShowLevelReward("Hoàn thành màn", database.LevelWinGold, string.Empty, items,
                new MessagePopup.ButtonSpec("Tiếp tục", null));
        }

        private static GameObject FindIncludingInactive(string path)
        {
            string[] parts = path.Split('/');
            GameObject rootObject = null;
            foreach (GameObject candidate in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (candidate.name == parts[0]) rootObject = candidate;
            if (rootObject == null) return null;
            Transform current = rootObject.transform;
            for (int i = 1; i < parts.Length && current != null; i++) current = current.Find(parts[i]);
            return current != null ? current.gameObject : null;
        }
    }
}
