using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static AlchemyTileMatch.EditorTools.FigmaUi;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Dựng scene Boot (Loading), MainMenu (Home), Workshop (Brew + Inventory), Store (Shop), Ranking theo đúng các màn Figma
    /// (toạ độ khung 941 × 1672 nhân K). Tính năng chưa chốt (Coins tiền thật) hiện "Sắp có".
    /// </summary>
    public static class MetaSceneBuilder
    {
        public const string ItemCellPrefabPath = "Assets/Prefabs/UI/ItemCell.prefab";
        public const string StockCellPrefabPath = "Assets/Prefabs/UI/StockCell.prefab";
        public const string RecipeRowPrefabPath = "Assets/Prefabs/UI/RecipeRow.prefab";

        private static readonly Color DimColor = new Color(0.2f, 0.2f, 0.2f, 0.45f);

        /// <summary>Chữ tự thu nhỏ từ maxFigmaPx xuống tối thiểu minFigmaPx để luôn vừa khung trên MỘT dòng (không bẻ dòng).</summary>
        private static void FitOneLine(Text text, float maxFigmaPx, float minFigmaPx)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = Mathf.RoundToInt(maxFigmaPx * K);
            text.resizeTextMinSize = Mathf.RoundToInt(minFigmaPx * K);
            text.horizontalOverflow = HorizontalWrapMode.Wrap; // best fit chỉ co chữ khi có giới hạn chiều rộng
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        [MenuItem("Tools/Alchemy Tile Match/Rebuild MainMenu + Workshop + Store + Ranking Scenes", priority = 22)]
        private static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Dựng lại scene",
                    "Ghi đè Assets/Scenes/Boot, MainMenu, Workshop, Store, Ranking bằng bản dựng mới?", "Ghi đè", "Hủy")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildBoot(SceneBuilder.GetScenePath(SceneNames.Boot));
            BuildMainMenu(SceneBuilder.GetScenePath(SceneNames.MainMenu));
            BuildWorkshop(SceneBuilder.GetScenePath(SceneNames.Workshop));
            BuildStore(SceneBuilder.GetScenePath(SceneNames.Store));
            BuildRanking(SceneBuilder.GetScenePath(SceneNames.Ranking));
        }

        /// <summary>Lối vào dòng lệnh: chỉ dựng lại MainMenu rồi gắn lại phản hồi nhấn cho Button.</summary>
        public static void BatchRebuildMainMenu()
        {
            ProceduralUiSprites.GeneratePlayButtonSprites();
            BuildMainMenu(SceneBuilder.GetScenePath(SceneNames.MainMenu));
            ButtonFeedbackInstaller.InstallAll();
            AssetDatabase.SaveAssets();
        }

        // ================= Boot / Loading (Figma "02 / Loading") =================

        public static void BuildBoot(string path)
        {
            Scene scene = NewScene(out RectTransform canvas, "BootCanvas", UiArt.LoadingBackground);

            // Logo Figma "Art / Logo" (120,155, 701×467) nằm đúng giữa khung 941 nên neo giữa-trên: màn cao hơn/thấp hơn
            // vẫn cách mép trên như Figma và luôn ở giữa. Ngay sau Background, dưới thanh tiến trình và chữ. Không animation.
            Image logo = Img(canvas, "Logo", UiArt.Load(UiArt.LoadingLogo), 120f, 155f, 701f, 467f);
            RectTransform logoRect = logo.rectTransform;
            logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 1f);
            logoRect.pivot = new Vector2(0.5f, 1f);
            logoRect.anchoredPosition = new Vector2((120f + 701f * 0.5f - 941f * 0.5f) * K, -155f * K);

            // Thanh tiến trình Figma "Loading / Polished gold and aqua progress" (100,1420, 741×88), toạ độ con tính trong thanh.
            RectTransform bar = PlaceFromBottom(Rect(canvas, "ProgressBar"), 100f, 1420f, 741f, 88f);
            CenterHorizontally(bar, 100f, 741f); // màn dài hơn 9:16 (canvas rộng hơn 1080) vẫn ở giữa, không lệch/cắt mép phải
            Img(bar, "Frame", UiArt.Load(UiArt.LoadingFrame), 0f, 0f, 741f, 88f, false);

            // Phần chạy: ảnh fill (rãnh 445×41 tại 28,21 + quầng sáng 10 px) kéo giãn ngang; BootController đổi chiều rộng.
            Image fill = Sliced(bar, "Fill", UiArt.Load(UiArt.LoadingFill), 18f, 11f, 61f, 61f, 2f / K);
            RectTransform fillRect = fill.rectTransform;
            // Vệt bóng (Figma 39,24 rộng tới 462): cách mép phần chạy 21 px mỗi bên, cao 12.
            Image gloss = Sliced(fillRect, "Gloss", UiArt.Load(UiArt.LoadingGloss), 0f, 13f, 0f, 12f, 2f / K);
            gloss.rectTransform.anchorMin = new Vector2(0f, 1f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            gloss.rectTransform.offsetMin = new Vector2(21f * K, -25f * K);
            gloss.rectTransform.offsetMax = new Vector2(-21f * K, -13f * K);
            // Lấp lánh (Figma 28,18, 445×48) bị cắt theo phần đã chạy.
            RectTransform sparkleMask = Rect(fillRect, "SparkleMask");
            SceneBuilder.Stretch(sparkleMask);
            sparkleMask.offsetMin = new Vector2(10f * K, 6f * K);
            sparkleMask.offsetMax = new Vector2(-10f * K, -7f * K);
            sparkleMask.gameObject.AddComponent<RectMask2D>();
            Img(sparkleMask, "Sparkles", UiArt.Load(UiArt.LoadingSparkles), 0f, 0f, 445f, 48f, false);
            // Rãnh đầy dài 685 nên lặp thêm một dải lấp lánh nối tiếp để phần cuối thanh không trơn.
            Img(sparkleMask, "Sparkles2", UiArt.Load(UiArt.LoadingSparkles), 445f, 0f, 445f, 48f, false);
            // Đầu sáng (Figma 451,24, 20×34): bám mép phải phần chạy.
            Image edge = Img(fillRect, "LeadingEdge", UiArt.Load(UiArt.LoadingLeadingEdge), 0f, 0f, 20f, 34f, false);
            edge.rectTransform.anchorMin = edge.rectTransform.anchorMax = new Vector2(1f, 1f);
            edge.rectTransform.anchoredPosition = new Vector2(-22f * K, -30f * K);

            // Chữ Figma "Loading…  65%": Baloo 2 Bold 34, #fff5d6, không viền.
            Text text = Label(canvas, "LoadingText", "Đang tải... 0%", 34f, new Color(1f, 0.96f, 0.84f), 150f, 1505f, 641f, 60f);
            PlaceFromBottom(text.rectTransform, 150f, 1505f, 641f, 60f);
            CenterHorizontally(text.rectTransform, 150f, 641f);

            var boot = new GameObject("Boot").AddComponent<BootController>();
            Assign(boot, ("progressFill", fillRect), ("progressText", text));
            Save(scene, path);
        }

        // ================= MainMenu / Home (Figma "01 / Home") =================

        // Phần nằm sát thanh điều hướng neo mép dưới: màn dài hơn 9:16 (Canvas Expand nới phía dưới) vẫn nằm ngay trên thanh
        // như Figma, khoảng trống dồn lên trên (04/12/2026, BlueStacks).
        private static readonly string[] HomePlayGroup = { "PlayButton", "MessageText" };
        private static readonly string[] WorkshopBrewGroup =
            { "Cauldron", "Mystery", "MysteryPotion", "IngredientSelection", "Feedback", "IngredientStock", "IngredientsHeader" };

        // Vùng cuộn kéo giãn tới sát thanh điều hướng; phần ghim đáy neo mép dưới.
        private static readonly string[] StoreStretchGroup = { "ShopScroll" };
        private static readonly string[] RankingStretchGroup = { "RankingScroll", "Scrollbar" };
        private static readonly string[] RankingBottomGroup = { "BottomFade", "PinnedBacking", "PinnedPlayerRow" };
        private static readonly string[] InventoryStretchGroup = { "Panel", "Scroll" };
        private static readonly string[] InventoryBottomGroup = { "Hint" };

        private static int AnchorGroupToBottom(Transform parent, string[] names) => ApplyToGroup(parent, names, r => AnchorToBottom(r));

        private static int StretchGroupToBottom(Transform parent, string[] names) => ApplyToGroup(parent, names, r => StretchToBottom(r));

        /// <summary>Áp dụng cho các con (theo tên) còn neo mép trên; trả về số phần tử đã đổi. Chạy lại không đổi thêm.</summary>
        private static int ApplyToGroup(Transform parent, string[] names, System.Action<RectTransform> change)
        {
            int changed = 0;
            foreach (string name in names)
            {
                if (!(parent.Find(name) is RectTransform rect) || !Mathf.Approximately(rect.anchorMin.y, 1f)) continue;
                change(rect);
                changed++;
            }
            return changed;
        }

        /// <summary>
        /// Vá scene đã có (không dựng lại) cho màn dài hơn 9:16: Play ở Home và khu pha chế ở Workshop neo mép dưới;
        /// vùng cuộn Shop, Ranking, Inventory kéo tới sát thanh điều hướng, dòng "You" / gợi ý neo mép dưới. Chạy lại được.
        /// </summary>
        [MenuItem("Tools/Alchemy Tile Match/Fix Bottom Anchors", priority = 23)]
        public static void FixBottomAnchors()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach ((string sceneName, (string parent, string[] stretch, string[] bottom)[] groups) in new[]
                     {
                         (SceneNames.MainMenu, new[] { ("MainMenuCanvas", new string[0], HomePlayGroup) }),
                         (SceneNames.Workshop, new[]
                         {
                             ("WorkshopCanvas/BrewPanel", new string[0], WorkshopBrewGroup),
                             ("WorkshopCanvas/InventoryPanel", InventoryStretchGroup, InventoryBottomGroup)
                         }),
                         (SceneNames.Store, new[] { ("StoreCanvas", StoreStretchGroup, new string[0]) }),
                         (SceneNames.Ranking, new[] { ("RankingCanvas", RankingStretchGroup, RankingBottomGroup) })
                     })
            {
                Scene scene = EditorSceneManager.OpenScene(SceneBuilder.GetScenePath(sceneName), OpenSceneMode.Single);
                int changed = 0;
                foreach ((string parentPath, string[] stretch, string[] bottom) in groups)
                {
                    GameObject parent = FindIncludingInactive(parentPath);
                    if (parent == null)
                    {
                        Debug.LogError($"[BottomAnchor] {sceneName}: không tìm thấy {parentPath}.");
                        continue;
                    }
                    changed += StretchGroupToBottom(parent.transform, stretch) + AnchorGroupToBottom(parent.transform, bottom);
                }
                if (changed > 0) EditorSceneManager.SaveScene(scene);
                Debug.Log($"[BottomAnchor] {sceneName}: đổi {changed} phần tử.");
            }
        }

        private static GameObject FindIncludingInactive(string path)
        {
            string[] parts = path.Split('/');
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != parts[0]) continue;
                Transform found = parts.Length == 1 ? root.transform : root.transform.Find(string.Join("/", parts, 1, parts.Length - 1));
                if (found != null) return found.gameObject;
            }
            return null;
        }

        public static void BuildMainMenu(string path)
        {
            Scene scene = NewScene(out RectTransform canvas, "MainMenuCanvas", "Assets/Art/Background/BG_Home_Master.png");
            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            SettingsPopup settings = GameplaySceneBuilder.CreateSettingsPopup(canvas, popup);

            // Nút tắt bên phải (Figma "Home / Shortcuts" tại 771,192): Login Reward, Daily Tasks — Sắp có.
            RectTransform shortcuts = Place(Rect(canvas, "Shortcuts"), 771f, 192f, 158.4f, 300f);
            Button login = Shortcut(shortcuts, "LoginReward", "Điểm danh", GameDatabaseBuilder.FindSprite("ICO_Chest"), 0f, 0f,
                27f, 0f, 104f, 104f);
            Button daily = Shortcut(shortcuts, "DailyTasks", "Nhiệm vụ", GameDatabaseBuilder.FindSprite("ICO_DailyTasks_Scroll"),
                0f, 151.36f, 29f, 4f, 100f, 100f);
            GameObject loginDot = RewardDot(login);
            GameObject dailyDot = RewardDot(daily);
            EngagementSceneBuilder.EnsureRewardIconSet();

            // Nút Play (Figma "Home / Play" tại 201,1192): số màn nằm trong tam giác vàng, không còn nhãn Level phía trên (08/12/2026).
            Image playImage = Img(canvas, "PlayButton", UiArt.Load(UiArt.PlayButton), 201f, 1192f, 540f, 216f, false);
            playImage.raycastTarget = true;
            Button play = playImage.gameObject.AddComponent<Button>();
            play.targetGraphic = playImage;
            Img(playImage.transform, "PlayIcon", UiArt.Load(ProceduralUiSprites.PlayTriangle), 133f, 80f, 90f, 99f);
            Text level = Label(playImage.transform, "LevelText", "1", 60f, Color.white, 139.4f, 68f, 58f, 120f); // ô cao để Baloo (dòng cao) không bị co
            level.font = SceneBuilder.LoadFont(SceneBuilder.FontExtraBoldPath); // Figma: Baloo 2 ExtraBold 60
            FitOneLine(level, 60f, 30f); // "10" tự thu nhỏ cho vừa lòng tam giác
            Outline levelEdge = level.gameObject.AddComponent<Outline>();
            levelEdge.effectColor = new Color(0.604f, 0.31f, 0.039f); // #9a4f0a
            levelEdge.effectDistance = new Vector2(2.5f * K, -2.5f * K);
            // Đã qua hết Level: tam giác hiện dấu tích thay cho số.
            Image finishedMark = Img(playImage.transform, "FinishedMark", UiArt.Load(ProceduralUiSprites.CheckMark), 142f, 102f, 52f, 52f);
            finishedMark.gameObject.SetActive(false);
            // Bông hoa của nền nút nằm đè lên góc tam giác (vùng cắt (362,576)-(548,752) trên ảnh 1983 × 793).
            Img(playImage.transform, "FlowerDecor", UiArt.Load(ProceduralUiSprites.PlayFlower), 98.58f, 156.9f, 50.65f, 47.94f);
            Text playLabel = Label(playImage.transform, "Label", "Chơi", 78f, new Color(1f, 1f, 0.95f), 235f, 71f, 200f, 110f);
            playLabel.font = SceneBuilder.LoadFont(SceneBuilder.FontPlayPath); // Figma: Nunito ExtraBold 78
            // Đã qua hết Level nút đổi chữ thành "Hoàn thành" (dài hơn "Play"): tự thu nhỏ, giữ một dòng.
            FitOneLine(playLabel, 78f, 30f);

            Text message = Label(canvas, "MessageText", "", 34f, Cream, 0f, 1040f, 941f, 60f, true);
            AnchorGroupToBottom(canvas, HomePlayGroup);

            CreateNav(canvas, NavigationBarView.Destination.Home, popup);
            CreateHeader(canvas, popup, settings);
            // Điểm danh / Nhiệm vụ hằng ngày: popup phủ cả thanh điều hướng, mở từ hai nút tắt bên phải.
            EngagementSceneBuilder.CreateLoginRewardPopup(canvas, login);
            EngagementSceneBuilder.CreateDailyTasksPopup(canvas, daily);
            OrderPopupsLast(settings, popup);

            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            Assign(controller, ("levelText", level), ("messageText", message), ("playButton", play), ("playLabel", playLabel), ("popup", popup));
            var dots = new SerializedObject(controller);
            dots.FindProperty("finishedMark").objectReferenceValue = finishedMark.gameObject;
            dots.FindProperty("loginRewardDot").objectReferenceValue = loginDot;
            dots.FindProperty("dailyTasksDot").objectReferenceValue = dailyDot;
            dots.ApplyModifiedPropertiesWithoutUndo();
            Save(scene, path);
        }

        /// <summary>Chấm đỏ ở góc trên phải vòng tròn của nút tắt; mặc định ẩn, MainMenuController bật khi có quà.</summary>
        private static GameObject RewardDot(Button shortcut)
        {
            Image dot = Img(shortcut.transform, "RewardDot", UiArt.Load(ProceduralUiSprites.RedBadge), 112f, 4f, 36f, 36f);
            dot.gameObject.SetActive(false);
            return dot.gameObject;
        }

        // ================= Workshop (Figma "04 / Workshop — Brew", "15–16 / Inventory") =================

        public static void BuildWorkshop(string path)
        {
            EnsureItemCellPrefab(true);
            EnsureStockCellPrefab(true);
            EnsureRecipeRowPrefab(true);
            Scene scene = NewScene(out RectTransform canvas, "WorkshopCanvas", "Assets/Art/Background/BG_Gameplay_Master.png");
            Overlay(canvas, "DarkTealOverlay", 0.42f, new Color(0.02f, 0.18f, 0.17f));
            var cellPrefab = AssetDatabase.LoadAssetAtPath<ItemCellView>(ItemCellPrefabPath);
            var stockPrefab = AssetDatabase.LoadAssetAtPath<ItemCellView>(StockCellPrefabPath);
            var rowPrefab = AssetDatabase.LoadAssetAtPath<RecipeRowView>(RecipeRowPrefabPath);

            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            SettingsPopup settings = GameplaySceneBuilder.CreateSettingsPopup(canvas, popup);

            // ----- Brew -----
            RectTransform brew = Rect(canvas, "BrewPanel");
            SceneBuilder.Stretch(brew);
            Image cauldron = Img(brew, "Cauldron", GameDatabaseBuilder.FindSprite("ICO_Workshop_Cauldron"), 160.5f, 399f, 620f, 413.3f);
            Text mystery = Label(brew, "Mystery", "?", 120f, Cream, 375.5f, 368f, 190f, 160f, true);
            Image mysteryPotion = Img(brew, "MysteryPotion", null, 395.5f, 330f, 150f, 150f);
            Button recipes = Shortcut(brew, "RecipesShortcut", "Công thức", UiArt.Load(UiArt.RecipesBook), 764f, 196f, 24f, 16.9f, 110f, 73f);

            // Khung chọn nguyên liệu (Figma "Workshop / Ingredient selection" tại 50,725).
            RectTransform selection = Place(Rect(brew, "IngredientSelection"), 50f, 725f, 841f, 420f);
            Sliced(selection, "Frame", UiArt.Load(ProceduralUiSprites.FrameGold), 0f, 0f, 841f, 420f, 1f);
            Sprite slotEmpty = UiArt.Load(UiArt.SlotEmpty);
            var slots = new ItemCellView[WorkshopService.SlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = (ItemCellView)PrefabUtility.InstantiatePrefab(stockPrefab, selection);
                slots[i].name = "Slot_" + (i + 1);
                Place((RectTransform)slots[i].transform, 100.5f + i * 223.52f, 42f, 190.08f, 190.08f);
            }
            Button brewButton = PillButton(selection, "BrewButton", "Pha chế", Pill.Teal, 150.5f, 258f);
            Text feedback = Label(brew, "Feedback", "", 30f, Cream, 50f, 670f, 841f, 50f, true);

            // Nguyên liệu (Figma "Ingredients / Header" 260.5,1168 và "Ingredient stock" 50,1220).
            RectTransform stock = Place(Rect(brew, "IngredientStock"), 50f, 1220f, 841f, 230f);
            Sliced(stock, "Frame", UiArt.Load(ProceduralUiSprites.FrameGold), 0f, 0f, 841f, 230f, 1f);
            (ScrollRect scroll, RectTransform stockContent) = HorizontalScroll(stock, 35f, 48f, 736f, 148f, 14f * K);
            Button more = IconButton(stock, "MoreButton", UiArt.Load(UiArt.ArrowMore), 780f, 82f, 45f, 78f);
            Image header = Sliced(brew, "IngredientsHeader", UiArt.Load(ProceduralUiSprites.HeaderPill), 260.5f, 1168f, 420f, 85f);
            Label(header.transform, "Label", "Nguyên liệu", 46f, Cream, 15f, 5f, 390f, 75f, true);
            AnchorGroupToBottom(brew, WorkshopBrewGroup);

            RectTransform locked = Rect(brew, "LockedOverlay");
            SceneBuilder.Stretch(locked);
            locked.offsetMin = new Vector2(0f, 230f);
            locked.offsetMax = new Vector2(0f, -210f);
            locked.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);
            Text lockedText = SceneBuilder.CreateText(locked, "LockedText", "", 52, FontStyle.Bold);
            SceneBuilder.Stretch(lockedText.rectTransform);

            // ----- Inventory (Figma 15/16: 2 tab Herbs/Potions, khung kem, lưới 4 cột) -----
            RectTransform inventory = Rect(canvas, "InventoryPanel");
            SceneBuilder.Stretch(inventory);
            Button herbsTab = SubTab(inventory, "HerbsTab", "Herbs", GameDatabaseBuilder.FindSprite("ICO_H01_MoonMint"), 54f, 236f, 408f, 98f);
            Button potionsTab = SubTab(inventory, "PotionsTab", "Potions", GameDatabaseBuilder.FindSprite("ICO_P05_FocusElixir"), 478f, 236f, 411f, 98f);
            Sliced(inventory, "Panel", UiArt.Load(ProceduralUiSprites.InventoryPanel), 54f, 334f, 835f, 1100f, 1f);
            Text hint = Label(inventory, "Hint", "", 28f, DarkBrown, 70f, 1385f, 800f, 40f);
            RectTransform invScroll = Place(Rect(inventory, "Scroll"), 90f, 360f, 761f, 1020f);
            RectTransform invContent = VerticalGridScroll(invScroll, new Vector2(168f * K, 166f * K), new Vector2(13f * K, 15f * K), 4);
            StretchGroupToBottom(inventory, InventoryStretchGroup);
            AnchorGroupToBottom(inventory, InventoryBottomGroup);

            // ----- Popup Recipes (Figma "Workshop / Recipes") -----
            RectTransform recipesRoot = Rect(canvas, "RecipesPopup");
            SceneBuilder.Stretch(recipesRoot);
            recipesRoot.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);
            RectTransform recipesPanel = Place(Rect(recipesRoot, "Panel"), 50f, 200f, 841f, 1230f);
            GameplaySceneBuilder.AddPopupAnimator(recipesRoot, recipesPanel);
            GameplaySceneBuilder.ApplyPanelArt(recipesPanel.gameObject.AddComponent<Image>());
            Label(recipesPanel, "Title", "Công thức", 54f, Cream, 160f, 150f, 521f, 110f, true);
            Button recipesClose = IconButton(recipesPanel, "CloseButton", UiArt.Load(UiArt.CloseButton), 734f, 150f, 104f, 104f);
            Text recipesLocked = Label(recipesPanel, "LockedText", "", 28f, DarkBrown, 60f, 300f, 721f, 36f);
            RectTransform recipesScroll = Place(Rect(recipesPanel, "Scroll"), 75f, 335f, 691f, 680f);
            RectTransform recipeContent = VerticalListScroll(recipesScroll);
            recipesRoot.gameObject.SetActive(false);

            NewPotionPopup newPotion = CreateNewPotionPopup(canvas);
            SellPotionPopup sell = CreateSellPopup(canvas);
            NavigationBarView nav = CreateNav(canvas, NavigationBarView.Destination.Workshop, popup);
            CreateHeader(canvas, popup, settings);
            // Hướng dẫn pha chế phủ lên thanh trên và thanh điều hướng (chặn bấm), dưới popup Potion mới hiện ra sau khi Brew.
            BoardTutorial brewTutorial = GameplaySceneBuilder.CreateBoardTutorial(canvas);
            // Popup Recipes, Bán Potion, Potion mới phủ lên cả thanh trên và thanh điều hướng.
            recipesRoot.SetAsLastSibling();
            sell.transform.SetAsLastSibling();
            newPotion.transform.SetAsLastSibling();
            OrderPopupsLast(settings, popup);

            var controller = canvas.gameObject.AddComponent<WorkshopController>();
            Assign(controller, ("navigationBar", nav), ("brewPanel", brew.gameObject), ("inventoryPanel", inventory.gameObject),
                ("recipesButton", recipes), ("recipesPopupRoot", recipesRoot.gameObject), ("recipesCloseButton", recipesClose),
                ("brewLockedOverlay", locked.gameObject), ("brewLockedText", lockedText), ("brewButton", brewButton),
                ("brewFeedbackText", feedback), ("ingredientContainer", stockContent), ("ingredientScroll", scroll),
                ("moreIngredientsButton", more), ("cauldron", (RectTransform)cauldron.transform),
                ("mysteryText", mystery), ("mysteryPotion", mysteryPotion), ("slotEmptySprite", slotEmpty),
                ("slotFilledSprite", UiArt.Load(ProceduralUiSprites.SlotFilled)), ("stockCellPrefab", stockPrefab),
                ("herbsSubTabButton", herbsTab), ("potionsSubTabButton", potionsTab), ("inventoryContainer", invContent),
                ("inventoryHintText", hint), ("recipeContainer", recipeContent), ("recipesLockedText", recipesLocked),
                ("itemCellPrefab", cellPrefab), ("recipeRowPrefab", rowPrefab), ("messagePopup", popup), ("sellPopup", sell),
                ("newPotionPopup", newPotion), ("brewTutorial", brewTutorial), ("tabSelectedSprite", UiArt.Load(ProceduralUiSprites.TabSelected)),
                ("tabNormalSprite", UiArt.Load(ProceduralUiSprites.TabNormal)));
            var so = new SerializedObject(controller);
            SerializedProperty slotProperty = so.FindProperty("slotCells");
            slotProperty.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++) slotProperty.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(scene, path);
        }

        // ================= Store / Shop (Figma "08 / Shop") =================

        public static void BuildStore(string path)
        {
            Scene scene = NewScene(out RectTransform canvas, "StoreCanvas", "Assets/Art/Background/BG_Gameplay_Master.png");
            Overlay(canvas, "BlackOverlay", 0.6f);
            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            SettingsPopup settings = GameplaySceneBuilder.CreateSettingsPopup(canvas, popup);

            // Vùng cuộn (Figma "Shop / Scroll viewport" 0,200). Các khung cách nhau 60 như Figma "08 / Shop" (người dùng 07/12/2026).
            RectTransform viewport = Place(Rect(canvas, "ShopScroll"), 0f, 200f, 941f, 1265f);
            ScrollRect scrollRect = viewport.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 1720f * K);
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            StretchGroupToBottom(canvas, StoreStretchGroup);

            // ----- Coins (Sắp có) -----
            RectTransform coins = Section(content, "Coins", "Vàng", 90f, 430f);
            string[] amounts = { "500", "1200", "3000" };
            string[] prices = { "$0.99", "$1.99", "$3.99" };
            Sprite[] packs =
            {
                GameDatabaseBuilder.FindSprite("ICO_Coins_Pack_Small_v02"), GameDatabaseBuilder.FindSprite("ICO_Coins_Pack_Large_v02"),
                UiArt.Load(ProceduralUiSprites.CoinsBagCrop)
            };
            var coinButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                float x = 49f + i * 260f;
                Img(coins, "Pack_" + (i + 1), packs[i], x + 6f, 62f, 205f, 205f);
                Img(coins, "Ribbon_" + (i + 1), UiArt.Load(UiArt.ShopCreamRibbon), x + 23f, 277f, 180f, 36f, false);
                Label(coins, "Amount_" + (i + 1), amounts[i], 34f, DarkBrown, x, 268f, 225f, 47f);
                coinButtons[i] = PurchaseButton(coins, "Buy_" + (i + 1), x, 329f, prices[i], false, out _);
            }
            Img(coins, "Divider_1", UiArt.Load(UiArt.ShopDivider), 291f, 63f, 5f, 330f, false);
            Img(coins, "Divider_2", UiArt.Load(UiArt.ShopDivider), 551f, 63f, 5f, 330f, false);

            // ----- Lives -----
            RectTransform livesSection = Section(content, "Lives", "Mạng", 580f, 260f);
            Img(livesSection, "Heart", GameDatabaseBuilder.FindSprite("ICO_Heart"), 90f, 40f, 180f, 180f);
            Img(livesSection, "Divider", UiArt.Load(UiArt.ShopDivider), 335f, 53f, 5f, 166f, false);
            Img(livesSection, "Ribbon", UiArt.Load(UiArt.ShopRefillRibbon), 378f, 52f, 368f, 55f, false);
            Label(livesSection, "RefillTitle", "Hồi đầy mạng", 37f, DarkBrown, 356f, 55f, 410f, 50f);
            Button refill = PurchaseButton(livesSection, "RefillButton", 449.5f, 132f, "250", true, out Text refillLabel);

            // ----- Boosters (5 ô: 3 trên, 2 dưới) -----
            RectTransform boosters = Section(content, "Boosters", "Booster", 900f, 730f);
            var cards = new StoreBoosterCard[5];
            float[] cardX = { 49f, 309f, 569f, 179f, 439f };
            float[] cardY = { 55f, 55f, 55f, 390f, 390f };
            for (int i = 0; i < 5; i++) cards[i] = StoreCard(boosters, i, cardX[i], cardY[i]);
            Img(boosters, "Divider_1", UiArt.Load(UiArt.ShopDivider), 289f, 75f, 5f, 260f, false);
            Img(boosters, "Divider_2", UiArt.Load(UiArt.ShopDivider), 549f, 75f, 5f, 260f, false);
            Img(boosters, "Divider_3", UiArt.Load(UiArt.ShopDivider), 419f, 422f, 5f, 260f, false);
            Image row = Place(Rect(boosters, "RowDivider"), 70f, 367f, 700f, 3f).gameObject.AddComponent<Image>();
            row.color = new Color(0.85f, 0.66f, 0.27f, 0.8f);
            row.raycastTarget = false;

            CreateNav(canvas, NavigationBarView.Destination.Shop, popup);
            CreateHeader(canvas, popup, settings);
            OrderPopupsLast(settings, popup);

            var controller = canvas.gameObject.AddComponent<StoreController>();
            Assign(controller, ("popup", popup), ("refillLifeButton", refill), ("refillLifeLabel", refillLabel));
            var so = new SerializedObject(controller);
            SerializedProperty cardsProperty = so.FindProperty("cards");
            cardsProperty.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) cardsProperty.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            SerializedProperty packProperty = so.FindProperty("coinPackButtons");
            packProperty.arraySize = coinButtons.Length;
            for (int i = 0; i < coinButtons.Length; i++) packProperty.GetArrayElementAtIndex(i).objectReferenceValue = coinButtons[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(scene, path);
        }

        // ================= Ranking (Figma "Ranking / Global leaderboard") =================

        /// <summary>Chữ trắng kem viền nâu của dòng Ranking (Figma: Baloo 2 ExtraBold #fffceb, viền nâu).</summary>
        private static readonly Color RankText = new Color(1f, 0xfc / 255f, 0xeb / 255f);
        private static readonly Color RankOutline = new Color(0x59 / 255f, 0x33 / 255f, 0x17 / 255f, 1f);

        public static void BuildRanking(string path)
        {
            Scene scene = NewScene(out RectTransform canvas, "RankingCanvas", "Assets/Art/Background/BG_Home_Master.png");
            // Figma "Background / Black overlay 85%" (quy đổi cho màu Linear như các màn khác).
            Overlay(canvas, "BlackOverlay", GameplaySceneBuilder.FigmaOverlayAlpha(0.85f));
            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            SettingsPopup settings = GameplaySceneBuilder.CreateSettingsPopup(canvas, popup);

            RankingConfig config = GameServicesDatabase()?.Ranking ?? new RankingConfig();
            int rowCount = Mathf.Max(1, config.rowCount);
            const float rowPitch = 120f, rowH = 110f;

            // Vùng cuộn Figma "Ranking / Scroll viewport" (40,220, 850 × 1090); danh sách cao 30 × 120 − 10.
            RectTransform viewport = Place(Rect(canvas, "RankingScroll"), 40f, 220f, 850f, 1090f);
            ScrollRect scrollRect = viewport.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, ((rowCount - 1) * rowPitch + rowH) * K);
            scrollRect.viewport = viewport;
            scrollRect.content = content;
            var rows = new RankingRowView[rowCount];
            for (int i = 0; i < rowCount; i++) rows[i] = RankRow(content, "Row_" + (i + 1), 0f, i * rowPitch);

            // Thanh cuộn Figma "Scroll / Track" (906,220, 7 × 1090) và "Scroll / Thumb".
            Image track = Sliced(canvas, "Scrollbar", UiArt.Load(ProceduralUiSprites.RankScrollTrack), 906f, 220f, 7f, 1090f, 2f / K);
            track.raycastTarget = true;
            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            RectTransform slidingArea = Rect(track.transform, "SlidingArea");
            SceneBuilder.Stretch(slidingArea);
            RectTransform handle = Rect(slidingArea, "Handle");
            SceneBuilder.Stretch(handle);
            Image thumb = handle.gameObject.AddComponent<Image>();
            thumb.sprite = UiArt.Load(ProceduralUiSprites.RankScrollThumb);
            thumb.type = Image.Type.Sliced;
            thumb.pixelsPerUnitMultiplier = 2f / K;
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = thumb;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // Mờ cuối danh sách + nền dòng "You" ghim đáy (Figma "Fade / Bottom of list", "Backing / Pinned player row").
            Img(canvas, "BottomFade", UiArt.Load(ProceduralUiSprites.RankFade), 40f, 1220f, 850f, 90f, false);
            Sliced(canvas, "PinnedBacking", UiArt.Load(ProceduralUiSprites.RankPinnedBacking), 40f, 1312f, 850f, 142f, 2f / K);
            RankingRowView pinned = RankRow(canvas, "PinnedPlayerRow", 40f, 1328f);
            Shadow pinnedShadow = pinned.transform.Find("Background").gameObject.AddComponent<Shadow>();
            pinnedShadow.effectColor = new Color(0f, 0f, 0f, 0.48f); // Figma drop-shadow 0 7 8 rgba(0,0,0,.48)
            pinnedShadow.effectDistance = new Vector2(0f, -7f * K);

            // Dòng báo trạng thái (đang tải / không kết nối được) giữa thanh trên và danh sách.
            Text status = Label(canvas, "StatusText", "", 26f, Cream, 40f, 184f, 850f, 34f);
            status.gameObject.SetActive(false);
            StretchGroupToBottom(canvas, RankingStretchGroup);
            AnchorGroupToBottom(canvas, RankingBottomGroup);

            CreateNav(canvas, NavigationBarView.Destination.Ranking, popup);
            CreateHeader(canvas, popup, settings);
            OrderPopupsLast(settings, popup);

            var controller = canvas.gameObject.AddComponent<RankingController>();
            Assign(controller, ("pinnedRow", pinned), ("scroll", scrollRect), ("content", content), ("statusText", status));
            var so = new SerializedObject(controller);
            SerializedProperty rowsProperty = so.FindProperty("rows");
            rowsProperty.arraySize = rows.Length;
            for (int i = 0; i < rows.Length; i++) rowsProperty.GetArrayElementAtIndex(i).objectReferenceValue = rows[i];
            string[] backgrounds =
            {
                ProceduralUiSprites.RankRowGold, ProceduralUiSprites.RankRowSilver, ProceduralUiSprites.RankRowBronze,
                ProceduralUiSprites.RankRowRegular, ProceduralUiSprites.RankRowYou
            };
            SerializedProperty bgProperty = so.FindProperty("rowBackgrounds");
            bgProperty.arraySize = backgrounds.Length;
            for (int i = 0; i < backgrounds.Length; i++) bgProperty.GetArrayElementAtIndex(i).objectReferenceValue = UiArt.Load(backgrounds[i]);
            string[] trophies = { UiArt.TrophyGold, UiArt.TrophySilver, UiArt.TrophyBronze };
            SerializedProperty trophyProperty = so.FindProperty("trophies");
            trophyProperty.arraySize = trophies.Length;
            for (int i = 0; i < trophies.Length; i++) trophyProperty.GetArrayElementAtIndex(i).objectReferenceValue = UiArt.Load(trophies[i]);
            so.FindProperty("rowStep").floatValue = rowPitch * K;
            so.FindProperty("rowHeight").floatValue = rowH * K;
            so.ApplyModifiedPropertiesWithoutUndo();
            Save(scene, path);
        }

        private static GameDatabase GameServicesDatabase() => AssetDatabase.LoadAssetAtPath<GameDatabase>(GameDatabaseBuilder.AssetPath);

        /// <summary>Một dòng Ranking (Figma component "UI / Ranking / Row", 850 × 110) tại toạ độ Figma (x, y) trong parent.</summary>
        private static RankingRowView RankRow(RectTransform parent, string name, float x, float y)
        {
            RectTransform row = Place(Rect(parent, name), x, y, 850f, 110f);
            Sliced(row, "Background", UiArt.Load(ProceduralUiSprites.RankRowRegular), 0f, 0f, 850f, 110f, 2f / K);
            Img(row, "AvatarRim", UiArt.Load(ProceduralUiSprites.RankAvatarRim), 136f, 0f, 102f, 102f, false);
            // Ảnh avatar bo góc 21 (Figma "Avatar / Image" 141,5, 92 × 92): mặt nạ RoundRect.
            RectTransform mask = Place(Rect(row, "AvatarMask"), 141f, 5f, 92f, 92f);
            Image maskImage = mask.gameObject.AddComponent<Image>();
            maskImage.sprite = UiArt.Load(ProceduralUiSprites.RoundRect);
            maskImage.type = Image.Type.Sliced;
            maskImage.pixelsPerUnitMultiplier = ProceduralUiSprites.RoundRectCorner / (21f * K);
            maskImage.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform avatarRect = Rect(mask, "Avatar");
            SceneBuilder.Stretch(avatarRect);
            Image avatar = avatarRect.gameObject.AddComponent<Image>();
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;
            Image trophy = Img(row, "Trophy", null, 4f, -1f, 120f, 104f);
            Font extraBold = SceneBuilder.LoadFont(SceneBuilder.FontExtraBoldPath);
            Text rank = RankLabel(row, "Rank", 55f, 6f, 10f, 116f, 82f, TextAnchor.MiddleCenter, extraBold);
            Text playerName = RankLabel(row, "Name", 49f, 278f, 9f, 315f, 84f, TextAnchor.MiddleLeft, extraBold);
            Text level = RankLabel(row, "Level", 46f, 606f, 11f, 220f, 80f, TextAnchor.MiddleLeft, extraBold);
            RankingRowView view = row.gameObject.AddComponent<RankingRowView>();
            Assign(view, ("background", row.Find("Background").GetComponent<Image>()), ("trophy", trophy), ("rankText", rank),
                ("avatar", avatar), ("nameText", playerName), ("levelText", level));
            var so = new SerializedObject(view);
            so.FindProperty("trophyRankFontSize").intValue = Mathf.RoundToInt(42f * K);
            so.FindProperty("rankFontSize").intValue = Mathf.RoundToInt(55f * K);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Text RankLabel(RectTransform row, string name, float size, float x, float y, float w, float h, TextAnchor anchor, Font font)
        {
            Text text = Label(row, name, "", size, RankText, x, y, w, h, true, anchor);
            text.font = font;
            FitOneLine(text, size, size * 0.6f);
            Outline outline = text.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = RankOutline;
                outline.effectDistance = new Vector2(3f * K, -3f * K);
            }
            return text;
        }

        /// <summary>Mục Shop: khung kem viền vàng (Figma "Panel / Editable cream and gold frame") + dải tiêu đề PNL_Shop_Section_Header.</summary>
        private static RectTransform Section(RectTransform content, string name, string title, float y, float height)
        {
            RectTransform section = Place(Rect(content, name + "Section"), 50f, y, 841f, height);
            Sliced(section, "Frame", UiArt.Load(UiArt.ShopSectionFrame), 0f, 0f, 841f, height);
            Img(section, "Header", GameDatabaseBuilder.FindSprite("PNL_Shop_Section_Header"), 208f, -58f, 425f, 130f);
            Label(section, "Title", title, 30f, Cream, 251f, -16f, 341f, 51f, true);
            return section;
        }

        /// <summary>Nút mua (BTN_Shop_Purchase_Backplate) có icon đồng xu tùy chọn và chữ giá.</summary>
        private static Button PurchaseButton(RectTransform parent, string name, float x, float y, string price, bool coin, out Text label)
        {
            Image image = Img(parent, name, GameDatabaseBuilder.FindSprite("BTN_Shop_Purchase_Backplate"), x, y, 225f, 75f, false);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (coin)
            {
                Img(image.transform, "Coin", GameDatabaseBuilder.FindSprite("ICO_Coin"), 35f, 17f, 42f, 42f);
                label = Label(image.transform, "Price", price, 32f, new Color(1f, 1f, 0.9f), 77f, 12f, 115f, 51f, true);
            }
            else label = Label(image.transform, "Price", price, 30f, new Color(1f, 1f, 0.9f), 0f, 14f, 225f, 45f, true);
            return button;
        }

        /// <summary>Ô Booster trong Shop: icon, tên, ruy băng "×3", nút giá có đồng xu.</summary>
        private static StoreBoosterCard StoreCard(RectTransform parent, int index, float x, float top)
        {
            RectTransform card = Place(Rect(parent, "Card_" + (index + 1)), x, top, 225f, 300f);
            Image icon = Img(card, "Icon", null, 50f, 0f, 125f, 125f);
            Text name = Label(card, "Name", "", 34f, DarkBrown, 0f, 128f, 225f, 50f);
            Img(card, "Ribbon", UiArt.Load(UiArt.ShopCreamRibbon), 22.5f, 168f, 180f, 36f, false);
            Text amount = Label(card, "Amount", "×3", 30f, DarkBrown, 0f, 166f, 225f, 43f);
            Button buy = PurchaseButton(card, "BuyButton", 0f, 215f, "", true, out Text price);
            StoreBoosterCard view = card.gameObject.AddComponent<StoreBoosterCard>();
            Assign(view, ("icon", icon), ("nameText", name), ("amountText", amount), ("buyButton", buy), ("buyLabel", price));
            return view;
        }

        // ================= Popup đặc biệt =================

        /// <summary>Màn "Potion mới" toàn màn hình (Figma "17 / Potion Unlocked").</summary>
        private static NewPotionPopup CreateNewPotionPopup(RectTransform canvas)
        {
            RectTransform host = Rect(canvas, "NewPotionPopup");
            SceneBuilder.Stretch(host);
            NewPotionPopup popup = host.gameObject.AddComponent<NewPotionPopup>();
            RectTransform root = Rect(host, "Root");
            SceneBuilder.Stretch(root);
            // Figma "Overlay / Dim ALL Workshop 85%" (quy đổi cho màu Linear).
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, GameplaySceneBuilder.FigmaOverlayAlpha(0.85f));
            // Màn toàn màn hình không có khung: gom nội dung vào "Content" để phóng/mờ như bảng popup (ANIMATION_SPEC 1.3).
            RectTransform content = Place(Rect(root, "Content"), 0f, 0f, 941f, 1672f); // AddPopupAnimator đưa khung vào giữa màn
            GameplaySceneBuilder.AddPopupAnimator(root, content);
            // Vầng sáng đứng yên chỗ cũ ở cả 2 chế độ; mọi thứ khác nằm trong "Body" (màn Brewed dời Body lên 79 px Figma).
            Image aura = Img(content, "Aura", UiArt.Load(UiArt.UnlockAura), 140f, 450f, 660f, 650f);
            RectTransform body = Rect(content, "Body");
            SceneBuilder.Stretch(body);
            Font extraBold = SceneBuilder.LoadFont(SceneBuilder.FontExtraBoldPath);

            // Figma "NEW POTION" / "POTION BREWED!": Baloo 2 ExtraBold 100 (Brewed 78), gradient vàng, bóng #b96a0b lệch 7.
            Text title = Label(body, "Title", "POTION MỚI", 100f, Color.white, 40f, 255f, 861f, 145f);
            title.font = extraBold;
            GameplaySceneBuilder.AddGradientAndShadow(title, GameplaySceneBuilder.Hex("#fff6b4"), GameplaySceneBuilder.Hex("#f6a91a"),
                GameplaySceneBuilder.Hex("#b96a0b"), 7f);
            Image icon = Img(body, "PotionIcon", null, 272f, 580f, 390f, 390f);
            Text fallback = Label(body, "PotionFallback", "", 50f, Cream, 272f, 580f, 390f, 390f, true);
            // Tên Potion: ExtraBold 68, gradient xanh #f0ffe3 → #13ad86, bóng #075747 lệch 4.
            Text name = Label(body, "PotionName", "", 68f, Color.white, 75f, 1115f, 791f, 90f);
            name.font = extraBold;
            GameplaySceneBuilder.AddGradientAndShadow(name, GameplaySceneBuilder.Hex("#f0ffe3"), GameplaySceneBuilder.Hex("#13ad86"),
                GameplaySceneBuilder.Hex("#075747"), 4f);
            // Mô tả: Bold 46 #fff7d6, bóng nâu 70% lệch 2.
            Text description = Label(body, "Description", "Potion mới đã có\ntrong bộ sưu tập của bạn!", 46f,
                GameplaySceneBuilder.Hex("#fff7d6"), 85f, 1230f, 771f, 120f);
            description.lineSpacing = 0.9f;
            Shadow descriptionShadow = description.gameObject.AddComponent<Shadow>();
            descriptionShadow.effectColor = new Color(75f / 255f, 54f / 255f, 24f / 255f, 0.7f);
            descriptionShadow.effectDistance = new Vector2(0f, -2f * K);
            Button claim = PillButton(body, "ClaimButton", "Nhận", Pill.Teal, 200.5f, 1457.5f);
            Text claimLabel = claim.GetComponentInChildren<Text>();
            claimLabel.font = extraBold;
            claimLabel.color = GameplaySceneBuilder.Hex("#fff5cc");
            Assign(popup, ("root", root.gameObject), ("aura", (RectTransform)aura.transform), ("potionIcon", icon),
                ("potionFallbackText", fallback), ("potionNameText", name), ("claimButton", claim),
                ("titleText", title), ("descriptionText", description), ("body", body));
            root.gameObject.SetActive(false);
            return popup;
        }

        /// <summary>Popup bán Potion: khung PNL_Standard, icon, chọn số lượng (−, số, +, Tối đa), tổng Gold, Bán (xanh) / Hủy (kem).</summary>
        private static SellPotionPopup CreateSellPopup(RectTransform canvas)
        {
            RectTransform host = Rect(canvas, "SellPopup");
            SceneBuilder.Stretch(host);
            SellPotionPopup popup = host.gameObject.AddComponent<SellPotionPopup>();
            RectTransform root = Rect(host, "PopupRoot");
            SceneBuilder.Stretch(root);
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
            RectTransform panel = Place(Rect(root, "Panel"), 70.5f, 286f, 800f, 1100f);
            GameplaySceneBuilder.AddPopupAnimator(root, panel);
            GameplaySceneBuilder.ApplyPanelArt(panel.gameObject.AddComponent<Image>());

            Label(panel, "Header", "Bán Potion", 54f, Cream, 140f, 131f, 520f, 100f, true);
            Button close = IconButton(panel, "CloseButton", UiArt.Load(UiArt.CloseButton), 697f, 155f, 104f, 104f);
            Image icon = Img(panel, "Icon", null, 325f, 305f, 150f, 150f);
            Text title = Label(panel, "Title", "", 40f, DarkTeal, 75f, 475f, 650f, 70f);
            Button minus = PillButton(panel, "Minus", "−", Pill.Teal, 110f, 570f, 120f, 110f, 60f);
            Text quantity = Label(panel, "Quantity", "1", 60f, DarkTeal, 240f, 570f, 140f, 110f);
            Button plus = PillButton(panel, "Plus", "+", Pill.Teal, 390f, 570f, 120f, 110f, 60f);
            Button max = PillButton(panel, "Max", "Tối đa", Pill.Cream, 525f, 570f, 170f, 110f, 34f);
            // Gold nhận được: icon xu + số, căn giữa cả cụm (người dùng 08/12/2026).
            RectTransform totalRow = Place(Rect(panel, "TotalRow"), 75f, 705f, 650f, 75f);
            HorizontalLayoutGroup totalLayout = totalRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            totalLayout.childAlignment = TextAnchor.MiddleCenter;
            totalLayout.spacing = 12f * K;
            totalLayout.childControlWidth = totalLayout.childControlHeight = true;
            totalLayout.childForceExpandWidth = totalLayout.childForceExpandHeight = false;
            Image coin = Img(totalRow, "Coin", GameDatabaseBuilder.FindSprite("ICO_Coin"), 0f, 0f, 64f, 64f);
            LayoutElement coinSize = coin.gameObject.AddComponent<LayoutElement>();
            coinSize.preferredWidth = coinSize.preferredHeight = 64f * K;
            Text total = Label(totalRow, "Total", "", 48f, DarkTeal, 0f, 0f, 200f, 75f);
            Button sell = PillButton(panel, "SellButton", "Bán", Pill.Teal, 130f, 800f);

            Assign(popup, ("root", root.gameObject), ("potionIcon", icon), ("titleText", title), ("quantityText", quantity),
                ("totalText", total), ("minusButton", minus), ("plusButton", plus), ("maxButton", max),
                ("sellButton", sell));
            UnityEditor.Events.UnityEventTools.AddVoidPersistentListener(close.onClick, popup.Hide);
            root.gameObject.SetActive(false);
            return popup;
        }

        // ================= Prefab =================

        /// <summary>Ô Inventory (Figma 15/16): nền xanh lá nhạt, icon, "×N" góc phải dưới.</summary>
        public static ItemCellView EnsureItemCellPrefab(bool rebuild = false) =>
            EnsureCellPrefab(ItemCellPrefabPath, "ItemCell", UiArt.Load(ProceduralUiSprites.InventoryCell), DarkBrown, rebuild);

        /// <summary>Ô nguyên liệu Workshop (Figma "Ingredient / Stock"): nền xanh, viền vàng, "×N" màu kem.</summary>
        public static ItemCellView EnsureStockCellPrefab(bool rebuild = false) =>
            EnsureCellPrefab(StockCellPrefabPath, "StockCell", UiArt.Load(ProceduralUiSprites.StockCell), Cream, rebuild);

        private static ItemCellView EnsureCellPrefab(string path, string name, Sprite backgroundSprite, Color countColor, bool rebuild)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ItemCellView>(path);
            if (existing != null && !rebuild) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? "Assets/Prefabs/UI");

            var root = new GameObject(name, typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = new Vector2(170f, 170f);
            Image background = root.AddComponent<Image>();
            background.sprite = backgroundSprite != null ? backgroundSprite : GameplaySceneBuilder.UiSprite();
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 2f;
            Button button = root.AddComponent<Button>();
            button.targetGraphic = background;
            // Kích thước ô trong danh sách cuộn ngang (Figma "Ingredient / Stock" 136 × 148).
            LayoutElement layout = root.AddComponent<LayoutElement>();
            layout.preferredWidth = 136f * K;
            layout.preferredHeight = 148f * K;

            RectTransform iconRect = Rect(root.transform, "Icon");
            SceneBuilder.Stretch(iconRect);
            iconRect.offsetMin = new Vector2(14f, 18f);
            iconRect.offsetMax = new Vector2(-14f, -8f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false; // bật khi có sprite (ItemCellView.Set)

            Text label = SceneBuilder.CreateText((RectTransform)root.transform, "Label", "", 28, FontStyle.Bold);
            SceneBuilder.Stretch(label.rectTransform);
            label.color = countColor;
            Object.DestroyImmediate(label.GetComponent<Outline>());

            Text count = SceneBuilder.CreateText((RectTransform)root.transform, "Count", "", 32, FontStyle.Bold);
            count.rectTransform.anchorMin = new Vector2(0f, 0f);
            count.rectTransform.anchorMax = new Vector2(1f, 0.32f);
            count.rectTransform.offsetMin = new Vector2(0f, 4f);
            count.rectTransform.offsetMax = new Vector2(-12f, 0f);
            count.alignment = TextAnchor.LowerRight;
            count.color = countColor;

            RectTransform dimRect = Rect(root.transform, "Dimmer");
            SceneBuilder.Stretch(dimRect);
            Image dim = dimRect.gameObject.AddComponent<Image>();
            dim.sprite = background.sprite;
            dim.type = Image.Type.Sliced;
            dim.pixelsPerUnitMultiplier = 2f;
            dim.color = DimColor;
            dim.raycastTarget = false;
            dim.enabled = false;

            ItemCellView view = root.AddComponent<ItemCellView>();
            Assign(view, ("background", background), ("icon", icon), ("countText", count), ("labelText", label), ("dimmer", dim), ("button", button));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<ItemCellView>(path);
        }

        /// <summary>Dòng công thức (Figma "Workshop / Recipes"): 3 nguyên liệu "có/cần" nối bằng "+", mũi tên → Potion.</summary>
        public static RecipeRowView EnsureRecipeRowPrefab(bool rebuild = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<RecipeRowView>(RecipeRowPrefabPath);
            if (existing != null && !rebuild) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(RecipeRowPrefabPath) ?? "Assets/Prefabs/UI");

            var root = new GameObject("RecipeRow", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(790f, 170f);
            Image background = root.AddComponent<Image>();
            background.sprite = UiArt.Load(ProceduralUiSprites.CreamBadge);
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 2f;
            root.AddComponent<LayoutElement>().preferredHeight = 170f;

            var icons = new Image[3];
            var texts = new Text[3];
            var plusSigns = new Text[2];
            for (int i = 0; i < 3; i++)
            {
                float x = -300f + i * 145f;
                icons[i] = RowIcon(rect, "Ingredient_" + (i + 1), new Vector2(x, 22f), 90f);
                texts[i] = RowText(rect, "IngredientText_" + (i + 1), new Vector2(x, -52f), new Vector2(140f, 50f), 28);
                if (i < 2)
                {
                    plusSigns[i] = RowText(rect, "Plus_" + (i + 1), new Vector2(x + 72f, 22f), new Vector2(40f, 60f), 40);
                    plusSigns[i].text = "+";
                }
            }
            Text arrow = RowText(rect, "Arrow", new Vector2(130f, 22f), new Vector2(60f, 60f), 46);
            arrow.text = "→";
            arrow.color = new Color(0.9f, 0.55f, 0.15f);
            Image potionIcon = RowIcon(rect, "PotionIcon", new Vector2(270f, 25f), 100f);
            Text potionText = RowText(rect, "PotionText", new Vector2(270f, -52f), new Vector2(230f, 60f), 24);

            RecipeRowView view = root.AddComponent<RecipeRowView>();
            var serialized = new SerializedObject(view);
            SerializedProperty iconProperty = serialized.FindProperty("ingredientIcons");
            SerializedProperty textProperty = serialized.FindProperty("ingredientTexts");
            iconProperty.arraySize = 3;
            textProperty.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                iconProperty.GetArrayElementAtIndex(i).objectReferenceValue = icons[i];
                textProperty.GetArrayElementAtIndex(i).objectReferenceValue = texts[i];
            }
            serialized.FindProperty("potionIcon").objectReferenceValue = potionIcon;
            serialized.FindProperty("potionText").objectReferenceValue = potionText;
            SerializedProperty plusProperty = serialized.FindProperty("plusSigns");
            plusProperty.arraySize = plusSigns.Length;
            for (int i = 0; i < plusSigns.Length; i++) plusProperty.GetArrayElementAtIndex(i).objectReferenceValue = plusSigns[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, RecipeRowPrefabPath);
            Object.DestroyImmediate(root);
            return AssetDatabase.LoadAssetAtPath<RecipeRowView>(RecipeRowPrefabPath);
        }

        // ================= Tiện ích =================

        /// <summary>
        /// Đổi neo ngang về giữa (giữ neo dọc và vị trí dọc): phần tử Figma nằm giữa khung 941 vẫn ở giữa khi canvas
        /// rộng hơn 1080 (Canvas Scaler match 0.5 trên màn dài 9:19.5, 9:21).
        /// </summary>
        private static void CenterHorizontally(RectTransform rect, float x, float w)
        {
            rect.anchorMin = new Vector2(0.5f, rect.anchorMin.y);
            rect.anchorMax = new Vector2(0.5f, rect.anchorMax.y);
            rect.pivot = new Vector2(0.5f, rect.pivot.y);
            rect.anchoredPosition = new Vector2((x + w * 0.5f - 941f * 0.5f) * K, rect.anchoredPosition.y);
        }

        private static Scene NewScene(out RectTransform canvas, string canvasName, string backgroundPath)
        {
            UiArt.Configure();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.CreateCamera();
            SceneBuilder.CreateEventSystem();
            canvas = SceneBuilder.CreateCanvas(canvasName);
            Sprite background = UiArt.Load(backgroundPath);
            if (background != null) SceneBuilder.CreateBackground(canvas, background);
            return scene;
        }

        /// <summary>Đưa popup Settings và popup thông báo lên trên cùng (popup thông báo trên Settings).</summary>
        private static void OrderPopupsLast(SettingsPopup settings, MessagePopup popup)
        {
            settings.transform.SetAsLastSibling();
            popup.transform.SetAsLastSibling();
        }

        private static void AddComingSoon(Button button, string feature, MessagePopup popup)
        {
            ComingSoonButton comingSoon = button.gameObject.AddComponent<ComingSoonButton>();
            Assign(comingSoon, ("popup", popup));
            var so = new SerializedObject(comingSoon);
            so.FindProperty("featureName").stringValue = feature;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Tab Herbs / Potions của Inventory: khung tab + icon nhỏ + chữ.</summary>
        private static Button SubTab(RectTransform parent, string name, string label, Sprite icon, float x, float y, float w, float h)
        {
            Image image = Sliced(parent, name, UiArt.Load(ProceduralUiSprites.TabNormal), x, y, w, h);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Img(image.transform, "Icon", icon, 50f, 14f, 70f, 70f);
            Label(image.transform, "Label", label, 48f, Cream, 110f, 0f, w - 130f, h, true);
            return button;
        }

        /// <summary>Danh sách cuộn ngang (Workshop: nguyên liệu); trả về ScrollRect và Content.</summary>
        private static (ScrollRect, RectTransform) HorizontalScroll(RectTransform parent, float x, float y, float w, float h, float spacing)
        {
            RectTransform viewport = Place(Rect(parent, "Scroll"), x, y, w, h);
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.sizeDelta = Vector2.zero;
            HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return (scroll, content);
        }

        /// <summary>Lưới cuộn dọc (Inventory); trả về Content có GridLayoutGroup.</summary>
        private static RectTransform VerticalGridScroll(RectTransform viewport, Vector2 cell, Vector2 spacing, int columns)
        {
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            GridLayoutGroup grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cell;
            grid.spacing = spacing;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>Danh sách cuộn dọc (Recipes); trả về Content.</summary>
        private static RectTransform VerticalListScroll(RectTransform viewport)
        {
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            viewport.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        private static Image RowIcon(RectTransform parent, string name, Vector2 position, float size)
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Text RowText(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            Text text = SceneBuilder.CreateText(parent, name, "", fontSize, FontStyle.Bold);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = size;
            text.color = DarkBrown;
            Object.DestroyImmediate(text.GetComponent<Outline>());
            return text;
        }

        /// <summary>Gán nhiều trường SerializeField của một component theo tên.</summary>
        internal static void Assign(Object target, params (string field, Object value)[] values)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in values)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null) Debug.LogError($"[MetaSceneBuilder] {target.GetType().Name} không có trường '{field}'.");
                else property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path)) Debug.LogError($"[MetaSceneBuilder] Không lưu được {path}.");
            else Debug.Log($"[MetaSceneBuilder] Đã dựng {path}.");
        }
    }
}
