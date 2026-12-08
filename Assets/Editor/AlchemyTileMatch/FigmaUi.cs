using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Dựng UI theo đúng toạ độ Figma. Khung Figma rộng 941 px, Canvas Unity rộng 1080 px → nhân K = 1080/941.
    /// Place(...) đặt phần tử theo góc trên-trái (x, y, w, h) như số đọc trong Figma.
    /// Gồm các thành phần dùng chung: thanh trên (avatar, Life, Gold, Settings), thanh điều hướng 5 tab, nút viên thuốc, nút tắt bên phải.
    /// </summary>
    public static class FigmaUi
    {
        public const float K = 1080f / 941f;

        public static readonly Color Cream = new Color(1f, 0.957f, 0.8f);
        public static readonly Color DarkBrown = new Color(0.3f, 0.18f, 0.08f);
        public static readonly Color DarkTeal = new Color(0.1f, 0.32f, 0.29f);
        public static readonly Color Yellow = new Color(1f, 0.82f, 0.25f);
        public static readonly Color MintText = new Color(0.5f, 0.88f, 0.78f);

        public enum Pill { Teal, Cream, Red }

        // ---------------- Vị trí ----------------

        /// <summary>Đặt rect theo toạ độ Figma tính từ góc trên-trái của phần tử cha.</summary>
        public static RectTransform Place(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x * K, -y * K);
            rect.sizeDelta = new Vector2(w * K, h * K);
            return rect;
        }

        /// <summary>Đặt rect theo toạ độ Figma nhưng neo đáy màn hình (cho thanh điều hướng, thanh Booster...).</summary>
        public static RectTransform PlaceFromBottom(RectTransform rect, float x, float y, float w, float h, float frameHeight = 1672f)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(x * K, (frameHeight - y - h) * K);
            rect.sizeDelta = new Vector2(w * K, h * K);
            return rect;
        }

        /// <summary>
        /// Đổi rect đã Place (neo mép trên) sang neo mép dưới, giữ nguyên chỗ trong khung Figma 941 × 1672.
        /// Dùng cho phần nằm sát thanh điều hướng (nút Play): màn dài hơn 9:16 thì Canvas Expand nới thêm phía dưới,
        /// neo mép trên sẽ để lại khoảng trống lớn giữa nút và thanh điều hướng (04/12/2026, BlueStacks).
        /// </summary>
        public static RectTransform AnchorToBottom(RectTransform rect, float frameHeight = 1672f)
        {
            if (!Mathf.Approximately(rect.anchorMin.y, 1f) || !Mathf.Approximately(rect.anchorMax.y, 1f)) return rect;
            Vector2 position = rect.anchoredPosition;
            rect.anchorMin = new Vector2(rect.anchorMin.x, 0f);
            rect.anchorMax = new Vector2(rect.anchorMax.x, 0f);
            rect.anchoredPosition = new Vector2(position.x, position.y + frameHeight * K);
            return rect;
        }

        /// <summary>
        /// Đổi rect đã Place (neo mép trên) sang kéo giãn dọc: mép trên giữ khoảng cách tới đỉnh, mép dưới giữ khoảng cách tới đáy
        /// như trong khung Figma. Dùng cho vùng cuộn: màn dài hơn 9:16 thì vùng cuộn dài ra tới sát thanh điều hướng.
        /// </summary>
        public static RectTransform StretchToBottom(RectTransform rect, float frameHeight = 1672f)
        {
            if (!Mathf.Approximately(rect.anchorMin.y, 1f) || !Mathf.Approximately(rect.anchorMax.y, 1f)) return rect;
            float height = rect.rect.height;
            float top = rect.anchoredPosition.y + (1f - rect.pivot.y) * height;   // so với đỉnh khung (âm)
            float bottom = rect.anchoredPosition.y - rect.pivot.y * height;      // so với đỉnh khung (âm)
            float minX = rect.offsetMin.x, maxX = rect.offsetMax.x;
            rect.anchorMin = new Vector2(rect.anchorMin.x, 0f);
            rect.anchorMax = new Vector2(rect.anchorMax.x, 1f);
            rect.offsetMin = new Vector2(minX, bottom + frameHeight * K);
            rect.offsetMax = new Vector2(maxX, top);
            return rect;
        }

        /// <summary>
        /// Đổi bảng popup đã Place (neo góc trên-trái) sang neo giữa màn hình, giữ nguyên chỗ trong khung Figma 941 × 1672.
        /// Máy dài hơn 9:16 thì phần dư chia đều trên / dưới thay vì dồn hết xuống dưới (08/12/2026).
        /// </summary>
        public static RectTransform AnchorToCenter(RectTransform rect, float frameHeight = 1672f)
        {
            var topLeft = new Vector2(0f, 1f);
            if (rect.anchorMin != topLeft || rect.anchorMax != topLeft) return rect;
            var center = new Vector2(0.5f, 0.5f);
            Vector2 middle = rect.anchoredPosition + Vector2.Scale(center - rect.pivot, rect.sizeDelta);
            rect.anchorMin = rect.anchorMax = rect.pivot = center;
            rect.anchoredPosition = middle - new Vector2(941f * 0.5f * K, -frameHeight * 0.5f * K);
            return rect;
        }

        public static RectTransform Rect(Transform parent, string name) => GameplaySceneBuilder.CreateRect(parent, name);

        // ---------------- Thành phần cơ bản ----------------

        public static Image Img(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, bool preserve = true)
        {
            RectTransform rect = Place(Rect(parent, name), x, y, w, h);
            // Preserve Aspect căn ảnh theo pivot: pivot góc trên-trái làm ảnh lệch trái/lên khi tỉ lệ ảnh khác khung.
            // Figma (object-contain) căn giữa, nên đặt pivot giữa và dời vị trí tương ứng (khung không đổi).
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2((x + w * 0.5f) * K, -(y + h * 0.5f) * K);
            Image image = rect.gameObject.AddComponent<Image>();
            // Figma đặt nguyên ảnh (kể cả lề trong suốt) vào khung; dùng mảnh toàn ảnh để hình không bị phóng to, lệch.
            image.sprite = preserve ? UiArt.FullFrame(sprite) : sprite;
            image.preserveAspect = preserve;
            image.raycastTarget = false;
            image.enabled = sprite != null;
            return image;
        }

        /// <summary>Ảnh 9-slice (khung kéo giãn). multiplier = 2 cho ảnh xuất 2x.</summary>
        public static Image Sliced(Transform parent, string name, Sprite sprite, float x, float y, float w, float h, float multiplier = 2f)
        {
            RectTransform rect = Place(Rect(parent, name), x, y, w, h);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = multiplier;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, string name, string text, float fontSize, Color color, float x, float y, float w, float h,
            bool outline = false, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Text label = SceneBuilder.CreateText((RectTransform)parent, name, text, Mathf.RoundToInt(fontSize * K), FontStyle.Bold);
            Place(label.rectTransform, x, y, w, h);
            label.color = color;
            label.alignment = anchor;
            if (!outline) Object.DestroyImmediate(label.GetComponent<Outline>());
            return label;
        }

        /// <summary>Nút viên thuốc Figma (xanh / kem / đỏ) với nhãn chữ.</summary>
        public static Button PillButton(Transform parent, string name, string label, Pill style, float x, float y, float w = 540f, float h = 125f,
            float fontSize = 58f)
        {
            Image image = Sliced(parent, name, UiArt.Load(style == Pill.Cream ? UiArt.PillCream : style == Pill.Red ? UiArt.PillRed : UiArt.PillTeal),
                x, y, w, h);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text text = SceneBuilder.CreateText((RectTransform)image.transform, "Label", label, Mathf.RoundToInt(fontSize * K), FontStyle.Bold);
            SceneBuilder.Stretch(text.rectTransform);
            if (style == Pill.Cream)
            {
                text.color = DarkTeal;
                Object.DestroyImmediate(text.GetComponent<Outline>());
            }
            return button;
        }

        /// <summary>Nút chỉ có hình (Back, Settings, X).</summary>
        public static Button IconButton(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            Image image = Img(parent, name, sprite, x, y, w, h);
            image.raycastTarget = true;
            image.enabled = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        // ---------------- Thanh trên ----------------

        /// <summary>
        /// Thanh trên Figma "Home / Avatar and resources" (nhóm tại 43,45): avatar, ô Life, ô Gold, nút Settings.
        /// </summary>
        public static HeaderBarView CreateHeader(RectTransform canvas, MessagePopup popup, SettingsPopup settings)
        {
            RectTransform group = Place(Rect(canvas, "Header"), 43f, 45f, 855f, 138f);
            Img(group, "Avatar", GameDatabaseBuilder.FindSprite("AVT_Witch_Blonde_Framed"), 0f, 0f, 136f, 136f);

            (Text lifeCount, Text lifeStatus, Button addLife) = ResourcePanel(group, "Life", GameDatabaseBuilder.FindSprite("ICO_Heart"),
                182.36f, 248.32f, 141.62f);
            (_, Text gold, Button addGold) = ResourcePanel(group, "Gold", GameDatabaseBuilder.FindSprite("ICO_Coin"), 489.85f, 234.74f, 128.04f);
            Button settingsButton = IconButton(group, "SettingsButton", UiArt.Load(UiArt.SettingsButton), 758.92f, 12.99f, 104f, 104f);

            HeaderBarView header = group.gameObject.AddComponent<HeaderBarView>();
            var so = new SerializedObject(header);
            so.FindProperty("lifeCountText").objectReferenceValue = lifeCount;
            so.FindProperty("lifeStatusText").objectReferenceValue = lifeStatus;
            so.FindProperty("addLifeButton").objectReferenceValue = addLife;
            so.FindProperty("goldText").objectReferenceValue = gold;
            so.FindProperty("addGoldButton").objectReferenceValue = addGold;
            so.FindProperty("settingsButton").objectReferenceValue = settingsButton;
            so.FindProperty("settingsPopup").objectReferenceValue = settings;
            so.FindProperty("popup").objectReferenceValue = popup;
            so.ApplyModifiedPropertiesWithoutUndo();
            return header;
        }

        /// <summary>Ô tài nguyên Figma "Resource / Heart|Coin": thân, icon đè cạnh trái (số trên icon), chữ, nút "+".</summary>
        private static (Text iconText, Text valueText, Button plus) ResourcePanel(RectTransform group, string name, Sprite icon,
            float x, float width, float labelWidth)
        {
            RectTransform panel = Place(Rect(group, name + "Panel"), x, 25.22f, width, 84.39f);
            Sliced(panel, "Body", ProceduralSprite(ProceduralUiSprites.ResourceBody), 0f, 0f, width, 76.63f);
            Image art = Img(panel, "Icon", icon, -21.34f, -7.76f, 87.3f, 87.3f);
            Text iconText = Label(art.transform, "Count", "", 31f, Cream, 0f, 0f, 87.3f, 80f);
            Text value = Label(panel, "Value", "", 30f, Cream, 55.29f, 3.88f, labelWidth, 63.05f);
            Image plusImage = Img(panel, "Plus", ProceduralSprite(ProceduralUiSprites.GreenPlus), width - 44.62f, 40.74f, 41.71f, 41.71f, false);
            plusImage.raycastTarget = true;
            Button plus = plusImage.gameObject.AddComponent<Button>();
            plus.targetGraphic = plusImage;
            Label(plusImage.transform, "Label", "+", 34f, Color.white, 0f, -2f, 41.71f, 41.71f, true);
            // Vùng bấm 106 × 106 quanh nút "+" (Figma "Hit area / Add (44pt)").
            RectTransform hit = Place(Rect(plusImage.transform, "HitArea"), -32f, -32f, 106f, 106f);
            Image hitImage = hit.gameObject.AddComponent<Image>();
            hitImage.color = new Color(0f, 0f, 0f, 0f);
            return (iconText, value, plus);
        }

        // ---------------- Thanh điều hướng ----------------

        /// <summary>
        /// Thanh điều hướng Figma (y 1474): viền vàng, mặt xanh, 5 tab 171 × 181 cách 10. Tab chọn = khung vàng hình mái nhà.
        /// </summary>
        public static NavigationBarView CreateNav(RectTransform canvas, NavigationBarView.Destination selected, MessagePopup popup)
        {
            RectTransform bar = PlaceFromBottom(Rect(canvas, "Navigation"), 0f, 1474f, 941f, 198f);
            // Figma: viền vàng y 12 cao 186, mặt xanh y 20 kéo xuống quá đáy màn hình.
            Image background = Sliced(bar, "Background", ProceduralSprite(ProceduralUiSprites.NavBar), 0f, 12f, 941f, 240f);
            background.raycastTarget = true; // chặn bấm xuyên xuống dưới thanh

            // Thứ tự tab (người dùng đổi 01/12/2026): Shop, Inventory, Home, Workshop, Ranking — trùng thứ tự enum Destination.
            string[] labels = { "Shop", "Inventory", "Home", "Workshop", "Ranking" }; // tên GameObject (…Tab), không đổi
            string[] captions = { "Cửa hàng", "Túi đồ", "Trang chủ", "Xưởng", "Xếp hạng" }; // chữ hiển thị (người dùng 05/12/2026: UI tiếng Việt)
            string[] icons = { "ICO_Shop", null, "ICO_Home_House", "ICO_Workshop_Mortar", "ICO_Ranking_Trophy" };
            Sprite lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProceduralUiSprites.LockIcon);
            var buttons = new Button[5];
            Sprite card = ProceduralSprite(ProceduralUiSprites.NavCard);
            Sprite house = GameDatabaseBuilder.FindSprite("TAB_Home_Selected_Backplate");
            for (int i = 0; i < 5; i++)
            {
                RectTransform tab = Place(Rect(bar, labels[i] + "Tab"), 23f + i * 181f, 1f, 171f, 181f);
                Image cardImage = Sliced(tab, "Card", card, 0f, 31f, 171f, 134f);
                Image selectedImage = Img(tab, "Selected", house, -28f, -45f, 228f, 228f);
                Sprite iconSprite = icons[i] != null ? GameDatabaseBuilder.FindSprite(icons[i]) : UiArt.Load(UiArt.InventoryBag);
                bool isInventory = i == (int)NavigationBarView.Destination.Inventory;
                Img(tab, "Icon", iconSprite, isInventory ? 10.5f : 25.5f, isInventory ? 24.5f : 36f, isInventory ? 150f : 120f, isInventory ? 115f : 92f);
                Text label = Label(tab, "Label", captions[i], 26f, Cream, 2f, 122f, 167f, 39f);
                // Ổ khóa to giữa thẻ thay cho icon, chỉ hiện khi tab chưa mở (NavigationBarView bật/tắt; người dùng 01/12/2026).
                Image lockImage = Img(tab, "Lock", lockSprite, 52.5f, 43.5f, 66f, 77f);
                lockImage.raycastTarget = false;
                lockImage.gameObject.SetActive(false);
                // Hit area phủ cả tab.
                Image hit = tab.gameObject.AddComponent<Image>();
                hit.color = new Color(0f, 0f, 0f, 0f);
                Button button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = cardImage;
                buttons[i] = button;
                bool isSelected = (int)selected == i;
                cardImage.gameObject.SetActive(!isSelected);
                selectedImage.gameObject.SetActive(isSelected);
                if (isSelected)
                {
                    label.color = new Color(0.66f, 0.42f, 0.13f);
                    Object.DestroyImmediate(label.GetComponent<Outline>());
                    Transform icon = tab.Find("Icon");
                    // Tab chọn: icon nhô lên 17 px (Figma: top 36 → 19).
                    if (icon is RectTransform iconRect)
                        iconRect.anchoredPosition += new Vector2(0f, NavigationBarView.SelectedIconRaise * K);
                }
            }

            NavigationBarView nav = bar.gameObject.AddComponent<NavigationBarView>();
            var so = new SerializedObject(nav);
            so.FindProperty("shopButton").objectReferenceValue = buttons[0];
            so.FindProperty("inventoryButton").objectReferenceValue = buttons[1];
            so.FindProperty("homeButton").objectReferenceValue = buttons[2];
            so.FindProperty("workshopButton").objectReferenceValue = buttons[3];
            so.FindProperty("rankingButton").objectReferenceValue = buttons[4];
            so.FindProperty("popup").objectReferenceValue = popup;
            so.ApplyModifiedPropertiesWithoutUndo();
            return nav;
        }

        // ---------------- Nút tắt bên phải ----------------

        /// <summary>Nút tắt Figma (BTN_SideMenu_Backplate + icon + nhãn), ví dụ Login Reward, Daily Tasks, Recipes.</summary>
        public static Button Shortcut(RectTransform parent, string name, string label, Sprite icon, float x, float y,
            float iconX = 27f, float iconY = 0f, float iconW = 104f, float iconH = 104f, bool twoLines = false)
        {
            RectTransform root = Place(Rect(parent, name), x, y, 158.4f, 140.8f);
            Sprite plate = UiArt.Load(UiArt.SideMenuBackplate);
            // Ảnh xuất Figma 412 × 320 (2x), phần hình lệch trái trong ảnh: đặt để tâm hình trùng tâm nhãn (79.5) như Figma.
            Image back = plate != null ? Img(root, "Backplate", plate, -33f, -8f, 206f, 160f)
                : Img(root, "Backplate", GameDatabaseBuilder.FindSprite("BTN_SideMenu_Backplate"), -36f, -8f, 230f, 160f);
            back.raycastTarget = true;
            Img(root, "Icon", icon, iconX, iconY, iconW, iconH);
            // Figma: Baloo 2 Bold 26, leading 1 (dòng sát nhau), tâm (79.5, 108).
            Text text = Label(root, "Label", label, twoLines ? 21f : 23f, Cream, 11f, twoLines ? 82f : 90f, 137f, twoLines ? 52f : 40f);
            text.lineSpacing = twoLines ? 0.92f : 1f; // font mặc định cao hơn Baloo 2 nên dồn dòng để vừa khung nhãn
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            return button;
        }

        // ---------------- Tiện ích ----------------

        public static Sprite ProceduralSprite(string path) => UiArt.Load(path);

        /// <summary>Lớp phủ tối toàn màn hình (alpha 0..1).</summary>
        public static Image Overlay(RectTransform parent, string name, float alpha, Color? color = null)
        {
            RectTransform rect = Rect(parent, name);
            SceneBuilder.Stretch(rect);
            Image image = rect.gameObject.AddComponent<Image>();
            Color c = color ?? Color.black;
            c.a = alpha;
            image.color = c;
            return image;
        }
    }
}
