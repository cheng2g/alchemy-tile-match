using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Popup Settings theo Figma "Settings / Home": 3 nút biểu tượng Âm thanh / Nhạc / Rung (bật sáng, tắt mờ; lưu và áp dụng ngay),
    /// nút Hỗ trợ và Giới thiệu (popup nội dung theo Figma "Settings / Support", "Settings / About"),
    /// dòng liên kết Ngôn ngữ · Điều khoản · Quyền riêng tư (Sắp có), nút đóng X.
    /// </summary>
    public sealed class SettingsPopup : MonoBehaviour
    {
        private static readonly Color OnTint = Color.white;
        private static readonly Color OffTint = new Color(0.55f, 0.55f, 0.55f, 1f);

        [SerializeField] private GameObject root;
        [SerializeField] private Button soundButton;
        [SerializeField] private Image soundIcon;
        [SerializeField] private Text soundLabel;
        [SerializeField] private Button musicButton;
        [SerializeField] private Image musicIcon;
        [SerializeField] private Text musicLabel;
        [SerializeField] private Button vibrationButton;
        [SerializeField] private Image vibrationIcon;
        [SerializeField] private Text vibrationLabel;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button supportButton;
        [SerializeField] private Button aboutButton;
        [SerializeField] private Button closeButton;
        [Tooltip("Popup thông báo dùng cho Hỗ trợ, Giới thiệu, \"Sắp có\".")]
        [SerializeField] private MessagePopup messagePopup;

        private Action closed;

        public bool IsOpen => UIAnim.IsOpen(root);

        private void Awake()
        {
            soundButton?.onClick.AddListener(() => Toggle(p => p.SetSfxEnabled(!p.SfxEnabled)));
            musicButton?.onClick.AddListener(() => Toggle(p => p.SetMusicEnabled(!p.MusicEnabled)));
            vibrationButton?.onClick.AddListener(() =>
            {
                Toggle(p => p.SetVibrationEnabled(!p.VibrationEnabled));
                if (GameServices.Progress != null && GameServices.Progress.VibrationEnabled) Sfx.Vibrate();
            });
            languageButton?.onClick.AddListener(() => Info("Ngôn ngữ", "Bản chạy thử dùng Tiếng Việt.\nĐổi ngôn ngữ, điều khoản và quyền riêng tư: (Sắp có)"));
            supportButton?.onClick.AddListener(() => Info("Hỗ trợ",
                "Làm sao để có Herb?\nGhép 3 Tile giống nhau rồi hoàn thành Level.\n\n" +
                "Làm sao để pha Potion?\nChọn 2–3 nguyên liệu ở Workshop rồi bấm Brew.\n\n" +
                "Làm sao để có thêm Life?\nChờ Life tự hồi, hoặc hồi đầy bằng Gold."));
            aboutButton?.onClick.AddListener(() => Info("Giới thiệu",
                "Alchemy Tile Match\n\nGhép. Thu thập. Pha chế.\nMột cuộc phiêu lưu giải đố giả kim ấm áp.\n\n" +
                "Ghép ba Tile giống nhau, thu thập thảo mộc\nvà pha những lọ thuốc phép của riêng bạn."));
            closeButton?.onClick.AddListener(Hide);
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy()
        {
            foreach (Button button in new[] { soundButton, musicButton, vibrationButton, languageButton, supportButton, aboutButton, closeButton })
                button?.onClick.RemoveAllListeners();
        }

        /// <summary>Mở popup; onClosed gọi khi đóng (ví dụ Gameplay tiếp tục Level).</summary>
        public void Show(Action onClosed = null)
        {
            if (root == null) return;
            closed = onClosed;
            Refresh();
            root.transform.SetAsLastSibling();
            UIAnim.ShowPopup(root); // animation mở (ANIMATION_SPEC 1.3)
        }

        public void Hide()
        {
            if (!UIAnim.IsOpen(root)) return;
            UIAnim.HidePopup(root);
            Action callback = closed;
            closed = null;
            callback?.Invoke();
        }

        private void Refresh()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;
            SetState(soundButton, soundIcon, soundLabel, "Âm thanh", progress.SfxEnabled);
            SetState(musicButton, musicIcon, musicLabel, "Nhạc", progress.MusicEnabled);
            SetState(vibrationButton, vibrationIcon, vibrationLabel, "Rung", progress.VibrationEnabled);
        }

        private void Toggle(Action<PlayerProgress> change)
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;
            change(progress); // PlayerProgress lưu save; AudioManager áp dụng ngay qua sự kiện Changed
            Refresh();
        }

        /// <summary>Hiện popup nội dung đè lên Settings; đóng thì quay lại Settings.</summary>
        private void Info(string title, string body)
        {
            if (messagePopup == null) return;
            messagePopup.Present(title, body, null, null, null,
                new[] { new MessagePopup.ButtonSpec("Đã hiểu", messagePopup.Hide) }, messagePopup.Hide);
        }

        private static void SetState(Button button, Image icon, Text label, string name, bool on)
        {
            if (label != null) label.text = name; // trạng thái tắt chỉ thể hiện bằng nút tối, không thêm chữ
            if (icon != null) icon.color = on ? OnTint : new Color(1f, 1f, 1f, 0.35f);
            if (button != null && button.targetGraphic != null) button.targetGraphic.color = on ? OnTint : OffTint;
        }
    }
}
