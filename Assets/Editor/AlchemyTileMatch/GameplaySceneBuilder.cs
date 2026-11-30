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
        private static readonly Color BlockedShadeColor = new Color(0.1f, 0.08f, 0.15f, 0.55f);
        private static readonly Color TrayColor = new Color(0.25f, 0.16f, 0.10f, 0.85f);
        private static readonly Color SlotColor = new Color(0f, 0f, 0f, 0.3f);
        private static readonly Color OverlayColor = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color ReserveSlotColor = new Color(0.35f, 0.25f, 0.5f, 0.55f);
        private static readonly Color BoosterColor = new Color(0.12f, 0.45f, 0.42f);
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
        public static void Build(string path)
        {
            EnsureTilePrefab();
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
            Text title = SceneBuilder.CreateText(canvas, "LevelTitle", "Level", 72, FontStyle.Bold);
            SetTopAnchored(title.rectTransform, new Vector2(0f, -110f), new Vector2(600f, 110f));
            Text info = SceneBuilder.CreateText(canvas, "InfoText", "", 34, FontStyle.Normal);
            SetTopAnchored(info.rectTransform, new Vector2(0f, -215f), new Vector2(1000f, 100f));
            Button pause = CreateButton(canvas, "SettingsButton", "Cài đặt", new Vector2(190f, 110f));
            pause.GetComponentInChildren<Text>().fontSize = 38;
            var pauseRect = (RectTransform)pause.transform;
            pauseRect.anchorMin = pauseRect.anchorMax = new Vector2(1f, 1f);
            pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = new Vector2(-30f, -50f);
            Button back = CreateButton(canvas, "BackButton", "<", new Vector2(150f, 110f));
            var backRect = (RectTransform)back.transform;
            backRect.anchorMin = backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(30f, -50f);

            // Board: khung từ dưới HUD tới trên Tray.
            RectTransform boardArea = CreateRect(canvas, "BoardArea");
            boardArea.anchorMin = new Vector2(0f, 0f);
            boardArea.anchorMax = new Vector2(1f, 1f);
            boardArea.offsetMin = new Vector2(40f, 600f); // chừa chỗ cho Reserve, Tray và thanh Booster
            boardArea.offsetMax = new Vector2(-40f, -290f);

            // Tray
            RectTransform tray = CreateRect(canvas, "TrayArea");
            tray.anchorMin = tray.anchorMax = new Vector2(0.5f, 0f);
            tray.pivot = new Vector2(0.5f, 0.5f);
            tray.anchoredPosition = new Vector2(0f, 300f);
            tray.sizeDelta = new Vector2(1050f, 230f);
            Image trayImage = tray.gameObject.AddComponent<Image>();
            trayImage.sprite = UiSprite();
            trayImage.type = Image.Type.Sliced;
            trayImage.color = TrayColor;
            trayImage.raycastTarget = false;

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
            // Reserve: 3 ô phía trên Tray (Booster Reserve).
            RectTransform reserveArea = CreateRect(canvas, "ReserveArea");
            reserveArea.anchorMin = reserveArea.anchorMax = new Vector2(0.5f, 0f);
            reserveArea.anchoredPosition = new Vector2(0f, 510f);
            reserveArea.sizeDelta = new Vector2(520f, 170f);
            var reserveSlots = new RectTransform[LevelSession.ReserveCapacity];
            for (int i = 0; i < reserveSlots.Length; i++)
            {
                RectTransform slot = CreateRect(reserveArea, "ReserveSlot_" + (i + 1));
                slot.anchorMin = slot.anchorMax = slot.pivot = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(120f, 120f);
                Image slotImage = slot.gameObject.AddComponent<Image>();
                slotImage.sprite = UiSprite();
                slotImage.type = Image.Type.Sliced;
                slotImage.color = ReserveSlotColor;
                slotImage.raycastTarget = false;
                reserveSlots[i] = slot;
            }

            // Thanh Booster dưới cùng (theo Figma "03 / Gameplay"), thứ tự theo GameDatabase.
            RectTransform boosterBar = CreateRect(canvas, "BoosterBar");
            boosterBar.anchorMin = boosterBar.anchorMax = new Vector2(0.5f, 0f);
            boosterBar.anchoredPosition = new Vector2(0f, 95f);
            boosterBar.sizeDelta = new Vector2(1040f, 150f);
            HorizontalLayoutGroup barLayout = boosterBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            barLayout.spacing = 22f;
            barLayout.childAlignment = TextAnchor.MiddleCenter;
            barLayout.childControlWidth = barLayout.childControlHeight = false;
            barLayout.childForceExpandWidth = barLayout.childForceExpandHeight = false;
            var boosterButtons = new BoosterButtonView[5];
            for (int i = 0; i < boosterButtons.Length; i++) boosterButtons[i] = CreateBoosterButton(boosterBar, i);

            RectTransform tileLayer = CreateRect(canvas, "TileLayer");
            SceneBuilder.Stretch(tileLayer);

            MessagePopup popup = CreatePopup(canvas);

            var controller = canvas.gameObject.AddComponent<GameplayController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("levelTitleText").objectReferenceValue = title;
            serialized.FindProperty("infoText").objectReferenceValue = info;
            serialized.FindProperty("boardArea").objectReferenceValue = boardArea;
            serialized.FindProperty("trayArea").objectReferenceValue = tray;
            serialized.FindProperty("tileLayer").objectReferenceValue = tileLayer;
            serialized.FindProperty("tilePrefab").objectReferenceValue = tilePrefab;
            serialized.FindProperty("popup").objectReferenceValue = popup;
            serialized.FindProperty("settingsPopup").objectReferenceValue = CreateSettingsPopup(canvas, popup);
            serialized.FindProperty("pauseButton").objectReferenceValue = pause;
            serialized.FindProperty("backButton").objectReferenceValue = back;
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
            rect.sizeDelta = new Vector2(180f, 150f);
            Image background = rect.gameObject.AddComponent<Image>();
            background.sprite = UiSprite();
            background.type = Image.Type.Sliced;
            background.color = BoosterColor;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;

            RectTransform iconRect = CreateRect(rect, "Icon");
            SceneBuilder.Stretch(iconRect);
            iconRect.offsetMin = new Vector2(22f, 14f);
            iconRect.offsetMax = new Vector2(-22f, -14f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            Text name = SceneBuilder.CreateText(rect, "Name", "", 28, FontStyle.Bold);
            SceneBuilder.Stretch(name.rectTransform);

            RectTransform dimRect = CreateRect(rect, "Dimmer");
            SceneBuilder.Stretch(dimRect);
            Image dim = dimRect.gameObject.AddComponent<Image>();
            dim.sprite = UiSprite();
            dim.type = Image.Type.Sliced;
            dim.color = BlockedShadeColor;
            dim.raycastTarget = false;
            dim.enabled = false;

            // Huy hiệu đỏ số lượt ở góc phải trên (theo Figma "Quantity badge"); số lấy từ dữ liệu, không vẽ sẵn trong ảnh.
            RectTransform badge = CreateRect(rect, "Badge");
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
            badge.anchoredPosition = new Vector2(-10f, -8f);
            badge.sizeDelta = new Vector2(62f, 62f);
            Image badgeImage = badge.gameObject.AddComponent<Image>();
            badgeImage.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            badgeImage.color = new Color(0.85f, 0.12f, 0.15f);
            badgeImage.raycastTarget = false;
            Outline badgeRim = badge.gameObject.AddComponent<Outline>();
            badgeRim.effectColor = new Color(1f, 0.82f, 0.3f);
            badgeRim.effectDistance = new Vector2(3f, -3f);
            Text count = SceneBuilder.CreateText(badge, "Count", "0", 36, FontStyle.Bold);
            SceneBuilder.Stretch(count.rectTransform);

            Text lockText = SceneBuilder.CreateText(rect, "Lock", "", 34, FontStyle.Bold);
            SceneBuilder.Stretch(lockText.rectTransform);

            BoosterButtonView view = rect.gameObject.AddComponent<BoosterButtonView>();
            var serialized = new SerializedObject(view);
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

        /// <summary>Tạo prefab TileView nếu chưa có; đã có thì giữ nguyên.</summary>
        public static TileView EnsureTilePrefab()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TileView>(TilePrefabPath);
            if (existing != null) return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(TilePrefabPath) ?? "Assets/Prefabs/Gameplay");
            var root = new GameObject("TileView", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(138f, 175f);

            Image frame = root.AddComponent<Image>();
            frame.sprite = UiSprite();
            frame.type = Image.Type.Sliced;
            frame.color = TileFrameColor;
            Outline border = root.AddComponent<Outline>();
            border.effectColor = TileBorderColor;
            border.effectDistance = new Vector2(3f, -3f);
            Outline glue = root.AddComponent<Outline>();
            glue.effectDistance = new Vector2(9f, -9f);
            glue.enabled = false;
            Button button = root.AddComponent<Button>();
            button.targetGraphic = frame;
            button.transition = Selectable.Transition.ColorTint;

            RectTransform iconRect = CreateRect(rect, "Icon");
            SceneBuilder.Stretch(iconRect);
            iconRect.offsetMin = new Vector2(12f, 12f);
            iconRect.offsetMax = new Vector2(-12f, -12f);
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
            shade.sprite = UiSprite();
            shade.type = Image.Type.Sliced;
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

        /// <summary>Popup với lớp phủ tối, tiêu đề, nội dung và 3 nút.</summary>
        internal static MessagePopup CreatePopup(RectTransform canvas)
        {
            RectTransform host = CreateRect(canvas, "Popup");
            SceneBuilder.Stretch(host);
            MessagePopup popup = host.gameObject.AddComponent<MessagePopup>();

            RectTransform root = CreateRect(host, "PopupRoot");
            SceneBuilder.Stretch(root);
            Image overlay = root.gameObject.AddComponent<Image>();
            overlay.color = OverlayColor; // chặn click xuống Board khi popup mở

            RectTransform panel = CreateRect(root, "Panel");
            SceneBuilder.SetAnchored(panel, new Vector2(0.5f, 0.5f), new Vector2(860f, 1000f));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiSprite();
            panelImage.type = Image.Type.Sliced;
            panelImage.color = PanelColor;

            Text title = SceneBuilder.CreateText(panel, "Title", "", 72, FontStyle.Bold);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -90f);
            title.rectTransform.sizeDelta = new Vector2(780f, 100f);
            RectTransform iconRect = CreateRect(panel, "Icon");
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 1f);
            iconRect.anchoredPosition = new Vector2(0f, -225f);
            iconRect.sizeDelta = new Vector2(150f, 150f);
            Image icon = iconRect.gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = false;
            Text body = SceneBuilder.CreateText(panel, "Body", "", 40, FontStyle.Normal);
            body.rectTransform.anchorMin = body.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            body.rectTransform.anchoredPosition = new Vector2(0f, -430f);
            body.rectTransform.sizeDelta = new Vector2(760f, 180f);

            var buttons = new Button[3];
            var labels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                Button button = CreateButton(panel, "Button_" + (i + 1), "", new Vector2(560f, 120f));
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 400f - i * 145f);
                buttons[i] = button;
                labels[i] = button.GetComponentInChildren<Text>();
            }

            var serialized = new SerializedObject(popup);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("titleText").objectReferenceValue = title;
            serialized.FindProperty("bodyText").objectReferenceValue = body;
            serialized.FindProperty("iconImage").objectReferenceValue = icon;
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
        /// Popup Settings (Figma "Settings / Home"): Âm thanh, Nhạc, Rung, Ngôn ngữ, Support, About, nút đóng.
        /// Đặt ngay dưới popup thông báo để thông báo "Sắp có" hiện đè lên.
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

            RectTransform panel = CreateRect(root, "Panel");
            SceneBuilder.SetAnchored(panel, new Vector2(0.5f, 0.5f), new Vector2(860f, 1000f));
            Image panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.sprite = UiSprite();
            panelImage.type = Image.Type.Sliced;
            panelImage.color = PanelColor;

            Text title = SceneBuilder.CreateText(panel, "Title", "Settings", 72, FontStyle.Bold);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -90f);
            title.rectTransform.sizeDelta = new Vector2(600f, 100f);

            Button close = CreateButton(panel, "CloseButton", "X", new Vector2(110f, 110f));
            var closeRect = (RectTransform)close.transform;
            closeRect.anchorMin = closeRect.anchorMax = closeRect.pivot = new Vector2(1f, 1f);
            closeRect.anchoredPosition = new Vector2(-20f, -20f);

            Button sound = SettingsToggle(panel, "SoundButton", -250f, -270f);
            Button music = SettingsToggle(panel, "MusicButton", 0f, -270f);
            Button vibration = SettingsToggle(panel, "VibrationButton", 250f, -270f);

            Button language = CreateButton(panel, "LanguageButton", "Tiếng Việt", new Vector2(600f, 120f));
            var languageRect = (RectTransform)language.transform;
            languageRect.anchorMin = languageRect.anchorMax = new Vector2(0.5f, 1f);
            languageRect.anchoredPosition = new Vector2(0f, -560f);
            Button support = CreateButton(panel, "SupportButton", "Support", new Vector2(320f, 120f));
            var supportRect = (RectTransform)support.transform;
            supportRect.anchorMin = supportRect.anchorMax = new Vector2(0.5f, 1f);
            supportRect.anchoredPosition = new Vector2(-170f, -740f);
            Button about = CreateButton(panel, "AboutButton", "About", new Vector2(320f, 120f));
            var aboutRect = (RectTransform)about.transform;
            aboutRect.anchorMin = aboutRect.anchorMax = new Vector2(0.5f, 1f);
            aboutRect.anchoredPosition = new Vector2(170f, -740f);

            var serialized = new SerializedObject(settings);
            serialized.FindProperty("root").objectReferenceValue = root.gameObject;
            serialized.FindProperty("soundButton").objectReferenceValue = sound;
            serialized.FindProperty("soundLabel").objectReferenceValue = sound.GetComponentInChildren<Text>();
            serialized.FindProperty("musicButton").objectReferenceValue = music;
            serialized.FindProperty("musicLabel").objectReferenceValue = music.GetComponentInChildren<Text>();
            serialized.FindProperty("vibrationButton").objectReferenceValue = vibration;
            serialized.FindProperty("vibrationLabel").objectReferenceValue = vibration.GetComponentInChildren<Text>();
            serialized.FindProperty("languageButton").objectReferenceValue = language;
            serialized.FindProperty("supportButton").objectReferenceValue = support;
            serialized.FindProperty("aboutButton").objectReferenceValue = about;
            serialized.FindProperty("closeButton").objectReferenceValue = close;
            serialized.FindProperty("messagePopup").objectReferenceValue = messagePopup;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return settings;
        }

        private static Button SettingsToggle(RectTransform panel, string name, float x, float y)
        {
            Button button = CreateButton(panel, name, "", new Vector2(210f, 190f));
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            button.GetComponentInChildren<Text>().fontSize = 40;
            return button;
        }

        /// <summary>Nút có nền bo góc và nhãn chữ.</summary>
        internal static Button CreateButton(RectTransform parent, string name, string label, Vector2 size)
        {
            RectTransform rect = CreateRect(parent, name);
            rect.sizeDelta = size;
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = UiSprite();
            image.type = Image.Type.Sliced;
            image.color = SceneBuilder.ButtonColor;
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

        internal static Sprite UiSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }
}
