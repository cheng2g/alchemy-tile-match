using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn "Booster Unlocked!" (Figma "Popup / Booster unlocked / Undo…Extra Slot", màn 09–13): nền tối 85% phủ Gameplay,
    /// chữ "BOOSTER UNLOCKED!", vầng sáng tím + khung vàng chứa icon Booster, tên Booster, một dòng mô tả và nút "Show me!".
    /// Bố cục do builder dựng sẵn; component này chỉ đổi nội dung theo Booster và báo khi bấm nút.
    /// </summary>
    public sealed class BoosterUnlockPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Image iconImage;
        [SerializeField] private Text nameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Button showMeButton;

        private Action showMe;

        public bool IsOpen => UIAnim.IsOpen(root);

        private void Awake()
        {
            showMeButton?.onClick.AddListener(HandleShowMe);
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy() => showMeButton?.onClick.RemoveListener(HandleShowMe);

        /// <summary>
        /// Hiện màn mở khóa cho booster; onShowMe chạy khi bấm "Show me!". Đang mở sẵn (nhiều Booster mở cùng lúc)
        /// thì chuyển nội dung bằng crossfade thay vì đóng/mở lại.
        /// </summary>
        public void Show(BoosterDefinition booster, Action onShowMe)
        {
            if (root == null || booster == null)
            {
                onShowMe?.Invoke();
                return;
            }
            showMe = onShowMe;
            if (iconImage != null)
            {
                iconImage.sprite = booster.icon;
                iconImage.enabled = booster.icon != null;
            }
            if (nameText != null) nameText.text = booster.displayName.ToUpperInvariant();
            if (descriptionText != null)
                descriptionText.text = string.IsNullOrEmpty(booster.unlockText) ? booster.description : booster.unlockText;
            root.transform.SetAsLastSibling();
            UIAnim.ShowOrSwapPopup(root);
        }

        /// <summary>Đóng màn có animation.</summary>
        public void Hide() => UIAnim.HidePopup(root);

        private void HandleShowMe()
        {
            Sfx.Play(SoundId.ButtonClick);
            Action action = showMe;
            showMe = null;
            if (action != null) action();
            else Hide();
        }
    }
}
