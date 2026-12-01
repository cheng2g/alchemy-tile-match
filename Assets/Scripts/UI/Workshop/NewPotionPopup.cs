using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn "Potion mới" toàn màn hình theo Figma "17 / Potion Unlocked": tiêu đề lớn, vầng sáng xoay, lọ Potion,
    /// tên Potion, mô tả, nút "Nhận".
    /// </summary>
    public sealed class NewPotionPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform aura;
        [SerializeField] private Image potionIcon;
        [SerializeField] private Text potionNameText;
        [SerializeField] private Text potionFallbackText;
        [SerializeField] private Button claimButton;

        private Action claimed;

        public bool IsOpen => UIAnim.IsOpen(root);

        private void Awake()
        {
            claimButton?.onClick.AddListener(Claim);
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy() => claimButton?.onClick.RemoveListener(Claim);

        private void Update()
        {
            if (IsOpen && aura != null) aura.Rotate(0f, 0f, -20f * Time.unscaledDeltaTime);
        }

        /// <summary>Hiện Potion mới; onClaimed gọi khi bấm "Nhận".</summary>
        public void Show(PotionDefinition potion, Action onClaimed = null)
        {
            if (root == null || potion == null) return;
            claimed = onClaimed;
            if (potionIcon != null)
            {
                potionIcon.sprite = potion.icon;
                potionIcon.enabled = potion.icon != null;
                potionIcon.preserveAspect = true;
            }
            if (potionFallbackText != null)
            {
                potionFallbackText.enabled = potion.icon == null;
                potionFallbackText.text = potion.displayName;
            }
            if (potionNameText != null) potionNameText.text = potion.displayName.ToUpperInvariant();
            Sfx.Play(SoundId.Unlock);
            root.transform.SetAsLastSibling();
            UIAnim.ShowPopup(root); // animation mở (ANIMATION_SPEC 1.3)
        }

        private void Claim()
        {
            Sfx.Play(SoundId.ButtonClick);
            UIAnim.HidePopup(root);
            Action callback = claimed;
            claimed = null;
            callback?.Invoke();
        }
    }
}
