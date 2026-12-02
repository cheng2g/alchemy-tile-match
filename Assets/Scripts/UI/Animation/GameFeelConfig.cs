using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Mọi thông số animation (docs/ANIMATION_SPEC.md mục 1, style "Tiết chế") ở một chỗ để chỉnh trong Inspector.
    /// Asset: Assets/Resources/GameFeelConfig.asset (tạo bởi Tools > Alchemy Tile Match, xem GameFeelConfigAsset).
    /// Kích thước/khoảng cách tính theo pixel Figma (khung 941 × 1672), nhân FigmaScale khi dùng trên Canvas 1080 × 1920.
    /// </summary>
    [CreateAssetMenu(fileName = "GameFeelConfig", menuName = "Alchemy Tile Match/Game Feel Config")]
    public sealed class GameFeelConfig : ScriptableObject
    {
        public const string ResourcePath = "GameFeelConfig";

        /// <summary>Hệ số đổi pixel Figma (941) sang Canvas Unity (1080).</summary>
        public const float FigmaScale = 1080f / 941f;

        [Header("1.1 Tile bay vào Tray")]
        [Tooltip("Thời gian Tile bay từ Board (hoặc Reserve) vào Tray. Trục X ease-out, trục Y ease-in, không nảy.")]
        [Min(0f)] public float tileFlyDuration = 0.40f;
        [Tooltip("Thời gian Tile dồn chỗ trong Tray, về Board (Undo), vào/ra Reserve.")]
        [Min(0f)] public float tileShiftDuration = 0.18f;

        [Header("1.2 Tia lửa tại ô vừa trống")]
        [Min(0)] public int sparkCount = 5;
        [Tooltip("Số hạt tạo sẵn khi vào màn chơi (không tạo thêm lúc chơi).")]
        [Min(1)] public int sparkPoolSize = 15;
        [Tooltip("Đường kính hạt nhỏ nhất / lớn nhất (px Figma).")]
        [Min(0f)] public float sparkSizeMin = 10f;
        [Min(0f)] public float sparkSizeMax = 18f;
        [Tooltip("Rải ngang ± bao nhiêu px Figma quanh giữa ô.")]
        [Min(0f)] public float sparkSpread = 52f;
        [Tooltip("Quãng rơi nhỏ nhất / lớn nhất (px Figma).")]
        [Min(0f)] public float sparkFallMin = 70f;
        [Min(0f)] public float sparkFallMax = 120f;
        [Tooltip("Thời gian rơi và mờ dần (ease-in).")]
        [Min(0.01f)] public float sparkDuration = 0.5f;
        public Color sparkColorA = new Color(1f, 0x9E / 255f, 0x26 / 255f); // #FF9E26 cam
        public Color sparkColorB = new Color(1f, 0xDB / 255f, 0x59 / 255f); // #FFDB59 vàng

        [Header("1.5 Tile bên dưới sáng dần (P3)")]
        [Tooltip("Tile vừa hết bị che: lớp tối mờ dần về 0 trong thời gian này (ease-out).")]
        [Min(0f)] public float tileRevealDuration = 0.25f;

        [Header("1.6 Chuyển tab thanh điều hướng")]
        [Tooltip("Tab cũ: nhà vàng → ô xanh; tab mới: ô xanh → nhà vàng (mái nâng lên dần), icon hạ/nhô theo (ease-out).")]
        [Min(0f)] public float navMorphDuration = 0.28f;
        [Tooltip("Phần đầu của chuyển động (0–1) dùng để đổi màu xanh ↔ vàng; phần còn lại chỉ nâng/hạ mái.")]
        [Range(0.05f, 1f)] public float navColorBlendEnd = 0.45f;

        [Header("1.3 Popup (mọi popup)")]
        [Tooltip("Nền tối: alpha 0 → alpha gốc (ease-out).")]
        [Min(0f)] public float popupOverlayInDuration = 0.40f;
        [Tooltip("Bảng: độ mờ 0 → 1.")]
        [Min(0f)] public float popupPanelFadeInDuration = 0.06f;
        [Tooltip("Bảng phóng từ scale này...")]
        public float popupScaleFrom = 0.85f;
        [Tooltip("...lên scale này (ease-out)...")]
        public float popupScaleOvershoot = 1.05f;
        [Min(0f)] public float popupScaleUpDuration = 0.13f;
        [Tooltip("...rồi về 1.00 trong thời gian này (ease-in-out).")]
        [Min(0f)] public float popupSettleDuration = 0.15f;
        [Tooltip("Đóng: bảng thu về scale này và mờ dần (ease-in).")]
        public float popupScaleClose = 0.92f;
        [Min(0f)] public float popupPanelOutDuration = 0.15f;
        [Tooltip("Đóng: nền tối mờ về 0.")]
        [Min(0f)] public float popupOverlayOutDuration = 0.25f;
        [Tooltip("Popup chuyển sang popup khác (ví dụ Hết chỗ → Bạn chắc chứ?): nền tối giữ nguyên, nội dung mới hiện dần (P3).")]
        [Min(0f)] public float popupSwapDuration = 0.15f;

        [Header("1.4 Nhấn nút (mọi Button)")]
        [Tooltip("Nhấn xuống: scale 1.00 → giá trị này (ease-out), giữ nguyên khi còn đang nhấn.")]
        public float buttonPressScale = 0.94f;
        [Min(0f)] public float buttonPressDuration = 0.08f;
        [Tooltip("Nhả: nảy lên scale này (ease-out)...")]
        public float buttonReleaseScale = 1.04f;
        [Min(0f)] public float buttonReleaseDuration = 0.12f;
        [Tooltip("...rồi về 1.00 trong thời gian này (ease-in-out).")]
        [Min(0f)] public float buttonSettleDuration = 0.12f;

        private static GameFeelConfig current;
        private static bool warnedMissing;

        /// <summary>Config đang dùng: asset trong Resources; thiếu asset thì dùng giá trị mặc định và báo một lần.</summary>
        public static GameFeelConfig Current
        {
            get
            {
                if (current != null) return current;
                current = Resources.Load<GameFeelConfig>(ResourcePath);
                if (current == null)
                {
                    if (!warnedMissing)
                    {
                        warnedMissing = true;
                        Debug.LogWarning("[GameFeel] Chưa có Assets/Resources/GameFeelConfig.asset, dùng thông số mặc định. " +
                                         "Chạy Tools > Alchemy Tile Match > Rebuild Gameplay Scene để tạo.");
                    }
                    current = CreateInstance<GameFeelConfig>();
                }
                return current;
            }
        }

        private void OnValidate()
        {
            if (sparkSizeMax < sparkSizeMin) sparkSizeMax = sparkSizeMin;
            if (sparkFallMax < sparkFallMin) sparkFallMax = sparkFallMin;
        }
    }
}
