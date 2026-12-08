using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Dựng scene Gameplay (Giai đoạn 2) và prefab TileView.
    /// Bố cục màn hình dọc 1080 × 1920: HUD trên cùng, Board ở giữa, Tray phía dưới, popup có lớp phủ tối.
    /// </summary>
    public static class GameplaySceneBuilder
    {
        public const string TilePrefabPath = "Assets/Prefabs/Gameplay/TileView.prefab";
        private const int TraySlotCount = 8; // 7 ô mặc định + 1 ô cho Extra Slot (Giai đoạn 5), ô thứ 8 ẩn.

        private static readonly Color TileFrameColor = new Color(1f, 0.95f, 0.82f);
        private static readonly Color TileBorderColor = new Color(0.45f, 0.30f, 0.18f);
        /// <summary>Lớp phủ Tile bị che: nâu nhạt, không quá tối (người dùng 30/11/2026: Tile bên dưới trông đen).</summary>
        private static readonly Color BlockedShadeColor = new Color(0.25f, 0.18f, 0.1f, 0.3f);
        private static readonly Color BoosterDimColor = new Color(0.1f, 0.08f, 0.15f, 0.55f);
        private static readonly Color TrayColor = new Color(0.25f, 0.16f, 0.10f, 0.85f);
        private static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.3f);
        private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color BoosterColor = new Color(0.12f, 0.45f, 0.42f);
        internal static readonly Color DarkTextColor = new Color(0.3f, 0.2f, 0.12f);
        private static readonly Color PanelColor = new Color(0.22f, 0.15f, 0.32f, 0.97f);

        /// <summary>Menu: dựng lại scene Gameplay (ghi đè, có hỏi xác nhận) và prefab TileView nếu thiếu.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Rebuild Gameplay Scene", priority = 21)]
        private static void RebuildFromMenu()
        {
            string path = SceneBuilder.GetScenePath(SceneNames.Gameplay);
            if (File.Exists(path) && !EditorUtility.DisplayDialog("Gameplay Scene",
                    $"Ghi đè {path} bằng bản dựng mới?", "Ghi đè", "Hủy")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build(path);
        }

        /// <summary>Dựng scene Gameplay và lưu vào path (ghi đè nếu đã có).</summary>
        public static void Build(string path, bool rebuildTilePrefab = false)
        {
            EnsureTilePrefab(rebuildTilePrefab);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Nạp lại từ đường dẫn: tham chiếu trả về ngay lúc tạo prefab có thể mất sau khi Unity import lại asset.
            var tilePrefab = AssetDatabase.LoadAssetAtPath<TileView>(TilePrefabPath);
            if (tilePrefab == null) Debug.LogError($"[GameplaySceneBuilder] Không nạp được {TilePrefabPath}.");

            SceneBuilder.CreateCamera();
            SceneBuilder.CreateEventSystem();
            RectTransform canvas = SceneBuilder.CreateCanvas("GameplayCanvas");

            Sprite background = GameDatabaseBuilder.FindSprite("BG_Gameplay_Master");
            if (background != null) SceneBuilder.CreateBackground(canvas, background);

            // HUD
            // Khung Level: dùng nút viên thuốc Figma (ảnh khung Level trong Figma có sẵn chữ "Level 5" nên không dùng).
            Sprite levelPill = UiArt.Load(UiArt.PillTeal);
            if (levelPill != null)
            {
                RectTransform levelPanel = CreateRect(canvas, "LevelPanel");
                SetTopAnchored(levelPanel, new Vector2(0f, -110f), new Vector2(500f, 130f));
                Image levelImage = levelPanel.gameObject.AddComponent<Image>();
                levelImage.sprite = levelPill;
                levelImage.type = Image.Type.Sliced;
                levelImage.pixelsPerUnitMultiplier = UiArt.SlicedMultiplier;
                levelImage.raycastTarget = false;
            }
            Text title = SceneBuilder.CreateText(canvas, "LevelTitle", "Màn", 64, FontStyle.Bold);
            SetTopAnchored(title.rectTransform, new Vector2(0f, -110f), new Vector2(480f, 110f));
            Text info = SceneBuilder.CreateText(canvas, "InfoText", "", 34, FontStyle.Normal);
            SetTopAnchored(info.rectTransform, new Vector2(0f, -215f), new Vector2(1000f, 100f));
            Button pause = CreateIconButton(canvas, "SettingsButton", UiArt.SettingsButton, "Cài đặt", new Vector2(130f, 130f));
            var pauseRect = (RectTransform)pause.transform;
            pauseRect.anchorMin = pauseRect.anchorMax = new Vector2(1f, 1f);
            pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-30f, -50f);
            Button back = CreateIconButton(canvas, "BackButton", UiArt.BackButton, "<", new Vector2(130f, 130f));
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(30f, -50f);

            // Board: khung từ dưới HUD tới trên Tray.
            RectTransform boardArea = CreateRect(canvas, "BoardArea");
            boardArea.anchorMin = new Vector2(0f, 0f);
            boardArea.anchorMax = new Vector2(1f, 1f);
            boardArea.offsetMin = new Vector2(40f, 660f); // chừa chỗ cho Reserve, Tray và thanh Booster
            boardArea.offsetMax = new Vector2(-40f, -290f);

            // Tray
            RectTransform tray = CreateRect(canvas, "TrayArea");
            tray.anchorMin = tray.anchorMax = new Vector2(0.5f, 0f);
            tray.pivot = new Vector2(0.5f, 0.5f);
            tray.anchoredPosition = new Vector2(0f, 360f);
            tray.sizeDelta = new Vector2(1040f, 1040f * 463f / 1839f); // đúng tỉ lệ ảnh Tray Figma
            Image trayImage = tray.gameObject.AddComponent<Image>();
            trayImage.sprite = UiSprite();
            trayImage.type = Image.Type.Sliced;
            trayImage.color = TrayColor;
            trayImage.raycastTarget = false;
            Image trayArt = null;
            Sprite traySprite = UiArt.Load(UiArt.Tray);
            if (traySprite != null)
            {
                RectTransform artRect = CreateRect(tray, "TrayArt");
                SceneBuilder.Stretch(artRect);
                trayArt = artRect.gameObject.AddComponent<Image>();
                trayArt.sprite = traySprite;
                trayArt.raycastTarget = false;
            }

            var slots = new RectTransform[TraySlotCount];
            for (int i = 0; i < TraySlotCount; i++)
            {
                RectTransform slot = CreateRect(tray, "Slot_" + (i + 1));
                slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(120f, 150f);
                Image slotImage = slot.gameObject.AddComponent<Image>();
                slotImage.sprite = UiSprite();
                slotImage.type = Image.Type.Sliced;
                slotImage.color = SlotColor;
                slotImage.raycastTarget = false;
                slots[i] = slot;
            }

            // Lớp chứa Tile phủ toàn màn hình (Tile trên Board và trong Tray cùng một lớp để bay qua lại).
            // Reserve: 3 vị trí phía trên Tray (Booster Reserve). Không vẽ nền ô (người dùng 01/12/2026): chỉ là mốc vị trí,
            // Tile được cất vào Reserve mới hiện ở đó.
            RectTransform reserveArea = CreateRect(canvas, "ReserveArea");
            reserveArea.anchorMin = reserveArea.anchorMax = new Vector2(0.5f, 0f);
            reserveArea.anchoredPosition = new Vector2(0f, 570f);
            reserveArea.sizeDelta = new Vector2(520f, 170f);
            var reserveSlots = new RectTransform[LevelSession.ReserveCapacity];
            for (int i = 0; i < reserveSlots.Length; i++)
            {
                RectTransform slot = CreateRect(reserveArea, "ReserveSlot_" + (i + 1));
                slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(120f, 120f);
                reserveSlots[i] = slot;
            }

            // Thanh Booster dưới cùng (theo Figma "03 / Gameplay"), thứ tự theo GameDatabase.
            RectTransform boosterBar = CreateRect(canvas, "BoosterBar");
            boosterBar.anchorMin = boosterBar.anchorMax = new Vector2(0.5f, 0f);
            // Cách mép dưới đủ để không vướng thanh điều hướng / vạch vuốt của máy (người dùng 08/12/2026).
            boosterBar.anchoredPosition = new Vector2(0f, 155f);
            boosterBar.sizeDelta = new Vector2(1040f, 160f);
            HorizontalLayoutGroup barLayout = boosterBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            barLayout.spacing = 22f;
            barLayout.childAlignment = TextAnchor.MiddleCenter;
            barLayout.childControlWidth = barLayout.childControlHeight = false;
            barLayout.childForceExpandWidth = barLayout.childForceExpandHeight = false;
            var boosterButtons = new BoosterButtonView[5];
            for (int i = 0; i < boosterButtons.Length; i++) boosterButtons[i] = CreateBoosterButton(boosterBar, i);

            RectTransform tileLayer = CreateRect(canvas, "TileLayer");
            SceneBuilder.Stretch(tileLayer);

            // Tia lửa khi lấy Tile (docs/ANIMATION_SPEC.md 1.2): trên lớp Tile, dưới popup. Hạt tròn dùng sprite Knob có sẵn của Unity.
            GameFeelConfigAsset.Ensure();
            RectTransform sparkLayer = CreateRect(canvas, "SparkLayer");
            SceneBuilder.Stretch(sparkLayer);
            SparkPool sparkPool = sparkLayer.gameObject.AddComponent<SparkPool>();
            var sparkSerialized = new SerializedObject(sparkPool);
            sparkSerialized.FindProperty("sparkSprite").objectReferenceValue =
                AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            sparkSerialized.ApplyModifiedPropertiesWithoutUndo();

            MessagePopup popup = CreatePopup(canvas);
            BoosterUnlockPopup boosterUnlock = CreateBoosterUnlockPopup(canvas);

            var controller = canvas.gameObject.AddComponent<GameplayController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("levelTitleText").objectReferenceValue = title;
            serialized.FindProperty("infoText").objectReferenceValue = info;
            serialized.FindProperty("boardArea").objectReferenceValue = boardArea;
            serialized.FindProperty("trayArea").objectReferenceValue = tray;
            serialized.FindProperty("trayArt").objectReferenceValue = trayArt;
            serialized.FindProperty("trayFallback").objectReferenceValue = trayImage;
            serialized.FindProperty("trayArtEightSlots").objectReferenceValue = UiArt.Load(UiArt.TrayEightSlots);
            serialized.FindProperty("tileLayer").objectReferenceValue = tileLayer;
            serialized.FindProperty("sparkPool").objectReferenceValue = sparkPool;
            serialized.FindProperty("tilePrefab").objectReferenceValue = tilePrefab;
            serialized.FindProperty("popup").objectReferenceValue = popup;
            serialized.FindProperty("settingsPopup").objectReferenceValue = CreateSettingsPopup(canvas, popup);
            serialized.FindProperty("pauseButton").objectReferenceValue = pause;
            serialized.FindProperty("backButton").objectReferenceValue = back;
            serialized.FindProperty("lifeBrokenIcon").objectReferenceValue = GameDatabaseBuilder.FindSprite("ICO_Life_Broken");
            serialized.FindProperty("boardTutorial").objectReferenceValue = CreateBoardTutorial(canvas);
            serialized.FindProperty("boosterUnlockPopup").objectReferenceValue = boosterUnlock;
            SerializedProperty reserveProperty = serialized.FindProperty("reserveSlots");
            reserveProperty.arraySize = reserveSlots.Length;
            for (int i = 0; i < reserveSlots.Length; i++)
                reserveProperty.GetArrayElementAtIndex(i).objectReferenceValue = reserveSlots[i];
            SerializedProperty boosterProperty = serialized.FindProperty("boosterButtons");
            boosterProperty.arraySize = boosterButtons.Length;
            for (int i = 0; i < boosterButtons.Length; i++)
                boosterProperty.GetArrayElementAtIndex(i).objectReferenceValue = boosterButtons[i];
            SerializedProperty slotsProperty = serialized.FindProperty("traySlots");
            slotsProperty.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
                slotsProperty.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (!EditorSceneManager.SaveScene(scene, path))
                Debug.LogError($"[GameplaySceneBuilder] Không lưu được {path}.");
            else
                Debug.Log($"[GameplaySceneBuilder] Đã dựng {path}.");
        }

        /// <summary>Nút Booster: nền, icon (hoặc tên), số lượt ở góc, chữ "Lv N" khi khóa, lớp mờ.</summary>
        private static BoosterButtonView CreateBoosterButton(RectTransform parent, int index)
        {
            RectTransform rect = CreateRect(parent, "Booster_" + (index + 1));
            rect.sizeDelta = new Vector2(160f, 160f); // nút vuông (người dùng 01/12/2026)
            Image background = rect.gameObject.AddComponent<Image>();
            // Nền nút Booster Figma không có số (cần asset BTN_Booster_Base.png); chưa có thì dùng khung xanh.
            Sprite boosterBase = UiArt.Load(ProceduralUiSprites.BoosterBase) ?? UiArt.Load(UiArt.BoosterBase);
            if (boosterBase != null)
            {
                background.sprite = boosterBase;
                background.type = boosterBase.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                background.pixelsPerUnitMultiplier = UiArt.SlicedMultiplier;
                background.color = Color.white;
            }
            else
            {
                background.sprite = UiSprite();
                background.type = Image.Type.Sliced;
                background.color = BoosterColor;
            }
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            RectTransform iconRect = CreateRect(rect, "Icon");
            SceneBuilder.Stretch(iconRect);
            iconRect.offsetMin = new Vector2(18f, 18f);
            iconRect.offsetMax = new Vector2(-18f, -18f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false; // bật khi có icon (BoosterButtonView)

            Text name = SceneBuilder.CreateText(rect, "Name", "", 28, FontStyle.Bold);
            SceneBuilder.Stretch(name.rectTransform);

            RectTransform dimRect = CreateRect(rect, "Dimmer");
            SceneBuilder.Stretch(dimRect);
            Image dim = dimRect.gameObject.AddComponent<Image>();
            dim.sprite = UiSprite();
            dim.type = Image.Type.Sliced;
            dim.color = BoosterDimColor; // Booster khóa/hết lượt vẫn làm tối rõ
            dim.raycastTarget = false;
            dim.enabled = false;

            // Huy hiệu đỏ số lượt ở góc phải trên (theo Figma "Quantity badge"); số lấy từ dữ liệu, không vẽ sẵn trong ảnh.
            RectTransform badge = CreateRect(rect, "Badge");
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
            badge.anchoredPosition = new Vector2(-10f, -8f);
            badge.sizeDelta = new Vector2(62f, 62f);
            Image badgeImage = badge.gameObject.AddComponent<Image>();
            Sprite redBadge = UiArt.Load(ProceduralUiSprites.RedBadge);
            badgeImage.sprite = redBadge != null ? redBadge : AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            badgeImage.color = redBadge != null ? Color.white : new Color(0.85f, 0.12f, 0.15f);
            badgeImage.raycastTarget = false;
            Text count = SceneBuilder.CreateText(badge, "Count", "0", 36, FontStyle.Bold);
            SceneBuilder.Stretch(count.rectTransform);

            Text lockText = SceneBuilder.CreateText(rect, "Lock", "", 34, FontStyle.Bold);
            SceneBuilder.Stretch(lockText.rectTransform);

            // Ổ khóa góc phải trên (dùng lại UI_Gen_Lock như thanh điều hướng); chỉ hiện khi Booster chưa mở khóa.
            RectTransform lockRect = CreateRect(rect, "LockIcon");
            lockRect.anchorMin = lockRect.anchorMax = new Vector2(1f, 1f);
            lockRect.pivot = new Vector2(0.5f, 0.5f);
            lockRect.anchoredPosition = new Vector2(-14f, -6f);
            lockRect.sizeDelta = new Vector2(52f, 60f);
            Image lockImage = lockRect.gameObject.AddComponent<Image>();
            lockImage.sprite = UiArt.Load(ProceduralUiSprites.LockIcon);
            lockImage.preserveAspect = true;
            lockImage.raycastTarget = false;
            lockRect.gameObject.SetActive(false);

            BoosterButtonView view = rect.gameObject.AddComponent<BoosterButtonView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("lockIcon").objectReferenceValue = lockRect.gameObject;
            serialized.FindProperty("background").objectReferenceValue = background;
            serialized.FindProperty("grayscaleMaterial").objectReferenceValue = EnsureGrayscaleMaterial();
            serialized.FindProperty("icon").objectReferenceValue = icon;
            serialized.FindProperty("nameText").objectReferenceValue = name;
            serialized.FindProperty("countText").objectReferenceValue = count;
            serialized.FindProperty("badge").objectReferenceValue = badge.gameObject;
            serialized.FindProperty("lockText").objectReferenceValue = lockText;
            serialized.FindProperty("dimmer").objectReferenceValue = dim;
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private const string GrayscaleMaterialPath = "Assets/Materials/UI_Grayscale.mat";

        /// <summary>Vật liệu khử màu cho nút Booster khóa; tạo nếu chưa có (nền xám sáng như Figma).</summary>
        private static Material EnsureGrayscaleMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GrayscaleMaterialPath);
            Shader shader = Shader.Find("AlchemyTileMatch/UI Grayscale");
            if (shader == null)
            {
                Debug.LogError("[GameplaySceneBuilder] Không tìm thấy shader AlchemyTileMatch/UI Grayscale.");
                return material;
            }
            if (material == null)
            {
                Directory.CreateDirectory("Assets/Materials");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, GrayscaleMaterialPath);
            }
            material.shader = shader;
            material.SetFloat("_Saturation", 0f);
            material.SetFloat("_Brightness", 1.25f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Tạo prefab TileView nếu chưa có; đã có thì giữ nguyên.</summary>
        public static TileView EnsureTilePrefab(bool rebuild = false)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TileView>(TilePrefabPath);
            if (existing != null && !rebuild) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(TilePrefabPath) ?? "Assets/Prefabs/Gameplay");
            var root = new GameObject("TileView", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(138f, 175f);

            Image frame = root.AddComponent<Image>();
            Sprite tileArt = UiArt.Load(UiArt.Tile);
            if (tileArt != null)
            {
                frame.sprite = tileArt; // khung Tile Figma "Gameplay/HerbTile/Normal"
                frame.color = Color.white;
            }
            else
            {
                frame.sprite = UiSprite();
                frame.type = Image.Type.Sliced;
                frame.color = TileFrameColor;
                Outline border = root.AddComponent<Outline>();
                border.effectColor = TileBorderColor;
                border.effectDistance = new Vector2(3f, -3f);
            }
            Outline glue = root.AddComponent<Outline>();
            glue.effectDistance = new Vector2(9f, -9f);
            glue.enabled = false;
            Button button = root.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.ColorTint;

            RectTransform iconRect = CreateRect(rect, "Icon");
            // Herb nằm ở phần mặt trên của khung Tile (phần dưới là độ dày khung), theo tỉ lệ trong Figma.
            iconRect.anchorMin = new Vector2(0.1f, 0.17f);
            iconRect.anchorMax = new Vector2(0.9f, 0.95f);
            iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            Text label = SceneBuilder.CreateText(rect, "FallbackLabel", "", 26, FontStyle.Bold);
            SceneBuilder.Stretch(label.rectTransform);
            label.color = TileBorderColor;
            Object.DestroyImmediate(label.GetComponent<Outline>());

            RectTransform shadeRect = CreateRect(rect, "BlockedShade");
            SceneBuilder.Stretch(shadeRect);
            Image shade = shadeRect.gameObject.AddComponent<Image>();
            if (tileArt != null)
            {
                // Dùng chính hình khung Tile làm khuôn: chỉ tối trong hình Tile bo góc, không lộ viền vuông ở lề trong suốt.
                shade.sprite = tileArt;
                shade.type = Image.Type.Simple;
            }
            else
            {
                shade.sprite = UiSprite();
                shade.type = Image.Type.Sliced;
            }
            shade.color = BlockedShadeColor;
            shade.raycastTarget = false;
            shade.enabled = false;

            TileView view = root.AddComponent<TileView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("frame").objectReferenceValue = frame;
            serialized.FindProperty("icon").objectReferenceValue = icon;
            serialized.FindProperty("fallbackLabel").objectReferenceValue = label;
            serialized.FindProperty("blockedShade").objectReferenceValue = shade;
            serialized.FindProperty("glueOutline").objectReferenceValue = glue;
            serialized.FindProperty("button").objectReferenceValue = button;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TilePrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[GameplaySceneBuilder] Đã tạo {TilePrefabPath}.");
            return prefab.GetComponent<TileView>();
        }

        /// <summary>
        /// Popup thông báo chung theo Figma (Level Complete, Hết chỗ, Bạn chắc chứ?, Hết Life...): khung PNL 800 × 1100,
        /// hình trang trí trên đỉnh, nút X, tiêu đề, icon, dải "Đã thu thập" + lưới 3 cột, nội dung, tối đa 3 nút viên thuốc.
        /// </summary>
        internal static MessagePopup CreatePopup(RectTransform canvas)
        {
            RectTransform host = CreateRect(canvas, "Popup");
            SceneBuilder.Stretch(host);
            MessagePopup popup = host.gameObject.AddComponent<MessagePopup>();

            RectTransform root = CreateRect(host, "PopupRoot");
            SceneBuilder.Stretch(root);
            Image overlay = root.gameObject.AddComponent<Image>();
            overlay.color = OverlayColor; // chặn click xuống Board khi popup mở

            RectTransform panel = FigmaUi.Place(CreateRect(root, "Panel"), 70.5f, 286f, 800f, 1100f);
            AddPopupAnimator(root, panel);
            ApplyPanelArt(panel.gameObject.AddComponent<Image>());

            Image decoration = FigmaUi.Img(panel, "Decoration", null, 305f, -72f, 190f, 190f);
            Button close = FigmaUi.IconButton(panel, "CloseButton", UiArt.Load(UiArt.CloseButton), 697f, 155f, 104f, 104f);
            Text title = FigmaUi.Label(panel, "Title", "", 54f, FigmaUi.Cream, 140f, 131f, 520f, 100f, true);
            // Icon to (người dùng 01/12/2026: tim vỡ ở "Rời Level?" quá nhỏ): khung 240 × 200, chữ nội dung bắt đầu ngay dưới (y 460).
            Image icon = FigmaUi.Img(panel, "Icon", null, 280f, 250f, 240f, 200f);

            Image caption = FigmaUi.Sliced(panel, "ItemCaption", UiArt.Load(ProceduralUiSprites.CreamBadge), 240f, 289f, 320f, 75f);
            FigmaUi.Label(caption.transform, "Label", "Đã thu thập", 44f, Hex("#0F4F40"), 0f, 0f, 320f, 75f);
            caption.gameObject.SetActive(false);

            Text body = FigmaUi.Label(panel, "Body", "", 36f, DarkTextColor, 75f, 460f, 650f, 200f);
            // Chữ dài (Giới thiệu, Hỗ trợ) tự thu nhỏ vừa vùng phía trên nút, không tràn xuống đè nút (người dùng 01/12/2026).
            body.resizeTextForBestFit = true;
            body.resizeTextMinSize = Mathf.RoundToInt(26f * FigmaUi.K);
            body.resizeTextMaxSize = Mathf.RoundToInt(36f * FigmaUi.K);
            body.verticalOverflow = VerticalWrapMode.Truncate;

            var buttons = new Button[3];
            var labels = new Text[3];
            // 3 ô nút xếp sát đáy vùng kem của bảng (vùng kem tới ~y 990; ô dưới cùng y 825, đáy nút 950), nút cách nhau 25
            // (người dùng 01/12/2026: nút không dính nhau, không bị đẩy lên). Popup ít nút dùng các ô dưới (MessagePopup.SlotPosition).
            for (int i = 0; i < 3; i++)
            {
                buttons[i] = FigmaUi.PillButton(panel, "Button_" + (i + 1), "", FigmaUi.Pill.Teal, 130f, 525f + i * 150f);
                labels[i] = buttons[i].GetComponentInChildren<Text>();
            }

            // Lưới vật phẩm (Level Complete: Herb đã thu thập), 3 cột ô 150.
            RectTransform grid = FigmaUi.Place(CreateRect(panel, "ItemGrid"), 145f, 380f, 510f, 330f);
            GridLayoutGroup gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(150f * FigmaUi.K, 150f * FigmaUi.K);
            gridLayout.spacing = new Vector2(20f * FigmaUi.K, 20f * FigmaUi.K);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            grid.gameObject.SetActive(false);

            // Nhóm "Phần thưởng" của popup thắng (Figma "Win / Level Complete — Gold reward", toạ độ trong khung 800 × 1100):
            // nhãn x240 y283 320×75; hàng xu x293 y368 214×92 (icon xu 92×92 + "+N" cỡ 68 #5C3300, không nền/viền); đường kẻ x140 y474 520×5.
            RectTransform rewardGroup = FigmaUi.Place(CreateRect(panel, "RewardGroup"), 0f, 0f, 800f, 1100f);
            Image rewardCaption = FigmaUi.Sliced(rewardGroup, "RewardCaption", UiArt.Load(ProceduralUiSprites.CreamBadge), 240f, 283f, 320f, 75f);
            FigmaUi.Label(rewardCaption.transform, "Label", "Phần thưởng", 44f, Hex("#0F4F40"), 0f, 0f, 320f, 75f);
            RectTransform coinRow = FigmaUi.Place(CreateRect(rewardGroup, "CoinRow"), 293f, 368f, 214f, 92f);
            Image coinIcon = FigmaUi.Img(coinRow, "Coin", GameDatabaseBuilder.FindSprite("ICO_Coin"), 0f, 0f, 92f, 92f);
            Text coinAmount = FigmaUi.Label(coinRow, "Amount", "+10", 68f, Hex("#5C3300"), 100f, 0f, 114f, 92f, false, TextAnchor.MiddleLeft);
            coinAmount.horizontalOverflow = HorizontalWrapMode.Overflow;
            Image divider = FigmaUi.Sliced(rewardGroup, "Divider", UiArt.Load(ProceduralUiSprites.RoundRect), 140f, 474f, 520f, 5f,
                ProceduralUiSprites.RoundRectCorner / (2.5f * FigmaUi.K));
            divider.color = new Color(Hex("#EDBD45").r, Hex("#EDBD45").g, Hex("#EDBD45").b, 0.55f);
            rewardGroup.gameObject.SetActive(false);

            var serialized = new SerializedObject(popup);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("rewardGroup").objectReferenceValue = rewardGroup.gameObject;
            serialized.FindProperty("rewardCoinIcon").objectReferenceValue = coinIcon;
            serialized.FindProperty("rewardAmountText").objectReferenceValue = coinAmount;
            // Chế độ thắng: "Đã thu thập" x240 y493; lưới Herb thu 86% (ô 138×157, cách ngang 29,5, cách dọc 2) x145 y576;
            // nút "Tiếp tục" x130 y915. Toạ độ anchored = (x, -y) × K (gốc trên-trái khung).
            serialized.FindProperty("rewardCaptionPosition").vector2Value = new Vector2(240f, -493f) * FigmaUi.K;
            serialized.FindProperty("rewardGridPosition").vector2Value = new Vector2(145f, -576f) * FigmaUi.K;
            serialized.FindProperty("rewardGridSize").vector2Value = new Vector2(510f, 320f) * FigmaUi.K;
            serialized.FindProperty("rewardCellSize").vector2Value = new Vector2(138f, 157f) * FigmaUi.K;
            serialized.FindProperty("rewardCellSpacing").vector2Value = new Vector2(29.5f, 2f) * FigmaUi.K;
            serialized.FindProperty("rewardButtonPosition").vector2Value = new Vector2(130f, -915f) * FigmaUi.K;
            serialized.FindProperty("rewardBodyPosition").vector2Value = new Vector2(75f, -600f) * FigmaUi.K;
            serialized.FindProperty("itemGrid").objectReferenceValue = grid;
            serialized.FindProperty("itemCaption").objectReferenceValue = caption.gameObject;
            serialized.FindProperty("itemCellPrefab").objectReferenceValue = MetaSceneBuilder.EnsureItemCellPrefab();
            // Có lưới Herb (tối đa 2 hàng, hết ở y 700): chữ Gold ngay dưới lưới (giữa ở y 735), nút ở ô dưới cùng y 825.
            serialized.FindProperty("bodyYWithItems").floatValue = -625f * FigmaUi.K;
            serialized.FindProperty("buttonsDropWithItems").floatValue = 0f;
            serialized.FindProperty("bodyGapAboveButtons").floatValue = 20f * FigmaUi.K;
            serialized.FindProperty("tealButtonSprite").objectReferenceValue = UiArt.Load(UiArt.PillTeal);
            serialized.FindProperty("creamButtonSprite").objectReferenceValue = UiArt.Load(UiArt.PillCream);
            serialized.FindProperty("dangerButtonSprite").objectReferenceValue = UiArt.Load(UiArt.PillRed);
            serialized.FindProperty("titleText").objectReferenceValue = title;
            serialized.FindProperty("bodyText").objectReferenceValue = body;
            serialized.FindProperty("iconImage").objectReferenceValue = icon;
            serialized.FindProperty("decorationImage").objectReferenceValue = decoration;
            serialized.FindProperty("closeButton").objectReferenceValue = close;
            SerializedProperty buttonsProperty = serialized.FindProperty("buttons");
            SerializedProperty labelsProperty = serialized.FindProperty("buttonLabels");
            buttonsProperty.arraySize = 3;
            labelsProperty.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                buttonsProperty.GetArrayElementAtIndex(i).objectReferenceValue = buttons[i];
                labelsProperty.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return popup;
        }

        /// <summary>
        /// Popup Settings (Figma "Settings / Home"): 3 nút biểu tượng Âm thanh / Nhạc / Rung, nút Hỗ trợ và Giới thiệu,
        /// dòng liên kết Ngôn ngữ · Điều khoản (Sắp có), nút X. Đặt ngay dưới popup thông báo để thông báo hiện đè lên.
        /// </summary>
        internal static SettingsPopup CreateSettingsPopup(RectTransform canvas, MessagePopup messagePopup)
        {
            RectTransform host = CreateRect(canvas, "SettingsPopup");
            SceneBuilder.Stretch(host);
            if (messagePopup != null) host.SetSiblingIndex(messagePopup.transform.GetSiblingIndex());
            SettingsPopup settings = host.gameObject.AddComponent<SettingsPopup>();

            RectTransform root = CreateRect(host, "PopupRoot");
            SceneBuilder.Stretch(root);
            root.gameObject.AddComponent<Image>().color = OverlayColor;

            RectTransform panel = FigmaUi.Place(CreateRect(root, "Panel"), 70.5f, 286f, 800f, 1100f);
            AddPopupAnimator(root, panel);
            ApplyPanelArt(panel.gameObject.AddComponent<Image>());
            FigmaUi.Label(panel, "Title", "Cài đặt", 54f, FigmaUi.Cream, 140f, 131f, 520f, 100f, true);
            Button close = FigmaUi.IconButton(panel, "CloseButton", UiArt.Load(UiArt.CloseButton), 697f, 155f, 104f, 104f);

            (Button sound, Image soundIcon, Text soundLabel) = SettingsToggle(panel, "Sound", UiArt.SettingsIconSound, 0);
            (Button music, Image musicIcon, Text musicLabel) = SettingsToggle(panel, "Music", UiArt.SettingsIconMusic, 1);
            (Button vibration, Image vibrationIcon, Text vibrationLabel) = SettingsToggle(panel, "Vibration", UiArt.SettingsIconVibration, 2);

            Button support = FigmaUi.PillButton(panel, "SupportButton", "Hỗ trợ", FigmaUi.Pill.Teal, 130f, 592f);
            Button about = FigmaUi.PillButton(panel, "AboutButton", "Giới thiệu", FigmaUi.Pill.Cream, 130f, 747f);
            Text link = FigmaUi.Label(panel, "LanguageLink", "Tiếng Việt  ·  Điều khoản  ·  Quyền riêng tư", 28f, DarkTextColor,
                80f, 925f, 640f, 60f);
            link.raycastTarget = true;
            Button language = link.gameObject.AddComponent<Button>();
            language.targetGraphic = link;

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("soundButton").objectReferenceValue = sound;
            serialized.FindProperty("soundIcon").objectReferenceValue = soundIcon;
            serialized.FindProperty("soundLabel").objectReferenceValue = soundLabel;
            serialized.FindProperty("musicButton").objectReferenceValue = music;
            serialized.FindProperty("musicIcon").objectReferenceValue = musicIcon;
            serialized.FindProperty("musicLabel").objectReferenceValue = musicLabel;
            serialized.FindProperty("vibrationButton").objectReferenceValue = vibration;
            serialized.FindProperty("vibrationIcon").objectReferenceValue = vibrationIcon;
            serialized.FindProperty("vibrationLabel").objectReferenceValue = vibrationLabel;
            serialized.FindProperty("languageButton").objectReferenceValue = language;
            serialized.FindProperty("supportButton").objectReferenceValue = support;
            serialized.FindProperty("aboutButton").objectReferenceValue = about;
            serialized.FindProperty("closeButton").objectReferenceValue = close;
            serialized.FindProperty("messagePopup").objectReferenceValue = messagePopup;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return settings;
        }

        /// <summary>Nút bật/tắt Settings (Figma): nền tròn UI_Settings_ToggleBack 164 px, icon ở giữa, nhãn bên dưới (y 500).</summary>
        private static (Button, Image, Text) SettingsToggle(RectTransform panel, string name, string iconPath, int index)
        {
            float x = 130f + index * (164f + 24f);
            Image back = FigmaUi.Img(panel, name + "Button", UiArt.Load(UiArt.SettingsToggleBack), x, 332f, 164f, 164f);
            back.enabled = true;
            if (back.sprite == null)
            {
                back.sprite = UiSprite();
                back.color = BoosterColor;
            }
            back.raycastTarget = true;
            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            Image icon = FigmaUi.Img(back.transform, "Icon", UiArt.Load(iconPath), 30f, 30f, 104f, 104f);
            Text label = FigmaUi.Label(panel, name + "Label", "", 30f, DarkTextColor, x - 20f, 500f, 204f, 50f);
            return (button, icon, label);
        }

        /// <summary>
        /// Lớp hướng dẫn chơi trực tiếp (Level 1): vầng sáng vàng quanh Tile được chỉ, bàn tay chỉ vào Tile (ngón trỏ ở đỉnh ảnh),
        /// bong bóng chữ kem. Nằm trên Board, dưới popup; mọi hình tắt raycast để chạm xuyên xuống Tile.
        /// </summary>
        internal static BoardTutorial CreateBoardTutorial(RectTransform canvas)
        {
            RectTransform layer = CreateRect(canvas, "TutorialLayer");
            SceneBuilder.Stretch(layer);
            var tutorial = layer.gameObject.AddComponent<BoardTutorial>();

            // Lớp phủ đen 4 mảnh (trên, dưới, trái, phải) chừa ô sáng quanh Tile được chỉ; BoardTutorial đặt kích thước mỗi khung hình.
            var dimPieces = new RectTransform[4];
            string[] dimNames = { "DimTop", "DimBottom", "DimLeft", "DimRight" };
            for (int i = 0; i < 4; i++)
            {
                dimPieces[i] = CreateRect(layer, dimNames[i]);
                dimPieces[i].anchorMin = dimPieces[i].anchorMax = new Vector2(0.5f, 0.5f);
                dimPieces[i].pivot = Vector2.zero;
                Image dimImage = dimPieces[i].gameObject.AddComponent<Image>();
                dimImage.color = new Color(0f, 0f, 0f, FigmaOverlayAlpha(0.75f));
                dimImage.raycastTarget = false;
                dimPieces[i].gameObject.SetActive(false);
            }

            RectTransform ring = CreateRect(layer, "Ring");
            ring.anchorMin = ring.anchorMax = ring.pivot = new Vector2(0.5f, 0.5f);
            Image ringImage = ring.gameObject.AddComponent<Image>();
            ringImage.sprite = UiArt.Load(ProceduralUiSprites.RoundRect);
            ringImage.type = Image.Type.Sliced;
            ringImage.pixelsPerUnitMultiplier = ProceduralUiSprites.RoundRectCorner / (28f * FigmaUi.K);
            ringImage.color = new Color(1f, 0.85f, 0.3f, 0.38f);
            ringImage.raycastTarget = false;

            RectTransform hand = CreateRect(layer, "Hand");
            hand.anchorMin = hand.anchorMax = new Vector2(0.5f, 0.5f);
            hand.pivot = new Vector2(0.525f, 0.977f); // đầu ngón trỏ nằm ở (0.525, 0.977) của ảnh
            hand.sizeDelta = new Vector2(190f, 190f);
            Image handImage = hand.gameObject.AddComponent<Image>();
            handImage.sprite = UiArt.Load("Assets/Art/UI/Tutorial/UI_Tutorial_Hand.png");
            handImage.preserveAspect = true;
            handImage.raycastTarget = false;

            // Bong bóng chữ dưới thanh tiêu đề, trên Board.
            Image bubbleImage = FigmaUi.Sliced(layer, "Bubble", UiArt.Load(ProceduralUiSprites.CreamBadge), 100f, 170f, 741f, 130f);
            Text bubbleText = FigmaUi.Label(bubbleImage.transform, "Text", "", 32f, FigmaUi.DarkBrown, 24f, 8f, 693f, 114f);
            bubbleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bubbleText.lineSpacing = 0.85f;
            bubbleText.verticalOverflow = VerticalWrapMode.Truncate;
            bubbleText.resizeTextForBestFit = true;
            bubbleText.resizeTextMinSize = Mathf.RoundToInt(22f * FigmaUi.K);
            bubbleText.resizeTextMaxSize = Mathf.RoundToInt(32f * FigmaUi.K);
            bubbleText.raycastTarget = false;

            var serialized = new SerializedObject(tutorial);
            SerializedProperty dimProperty = serialized.FindProperty("dimPieces");
            dimProperty.arraySize = 4;
            for (int i = 0; i < 4; i++) dimProperty.GetArrayElementAtIndex(i).objectReferenceValue = dimPieces[i];
            serialized.FindProperty("hand").objectReferenceValue = hand;
            serialized.FindProperty("ring").objectReferenceValue = ring;
            serialized.FindProperty("bubble").objectReferenceValue = bubbleImage.rectTransform;
            serialized.FindProperty("bubbleText").objectReferenceValue = bubbleText;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ring.gameObject.SetActive(false);
            hand.gameObject.SetActive(false);
            bubbleImage.gameObject.SetActive(false);
            return tutorial;
        }

        /// <summary>
        /// Màn "Booster Unlocked!" theo Figma "Popup / Booster unlocked" (941 × 1672, màn 09–13): nền đen 85% phủ cả Gameplay,
        /// tiêu đề vàng gradient, vầng sáng FX_Unlock_Aura, khung PNL_Booster_Unlock_Backplate + icon Booster 248,
        /// tên Booster xanh gradient, mô tả kem có bóng, nút "Show me!" xanh.
        /// </summary>
        internal static BoosterUnlockPopup CreateBoosterUnlockPopup(RectTransform canvas)
        {
            RectTransform host = CreateRect(canvas, "BoosterUnlockPopup");
            SceneBuilder.Stretch(host);
            BoosterUnlockPopup unlock = host.gameObject.AddComponent<BoosterUnlockPopup>();
            RectTransform root = CreateRect(host, "Root");
            SceneBuilder.Stretch(root);
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, FigmaOverlayAlpha(0.85f)); // Figma "Overlay / Dim ALL gameplay 85%"

            RectTransform content = FigmaUi.Place(CreateRect(root, "Content"), 0f, 0f, 941f, 1672f);
            AddPopupAnimator(root, content);
            Font extraBold = SceneBuilder.LoadFont(SceneBuilder.FontExtraBoldPath);

            // "BOOSTER UNLOCKED!": Baloo 2 ExtraBold 108, gradient #fff6b4 → #f6a91a, bóng #b96a0b lệch xuống 7.
            Text title = FigmaUi.Label(content, "Title", "MỞ KHÓA\nBOOSTER!", 108f, Color.white, 40f, 202f, 861f, 252f);
            title.font = extraBold;
            title.lineSpacing = 0.72f; // Figma line-height 1.1; Baloo 2 có khoảng trên dòng lớn nên phải thu lại
            AddGradientAndShadow(title, Hex("#fff6b4"), Hex("#f6a91a"), Hex("#b96a0b"), 7f);

            FigmaUi.Img(content, "Aura", UiArt.Load(UiArt.UnlockAura), 140f, 450f, 660f, 650f, false).raycastTarget = false;
            FigmaUi.Img(content, "Backplate", UiArt.Load(UiArt.BoosterUnlockBackplate), 260f, 590f, 421f, 421f);
            Image icon = FigmaUi.Img(content, "Icon", null, 346.5f, 676f, 248f, 248f);

            // Tên Booster: ExtraBold 74, gradient #f0ffe3 → #13ad86, bóng #075747 lệch xuống 4.
            Text boosterName = FigmaUi.Label(content, "BoosterName", "UNDO", 74f, Color.white, 75f, 1115f, 791f, 90f);
            boosterName.font = extraBold;
            AddGradientAndShadow(boosterName, Hex("#f0ffe3"), Hex("#13ad86"), Hex("#075747"), 4f);

            // Mô tả: Bold 46 #fff7d6, bóng nâu 70% lệch xuống 2.
            Text description = FigmaUi.Label(content, "Description", "", 46f, Hex("#fff7d6"), 85f, 1230f, 771f, 120f);
            description.lineSpacing = 0.9f;
            Shadow descriptionShadow = description.gameObject.AddComponent<Shadow>();
            descriptionShadow.effectColor = new Color(75f / 255f, 54f / 255f, 24f / 255f, 0.7f);
            descriptionShadow.effectDistance = new Vector2(0f, -2f * FigmaUi.K);

            Button showMe = FigmaUi.PillButton(content, "ShowMeButton", "Thử ngay!", FigmaUi.Pill.Teal, 200.5f, 1457.5f);
            Text showMeLabel = showMe.GetComponentInChildren<Text>();
            showMeLabel.font = extraBold;
            showMeLabel.color = Hex("#fff5cc");

            var serialized = new SerializedObject(unlock);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("iconImage").objectReferenceValue = icon;
            serialized.FindProperty("nameText").objectReferenceValue = boosterName;
            serialized.FindProperty("descriptionText").objectReferenceValue = description;
            serialized.FindProperty("showMeButton").objectReferenceValue = showMe;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return unlock;
        }

        /// <summary>Chữ gradient (TextGradient) + bóng cứng lệch xuống (Shadow), thay cho viền chữ mặc định.</summary>
        internal static void AddGradientAndShadow(Text text, Color top, Color bottom, Color shadow, float shadowFigmaPx)
        {
            Object.DestroyImmediate(text.GetComponent<Outline>());
            text.color = Color.white;
            text.gameObject.AddComponent<TextGradient>().SetColors(top, bottom);
            Shadow drop = text.gameObject.AddComponent<Shadow>();
            drop.effectColor = shadow;
            drop.effectDistance = new Vector2(0f, -shadowFigmaPx * FigmaUi.K);
        }

        /// <summary>
        /// Đổi độ mờ lớp phủ đen của Figma sang Unity. Project dùng màu Linear nên đen 85% trong Unity trông chỉ ~60%;
        /// quy đổi để độ tối trên màn hình giống Figma: 1 − (1 − a)^2.2 (ví dụ 85% → ~98.5%).
        /// </summary>
        internal static float FigmaOverlayAlpha(float figmaAlpha) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f - Mathf.Pow(1f - figmaAlpha, 2.2f) : figmaAlpha;

        internal static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        /// <summary>Nút có nền bo góc và nhãn chữ.</summary>
        internal static Button CreateButton(RectTransform parent, string name, string label, Vector2 size)
        {
            RectTransform rect = CreateRect(parent, name);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            Sprite pill = size.x >= size.y * 2f ? UiArt.Load(UiArt.PillTeal) : null;
            if (pill != null)
            {
                // Nút viên thuốc Figma (ảnh 2x, 9-slice): dùng cho nút ngang dài.
                image.sprite = pill;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = UiArt.SlicedMultiplier;
                image.color = Color.white;
            }
            else
            {
                image.sprite = UiSprite();
                image.type = Image.Type.Sliced;
                image.color = SceneBuilder.ButtonColor;
            }
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = SceneBuilder.CreateText(rect, "Label", label, 48, FontStyle.Bold);
            SceneBuilder.Stretch(text.rectTransform);
            return button;
        }

        internal static RectTransform CreateRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        internal static void SetTopAnchored(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>Nền popup: khung PNL_Standard (Figma). Không có ảnh thì dùng khung màu.</summary>
        /// <summary>
        /// Gắn animation mở/đóng popup (docs/ANIMATION_SPEC.md 1.3) lên gốc popup: nền tối = Image của gốc, bảng = panel
        /// (kèm CanvasGroup để làm mờ bảng).
        /// </summary>
        internal static void AddPopupAnimator(RectTransform root, RectTransform panel)
        {
            FigmaUi.AnchorToCenter(panel);
            if (panel.GetComponent<CanvasGroup>() == null) panel.gameObject.AddComponent<CanvasGroup>();
            PopupAnimator animator = root.gameObject.AddComponent<PopupAnimator>();
            var serialized = new SerializedObject(animator);
            serialized.FindProperty("overlay").objectReferenceValue = root.GetComponent<Image>();
            serialized.FindProperty("panel").objectReferenceValue = panel;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void ApplyPanelArt(Image image)
        {
            Sprite art = UiArt.Load(UiArt.PopupPanel);
            if (art != null)
            {
                image.sprite = art;
                image.type = Image.Type.Simple;
                image.color = Color.white;
                return;
            }
            image.sprite = UiSprite();
            image.type = Image.Type.Sliced;
            image.color = PanelColor;
        }

        /// <summary>Khoảng cách từ đỉnh popup tới giữa dải tiêu đề của khung PNL_Standard (~16% chiều cao).</summary>
        internal static float PopupTitleY(float panelHeight) => panelHeight * 0.165f;

        /// <summary>Chữ tối trên nền kem của khung popup (bỏ viền đen).</summary>
        internal static void UseDarkText(Text text)
        {
            text.color = DarkTextColor;
            Outline outline = text.GetComponent<Outline>();
            if (outline != null) Object.DestroyImmediate(outline);
        }

        /// <summary>Nút chỉ có hình (Back, Settings, Đóng). Thiếu ảnh thì thành nút chữ như cũ.</summary>
        internal static Button CreateIconButton(RectTransform parent, string name, string artPath, string fallbackLabel, Vector2 size)
        {
            Sprite art = UiArt.Load(artPath);
            if (art == null) return CreateButton(parent, name, fallbackLabel, size);
            RectTransform rect = CreateRect(parent, name);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = art;
            image.preserveAspect = true;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        internal static Sprite UiSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }
}
