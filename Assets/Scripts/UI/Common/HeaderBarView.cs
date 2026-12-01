using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Thanh trên dùng chung cho Home, Workshop, Inventory, Shop (Figma "Home / Avatar and resources"):
    /// avatar, ô Life (số trên trái tim, FULL hoặc đồng hồ, nút + hồi đầy), ô Gold (nút + mở Shop), nút Settings.
    /// </summary>
    public sealed class HeaderBarView : MonoBehaviour
    {
        [SerializeField] private Text lifeCountText;
        [SerializeField] private Text lifeStatusText;
        [SerializeField] private Button addLifeButton;
        [SerializeField] private Text goldText;
        [SerializeField] private Button addGoldButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private SettingsPopup settingsPopup;
        [SerializeField] private MessagePopup popup;

        private LifeService lives;
        private PlayerProgress subscribed;

        private void Start()
        {
            GameServices.EnsureInitialized();
            if (GameServices.Database != null && GameServices.Progress != null)
                lives = new LifeService(GameServices.Database, GameServices.Progress);
            subscribed = GameServices.Progress;
            if (subscribed != null) subscribed.Changed += Refresh;
            addLifeButton?.onClick.AddListener(() => LifePopups.ShowRefillOffer(popup, lives, Refresh));
            addGoldButton?.onClick.AddListener(OpenShop);
            settingsButton?.onClick.AddListener(() => settingsPopup?.Show());
            InvokeRepeating(nameof(Refresh), 0f, 1f);
        }

        private void OnDestroy()
        {
            if (subscribed != null) subscribed.Changed -= Refresh;
            addLifeButton?.onClick.RemoveAllListeners();
            addGoldButton?.onClick.RemoveAllListeners();
            settingsButton?.onClick.RemoveAllListeners();
        }

        /// <summary>Cập nhật Life (cả đồng hồ hồi Life) và Gold.</summary>
        public void Refresh()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null) return;
            if (goldText != null) goldText.text = progress.Gold.ToString();
            if (lives == null) return;
            int current = lives.Lives;
            if (lifeCountText != null) lifeCountText.text = current.ToString();
            if (lifeStatusText != null)
                lifeStatusText.text = current >= lives.MaxLives ? "FULL" : LifeService.FormatCountdown(lives.SecondsUntilNextLife);
        }

        private static void OpenShop()
        {
            if (SceneManager.GetActiveScene().name != SceneNames.Store) GameServices.Scenes?.Load(SceneNames.Store);
        }
    }
}
