using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn nhận Potion toàn màn hình, 2 chế độ (người dùng 01/12/2026):
    /// - Potion pha lần đầu: Figma "17 / Potion Unlocked" — "NEW POTION", mô tả "A new potion is now available…".
    /// - Potion đã từng pha: Figma "Reward / Potion Brewed" — "POTION BREWED!", mô tả "Your potion is ready!".
    /// Hai màn cùng bố cục (vầng sáng, lọ Potion, tên, mô tả, nút "Claim"); màn Brewed dời cả khối lên 79 px Figma
    /// và tiêu đề nhỏ hơn (78 thay cho 100), vầng sáng giữ nguyên chỗ.
    /// </summary>
    public sealed class NewPotionPopup : MonoBehaviour
    {
        /// <summary>Màn Brewed cao hơn màn New Potion bấy nhiêu px Figma (Figma: lọ 501 so với 580).</summary>
        public const float BrewedRaiseFigma = 79f;

        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform aura;
        [SerializeField] private Image potionIcon;
        [SerializeField] private Text potionNameText;
        [SerializeField] private Text potionFallbackText;
        [SerializeField] private Button claimButton;

        [Header("Hai chế độ New / Brewed")]
        [SerializeField] private Text titleText;
        [SerializeField] private Text descriptionText;
        [Tooltip("Khối tiêu đề + lọ + tên + mô tả + nút; màn Brewed dời khối này lên.")]
        [SerializeField] private RectTransform body;
        [SerializeField] private int newTitleSize = 115;
        [SerializeField] private int brewedTitleSize = 90;

        private Action claimed;

        public bool IsOpen => UIAnim.IsOpen(root);

        /// <summary>Đang hiện màn "POTION BREWED!" (Potion đã từng pha).</summary>
        public bool IsBrewedMode { get; private set; }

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

        /// <summary>Hiện màn Potion mới (pha lần đầu); onClaimed gọi khi bấm "Claim".</summary>
        public void Show(PotionDefinition potion, Action onClaimed = null) => Present(potion, false, onClaimed);

        /// <summary>Hiện màn "POTION BREWED!" cho Potion đã từng pha; onClaimed gọi khi bấm "Claim".</summary>
        public void ShowBrewed(PotionDefinition potion, Action onClaimed = null) => Present(potion, true, onClaimed);

        private void Present(PotionDefinition potion, bool brewed, Action onClaimed)
        {
            if (root == null || potion == null) return;
            claimed = onClaimed;
            IsBrewedMode = brewed;
            if (titleText != null)
            {
                titleText.text = brewed ? "ĐÃ PHA XONG!" : "POTION MỚI";
                titleText.fontSize = brewed ? brewedTitleSize : newTitleSize;
            }
            if (descriptionText != null)
                descriptionText.text = brewed ? "Potion của bạn đã sẵn sàng!" : "Potion mới đã có\ntrong bộ sưu tập của bạn!";
            if (body != null)
                body.anchoredPosition = new Vector2(0f, brewed ? BrewedRaiseFigma * GameFeelConfig.FigmaScale : 0f);
            if (potionIcon != null)
            {
                // Ảnh nguyên khung để lọ nằm đúng giữa vầng sáng như Figma (người dùng 01/12/2026 báo lọ bị lệch).
                Sprite sprite = potion.fullIcon != null ? potion.fullIcon : potion.icon;
                potionIcon.sprite = sprite;
                potionIcon.enabled = sprite != null;
                potionIcon.preserveAspect = true;
            }
            if (potionFallbackText != null)
            {
                potionFallbackText.enabled = potion.icon == null;
                potionFallbackText.text = potion.displayName;
            }
            if (potionNameText != null) potionNameText.text = potion.displayName.ToUpperInvariant();
            if (!brewed) Sfx.Play(SoundId.Unlock); // pha lại Potion cũ: chỉ có tiếng pha xong (PotionComplete) của Workshop
            root.transform.SetAsLastSibling();
            UIAnim.ShowOrSwapPopup(root); // animation mở (ANIMATION_SPEC 1.3)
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
