using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Một nút Booster trong thanh Booster của Gameplay (theo Figma "03 / Gameplay"): icon, số lượt ở góc,
    /// xám có ổ khóa và không bấm được khi chưa mở khóa, mờ khi không dùng được.
    /// </summary>
    public sealed class BoosterButtonView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text countText;
        [Tooltip("Huy hiệu đỏ chứa số lượt; ẩn khi Booster chưa mở khóa.")]
        [SerializeField] private GameObject badge;
        [SerializeField] private Text lockText;
        [Tooltip("Ổ khóa ở góc phải trên khi Booster chưa mở khóa (thay chữ \"Lv N\").")]
        [SerializeField] private GameObject lockIcon;
        [Tooltip("Nền nút, nhuộm xám khi khóa.")]
        [SerializeField] private Image background;

        [Tooltip("Vật liệu khử màu (shader AlchemyTileMatch/UI Grayscale) cho nền và icon khi khóa.")]
        [SerializeField] private Material grayscaleMaterial;
        [SerializeField] private Image dimmer;
        [SerializeField] private Button button;

        private Action clicked;

        /// <summary>Gán Booster và hành động khi bấm (gọi một lần khi vào scene).</summary>
        public void Bind(BoosterDefinition booster, Action onClick)
        {
            clicked = onClick;
            if (icon != null)
            {
                icon.sprite = booster?.icon;
                icon.enabled = booster?.icon != null;
                icon.preserveAspect = true;
            }
            if (nameText != null)
            {
                nameText.text = booster?.icon == null ? booster?.displayName : string.Empty;
                nameText.enabled = booster?.icon == null;
            }
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
                button.onClick.AddListener(HandleClick);
            }
        }

        /// <summary>
        /// Cập nhật trạng thái. Booster chưa mở khóa thì không bấm được (người dùng 08/12/2026);
        /// đã mở mà hết lượt vẫn bấm được để hiện popup mua; usable = false chỉ làm mờ.
        /// </summary>
        public void Refresh(bool unlocked, int unlockLevel, int count, bool usable)
        {
            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.disabledColor = Color.white; // nút khóa đã xám bằng vật liệu, không để Unity làm mờ thêm
                button.colors = colors;
                button.interactable = unlocked;
            }
            if (badge != null) badge.SetActive(unlocked);
            if (countText != null) countText.text = unlocked ? count.ToString() : string.Empty;
            if (lockText != null)
            {
                lockText.text = string.Empty; // khóa được báo bằng ổ khóa, không còn chữ "Lv N"
                lockText.enabled = false;
            }
            if (lockIcon != null) lockIcon.SetActive(!unlocked);
            // Khóa: nền và icon chuyển xám bằng vật liệu khử màu (như Figma), mở khóa: vật liệu mặc định.
            Material locked = unlocked ? null : grayscaleMaterial;
            if (background != null) background.material = locked;
            if (icon != null) icon.material = locked;
            // Khóa: nền/icon xám thay cho lớp tối; lớp tối chỉ dùng khi đã mở nhưng hết lượt hoặc không dùng được.
            if (dimmer != null) dimmer.enabled = unlocked && (count <= 0 || !usable);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => clicked?.Invoke();
    }
}
