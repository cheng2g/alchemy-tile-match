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

            public ButtonSpec(string label, Action action, ButtonStyle style = ButtonStyle.Teal)
            {
                Label = label;
                Action = action;
                Style = style;
            }
        }

        /// <summary>Một ô trong lưới vật phẩm.</summary>
        public readonly struct Item
        {
            public readonly Sprite Icon;
            public readonly int Count;
            public readonly string Name;

            public Item(Sprite icon, int count, string name)
            {
                Icon = icon;
                Count = count;
                Name = name;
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

        [Header("Kiểu nút")]
        [SerializeField] private Sprite tealButtonSprite;
        [SerializeField] private Sprite creamButtonSprite;
        [SerializeField] private Sprite dangerButtonSprite;

        private static readonly Color LightLabel = new Color(1f, 0.97f, 0.85f);
        private static readonly Color DarkLabel = new Color(0.1f, 0.32f, 0.29f);

        private readonly List<ItemCellView> itemCells = new List<ItemCellView>();
        private Vector2 bodyDefaultPosition;
        private Vector2 bodyDefaultSize;
        private Vector2[] buttonDefaultPositions = Array.Empty<Vector2>();
        private bool initialized;
        private Action closeAction;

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
            IReadOnlyList<ButtonSpec> buttonSpecs, Action onClose)
        {
            if (root == null) return;
            Initialize();

            SetImage(iconImage, icon);
            SetImage(decorationImage, decoration);
            if (titleText != null) titleText.text = title;
            bool hasItems = items != null && items.Count > 0 && itemGrid != null;
            int count = buttonSpecs?.Count ?? 0;
            if (bodyText != null)
            {
                bodyText.text = body;
                bodyText.rectTransform.anchoredPosition = hasItems
                    ? new Vector2(bodyDefaultPosition.x, bodyYWithItems)
                    : bodyDefaultPosition;
                bodyText.rectTransform.sizeDelta = bodyDefaultSize;
                // Không có lưới vật phẩm: vùng chữ giãn xuống sát nút trên cùng để chữ dài không bị nút đè.
                if (!hasItems && count > 0)
                {
                    float buttonTop = SlotPosition(count, 0).y;
                    float height = bodyDefaultPosition.y - (buttonTop + bodyGapAboveButtons);
                    if (height > bodyDefaultSize.y) bodyText.rectTransform.sizeDelta = new Vector2(bodyDefaultSize.x, height);
                }
            }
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
                ((RectTransform)button.transform).anchoredPosition =
                    SlotPosition(count, i) + new Vector2(0f, hasItems ? -buttonsDropWithItems : 0f);

                ButtonSpec spec = buttonSpecs[i];
                ApplyStyle(i, spec.Style);
                if (i < buttonLabels.Length && buttonLabels[i] != null) buttonLabels[i].text = spec.Label;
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

        private static void SetImage(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.preserveAspect = true;
        }

        /// <summary>Hiện lưới vật phẩm; không có thì ẩn lưới.</summary>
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
                if (used) itemCells[i].Set(items[i].Icon, items[i].Count, items[i].Name, null);
            }
        }

        private void OnDestroy()
        {
            closeButton?.onClick.RemoveAllListeners();
            foreach (Button button in buttons)
                if (button != null) button.onClick.RemoveAllListeners();
        }
    }
}
