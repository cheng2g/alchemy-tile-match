using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Thanh điều hướng dưới (Figma "Home / Navigation — five destinations"): Shop, Workshop, Home, Inventory, Ranking.
    /// Workshop khóa đến khi thắng Level 5 (báo bằng popup). Ranking chưa có trong bản này (Sắp có).
    /// Tab đang mở do builder chọn; bấm tab đang mở thì không làm gì (riêng Workshop/Inventory chuyển trong cùng scene).
    /// </summary>
    public sealed class NavigationBarView : MonoBehaviour
    {
        public enum Destination { Shop, Workshop, Home, Inventory, Ranking }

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
            Button[] all = { shopButton, workshopButton, homeButton, inventoryButton, rankingButton };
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
        }

        /// <summary>Hệ số đổi toạ độ Figma (khung 941 px) sang Canvas Unity (1080 px).</summary>
        public const float FigmaScale = 1080f / 941f;

        /// <summary>Icon tab đang chọn nhô lên bao nhiêu px Figma (Figma: top 36 → 19).</summary>
        public const float SelectedIconRaise = 17f;

        /// <summary>Scene Workshop đăng ký để chuyển tab trong cùng scene thay vì nạp lại.</summary>
        public System.Action<WorkshopTab> WorkshopTabRequested;

        private void Start()
        {
            shopButton?.onClick.AddListener(() => Go(Destination.Shop));
            workshopButton?.onClick.AddListener(() => Go(Destination.Workshop));
            homeButton?.onClick.AddListener(() => Go(Destination.Home));
            inventoryButton?.onClick.AddListener(() => Go(Destination.Inventory));
            rankingButton?.onClick.AddListener(() => Go(Destination.Ranking));
        }

        private void OnDestroy()
        {
            foreach (Button button in new[] { shopButton, workshopButton, homeButton, inventoryButton, rankingButton })
                button?.onClick.RemoveAllListeners();
        }

        public void Go(Destination destination)
        {
            GameServices.EnsureInitialized();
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
