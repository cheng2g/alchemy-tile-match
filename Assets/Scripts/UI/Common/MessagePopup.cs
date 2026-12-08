using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Popup dùng chung theo khung Figma (PNL_Standard): hình trang trí trên đỉnh, tiêu đề, nút đóng X, icon,
    /// nhãn + lưới vật phẩm (Level Complete), nội dung, tối đa 3 nút kiểu Xanh / Kem / Đỏ, lớp phủ tối phía sau.
    /// </summary>
    public sealed class MessagePopup : MonoBehaviour
    {
        /// <summary>Kiểu nút theo Figma: xanh (chính), kem (phụ, ví dụ "Chờ"), đỏ (rời đi, bỏ cuộc).</summary>
        public enum ButtonStyle { Teal, Cream, Red }

        /// <summary>Một nút của popup.</summary>
        public readonly struct ButtonSpec
        {
            public readonly string Label;
            public readonly Action Action;
            public readonly ButtonStyle Style;
            /// <summary>Icon nhỏ đứng sau chữ trên nút (ví dụ đồng xu ở "Mua · 60"); null = chỉ có chữ.</summary>
            public readonly Sprite LabelIcon;

            public ButtonSpec(string label, Action action, ButtonStyle style = ButtonStyle.Teal, Sprite labelIcon = null)
            {
                Label = label;
                Action = action;
                Style = style;
                LabelIcon = labelIcon;
            }
        }

        /// <summary>Một ô trong lưới vật phẩm.</summary>
        public readonly struct Item
        {
            public readonly Sprite Icon;
            public readonly int Count;
            public readonly string Name;
            /// <summary>Herb vừa mở khóa: hiện chữ "MỚI" ở góc trên phải ô.</summary>
            public readonly bool IsNew;

            public Item(Sprite icon, int count, string name, bool isNew = false)
            {
                Icon = icon;
                Count = count;
                Name = name;
                IsNew = isNew;
            }
        }

        [SerializeField] private GameObject root;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image decorationImage;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] buttons = new Button[3];
        [SerializeField] private Text[] buttonLabels = new Text[3];

        [Header("Lưới vật phẩm (tùy chọn)")]
        [SerializeField] private RectTransform itemGrid;
        [SerializeField] private GameObject itemCaption;
        [SerializeField] private ItemCellView itemCellPrefab;
        [SerializeField] private float bodyYWithItems = -640f;
        /// <summary>Khi có lưới vật phẩm, dời các nút xuống thêm bấy nhiêu (đơn vị Canvas) để không đè lên lưới.</summary>
        [SerializeField] private float buttonsDropWithItems;
        /// <summary>Khoảng hở giữa đáy vùng nội dung và nút trên cùng (đơn vị Canvas).</summary>
        [SerializeField] private float bodyGapAboveButtons = 20f;

        [Header("Bố cục thưởng Gold (popup thắng, Figma \"Win / Level Complete — Gold reward\")")]
        /// <summary>Nhóm "Phần thưởng": nhãn, hàng xu, đường kẻ. Chỉ hiện ở popup thắng (ShowLevelReward).</summary>
        [SerializeField] private GameObject rewardGroup;
        [SerializeField] private Image rewardCoinIcon;
        [SerializeField] private Text rewardAmountText;
        /// <summary>Vị trí/kích thước ở chế độ thắng (đơn vị Canvas, gốc trên-trái của khung).</summary>
        [SerializeField] private Vector2 rewardCaptionPosition;
        [SerializeField] private Vector2 rewardGridPosition;
        [SerializeField] private Vector2 rewardGridSize;
        [SerializeField] private Vector2 rewardCellSize;
        [SerializeField] private Vector2 rewardCellSpacing;
        [SerializeField] private Vector2 rewardButtonPosition;
        [SerializeField] private Vector2 rewardBodyPosition;

        [Header("Kiểu nút")]
        [SerializeField] private Sprite tealButtonSprite;
        [SerializeField] private Sprite creamButtonSprite;
        [SerializeField] private Sprite dangerButtonSprite;

        private static readonly Color LightLabel = new Color(1f, 0.97f, 0.85f);
        private static readonly Color DarkLabel = new Color(0.1f, 0.32f, 0.29f);

        private readonly List<ItemCellView> itemCells = new List<ItemCellView>();
        private Vector2 captionDefaultPosition;
        private Vector2 gridDefaultPosition;
        private Vector2 gridDefaultSize;
        private Vector2 gridDefaultCell;
        private Vector2 gridDefaultSpacing;
        private int gridDefaultColumns = 3;
        private Vector2 bodyDefaultPosition;
        private Vector2 bodyDefaultSize;
        private Vector2 iconDefaultPosition;
        private Vector2 iconDefaultSize;
        private Vector2[] buttonDefaultPositions = Array.Empty<Vector2>();
        private bool initialized;
        private Action closeAction;
        /// <summary>Lưới thưởng đang thu nhỏ hơn cỡ gốc (nhiều Herb): icon được phóng to bù (IconScaleFor).</summary>
        private bool rewardGridShrunk;

        public bool IsOpen => UIAnim.IsOpen(root);

        private void Awake()
        {
            closeButton?.onClick.AddListener(() =>
            {
                Sfx.Play(SoundId.ButtonClick);
                Action action = closeAction;
                if (action != null) action();
                else Hide();
            });
        }

        /// <summary>Hiện popup với tiêu đề, nội dung và danh sách nút xanh (nhãn, hành động).</summary>
        public void Show(string title, string body, params (string label, Action action)[] actions) =>
            Present(title, body, null, null, null, ToSpecs(actions, -1), null);

        /// <summary>Hiện popup kèm icon (ví dụ Potion mới, Herb bị thiếu).</summary>
        public void ShowWithIcon(string title, string body, Sprite icon, params (string label, Action action)[] actions) =>
            Present(title, body, icon, null, null, ToSpecs(actions, -1), null);

        /// <summary>Popup xác nhận 2 nút: nút 1 xanh, nút 2 đỏ. Nút X = hành động của nút 1.</summary>
        public void ShowConfirm(string title, string body, Sprite icon, (string label, Action action) safe, (string label, Action action) danger) =>
            Present(title, body, icon, null, null,
                new[] { new ButtonSpec(safe.label, safe.action), new ButtonSpec(danger.label, danger.action, ButtonStyle.Red) },
                safe.action);

        /// <summary>
        /// Hiện popup đầy đủ: decoration = hình trên đỉnh (null = ẩn), items = lưới vật phẩm (null = ẩn),
        /// onClose = hành động nút X (null = ẩn nút X).
        /// </summary>
        public void Present(string title, string body, Sprite icon, Sprite decoration, IReadOnlyList<Item> items,
            IReadOnlyList<ButtonSpec> buttonSpecs, Action onClose) =>
            PresentCore(title, body, icon, decoration, items, buttonSpecs, onClose, -1);

        /// <summary>
        /// Popup cảnh báo có hình lớn (mất Life: "Bạn chắc chứ?", "Rời Level?"; người dùng 03/12/2026): hình phóng to và căn giữa
        /// khoảng trống giữa tiêu đề và chữ, chữ nằm ngay trên nút trên cùng.
        /// </summary>
        public void PresentWarning(string title, string body, Sprite icon, IReadOnlyList<ButtonSpec> buttonSpecs, Action onClose) =>
            PresentCore(title, body, icon, null, null, buttonSpecs, onClose, -1, warningLayout: true);

        /// <summary>
        /// Popup thắng: nhãn "Phần thưởng" + hàng xu "+gold" (gold &lt;= 0 thì ẩn hàng xu), đường kẻ,
        /// nhãn "Đã thu thập" + lưới Herb thu nhỏ, một nút. Chỉ popup này dùng bố cục thưởng; các popup khác giữ nguyên.
        /// </summary>
        public void ShowLevelReward(string title, int gold, string bodyWhenNoItems, IReadOnlyList<Item> items, ButtonSpec button) =>
            PresentCore(title, bodyWhenNoItems, null, null, items, new[] { button }, null, Mathf.Max(0, gold));

        private void PresentCore(string title, string body, Sprite icon, Sprite decoration, IReadOnlyList<Item> items,
            IReadOnlyList<ButtonSpec> buttonSpecs, Action onClose, int rewardGold, bool warningLayout = false)
        {
            if (root == null) return;
            Initialize();
            bool rewardMode = rewardGold >= 0;
            ApplyLayoutMode(rewardMode, rewardGold, items?.Count ?? 0);

            SetImage(iconImage, icon);
            SetImage(decorationImage, decoration);
            if (titleText != null) titleText.text = title;
            bool hasItems = items != null && items.Count > 0 && itemGrid != null;
            int count = buttonSpecs?.Count ?? 0;
            if (bodyText != null)
            {
                bodyText.text = body;
                bodyText.rectTransform.anchoredPosition = rewardMode
                    ? rewardBodyPosition
                    : hasItems ? new Vector2(bodyDefaultPosition.x, bodyYWithItems) : bodyDefaultPosition;
                bodyText.rectTransform.sizeDelta = bodyDefaultSize;
                // Không có lưới vật phẩm: vùng chữ giãn xuống sát nút trên cùng để chữ dài không bị nút đè.
                if (!hasItems && count > 0)
                {
                    float buttonTop = SlotPosition(count, 0).y;
                    float height = bodyDefaultPosition.y - (buttonTop + bodyGapAboveButtons);
                    if (height > bodyDefaultSize.y) bodyText.rectTransform.sizeDelta = new Vector2(bodyDefaultSize.x, height);
                }
                ApplyTextOnlyLayout(!hasItems && !rewardMode && icon == null && count > 0, count);
            }
            // Mọi popup có hình (không lưới vật phẩm) dùng chung bố cục căn giữa: hình lớn giữa vùng trống, chữ sát trên nút
            // (người dùng 03/12/2026: hình popup bị lệch lên trên, để trống khoảng lớn).
            ApplyWarningLayout((warningLayout || (!hasItems && !rewardMode)) && icon != null && count > 0, count);
            ShowItems(items);
            if (itemCaption != null) itemCaption.SetActive(items != null);

            closeAction = onClose;
            if (closeButton != null) closeButton.gameObject.SetActive(onClose != null);

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;
                button.onClick.RemoveAllListeners();
                bool used = i < count;
                button.gameObject.SetActive(used);
                if (!used) continue;
                ((RectTransform)button.transform).anchoredPosition = rewardMode
                    ? rewardButtonPosition
                    : SlotPosition(count, i) + new Vector2(0f, hasItems ? -buttonsDropWithItems : 0f);

                ButtonSpec spec = buttonSpecs[i];
                ApplyStyle(i, spec.Style);
                if (i < buttonLabels.Length && buttonLabels[i] != null) buttonLabels[i].text = spec.Label;
                ApplyLabelIcon(i, spec.LabelIcon);
                Action action = spec.Action;
                button.onClick.AddListener(() =>
                {
                    Sfx.Play(SoundId.ButtonClick);
                    action?.Invoke();
                });
            }
            root.transform.SetAsLastSibling();
            UIAnim.ShowOrSwapPopup(root); // animation mở; đang mở sẵn thì crossfade sang nội dung mới (ANIMATION_SPEC 1.3)
        }

        // Bố cục cảnh báo (đơn vị Figma trong khung 800 × 1100): vùng hình bắt đầu dưới tiêu đề, chữ cao 110 cách nút 15.
        private const float WarningIconAreaTopFigma = 245f;
        private const float WarningIconMaxHeightFigma = 330f;
        private const float WarningIconAspect = 1.2f;
        private const float WarningBodyHeightFigma = 110f;
        private const float WarningBodyGapFigma = 15f;
        private const float WarningIconPaddingFigma = 15f;
        private const float PanelCenterXFigma = 400f;

        // Popup chỉ có chữ (Hỗ trợ, Giới thiệu...): vùng chữ chiếm cả chỗ dành cho hình, chữ to tối đa 40 (Figma)
        // để lấp kín bảng (người dùng 05/12/2026: chữ nhỏ, chừa khoảng trống thừa).
        private const float TextOnlyBodyTopFigma = 300f; // dưới đáy dải tiêu đề
        private const float TextOnlyWidenFigma = 10f;     // nới mỗi bên: vùng chữ rộng 670 thay vì 650, còn cách viền kem
        private const float TextOnlyMaxFontFigma = 40f; // to hơn nữa thì câu dài bị gãy dòng
        private int bodyDefaultMaxFont = -1;

        private void ApplyTextOnlyLayout(bool enabled, int buttonCount)
        {
            if (bodyText == null) return;
            if (bodyDefaultMaxFont < 0) bodyDefaultMaxFont = bodyText.resizeTextMaxSize;
            if (!enabled)
            {
                bodyText.resizeTextMaxSize = bodyDefaultMaxFont;
                return;
            }
            float s = FigmaScale;
            float top = -TextOnlyBodyTopFigma * s;
            float bottom = SlotPosition(buttonCount, 0).y + bodyGapAboveButtons;
            float widen = TextOnlyWidenFigma * s;
            bodyText.rectTransform.anchoredPosition = new Vector2(bodyDefaultPosition.x - widen, top);
            bodyText.rectTransform.sizeDelta = new Vector2(bodyDefaultSize.x + 2f * widen, Mathf.Max(bodyDefaultSize.y, top - bottom));
            bodyText.resizeTextMaxSize = Mathf.Max(bodyDefaultMaxFont, Mathf.RoundToInt(TextOnlyMaxFontFigma * s));
        }

        /// <summary>Bật: hình lớn căn giữa vùng trống, chữ sát trên nút. Tắt: trả hình và chữ về vị trí mặc định.</summary>
        private void ApplyWarningLayout(bool enabled, int buttonCount)
        {
            RectTransform iconRect = iconImage != null ? iconImage.rectTransform : null;
            if (!enabled)
            {
                if (iconRect != null)
                {
                    iconRect.anchoredPosition = iconDefaultPosition;
                    iconRect.sizeDelta = iconDefaultSize;
                }
                return;
            }
            float s = FigmaScale;
            float buttonTop = SlotPosition(buttonCount, 0).y; // đỉnh nút trên cùng (âm, tính từ đỉnh khung)
            // Chữ dài (nhiều dòng) thì vùng chữ cao theo chữ, hình tự nhỏ lại cho vừa.
            float bodyHeight = WarningBodyHeightFigma * s;
            if (bodyText != null)
            {
                bodyText.rectTransform.sizeDelta = new Vector2(bodyDefaultSize.x, bodyHeight);
                bodyHeight = Mathf.Max(bodyHeight, bodyText.preferredHeight);
            }
            float bodyTop = buttonTop + WarningBodyGapFigma * s + bodyHeight;
            if (bodyText != null)
            {
                bodyText.rectTransform.anchoredPosition = new Vector2(bodyDefaultPosition.x, bodyTop);
                bodyText.rectTransform.sizeDelta = new Vector2(bodyDefaultSize.x, bodyHeight);
            }
            if (iconRect == null) return;
            float areaTop = -WarningIconAreaTopFigma * s;
            float available = areaTop - bodyTop;
            float height = Mathf.Max(iconDefaultSize.y, Mathf.Min(WarningIconMaxHeightFigma * s, available - 2f * WarningIconPaddingFigma * s));
            iconRect.sizeDelta = new Vector2(height * WarningIconAspect, height);
            iconRect.anchoredPosition = new Vector2(PanelCenterXFigma * s, (areaTop + bodyTop) * 0.5f); // pivot giữa
        }

        /// <summary>Độ dời xuống (đơn vị Figma 941) của khối thưởng khi chỉ có 1 hàng Herb.</summary>
        private const float RewardBlockDropFigma = 36f;
        private const float FigmaScale = 1080f / 941f;

        /// <summary>
        /// Bật/tắt bố cục thưởng Gold: dời nhãn "Đã thu thập" và lưới Herb sang vị trí Figma mới, đổi cỡ ô, hiện nhóm "Phần thưởng".
        /// Tắt thì trả mọi thứ về giá trị mặc định đã lưu ở Initialize để popup khác không bị ảnh hưởng.
        /// </summary>
        private void ApplyLayoutMode(bool rewardMode, int gold, int itemCount)
        {
            if (rewardGroup != null) rewardGroup.SetActive(rewardMode);
            // Chỉ 1 hàng Herb (tối đa 3 ô) thì cả khối nội dung dời xuống để cân giữa vùng kem (khoảng trên và dưới đều nhau);
            // 2 hàng đã lấp gần kín vùng nên giữ nguyên.
            float shiftY = rewardMode && itemCount > 0 && itemCount <= 3 ? -RewardBlockDropFigma * FigmaScale : 0f;
            if (rewardGroup != null) ((RectTransform)rewardGroup.transform).anchoredPosition = new Vector2(0f, shiftY);
            if (rewardMode)
            {
                if (rewardAmountText != null) rewardAmountText.text = "+" + gold;
                // Không có Gold thì ẩn hàng xu (giữ nhãn và đường kẻ).
                if (rewardCoinIcon != null) rewardCoinIcon.transform.parent.gameObject.SetActive(gold > 0);
            }
            if (itemCaption != null)
                ((RectTransform)itemCaption.transform).anchoredPosition = rewardMode ? rewardCaptionPosition + new Vector2(0f, shiftY) : captionDefaultPosition;
            if (itemGrid == null) return;
            RectTransform gridRect = itemGrid;
            gridRect.anchoredPosition = rewardMode ? rewardGridPosition + new Vector2(0f, shiftY) : gridDefaultPosition;
            gridRect.sizeDelta = rewardMode ? rewardGridSize : gridDefaultSize;
            GridLayoutGroup layout = itemGrid.GetComponent<GridLayoutGroup>();
            if (layout == null) return;
            layout.cellSize = rewardMode ? rewardCellSize : gridDefaultCell;
            layout.spacing = rewardMode ? rewardCellSpacing : gridDefaultSpacing;
            layout.constraintCount = gridDefaultColumns;
            rewardGridShrunk = false;
            if (rewardMode && itemCount > 0) FitRewardGrid(layout, itemCount);
            // Thưởng Gold: Herb căn giữa theo chiều dọc trong vùng giữa nhãn "Đã thu thập" và nút (ít Herb không bị lệch lên trên).
            layout.childAlignment = rewardMode ? TextAnchor.MiddleCenter : TextAnchor.UpperCenter;
        }

        /// <summary>
        /// Nhiều Herb (người dùng 03/12/2026: 10 Herb bị tràn đè lên nhau): chọn số cột 3–5 (ưu tiên 2 hàng), rồi thu nhỏ ô
        /// và khoảng cách theo cùng tỉ lệ để cả lưới nằm trong vùng thưởng (không phóng to quá cỡ gốc).
        /// </summary>
        private void FitRewardGrid(GridLayoutGroup layout, int itemCount)
        {
            Vector2 area = rewardGridSize;
            Vector2 cell = rewardCellSize;
            Vector2 gap = rewardCellSpacing;
            // Tối đa 6 Herb: giữ 3 cột như cũ. Nhiều hơn: ưu tiên 2 hàng (người dùng 03/12/2026: 10 Herb để 2 hàng),
            // tối đa 5 cột; quá 10 Herb thì 5 cột và thêm hàng.
            int columns = itemCount <= 6 ? gridDefaultColumns : Mathf.Clamp(Mathf.CeilToInt(itemCount / 2f), 3, 5);
            int rows = Mathf.CeilToInt(itemCount / (float)columns);
            float width = columns * cell.x + (columns - 1) * gap.x;
            float height = rows * cell.y + (rows - 1) * gap.y;
            float scale = Mathf.Min(1f, area.x / width, area.y / height);
            layout.constraintCount = columns;
            layout.cellSize = cell * scale;
            layout.spacing = gap * scale;
            rewardGridShrunk = scale < 0.999f;
        }

        /// <summary>Ẩn popup.</summary>
        public void Hide()
        {
            UIAnim.HidePopup(root); // animation đóng
        }

        /// <summary>
        /// Vị trí nút thứ index khi có count nút: các nút xếp từ đáy bảng lên (người dùng 01/12/2026), nút cuối luôn ở ô dưới cùng.
        /// Ô đặt sẵn trong scene: Button_1..3 từ trên xuống, Button_3 sát đáy bảng.
        /// </summary>
        private Vector2 SlotPosition(int count, int index)
        {
            int slots = buttonDefaultPositions.Length;
            int slot = Mathf.Clamp(slots - Mathf.Min(count, slots) + index, 0, slots - 1);
            return buttonDefaultPositions[slot];
        }

        private static ButtonSpec[] ToSpecs((string label, Action action)[] actions, int dangerIndex)
        {
            if (actions == null) return Array.Empty<ButtonSpec>();
            var specs = new ButtonSpec[actions.Length];
            for (int i = 0; i < actions.Length; i++)
                specs[i] = new ButtonSpec(actions[i].label, actions[i].action, i == dangerIndex ? ButtonStyle.Red : ButtonStyle.Teal);
            return specs;
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (bodyText != null)
            {
                bodyDefaultPosition = bodyText.rectTransform.anchoredPosition;
                bodyDefaultSize = bodyText.rectTransform.sizeDelta;
            }
            if (itemCaption != null) captionDefaultPosition = ((RectTransform)itemCaption.transform).anchoredPosition;
            if (iconImage != null)
            {
                iconDefaultPosition = iconImage.rectTransform.anchoredPosition;
                iconDefaultSize = iconImage.rectTransform.sizeDelta;
            }
            if (itemGrid != null)
            {
                gridDefaultPosition = itemGrid.anchoredPosition;
                gridDefaultSize = itemGrid.sizeDelta;
                GridLayoutGroup layout = itemGrid.GetComponent<GridLayoutGroup>();
                if (layout != null)
                {
                    gridDefaultCell = layout.cellSize;
                    gridDefaultSpacing = layout.spacing;
                    gridDefaultColumns = layout.constraintCount;
                }
            }
            buttonDefaultPositions = new Vector2[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i] != null) buttonDefaultPositions[i] = ((RectTransform)buttons[i].transform).anchoredPosition;
        }

        private void ApplyStyle(int index, ButtonStyle style)
        {
            if (buttons[index].targetGraphic is Image image)
            {
                Sprite sprite = style == ButtonStyle.Cream ? creamButtonSprite : style == ButtonStyle.Red ? dangerButtonSprite : tealButtonSprite;
                if (sprite != null) image.sprite = sprite;
            }
            if (index < buttonLabels.Length && buttonLabels[index] != null)
            {
                Text label = buttonLabels[index];
                label.color = style == ButtonStyle.Cream ? DarkLabel : LightLabel;
                Outline outline = label.GetComponent<Outline>();
                if (outline != null) outline.enabled = style != ButtonStyle.Cream;
            }
        }

        /// <summary>Icon sau chữ của nút: tạo lúc cần (không cần dựng lại scene), chữ + icon căn giữa cùng nhau.</summary>
        private const float LabelIconSizeRatio = 1.05f; // so với cỡ chữ
        private const float LabelIconGapRatio = 0.2f;
        private Image[] labelIcons;
        private Vector2[] labelDefaultPositions;
        private bool[] labelPositionSaved;

        private void ApplyLabelIcon(int index, Sprite sprite)
        {
            if (index >= buttonLabels.Length || buttonLabels[index] == null) return;
            Text label = buttonLabels[index];
            if (labelIcons == null || labelIcons.Length != buttonLabels.Length)
            {
                labelIcons = new Image[buttonLabels.Length];
                labelDefaultPositions = new Vector2[buttonLabels.Length];
                labelPositionSaved = new bool[buttonLabels.Length];
            }
            if (!labelPositionSaved[index])
            {
                labelDefaultPositions[index] = label.rectTransform.anchoredPosition;
                labelPositionSaved[index] = true;
            }
            label.rectTransform.anchoredPosition = labelDefaultPositions[index];

            Image icon = labelIcons[index];
            if (sprite == null)
            {
                if (icon != null) icon.gameObject.SetActive(false);
                return;
            }
            if (icon == null)
            {
                var go = new GameObject("LabelIcon", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(label.transform.parent, false);
                icon = go.GetComponent<Image>();
                icon.raycastTarget = false;
                icon.preserveAspect = true;
                labelIcons[index] = icon;
            }
            icon.gameObject.SetActive(true);
            icon.sprite = sprite;

            float size = label.fontSize * LabelIconSizeRatio;
            float gap = label.fontSize * LabelIconGapRatio;
            float textWidth = label.preferredWidth;
            float total = textWidth + gap + size;
            Vector2 center = labelDefaultPositions[index];
            // Chữ căn giữa: dời chữ sang trái nửa phần icon, icon đặt ngay sau chữ.
            label.rectTransform.anchoredPosition = center - new Vector2((gap + size) * 0.5f, 0f);
            RectTransform rect = icon.rectTransform;
            rect.anchorMin = rect.anchorMax = label.rectTransform.anchorMin == label.rectTransform.anchorMax
                ? label.rectTransform.anchorMin : new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(center.x + total * 0.5f - size * 0.5f, center.y);
            rect.SetAsLastSibling();
        }

        private static void SetImage(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.preserveAspect = true;
        }

        /// <summary>Hiện lưới vật phẩm; không có thì ẩn lưới.</summary>
        /// <summary>Chữ số lượng trên nhãn (Figma #0F4F40).</summary>
        private static readonly Color QuantityTextColor = new Color(0.059f, 0.31f, 0.251f);

        /// <summary>Ảnh nhãn kem viền vàng lấy từ nhãn "Đã thu thập" đã có trong scene.</summary>
        private Sprite CaptionBadgeSprite =>
            itemCaption != null && itemCaption.TryGetComponent(out Image image) ? image.sprite : null;

        private void ShowItems(IReadOnlyList<Item> items)
        {
            if (itemGrid == null) return;
            int count = items?.Count ?? 0;
            itemGrid.gameObject.SetActive(count > 0);
            if (count == 0 || itemCellPrefab == null) return;
            while (itemCells.Count < count)
            {
                ItemCellView cell = Instantiate(itemCellPrefab, itemGrid);
                ButtonPressFeedback.AttachAll(cell.gameObject);
                itemCells.Add(cell);
            }
            for (int i = 0; i < itemCells.Count; i++)
            {
                bool used = i < count;
                itemCells[i].gameObject.SetActive(used);
                if (!used) continue;
                itemCells[i].Set(items[i].Icon, items[i].Count, items[i].Name, null);
                itemCells[i].SetBackgroundVisible(false); // Herb hiện trơn, không có ô nền xanh (người dùng 02/12/2026)
                // Số lượng trên nhãn kem viền vàng, chữ xanh đậm như Figma (dùng lại ảnh nhãn "Đã thu thập", không cần dựng lại scene).
                itemCells[i].ShowCountBadge(CaptionBadgeSprite, QuantityTextColor);
                itemCells[i].SetIconScale(IconScaleFor(itemCells[i]));
                itemCells[i].SetNewTag(items[i].IsNew, CellHeight);
            }
        }

        /// <summary>Chiều cao ô hiện tại của lưới (lưới thưởng nhiều Herb bị thu nhỏ).</summary>
        private float CellHeight => itemGrid.TryGetComponent(out GridLayoutGroup layout) ? layout.cellSize.y : 0f;

        /// <summary>Phóng icon Herb khi lưới thưởng đã bị thu nhỏ (người dùng 03/12/2026: 7+ Herb trông quá bé, to lên 1,5 lần).</summary>
        private const float ShrunkGridIconBoost = 1.5f;
        /// <summary>Phần bước lưới tối đa icon được chiếm sau khi phóng, để các Herb cạnh nhau không chạm nhau.</summary>
        private const float IconMaxPitchFill = 0.95f;

        /// <summary>
        /// Lưới thưởng bị thu nhỏ (nhiều Herb) thì icon to lên 1,5 lần trong ô, nhưng không vượt 95% khoảng cách giữa hai ô;
        /// lưới cỡ gốc (≤ 6 Herb) và các lưới khác giữ nguyên.
        /// </summary>
        private float IconScaleFor(ItemCellView cell)
        {
            if (!rewardGridShrunk || itemGrid == null) return 1f;
            GridLayoutGroup layout = itemGrid.GetComponent<GridLayoutGroup>();
            if (layout == null) return 1f;
            Vector2 iconBox = layout.cellSize - cell.IconInset;
            float iconSize = Mathf.Min(iconBox.x, iconBox.y); // icon Herb vuông, giữ tỉ lệ
            if (iconSize <= 0f) return 1f;
            Vector2 pitch = layout.cellSize + layout.spacing;
            float cap = IconMaxPitchFill * Mathf.Min(pitch.x, pitch.y) / iconSize;
            return Mathf.Max(1f, Mathf.Min(ShrunkGridIconBoost, cap));
        }

        private void OnDestroy()
        {
            closeButton?.onClick.RemoveAllListeners();
            foreach (Button button in buttons)
                if (button != null) button.onClick.RemoveAllListeners();
        }
    }
}
