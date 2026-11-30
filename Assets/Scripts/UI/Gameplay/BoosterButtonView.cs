using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Một nút Booster trong thanh Booster của Gameplay (theo Figma "03 / Gameplay"): icon, số lượt ở góc,
    /// chữ "Lv N" khi chưa mở khóa, mờ khi không dùng được.
    /// </summary>
    public sealed class BoosterButtonView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text countText;
        [Tooltip("Huy hiệu đỏ chứa số lượt; ẩn khi Booster chưa mở khóa.")]
        [SerializeField] private GameObject badge;
        [SerializeField] private Text lockText;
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
        /// Cập nhật trạng thái. Nút vẫn bấm được khi hết lượt hoặc chưa mở khóa để hiện thông báo lý do;
        /// usable = false chỉ làm mờ.
        /// </summary>
        public void Refresh(bool unlocked, int unlockLevel, int count, bool usable)
        {
            if (badge != null) badge.SetActive(unlocked);
            if (countText != null) countText.text = unlocked ? count.ToString() : string.Empty;
            if (lockText != null)
            {
                lockText.text = unlocked ? string.Empty : "Lv " + unlockLevel;
                lockText.enabled = !unlocked;
            }
            if (dimmer != null) dimmer.enabled = !unlocked || count <= 0 || !usable;
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => clicked?.Invoke();
    }
}
