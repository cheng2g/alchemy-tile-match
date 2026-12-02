using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn MainMenu (theo Figma "01 / Home"): nút Play chơi Level tiếp theo (mở khóa tuần tự, Level đã qua không chơi lại),
    /// thanh điều hướng dưới: Shop, Workshop, Home, Inventory. Ranking và Life chưa làm trong bản này.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Text levelText;
        [SerializeField] private Text messageText;
        [SerializeField] private Button playButton;
        [SerializeField] private Text playLabel;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button workshopButton;
        [SerializeField] private Text workshopLabel;
        [SerializeField] private Button inventoryButton;

        [Header("Life (chỉ hiển thị ở MainMenu)")]
        [SerializeField] private Text lifeText;
        [Tooltip("Số Life nằm trên icon trái tim (Figma); lifeText khi đó chỉ hiện FULL hoặc đồng hồ.")]
        [SerializeField] private Text lifeCountText;
        [SerializeField] private Button refillLifeButton;
        [SerializeField] private MessagePopup popup;
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsPopup settingsPopup;

        private LifeService lives;

        private PlayerProgress subscribed;

        private void Start()
        {
            GameServices.EnsureInitialized();
            playButton?.onClick.AddListener(Play);
            shopButton?.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.Store));
            workshopButton?.onClick.AddListener(OpenWorkshop);
            inventoryButton?.onClick.AddListener(() => WorkshopNavigation.Open(WorkshopTab.Inventory));
            if (GameServices.Database != null && GameServices.Progress != null)
                lives = new LifeService(GameServices.Database, GameServices.Progress);
            refillLifeButton?.onClick.AddListener(() => LifePopups.ShowRefillOffer(popup, lives, RefreshLife));
            popup?.Hide();
            settingsButton?.onClick.AddListener(() => settingsPopup?.Show());
            InvokeRepeating(nameof(RefreshLife), 0f, 1f);
            subscribed = GameServices.Progress;
            if (subscribed != null) subscribed.Changed += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.Changed -= Refresh;
            playButton?.onClick.RemoveAllListeners();
            shopButton?.onClick.RemoveAllListeners();
            workshopButton?.onClick.RemoveAllListeners();
            inventoryButton?.onClick.RemoveAllListeners();
            refillLifeButton?.onClick.RemoveAllListeners();
            settingsButton?.onClick.RemoveAllListeners();
        }

        /// <summary>Hiện Life và đồng hồ hồi Life (gọi mỗi giây).</summary>
        private void RefreshLife()
        {
            if (lifeText == null || lives == null) return;
            int current = lives.Lives;
            if (lifeCountText != null)
            {
                lifeCountText.text = current.ToString();
                lifeText.text = current >= lives.MaxLives ? "FULL" : LifeService.FormatCountdown(lives.SecondsUntilNextLife);
                return;
            }
            lifeText.text = current >= lives.MaxLives
                ? $"Life {current}/{lives.MaxLives}  FULL"
                : $"Life {current}/{lives.MaxLives}  +1 sau {LifeService.FormatCountdown(lives.SecondsUntilNextLife)}";
        }

        /// <summary>Cập nhật Level, trạng thái nút Play và nút Workshop.</summary>
        private void Refresh()
        {
            PlayerProgress progress = GameServices.Progress;
            GameDatabase database = GameServices.Database;
            if (progress == null || database == null) return;

            bool finished = progress.IsFinished;
            if (levelText != null)
                levelText.text = finished ? NoBreak($"Đã hoàn thành cả {progress.FinalLevel} Level") : $"Level {progress.CurrentLevel}";
            if (playButton != null) playButton.interactable = !finished;
            if (playLabel != null) playLabel.text = finished ? NoBreak("Hoàn thành") : "Play";

            bool workshopOpen = progress.HighestCompletedLevel >= database.WorkshopUnlockLevel;
            if (workshopLabel != null)
                workshopLabel.text = workshopOpen ? "Workshop" : $"Workshop\n(Level {database.WorkshopUnlockLevel})";
        }

        /// <summary>
        /// Đổi dấu cách thường thành dấu cách không ngắt dòng: chữ dài ở nhãn hẹp (Hoàn thành, Đã hoàn thành cả 10 Level)
        /// buộc phải tự thu nhỏ (best fit) thay vì bẻ thành nhiều dòng đè lên nhau.
        /// </summary>
        private static string NoBreak(string text) => text.Replace(' ', '\u00A0');

        /// <summary>Chơi Level tiếp theo.</summary>
        private void Play()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null || progress.IsFinished) return;
            if (lives != null && !lives.HasLife)
            {
                LifePopups.ShowOutOfLives(popup, lives, RefreshLife, RefreshLife);
                return;
            }
            GameServices.Scenes.LoadWithLoadingScreen(SceneNames.Gameplay);
        }

        /// <summary>Mở Workshop; nếu chưa mở khóa thì báo cần thắng Level nào.</summary>
        private void OpenWorkshop()
        {
            PlayerProgress progress = GameServices.Progress;
            GameDatabase database = GameServices.Database;
            if (progress == null || database == null) return;
            if (progress.HighestCompletedLevel < database.WorkshopUnlockLevel)
            {
                ShowMessage($"Workshop mở sau khi thắng Level {database.WorkshopUnlockLevel}.");
                return;
            }
            WorkshopNavigation.Open(WorkshopTab.Brew);
        }

        private void ShowMessage(string message)
        {
            if (messageText == null) return;
            messageText.text = message;
            CancelInvoke(nameof(ClearMessage));
            Invoke(nameof(ClearMessage), 2.5f);
        }

        private void ClearMessage()
        {
            if (messageText != null) messageText.text = string.Empty;
        }
    }
}
