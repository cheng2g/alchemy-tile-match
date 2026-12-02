using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Một ô Booster trong Store (theo Figma "08 / Shop", mục Boosters): icon, tên, "×3", số đang có, nút giá.</summary>
    public sealed class StoreBoosterCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text nameText;
        [SerializeField] private Text amountText;
        [SerializeField] private Text ownedText;
        [SerializeField] private Button buyButton;
        [SerializeField] private Text buyLabel;

        private Action clicked;

        /// <summary>Gán Booster và hành động khi bấm nút mua.</summary>
        public void Bind(BoosterDefinition booster, Action onBuy)
        {
            clicked = onBuy;
            if (icon != null)
            {
                icon.sprite = booster.icon;
                icon.enabled = booster.icon != null;
                icon.preserveAspect = true;
            }
            if (nameText != null) nameText.text = booster.displayName;
            if (amountText != null) amountText.text = "×" + booster.amountPerPurchase;
            if (buyButton != null)
            {
                buyButton.onClick.RemoveListener(HandleClick);
                buyButton.onClick.AddListener(HandleClick);
            }
        }

        /// <summary>Cập nhật số đang có và nút mua (chưa mở khóa thì hiện Level mở khóa, không mua được).</summary>
        public void Refresh(BoosterDefinition booster, bool unlocked, int owned)
        {
            if (ownedText != null) ownedText.text = unlocked ? $"Đang có: {owned}" : string.Empty;
            // Nút đã có icon đồng xu nên chỉ ghi số, không thêm chữ "Gold" (người dùng 01/12/2026; tránh xuống dòng).
            if (buyLabel != null) buyLabel.text = unlocked ? booster.price.ToString() : $"Level {booster.unlockLevel}";
            if (buyButton != null) buyButton.interactable = unlocked;
        }

        private void OnDestroy()
        {
            if (buyButton != null) buyButton.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => clicked?.Invoke();
    }
}
