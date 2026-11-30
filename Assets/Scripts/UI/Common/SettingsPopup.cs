using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Popup Settings (Figma "Settings / Home"): bật/tắt Âm thanh, Nhạc, Rung (lưu vào save, áp dụng ngay);
    /// Ngôn ngữ, Support, About hiện thông báo "Sắp có" (xác nhận 30/11/2026: đủ nút như Figma).
    /// </summary>
    public sealed class SettingsPopup : MonoBehaviour
    {
        private static readonly Color OnColor = new Color(0.12f, 0.55f, 0.5f);
        private static readonly Color OffColor = new Color(0.45f, 0.45f, 0.45f);

        [SerializeField] private GameObject root;
        [SerializeField] private Button soundButton;
        [SerializeField] private Text soundLabel;
        [SerializeField] private Button musicButton;
        [SerializeField] private Text musicLabel;
        [SerializeField] private Button vibrationButton;
        [SerializeField] private Text vibrationLabel;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button supportButton;
        [SerializeField] private Button aboutButton;
        [SerializeField] private Button closeButton;
        [Tooltip("Popup thông báo dùng cho \"Sắp có\".")]
        [SerializeField] private MessagePopup messagePopup;

        private Action closed;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            soundButton?.onClick.AddListener(() => Toggle(p => p.SetSfxEnabled(!p.SfxEnabled)));
            musicButton?.onClick.AddListener(() => Toggle(p => p.SetMusicEnabled(!p.MusicEnabled)));
            vibrationButton?.onClick.AddListener(() =>
            {
                Toggle(p => p.SetVibrationEnabled(!p.VibrationEnabled));
                if (GameServices.Progress != null && GameServices.Progress.VibrationEnabled) Sfx.Vibrate();
            });
            languageButton?.onClick.AddListener(() => ComingSoon("Ngôn ngữ", "Bản chạy thử chỉ có một ngôn ngữ."));
            supportButton?.onClick.AddListener(() => ComingSoon("Support", "Mục hỗ trợ sẽ có ở bản sau."));
            aboutButton?.onClick.AddListener(() => ComingSoon("About", "Alchemy Tile Match\nBản chạy thử (03/12/2026)."));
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
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (root == null || !root.activeSelf) return;
            root.SetActive(false);
            Action callback = closed;
            closed = null;
            callback?.Invoke();
        }

        /// <summary>Hiện trạng thái Bật/Tắt của 3 nút.</summary>
        private void Refresh()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;
            SetState(soundButton, soundLabel, "Âm thanh", progress.SfxEnabled);
            SetState(musicButton, musicLabel, "Nhạc", progress.MusicEnabled);
            SetState(vibrationButton, vibrationLabel, "Rung", progress.VibrationEnabled);
        }

        private void Toggle(Action<PlayerProgress> change)
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;
            change(progress); // PlayerProgress lưu save; AudioManager áp dụng ngay qua sự kiện Changed
            Refresh();
        }

        private void ComingSoon(string title, string body)
        {
            if (messagePopup == null) return;
            messagePopup.Show(title, body + "\n(Sắp có)", ("Đã hiểu", messagePopup.Hide));
        }

        private static void SetState(Button button, Text label, string name, bool on)
        {
            if (label != null) label.text = $"{name}\n{(on ? "Bật" : "Tắt")}";
            if (button != null && button.targetGraphic != null) button.targetGraphic.color = on ? OnColor : OffColor;
        }
    }
}
