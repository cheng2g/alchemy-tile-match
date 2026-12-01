using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Popup bán Potion: chọn số lượng bằng nút − / + / Tối đa, hiện tổng Gold, bấm Bán để xác nhận
    /// (xác nhận 30/11/2026: người chơi chọn số lượng muốn bán).
    /// </summary>
    public sealed class SellPotionPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image potionIcon;
        [SerializeField] private Text titleText;
        [SerializeField] private Text quantityText;
        [SerializeField] private Text totalText;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;
        [SerializeField] private Button maxButton;
        [SerializeField] private Button sellButton;
        [SerializeField] private Button cancelButton;

        private PotionDefinition potion;
        private int owned;
        private int quantity;
        private Func<string, int, int> sell;

        public bool IsOpen => UIAnim.IsOpen(root);
        public int Quantity => quantity;

        private void Awake()
        {
            minusButton?.onClick.AddListener(() => SetQuantity(quantity - 1));
            plusButton?.onClick.AddListener(() => SetQuantity(quantity + 1));
            maxButton?.onClick.AddListener(() => SetQuantity(owned));
            sellButton?.onClick.AddListener(Confirm);
            cancelButton?.onClick.AddListener(Hide);
            Hide();
        }

        private void OnDestroy()
        {
            minusButton?.onClick.RemoveAllListeners();
            plusButton?.onClick.RemoveAllListeners();
            maxButton?.onClick.RemoveAllListeners();
            sellButton?.onClick.RemoveAllListeners();
            cancelButton?.onClick.RemoveAllListeners();
        }

        /// <summary>Mở popup cho một Potion. onSell(potionId, quantity) trả về Gold nhận được hoặc -1 nếu lỗi.</summary>
        public void Show(PotionDefinition potionToSell, int ownedCount, Func<string, int, int> onSell)
        {
            if (root == null || potionToSell == null || ownedCount <= 0) return;
            potion = potionToSell;
            owned = ownedCount;
            sell = onSell;
            if (potionIcon != null)
            {
                potionIcon.sprite = potion.icon;
                potionIcon.enabled = potion.icon != null;
                potionIcon.preserveAspect = true;
            }
            if (titleText != null) titleText.text = $"Bán {potion.displayName}\n(đang có {owned}, giá {potion.sellPrice} Gold/chai)";
            SetQuantity(1);
            root.transform.SetAsLastSibling();
            UIAnim.ShowPopup(root); // animation mở (ANIMATION_SPEC 1.3)
        }

        public void Hide()
        {
            UIAnim.HidePopup(root);
        }

        /// <summary>Đặt số lượng trong khoảng 1..số đang có và cập nhật tổng Gold.</summary>
        public void SetQuantity(int value)
        {
            quantity = Mathf.Clamp(value, 1, Mathf.Max(1, owned));
            if (quantityText != null) quantityText.text = quantity.ToString();
            if (totalText != null && potion != null) totalText.text = $"Nhận: {(long)potion.sellPrice * quantity} Gold";
            if (minusButton != null) minusButton.interactable = quantity > 1;
            if (plusButton != null) plusButton.interactable = quantity < owned;
        }

        /// <summary>Bán đúng số lượng đã chọn rồi đóng popup. Nút Bán bị khóa ngay để tránh bấm 2 lần.</summary>
        public void Confirm()
        {
            if (potion == null || sell == null || !IsOpen) return;
            if (sellButton != null) sellButton.interactable = false;
            int gold = sell(potion.id, quantity);
            if (sellButton != null) sellButton.interactable = true;
            if (gold >= 0) Hide();
        }
    }
}
