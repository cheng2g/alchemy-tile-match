using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Ô hiển thị một vật phẩm (Herb, Potion hoặc ô pha chế): icon, số lượng "×N", tên dự phòng khi thiếu icon,
    /// lớp mờ khi không dùng được. Prefab: Assets/Prefabs/UI/ItemCell.prefab.
    /// </summary>
    public sealed class ItemCellView : MonoBehaviour
    {
        [Tooltip("Nền ô (đổi được, ví dụ ô pha chế trống/đã có Herb).")]
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private Text countText;
        [SerializeField] private Text labelText;
        [SerializeField] private Image dimmer;
        [SerializeField] private Button button;

        private Action clicked;

        /// <summary>Gán nội dung. count &lt; 0 thì ẩn số lượng. label hiện khi không có icon (hoặc dùng cho "+" / "?").</summary>
        public void Set(Sprite sprite, int count, string label, Action onClick, bool dimmed = false)
        {
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
                icon.preserveAspect = true;
            }
            if (countText != null)
            {
                countText.text = count >= 0 ? "×" + count : string.Empty;
                countText.enabled = count >= 0;
            }
            if (labelText != null)
            {
                labelText.text = sprite == null ? label ?? string.Empty : string.Empty;
                labelText.enabled = sprite == null && !string.IsNullOrEmpty(label);
            }
            if (dimmer != null) dimmer.enabled = dimmed;

            clicked = onClick;
            if (button != null)
            {
                // Ô không bấm được (ví dụ Herb trong Inventory, lưới phần thưởng) không bị Unity làm mờ.
                ColorBlock colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;
                button.onClick.RemoveListener(HandleClick);
                button.onClick.AddListener(HandleClick);
                button.interactable = onClick != null;
            }
        }

        /// <summary>Đổi hình nền ô (null = giữ nguyên).</summary>
        public void SetBackground(Sprite sprite)
        {
            if (background != null && sprite != null) background.sprite = sprite;
        }

        /// <summary>Ẩn/hiện nền ô (lưới Herb của popup Level Complete không có nền, người dùng 02/12/2026).</summary>
        public void SetBackgroundVisible(bool visible)
        {
            if (background != null) background.enabled = visible;
        }

        /// <summary>
        /// Nhãn số lượng dạng viên thuốc kem viền vàng ở góc dưới phải (Figma "Quantity / Badge" của popup Level Complete,
        /// người dùng 03/12/2026: số lượng bị chìm). Tạo lúc chạy, co giãn theo ô. Chỉ ô gọi hàm này mới đổi;
        /// Inventory và các nơi dùng chung prefab giữ kiểu cũ.
        /// </summary>
        public void ShowCountBadge(Sprite badgeSprite, Color textColor)
        {
            if (countText == null || badgeSprite == null) return;
            if (countBadge == null)
            {
                var go = new GameObject("CountBadge", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(countText.transform.parent, false);
                go.transform.SetSiblingIndex(countText.transform.GetSiblingIndex()); // nằm ngay dưới chữ
                countBadge = go.GetComponent<Image>();
                countBadge.raycastTarget = false;
                countBadge.type = Image.Type.Sliced;
                countBadge.pixelsPerUnitMultiplier = 2f; // bo góc vừa nhãn nhỏ

                // Toạ độ Figma trong ô 137,6 × 156,7: nhãn x55–135, y111–155 (tính từ trên).
                RectTransform badgeRect = countBadge.rectTransform;
                badgeRect.anchorMin = new Vector2(0.40f, 0.01f);
                badgeRect.anchorMax = new Vector2(0.985f, 0.29f);
                badgeRect.offsetMin = badgeRect.offsetMax = Vector2.zero;

                RectTransform textRect = countText.rectTransform;
                textRect.anchorMin = badgeRect.anchorMin;
                textRect.anchorMax = badgeRect.anchorMax;
                textRect.offsetMin = textRect.offsetMax = Vector2.zero;
                countText.alignment = TextAnchor.MiddleCenter;
                countText.resizeTextForBestFit = true;
                countText.resizeTextMinSize = 12;
                countText.resizeTextMaxSize = countText.fontSize;
                Outline outline = countText.GetComponent<Outline>();
                if (outline != null) outline.enabled = false;
            }
            countBadge.sprite = badgeSprite;
            countBadge.enabled = countText.enabled;
            countText.color = textColor;
        }

        private Image countBadge;

        public const string NewTagLabel = "MỚI";
        // Figma "Tag MỚI (C)": chữ 38 trong ô cao 156,7, đỏ viền trắng, nghiêng 12°, ở góc trên phải ô.
        private const float NewTagFontRatio = 38f / 156.7f;
        private const float NewTagOutlineRatio = 0.075f; // so với cỡ chữ
        private const int NewTagMinFont = 36; // ô bị thu nhỏ (nhiều Herb) chữ vẫn phải đọc được
        private const float NewTagTilt = -12f;
        private static readonly Vector2 NewTagAnchor = new Vector2(0.83f, 0.86f);
        private static readonly Color NewTagColor = new Color(0.91f, 0.22f, 0.188f);
        private Text newTag;

        /// <summary>
        /// Chữ "MỚI" (không nền) đánh dấu Herb vừa mở khóa ở popup thắng. Tạo lúc chạy; cỡ chữ theo chiều cao ô.
        /// Ô được tái sử dụng nên phải gọi cả khi isNew = false để ẩn chữ cũ.
        /// </summary>
        public void SetNewTag(bool isNew, float cellHeight)
        {
            if (!isNew || countText == null)
            {
                if (newTag != null) newTag.gameObject.SetActive(false);
                return;
            }
            if (newTag == null)
            {
                var go = new GameObject("NewTag", typeof(RectTransform), typeof(Text));
                go.transform.SetParent(transform, false);
                newTag = go.GetComponent<Text>();
                newTag.font = countText.font;
                newTag.fontStyle = countText.fontStyle;
                newTag.text = NewTagLabel;
                newTag.color = NewTagColor;
                newTag.alignment = TextAnchor.MiddleCenter;
                newTag.horizontalOverflow = HorizontalWrapMode.Overflow;
                newTag.verticalOverflow = VerticalWrapMode.Overflow;
                newTag.raycastTarget = false;
                // Hai lớp viền (chéo + ngang dọc) để viền trắng liền quanh nét chữ.
                go.AddComponent<Outline>().effectColor = Color.white;
                go.AddComponent<Outline>().effectColor = Color.white;
                RectTransform rect = newTag.rectTransform;
                rect.anchorMin = rect.anchorMax = NewTagAnchor;
                rect.localEulerAngles = new Vector3(0f, 0f, NewTagTilt);
            }
            newTag.gameObject.SetActive(true);
            newTag.transform.SetAsLastSibling();
            newTag.fontSize = Mathf.Max(NewTagMinFont, Mathf.RoundToInt(cellHeight * NewTagFontRatio));
            newTag.rectTransform.sizeDelta = new Vector2(newTag.fontSize * 2.4f, newTag.fontSize * 1.4f);
            float d = newTag.fontSize * NewTagOutlineRatio;
            Outline[] outlines = newTag.GetComponents<Outline>();
            outlines[0].effectDistance = new Vector2(d, d);
            outlines[1].effectDistance = new Vector2(d * 0.6f, 0f);
        }

        /// <summary>Phóng to/thu nhỏ riêng icon quanh tâm của nó (không đổi kích thước ô, không ảnh hưởng bố cục lưới).</summary>
        public void SetIconScale(float scale)
        {
            if (icon != null) icon.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>Phần chênh giữa kích thước ô và khung icon (lề icon trong ô), để tính cỡ icon khi ô đổi kích thước.</summary>
        public Vector2 IconInset => icon != null ? icon.rectTransform.offsetMin - icon.rectTransform.offsetMax : Vector2.zero;

        /// <summary>Gỡ sự kiện khi bị hủy.</summary>
        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => clicked?.Invoke();
    }
}
