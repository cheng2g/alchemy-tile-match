using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Dựng scene MainMenu và Workshop (Giai đoạn 4) cùng prefab ItemCell, RecipeRow.
    /// Bố cục theo các màn Figma (Home, Workshop – Brew, Inventory, Recipes) ở mức tạm: khung và màu mặc định,
    /// chưa dùng art Figma (Giai đoạn 6).
    /// </summary>
    public static class MetaSceneBuilder
    {
        public const string ItemCellPrefabPath = "Assets/Prefabs/UI/ItemCell.prefab";
        public const string RecipeRowPrefabPath = "Assets/Prefabs/UI/RecipeRow.prefab";

        private static readonly Color CellColor = new Color(0.93f, 0.96f, 0.86f, 0.95f);
        private static readonly Color PanelColor = new Color(0.98f, 0.95f, 0.86f, 0.93f);
        private static readonly Color DarkText = new Color(0.25f, 0.18f, 0.12f);
        private static readonly Color DimColor = new Color(0.2f, 0.2f, 0.2f, 0.45f);
        private static readonly Color NavColor = new Color(0.12f, 0.45f, 0.42f);
        private static readonly Color NavSelectedColor = new Color(0.95f, 0.75f, 0.35f);
        private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color PopupColor = new Color(0.22f, 0.15f, 0.32f, 0.97f);

        [MenuItem("Tools/Alchemy Tile Match/Rebuild MainMenu + Workshop + Store Scenes", priority = 22)]
        private static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("MainMenu + Workshop",
                    "Ghi đè Assets/Scenes/MainMenu.unity, Workshop.unity và Store.unity bằng bản dựng mới?", "Ghi đè", "Hủy")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildMainMenu(SceneBuilder.GetScenePath(SceneNames.MainMenu));
            BuildWorkshop(SceneBuilder.GetScenePath(SceneNames.Workshop));
            BuildStore(SceneBuilder.GetScenePath(SceneNames.Store));
        }

        // ---------------- MainMenu ----------------

        /// <summary>Dựng MainMenu: Level hiện tại, nút Play, thanh điều hướng dưới (Shop, Workshop, Home, Inventory).</summary>
        public static void BuildMainMenu(string path)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.CreateCamera();
            SceneBuilder.CreateEventSystem();
            RectTransform canvas = SceneBuilder.CreateCanvas("MainMenuCanvas");
            Sprite background = GameDatabaseBuilder.FindSprite("BG_Home_Master");
            if (background != null) SceneBuilder.CreateBackground(canvas, background);

            CreateTopBar(canvas, false);

            Text level = SceneBuilder.CreateText(canvas, "LevelText", "Level 1", 72, FontStyle.Bold);
            SceneBuilder.SetAnchored(level.rectTransform, new Vector2(0.5f, 0.42f), new Vector2(1000f, 120f));

            Button play = GameplaySceneBuilder.CreateButton(canvas, "PlayButton", "Play", new Vector2(560f, 170f));
            SceneBuilder.SetAnchored((RectTransform)play.transform, new Vector2(0.5f, 0.3f), new Vector2(560f, 170f));
            Text playLabel = play.GetComponentInChildren<Text>();
            playLabel.fontSize = 72;

            Text message = SceneBuilder.CreateText(canvas, "MessageText", "", 40, FontStyle.Bold);
            SceneBuilder.SetAnchored(message.rectTransform, new Vector2(0.5f, 0.21f), new Vector2(1000f, 100f));

            RectTransform nav = CreateNavBar(canvas);
            Button shop = CreateNavButton(nav, "Shop", false);
            Button workshop = CreateNavButton(nav, "Workshop", false);
            CreateNavButton(nav, "Home", true);
            Button inventory = CreateNavButton(nav, "Inventory", false);

            // Life chỉ hiển thị ở MainMenu: dòng Life + đồng hồ, nút "+" hồi đầy.
            Text lifeText = SceneBuilder.CreateText(canvas, "LifeText", "Life 5/5  FULL", 44, FontStyle.Bold);
            lifeText.rectTransform.anchorMin = lifeText.rectTransform.anchorMax = new Vector2(0f, 1f);
            lifeText.rectTransform.pivot = new Vector2(0f, 0.5f);
            lifeText.rectTransform.anchoredPosition = new Vector2(40f, -95f);
            lifeText.rectTransform.sizeDelta = new Vector2(560f, 90f);
            lifeText.alignment = TextAnchor.MiddleLeft;
            Button refillLife = GameplaySceneBuilder.CreateButton(canvas, "RefillLifeButton", "+", new Vector2(90f, 90f));
            var refillRect = (RectTransform)refillLife.transform;
            refillRect.anchorMin = refillRect.anchorMax = new Vector2(0f, 1f);
            refillRect.anchoredPosition = new Vector2(650f, -95f);

            Button settingsButton = GameplaySceneBuilder.CreateButton(canvas, "SettingsButton", "Cài đặt", new Vector2(190f, 100f));
            settingsButton.GetComponentInChildren<Text>().fontSize = 38;
            var settingsRect = (RectTransform)settingsButton.transform;
            settingsRect.anchorMin = settingsRect.anchorMax = settingsRect.pivot = new Vector2(1f, 1f);
            settingsRect.anchoredPosition = new Vector2(-30f, -170f);

            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            SettingsPopup settings = GameplaySceneBuilder.CreateSettingsPopup(canvas, popup);
            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            Assign(controller, ("levelText", level), ("messageText", message), ("playButton", play), ("playLabel", playLabel),
                ("shopButton", shop), ("workshopButton", workshop), ("workshopLabel", workshop.GetComponentInChildren<Text>()),
                ("inventoryButton", inventory), ("lifeText", lifeText), ("refillLifeButton", refillLife), ("popup", popup),
                ("settingsButton", settingsButton), ("settingsPopup", settings));
            Save(scene, path);
        }

        // ---------------- Workshop ----------------

        /// <summary>Dựng Workshop: màn Brew và màn Inventory (chuyển bằng thanh dưới), popup Recipes, popup thông báo, popup bán Potion.</summary>
        public static void BuildWorkshop(string path)
        {
            ItemCellView cellPrefab = EnsureItemCellPrefab();
            RecipeRowView rowPrefab = EnsureRecipeRowPrefab();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            cellPrefab = AssetDatabase.LoadAssetAtPath<ItemCellView>(ItemCellPrefabPath);
            rowPrefab = AssetDatabase.LoadAssetAtPath<RecipeRowView>(RecipeRowPrefabPath);

            SceneBuilder.CreateCamera();
            SceneBuilder.CreateEventSystem();
            RectTransform canvas = SceneBuilder.CreateCanvas("WorkshopCanvas");
            Sprite background = GameDatabaseBuilder.FindSprite("BG_Gameplay_Master");
            if (background != null) SceneBuilder.CreateBackground(canvas, background);

            CreateTopBar(canvas, false);

            // Theo Figma: Workshop (Brew) và Inventory là 2 màn riêng, chuyển bằng thanh điều hướng dưới,
            // không có hàng tab Brew/Inventory. Recipes là popup mở từ nút trên màn Brew (xác nhận 30/11/2026).
            RectTransform nav = CreateNavBar(canvas);
            Button shopNav = CreateNavButton(nav, "Shop", false);
            Button workshopNav = CreateNavButton(nav, "Workshop", true);
            Button homeNav = CreateNavButton(nav, "Home", false);
            Button inventoryNav = CreateNavButton(nav, "Inventory", false);

            // ----- Brew -----
            RectTransform brewPanel = CreatePanel(canvas, "BrewPanel");
            Text slotsTitle = Label(brewPanel, "SlotsTitle", "Chọn 2–3 nguyên liệu", 44, new Vector2(-110f, -70f), new Vector2(700f, 80f));
            slotsTitle.color = DarkText;
            Button recipesButton = GameplaySceneBuilder.CreateButton(brewPanel, "RecipesButton", "Recipes", new Vector2(230f, 95f));
            var recipesButtonRect = (RectTransform)recipesButton.transform;
            recipesButtonRect.anchorMin = recipesButtonRect.anchorMax = recipesButtonRect.pivot = new Vector2(1f, 1f);
            recipesButtonRect.anchoredPosition = new Vector2(-20f, -20f);
            recipesButton.GetComponentInChildren<Text>().fontSize = 40;
            RectTransform slotRow = GameplaySceneBuilder.CreateRect(brewPanel, "Slots");
            slotRow.anchorMin = slotRow.anchorMax = new Vector2(0.5f, 1f);
            slotRow.anchoredPosition = new Vector2(0f, -250f);
            slotRow.sizeDelta = new Vector2(760f, 230f);
            AddHorizontal(slotRow, 40f);
            var slots = new ItemCellView[WorkshopService.SlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = (ItemCellView)PrefabUtility.InstantiatePrefab(cellPrefab, slotRow);
                slots[i].name = "Slot_" + (i + 1);
                ((RectTransform)slots[i].transform).sizeDelta = new Vector2(220f, 220f);
            }
            Button brew = GameplaySceneBuilder.CreateButton(brewPanel, "BrewButton", "Brew", new Vector2(520f, 140f));
            var brewRect = (RectTransform)brew.transform;
            brewRect.anchorMin = brewRect.anchorMax = new Vector2(0.5f, 1f);
            brewRect.anchoredPosition = new Vector2(0f, -470f);
            Text feedback = Label(brewPanel, "Feedback", "", 36, new Vector2(0f, -590f), new Vector2(940f, 100f));
            feedback.color = DarkText;
            Text ingredientsTitle = Label(brewPanel, "IngredientsTitle", "Nguyên liệu", 44, new Vector2(0f, -690f), new Vector2(900f, 80f));
            ingredientsTitle.color = DarkText;
            RectTransform ingredientGrid = CreateGrid(brewPanel, "Ingredients", new Vector2(0f, -760f), new Vector2(960f, 460f),
                new Vector2(170f, 170f), 5);

            RectTransform locked = GameplaySceneBuilder.CreateRect(brewPanel, "LockedOverlay");
            SceneBuilder.Stretch(locked);
            Image lockedImage = locked.gameObject.AddComponent<Image>();
            lockedImage.color = OverlayColor;
            Text lockedText = SceneBuilder.CreateText(locked, "LockedText", "", 52, FontStyle.Bold);
            SceneBuilder.Stretch(lockedText.rectTransform);

            // ----- Inventory -----
            RectTransform inventoryPanel = CreatePanel(canvas, "InventoryPanel");
            RectTransform subTabs = GameplaySceneBuilder.CreateRect(inventoryPanel, "SubTabs");
            subTabs.anchorMin = subTabs.anchorMax = new Vector2(0.5f, 1f);
            subTabs.anchoredPosition = new Vector2(0f, -80f);
            subTabs.sizeDelta = new Vector2(800f, 110f);
            AddHorizontal(subTabs, 30f);
            Button herbsTab = GameplaySceneBuilder.CreateButton(subTabs, "HerbsTab", "Herbs", new Vector2(380f, 110f));
            Button potionsTab = GameplaySceneBuilder.CreateButton(subTabs, "PotionsTab", "Potions", new Vector2(380f, 110f));
            Text hint = Label(inventoryPanel, "Hint", "", 36, new Vector2(0f, -185f), new Vector2(940f, 70f));
            hint.color = DarkText;
            RectTransform inventoryGrid = CreateGrid(inventoryPanel, "Items", new Vector2(0f, -240f), new Vector2(960f, 900f),
                new Vector2(210f, 210f), 4);

            // ----- Recipes (popup) -----
            RectTransform recipesRoot = GameplaySceneBuilder.CreateRect(canvas, "RecipesPopup");
            SceneBuilder.Stretch(recipesRoot);
            recipesRoot.gameObject.AddComponent<Image>().color = OverlayColor; // lớp phủ tối, chặn bấm xuống dưới
            RectTransform recipesPanel = GameplaySceneBuilder.CreateRect(recipesRoot, "Panel");
            SceneBuilder.SetAnchored(recipesPanel, new Vector2(0.5f, 0.5f), new Vector2(1000f, 1500f));
            Image recipesPanelImage = recipesPanel.gameObject.AddComponent<Image>();
            recipesPanelImage.sprite = GameplaySceneBuilder.UiSprite();
            recipesPanelImage.type = Image.Type.Sliced;
            recipesPanelImage.color = PanelColor;
            Text recipesTitle = Label(recipesPanel, "Title", "Recipes", 64, new Vector2(0f, -75f), new Vector2(700f, 100f));
            recipesTitle.color = DarkText;
            Button recipesClose = GameplaySceneBuilder.CreateButton(recipesPanel, "CloseButton", "X", new Vector2(110f, 110f));
            var closeRect = (RectTransform)recipesClose.transform;
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-20f, -20f);
            Text recipesHeader = Label(recipesPanel, "Header", "Có / Cần", 40, new Vector2(0f, -160f), new Vector2(900f, 70f));
            recipesHeader.color = DarkText;
            Text recipesLocked = Label(recipesPanel, "LockedText", "", 34, new Vector2(0f, -220f), new Vector2(940f, 70f));
            recipesLocked.color = DarkText;
            RectTransform recipeContent = CreateScrollList(recipesPanel, new Vector2(0f, -270f));

            // ----- Popup -----
            recipesRoot.gameObject.SetActive(false);
            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            SellPotionPopup sell = CreateSellPopup(canvas);

            var controller = canvas.gameObject.AddComponent<WorkshopController>();
            Assign(controller, ("shopNavButton", shopNav), ("workshopNavButton", workshopNav), ("homeNavButton", homeNav),
                ("inventoryNavButton", inventoryNav),
                ("brewPanel", brewPanel.gameObject), ("inventoryPanel", inventoryPanel.gameObject),
                ("recipesButton", recipesButton), ("recipesPopupRoot", recipesRoot.gameObject), ("recipesCloseButton", recipesClose),
                ("brewLockedOverlay", locked.gameObject), ("brewLockedText", lockedText),
                ("brewButton", brew), ("brewFeedbackText", feedback), ("ingredientContainer", ingredientGrid),
                ("herbsSubTabButton", herbsTab), ("potionsSubTabButton", potionsTab), ("inventoryContainer", inventoryGrid),
                ("inventoryHintText", hint), ("recipeContainer", recipeContent), ("recipesLockedText", recipesLocked),
                ("itemCellPrefab", cellPrefab), ("recipeRowPrefab", rowPrefab), ("messagePopup", popup), ("sellPopup", sell));
            var serialized = new SerializedObject(controller);
            SerializedProperty slotProperty = serialized.FindProperty("slotCells");
            slotProperty.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++) slotProperty.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Save(scene, path);
        }

        // ---------------- Store ----------------

        /// <summary>Dựng Store: mục Boosters (5 ô, mua bằng Gold), popup thông báo, thanh điều hướng dưới (Shop được chọn).</summary>
        public static void BuildStore(string path)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneBuilder.CreateCamera();
            SceneBuilder.CreateEventSystem();
            RectTransform canvas = SceneBuilder.CreateCanvas("StoreCanvas");
            Sprite background = GameDatabaseBuilder.FindSprite("BG_Gameplay_Master");
            if (background != null) SceneBuilder.CreateBackground(canvas, background);
            CreateTopBar(canvas, false);

            RectTransform panel = CreatePanel(canvas, "BoostersPanel");
            panel.offsetMax = new Vector2(-30f, -190f);
            Text title = Label(panel, "Title", "Boosters", 60, new Vector2(0f, -70f), new Vector2(800f, 100f));
            title.color = DarkText;
            Text note = Label(panel, "Note", "Mỗi lần mua nhận 3 lượt. Booster mở khóa khi vào Level ghi trên nút.", 32,
                new Vector2(0f, -140f), new Vector2(960f, 60f));
            note.color = DarkText;
            RectTransform grid = CreateGrid(panel, "Cards", new Vector2(0f, -200f), new Vector2(980f, 1000f), new Vector2(300f, 440f), 3);

            var cards = new StoreBoosterCard[5];
            for (int i = 0; i < cards.Length; i++) cards[i] = CreateStoreCard(grid, i);

            // Mục Lives (Figma: Refill Lives 250).
            Text livesTitle = Label(panel, "LivesTitle", "Lives", 52, new Vector2(0f, -1130f), new Vector2(800f, 80f));
            livesTitle.color = DarkText;
            Button refillLife = GameplaySceneBuilder.CreateButton(panel, "RefillLifeButton", "Hồi đầy Life", new Vector2(640f, 120f));
            SetTop((RectTransform)refillLife.transform, -1240f);
            Text refillLabel = refillLife.GetComponentInChildren<Text>();
            refillLabel.fontSize = 42;

            RectTransform nav = CreateNavBar(canvas);
            CreateNavButton(nav, "Shop", true);
            Button workshop = CreateNavButton(nav, "Workshop", false);
            Button home = CreateNavButton(nav, "Home", false);
            Button inventory = CreateNavButton(nav, "Inventory", false);

            MessagePopup popup = GameplaySceneBuilder.CreatePopup(canvas);
            var controller = canvas.gameObject.AddComponent<StoreController>();
            Assign(controller, ("popup", popup), ("workshopNavButton", workshop), ("homeNavButton", home),
                ("inventoryNavButton", inventory), ("refillLifeButton", refillLife), ("refillLifeLabel", refillLabel));
            var serialized = new SerializedObject(controller);
            SerializedProperty cardsProperty = serialized.FindProperty("cards");
            cardsProperty.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) cardsProperty.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Save(scene, path);
        }

        private static StoreBoosterCard CreateStoreCard(RectTransform parent, int index)
        {
            RectTransform rect = GameplaySceneBuilder.CreateRect(parent, "Card_" + (index + 1));
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = GameplaySceneBuilder.UiSprite();
            background.type = Image.Type.Sliced;
            background.color = CellColor;

            Image icon = RowIcon(rect, "Icon", Vector2.zero, 150f);
            SetTop((RectTransform)icon.transform, -100f);
            Text name = RowText(rect, "Name", Vector2.zero, new Vector2(280f, 60f), 36);
            SetTop(name.rectTransform, -210f);
            Text amount = RowText(rect, "Amount", Vector2.zero, new Vector2(280f, 50f), 34);
            SetTop(amount.rectTransform, -260f);
            Text owned = RowText(rect, "Owned", Vector2.zero, new Vector2(280f, 44f), 28);
            SetTop(owned.rectTransform, -305f);
            Button buy = GameplaySceneBuilder.CreateButton(rect, "BuyButton", "", new Vector2(250f, 90f));
            SetTop((RectTransform)buy.transform, -380f);
            Text buyLabel = buy.GetComponentInChildren<Text>();
            buyLabel.fontSize = 36;

            StoreBoosterCard card = rect.gameObject.AddComponent<StoreBoosterCard>();
            Assign(card, ("icon", icon), ("nameText", name), ("amountText", amount), ("ownedText", owned),
                ("buyButton", buy), ("buyLabel", buyLabel));
            return card;
        }

        // ---------------- Prefab ----------------

        /// <summary>Prefab ô vật phẩm: nền, icon, tên dự phòng, số lượng, lớp mờ, nút bấm.</summary>
        public static ItemCellView EnsureItemCellPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ItemCellView>(ItemCellPrefabPath);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(ItemCellPrefabPath) ?? "Assets/Prefabs/UI");

            var root = new GameObject("ItemCell", typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = new Vector2(170f, 170f);
            Image background = root.AddComponent<Image>();
            background.sprite = GameplaySceneBuilder.UiSprite();
            background.type = Image.Type.Sliced;
            background.color = CellColor;
            Button button = root.AddComponent<Button>();
            button.targetGraphic = background;

            RectTransform iconRect = GameplaySceneBuilder.CreateRect(root.transform, "Icon");
            SceneBuilder.Stretch(iconRect);
            iconRect.offsetMin = new Vector2(16f, 16f);
            iconRect.offsetMax = new Vector2(-16f, -16f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            Text label = SceneBuilder.CreateText((RectTransform)root.transform, "Label", "", 30, FontStyle.Bold);
            SceneBuilder.Stretch(label.rectTransform);
            label.color = DarkText;
            Object.DestroyImmediate(label.GetComponent<Outline>());

            Text count = SceneBuilder.CreateText((RectTransform)root.transform, "Count", "", 30, FontStyle.Bold);
            count.rectTransform.anchorMin = new Vector2(0f, 0f);
            count.rectTransform.anchorMax = new Vector2(1f, 0.3f);
            count.rectTransform.offsetMin = new Vector2(0f, 4f);
            count.rectTransform.offsetMax = new Vector2(-12f, 0f);
            count.alignment = TextAnchor.LowerRight;

            RectTransform dimRect = GameplaySceneBuilder.CreateRect(root.transform, "Dimmer");
            SceneBuilder.Stretch(dimRect);
            Image dim = dimRect.gameObject.AddComponent<Image>();
            dim.sprite = GameplaySceneBuilder.UiSprite();
            dim.type = Image.Type.Sliced;
            dim.color = DimColor;
            dim.raycastTarget = false;
            dim.enabled = false;

            ItemCellView view = root.AddComponent<ItemCellView>();
            Assign(view, ("icon", icon), ("countText", count), ("labelText", label), ("dimmer", dim), ("button", button));
            PrefabUtility.SaveAsPrefabAsset(root, ItemCellPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[MetaSceneBuilder] Đã tạo {ItemCellPrefabPath}.");
            return AssetDatabase.LoadAssetAtPath<ItemCellView>(ItemCellPrefabPath);
        }

        /// <summary>Prefab một dòng công thức: 3 nguyên liệu (icon + có/cần) → Potion (icon + tên, giá).</summary>
        public static RecipeRowView EnsureRecipeRowPrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RecipeRowView>(RecipeRowPrefabPath);
            if (existing != null) return existing;
            Directory.CreateDirectory(Path.GetDirectoryName(RecipeRowPrefabPath) ?? "Assets/Prefabs/UI");

            var root = new GameObject("RecipeRow", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(940f, 190f);
            Image background = root.AddComponent<Image>();
            background.sprite = GameplaySceneBuilder.UiSprite();
            background.type = Image.Type.Sliced;
            background.color = CellColor;
            root.AddComponent<LayoutElement>().preferredHeight = 190f;

            var icons = new Image[3];
            var texts = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float x = -360f + i * 150f;
                icons[i] = RowIcon(rect, "Ingredient_" + (i + 1), new Vector2(x, 25f), 100f);
                texts[i] = RowText(rect, "IngredientText_" + (i + 1), new Vector2(x, -60f), new Vector2(150f, 70f), 30);
            }
            RowText(rect, "Arrow", new Vector2(80f, 0f), new Vector2(60f, 80f), 48).text = "→";
            Image potionIcon = RowIcon(rect, "PotionIcon", new Vector2(175f, 0f), 120f);
            Text potionText = RowText(rect, "PotionText", new Vector2(345f, 0f), new Vector2(220f, 150f), 30);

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
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, RecipeRowPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[MetaSceneBuilder] Đã tạo {RecipeRowPrefabPath}.");
            return AssetDatabase.LoadAssetAtPath<RecipeRowView>(RecipeRowPrefabPath);
        }

        // ---------------- Thành phần ----------------

        /// <summary>Thanh trên: Gold (TopBarView); nếu withHome thì có nút về MainMenu ở bên trái.</summary>
        private static Button CreateTopBar(RectTransform canvas, bool withHome)
        {
            RectTransform bar = GameplaySceneBuilder.CreateRect(canvas, "TopBar");
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.anchoredPosition = new Vector2(0f, -40f);
            bar.sizeDelta = new Vector2(0f, 110f);
            Text gold = SceneBuilder.CreateText(bar, "GoldText", "Gold: 0", 48, FontStyle.Bold);
            gold.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            gold.rectTransform.anchorMax = new Vector2(1f, 1f);
            gold.rectTransform.offsetMin = Vector2.zero;
            gold.rectTransform.offsetMax = new Vector2(-40f, 0f);
            gold.alignment = TextAnchor.MiddleRight;
            Assign(bar.gameObject.AddComponent<TopBarView>(), ("goldText", gold));

            if (!withHome) return null;
            Button home = GameplaySceneBuilder.CreateButton(bar, "HomeButton", "Home", new Vector2(220f, 110f));
            var rect = (RectTransform)home.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(40f, 0f);
            return home;
        }

        /// <summary>Thanh điều hướng dưới cùng.</summary>
        private static RectTransform CreateNavBar(RectTransform canvas)
        {
            RectTransform nav = GameplaySceneBuilder.CreateRect(canvas, "NavBar");
            nav.anchorMin = new Vector2(0f, 0f);
            nav.anchorMax = new Vector2(1f, 0f);
            nav.pivot = new Vector2(0.5f, 0f);
            nav.anchoredPosition = new Vector2(0f, 30f);
            nav.sizeDelta = new Vector2(-40f, 170f);
            AddHorizontal(nav, 16f);
            return nav;
        }

        private static Button CreateNavButton(RectTransform nav, string label, bool selected)
        {
            Button button = GameplaySceneBuilder.CreateButton(nav, label + "Nav", label, new Vector2(240f, 170f));
            button.targetGraphic.color = selected ? NavSelectedColor : NavColor;
            Text text = button.GetComponentInChildren<Text>();
            text.fontSize = 36;
            return button;
        }

        /// <summary>Khung nội dung của một tab (dưới hàng tab).</summary>
        private static RectTransform CreatePanel(RectTransform canvas, string name)
        {
            RectTransform panel = GameplaySceneBuilder.CreateRect(canvas, name);
            panel.anchorMin = new Vector2(0f, 0f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.offsetMin = new Vector2(30f, 230f);   // trên thanh điều hướng dưới
            panel.offsetMax = new Vector2(-30f, -170f); // dưới thanh Gold
            Image image = panel.gameObject.AddComponent<Image>();
            image.sprite = GameplaySceneBuilder.UiSprite();
            image.type = Image.Type.Sliced;
            image.color = PanelColor;
            return panel;
        }

        private static RectTransform CreateGrid(RectTransform parent, string name, Vector2 topPosition, Vector2 size,
            Vector2 cellSize, int columns)
        {
            RectTransform grid = GameplaySceneBuilder.CreateRect(parent, name);
            grid.anchorMin = grid.anchorMax = new Vector2(0.5f, 1f);
            grid.pivot = new Vector2(0.5f, 1f);
            grid.anchoredPosition = topPosition;
            grid.sizeDelta = size;
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = cellSize;
            layout.spacing = new Vector2(16f, 16f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            layout.childAlignment = TextAnchor.UpperCenter;
            return grid;
        }

        /// <summary>Danh sách cuộn dọc (ScrollRect + Mask), trả về Content để thêm dòng.</summary>
        private static RectTransform CreateScrollList(RectTransform parent, Vector2 topOffset)
        {
            RectTransform scroll = GameplaySceneBuilder.CreateRect(parent, "Scroll");
            scroll.anchorMin = new Vector2(0f, 0f);
            scroll.anchorMax = new Vector2(1f, 1f);
            scroll.offsetMin = new Vector2(20f, 20f);
            scroll.offsetMax = new Vector2(-20f, topOffset.y);
            ScrollRect scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = GameplaySceneBuilder.CreateRect(scroll, "Viewport");
            SceneBuilder.Stretch(viewport);
            Image viewportImage = viewport.gameObject.AddComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = GameplaySceneBuilder.CreateRect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;
            return content;
        }

        /// <summary>Popup bán Potion: icon, tiêu đề, chọn số lượng (− số + Tối đa), tổng Gold, Bán / Hủy.</summary>
        private static SellPotionPopup CreateSellPopup(RectTransform canvas)
        {
            RectTransform host = GameplaySceneBuilder.CreateRect(canvas, "SellPopup");
            SceneBuilder.Stretch(host);
            SellPotionPopup popup = host.gameObject.AddComponent<SellPotionPopup>();
            RectTransform root = GameplaySceneBuilder.CreateRect(host, "PopupRoot");
            SceneBuilder.Stretch(root);
            root.gameObject.AddComponent<Image>().color = OverlayColor;

            RectTransform panel = GameplaySceneBuilder.CreateRect(root, "Panel");
            SceneBuilder.SetAnchored(panel, new Vector2(0.5f, 0.5f), new Vector2(860f, 1000f));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = GameplaySceneBuilder.UiSprite();
            panelImage.type = Image.Type.Sliced;
            panelImage.color = PopupColor;

            Image icon = RowIcon(panel, "Icon", Vector2.zero, 170f);
            SetTop((RectTransform)icon.transform, -130f);
            Text title = SceneBuilder.CreateText(panel, "Title", "", 40, FontStyle.Bold);
            title.rectTransform.sizeDelta = new Vector2(780f, 130f);
            SetTop(title.rectTransform, -300f);

            Button minus = GameplaySceneBuilder.CreateButton(panel, "Minus", "−", new Vector2(130f, 120f));
            SetTop((RectTransform)minus.transform, -450f, -230f);
            Text quantity = SceneBuilder.CreateText(panel, "Quantity", "1", 64, FontStyle.Bold);
            quantity.rectTransform.sizeDelta = new Vector2(160f, 120f);
            SetTop(quantity.rectTransform, -450f, -70f);
            Button plus = GameplaySceneBuilder.CreateButton(panel, "Plus", "+", new Vector2(130f, 120f));
            SetTop((RectTransform)plus.transform, -450f, 90f);
            Button max = GameplaySceneBuilder.CreateButton(panel, "Max", "Tối đa", new Vector2(190f, 120f));
            SetTop((RectTransform)max.transform, -450f, 280f);
            max.GetComponentInChildren<Text>().fontSize = 38;

            Text total = SceneBuilder.CreateText(panel, "Total", "", 48, FontStyle.Bold);
            total.rectTransform.sizeDelta = new Vector2(780f, 90f);
            SetTop(total.rectTransform, -590f);

            Button sell = GameplaySceneBuilder.CreateButton(panel, "SellButton", "Bán", new Vector2(560f, 120f));
            SetTop((RectTransform)sell.transform, -740f);
            Button cancel = GameplaySceneBuilder.CreateButton(panel, "CancelButton", "Hủy", new Vector2(560f, 120f));
            SetTop((RectTransform)cancel.transform, -880f);

            Assign(popup, ("root", root.gameObject), ("potionIcon", icon), ("titleText", title), ("quantityText", quantity),
                ("totalText", total), ("minusButton", minus), ("plusButton", plus), ("maxButton", max),
                ("sellButton", sell), ("cancelButton", cancel));
            root.gameObject.SetActive(false);
            return popup;
        }

        private static Image RowIcon(RectTransform parent, string name, Vector2 position, float size)
        {
            RectTransform rect = GameplaySceneBuilder.CreateRect(parent, name);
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
            text.color = DarkText;
            Object.DestroyImmediate(text.GetComponent<Outline>());
            return text;
        }

        private static Text Label(RectTransform parent, string name, string content, int size, Vector2 topPosition, Vector2 boxSize)
        {
            Text text = SceneBuilder.CreateText(parent, name, content, size, FontStyle.Bold);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            text.rectTransform.anchoredPosition = topPosition;
            text.rectTransform.sizeDelta = boxSize;
            Object.DestroyImmediate(text.GetComponent<Outline>());
            return text;
        }

        private static void SetTop(RectTransform rect, float y, float x = 0f)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
        }

        private static void AddHorizontal(RectTransform rect, float spacing)
        {
            HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        /// <summary>Gán nhiều trường SerializeField của một component theo tên.</summary>
        private static void Assign(Object target, params (string field, Object value)[] values)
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
