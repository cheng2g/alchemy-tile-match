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
        [Tooltip("Số màn sắp chơi, nằm trong tam giác của nút Play.")]
        [SerializeField] private Text levelText;
        [Tooltip("Dấu tích hiện thay cho số màn khi đã qua hết Level.")]
        [SerializeField] private GameObject finishedMark;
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

        [Header("Chấm đỏ báo có quà chờ nhận trên hai nút tắt")]
        [SerializeField] private GameObject loginRewardDot;
        [SerializeField] private GameObject dailyTasksDot;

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
            InvokeRepeating(nameof(RefreshRewardDots), 1f, 1f); // qua 0h khi đang ở Home vẫn hiện chấm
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
                lifeText.text = current >= lives.MaxLives ? "ĐẦY" : LifeService.FormatCountdown(lives.SecondsUntilNextLife);
                return;
            }
            lifeText.text = current >= lives.MaxLives
                ? $"Mạng {current}/{lives.MaxLives}  ĐẦY"
                : $"Mạng {current}/{lives.MaxLives}  +1 sau {LifeService.FormatCountdown(lives.SecondsUntilNextLife)}";
        }

        /// <summary>
        /// Chấm đỏ (người dùng 07/12/2026): Điểm danh khi hôm nay chưa nhận; Nhiệm vụ khi có nhiệm vụ đã xong
        /// hoặc mốc điểm đã đủ mà chưa nhận.
        /// </summary>
        private void RefreshRewardDots()
        {
            if (loginRewardDot != null) loginRewardDot.SetActive(GameServices.LoginReward?.CanClaim ?? false);
            if (dailyTasksDot != null) dailyTasksDot.SetActive(GameServices.DailyTasks?.HasUnclaimed() ?? false);
        }

        /// <summary>Cập nhật Level, trạng thái nút Play, nút Workshop và chấm đỏ.</summary>
        private void Refresh()
        {
            PlayerProgress progress = GameServices.Progress;
            GameDatabase database = GameServices.Database;
            if (progress == null || database == null) return;
            RefreshRewardDots();

            bool finished = progress.IsFinished;
            if (levelText != null) levelText.text = finished ? "" : progress.CurrentLevel.ToString();
            if (finishedMark != null) finishedMark.SetActive(finished);
            if (playButton != null) playButton.interactable = !finished;
            if (playLabel != null) playLabel.text = finished ? NoBreak("Hoàn thành") : "Chơi";

            bool workshopOpen = progress.HighestCompletedLevel >= database.WorkshopUnlockLevel;
            if (workshopLabel != null)
                workshopLabel.text = workshopOpen ? "Xưởng" : $"Xưởng\n(màn {database.WorkshopUnlockLevel})";
        }

        /// <summary>
        /// Đổi dấu cách thường thành dấu cách không ngắt dòng: chữ dài ở nhãn hẹp (Hoàn thành)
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
                ShowMessage($"Xưởng mở sau khi thắng màn {database.WorkshopUnlockLevel}.");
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
