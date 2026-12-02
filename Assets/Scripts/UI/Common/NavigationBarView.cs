using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Thanh điều hướng dưới (Figma "Home / Navigation — five destinations"): Shop, Inventory, Home, Workshop, Ranking
    /// (thứ tự người dùng đổi 01/12/2026).
    /// Workshop khóa đến khi thắng Level 5, Ranking khóa đến khi thắng Level 10 (người dùng chốt 01/12/2026): tab khóa ẩn icon,
    /// hiện ổ khóa to giữa thẻ, chữ xám, không bấm được. Ranking mở rồi vẫn báo "Sắp có" vì bảng xếp hạng chưa làm trong bản này.
    /// Tab đang mở do builder chọn; bấm tab đang mở thì không làm gì (riêng Workshop/Inventory chuyển trong cùng scene).
    /// </summary>
    public sealed class NavigationBarView : MonoBehaviour
    {
        /// <summary>Thứ tự trùng thứ tự tab từ trái sang phải.</summary>
        public enum Destination { Shop, Inventory, Home, Workshop, Ranking }

        /// <summary>Ranking mở sau khi thắng Level này (người dùng chốt 01/12/2026).</summary>
        public const int RankingUnlockLevel = 10;

        [SerializeField] private Button shopButton;
        [SerializeField] private Button workshopButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button inventoryButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private MessagePopup popup;

        private static readonly Color SelectedLabel = new Color(0.66f, 0.42f, 0.13f);
        private static readonly Color NormalLabel = new Color(1f, 0.95f, 0.8f);

        /// <summary>
        /// Tô sáng tab đang mở: mỗi tab có con "Card" (thẻ xanh) và "Selected" (khung vàng hình mái nhà, Figma);
        /// tab chọn hiện "Selected", icon nhô lên, chữ màu nâu vàng. Dùng khi Workshop chuyển Brew ↔ Inventory trong cùng scene.
        /// </summary>
        public void SetSelected(Destination destination)
        {
            Button[] all = AllButtons();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                bool selected = (Destination)i == destination;
                Transform tab = all[i].transform;
                Transform card = tab.Find("Card");
                Transform highlight = tab.Find("Selected");
                Transform icon = tab.Find("Icon");

                if (icon is RectTransform iconRect)
                {
                    // Icon đang nhô lên đúng khi khung "Selected" đang hiện; chỉ dời khi trạng thái đổi.
                    bool wasRaised = highlight != null && highlight.gameObject.activeSelf;
                    if (wasRaised != selected)
                        iconRect.anchoredPosition += new Vector2(0f, (selected ? 1f : -1f) * SelectedIconRaise * FigmaScale);
                }
                if (card != null) card.gameObject.SetActive(!selected);
                if (highlight != null) highlight.gameObject.SetActive(selected);
                Text label = tab.GetComponentInChildren<Text>();
                if (label != null)
                {
                    label.color = selected ? SelectedLabel : NormalLabel;
                    Outline outline = label.GetComponent<Outline>();
                    if (outline != null) outline.enabled = !selected;
                }
            }
            RefreshLocks(); // giữ màu xám của tab đang khóa sau khi đổi màu chữ
        }

        /// <summary>Hệ số đổi toạ độ Figma (khung 941 px) sang Canvas Unity (1080 px).</summary>
        public const float FigmaScale = 1080f / 941f;

        /// <summary>Icon tab đang chọn nhô lên bao nhiêu px Figma (Figma: top 36 → 19).</summary>
        public const float SelectedIconRaise = 17f;

        /// <summary>Scene Workshop đăng ký để chuyển tab trong cùng scene thay vì nạp lại.</summary>
        public System.Action<WorkshopTab> WorkshopTabRequested;

        private Button[] AllButtons() => new[] { shopButton, inventoryButton, homeButton, workshopButton, rankingButton };

        private static readonly Color LockedLabel = new Color(0.78f, 0.78f, 0.74f, 0.8f);

        /// <summary>Tab đã mở chưa: Workshop sau khi thắng Level 5, Ranking sau khi thắng Level 10, còn lại luôn mở.</summary>
        public static bool IsUnlocked(Destination destination)
        {
            PlayerProgress progress = GameServices.Progress;
            int completed = progress != null ? progress.HighestCompletedLevel : 0;
            switch (destination)
            {
                case Destination.Workshop:
                    GameDatabase database = GameServices.Database;
                    return database != null && completed >= database.WorkshopUnlockLevel;
                case Destination.Ranking:
                    return completed >= RankingUnlockLevel;
                default:
                    return true;
            }
        }

        /// <summary>Khóa/mở tab Workshop và Ranking theo tiến trình: khóa thì không bấm được, ẩn icon, hiện ổ khóa to, chữ xám.</summary>
        public void RefreshLocks()
        {
            SetLocked(workshopButton, !IsUnlocked(Destination.Workshop));
            SetLocked(rankingButton, !IsUnlocked(Destination.Ranking));
        }

        private static void SetLocked(Button button, bool locked)
        {
            if (button == null) return;
            button.interactable = !locked;
            // Thẻ tab giữ nguyên độ đậm khi khóa (mặc định Unity làm mờ 50%), chỉ hơi xám.
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            button.colors = colors;
            Transform tab = button.transform;
            Transform lockIcon = tab.Find("Lock");
            if (lockIcon != null) lockIcon.gameObject.SetActive(locked);
            // Tab khóa không hiện hình tính năng, chỉ có ổ khóa to trên thẻ (người dùng 01/12/2026).
            Transform icon = tab.Find("Icon");
            if (icon != null) icon.gameObject.SetActive(!locked);
            Text label = tab.Find("Label") != null ? tab.Find("Label").GetComponent<Text>() : null;
            if (label != null && !(tab.Find("Selected") is Transform selected && selected.gameObject.activeSelf))
            {
                label.color = locked ? LockedLabel : NormalLabel;
                Outline outline = label.GetComponent<Outline>();
                if (outline != null) outline.enabled = !locked;
            }
        }

        private void Start()
        {
            GameServices.EnsureInitialized();
            RefreshLocks();
            shopButton?.onClick.AddListener(() => Go(Destination.Shop));
            workshopButton?.onClick.AddListener(() => Go(Destination.Workshop));
            homeButton?.onClick.AddListener(() => Go(Destination.Home));
            inventoryButton?.onClick.AddListener(() => Go(Destination.Inventory));
            rankingButton?.onClick.AddListener(() => Go(Destination.Ranking));
        }

        private void OnDestroy()
        {
            foreach (Button button in AllButtons())
                button?.onClick.RemoveAllListeners();
        }

        public void Go(Destination destination)
        {
            GameServices.EnsureInitialized();
            if (!IsUnlocked(destination)) return; // tab khóa không bấm được (phòng gọi từ code)
            string current = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            switch (destination)
            {
                case Destination.Shop:
                    if (current != SceneNames.Store) GameServices.Scenes.Load(SceneNames.Store);
                    break;
                case Destination.Home:
                    if (current != SceneNames.MainMenu) GameServices.Scenes.Load(SceneNames.MainMenu);
                    break;
                case Destination.Workshop:
                    OpenWorkshopTab(WorkshopTab.Brew, current);
                    break;
                case Destination.Inventory:
                    OpenWorkshopTab(WorkshopTab.Inventory, current);
                    break;
                case Destination.Ranking:
                    popup?.Show("Ranking", "Bảng xếp hạng chưa có trong bản chạy thử.\n(Sắp có)", ("Đã hiểu", popup.Hide));
                    break;
            }
        }

        private void OpenWorkshopTab(WorkshopTab tab, string current)
        {
            if (current == SceneNames.Workshop && WorkshopTabRequested != null)
            {
                WorkshopTabRequested(tab);
                return;
            }
            WorkshopNavigation.Open(tab);
        }
    }
}
