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
                button.onClick.RemoveListener(HandleClick);
                button.onClick.AddListener(HandleClick);
                button.interactable = onClick != null;
            }
        }

        /// <summary>Gỡ sự kiện khi bị hủy.</summary>
        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => clicked?.Invoke();
    }
}
