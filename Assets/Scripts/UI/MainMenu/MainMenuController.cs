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

        private PlayerProgress subscribed;

        private void Start()
        {
            GameServices.EnsureInitialized();
            playButton?.onClick.AddListener(Play);
            shopButton?.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.Store));
            workshopButton?.onClick.AddListener(OpenWorkshop);
            inventoryButton?.onClick.AddListener(() => WorkshopNavigation.Open(WorkshopTab.Inventory));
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
        }

        /// <summary>Cập nhật Level, trạng thái nút Play và nút Workshop.</summary>
        private void Refresh()
        {
            PlayerProgress progress = GameServices.Progress;
            GameDatabase database = GameServices.Database;
            if (progress == null || database == null) return;

            bool finished = progress.IsFinished;
            if (levelText != null)
                levelText.text = finished ? $"Đã hoàn thành cả {progress.FinalLevel} Level" : $"Level {progress.CurrentLevel}";
            if (playButton != null) playButton.interactable = !finished;
            if (playLabel != null) playLabel.text = finished ? "Hoàn thành" : "Play";

            bool workshopOpen = progress.HighestCompletedLevel >= database.WorkshopUnlockLevel;
            if (workshopLabel != null)
                workshopLabel.text = workshopOpen ? "Workshop" : $"Workshop\n(Level {database.WorkshopUnlockLevel})";
        }

        /// <summary>Chơi Level tiếp theo.</summary>
        private void Play()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null || progress.IsFinished) return;
            GameServices.Scenes.Load(SceneNames.Gameplay);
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
