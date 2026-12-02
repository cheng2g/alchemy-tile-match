using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Thanh điều hướng dưới (Figma "Home / Navigation — five destinations"): Shop, Inventory, Home, Workshop, Ranking
    /// (thứ tự người dùng đổi 01/12/2026).
    /// Workshop khóa đến khi thắng Level 5, Ranking khóa đến khi thắng Level 10 (người dùng chốt 01/12/2026): tab khóa ẩn icon,
    /// hiện ổ khóa to giữa thẻ, chữ xám, không bấm được. Ranking mở rồi vẫn báo "Sắp có" vì bảng xếp hạng chưa làm trong bản này.
    /// Chuyển tab có chuyển động (người dùng 02/12/2026): tab cũ biến từ nhà vàng về ô xanh, tab mới biến từ ô xanh thành nhà vàng
    /// (mái nâng lên dần, đổi màu, icon nhô lên); chuyển sang scene khác thì chờ chuyển động xong rồi mới nạp scene.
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
        private static readonly Color LockedLabel = new Color(0.78f, 0.78f, 0.74f, 0.8f);

        /// <summary>Hệ số đổi toạ độ Figma (khung 941 px) sang Canvas Unity (1080 px).</summary>
        public const float FigmaScale = 1080f / 941f;

        /// <summary>Icon tab đang chọn nhô lên bao nhiêu px Figma (Figma: top 36 → 19).</summary>
        public const float SelectedIconRaise = 17f;

        /// <summary>Scene Workshop đăng ký để chuyển tab trong cùng scene thay vì nạp lại.</summary>
        public Action<WorkshopTab> WorkshopTabRequested;

        /// <summary>Các phần nhìn thấy của một tab và mức biến hình hiện tại (0 = ô xanh, 1 = nhà vàng).</summary>
        private sealed class TabVisual
        {
            public Image card;
            public Image highlight;
            public HouseMorph morph;
            public RectTransform icon;
            public float iconBaseY;
            public Text label;
            public Outline labelOutline;
            public float progress;
        }

        private TabVisual[] tabs;
        private Destination selectedDestination;
        private Coroutine morphRoutine;
        private bool navigating;

        private Button[] AllButtons() => new[] { shopButton, inventoryButton, homeButton, workshopButton, rankingButton };

        // ---------- Chọn tab và chuyển động ----------

        /// <summary>
        /// Dựng danh sách phần nhìn thấy của từng tab và đọc tab đang chọn do builder đặt (tab có khung "Selected" đang bật).
        /// Từ đây mọi tab luôn có cả thẻ xanh và khung vàng, chỉ đổi độ trong suốt và mức biến hình.
        /// </summary>
        private void EnsureTabs()
        {
            if (tabs != null) return;
            Button[] all = AllButtons();
            tabs = new TabVisual[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                Transform tab = all[i].transform;
                Transform highlight = tab.Find("Selected");
                Transform card = tab.Find("Card");
                bool selected = highlight != null && highlight.gameObject.activeSelf;
                if (selected) selectedDestination = (Destination)i;

                var visual = new TabVisual { progress = selected ? 1f : 0f };
                visual.card = card != null ? card.GetComponent<Image>() : null;
                if (highlight != null)
                {
                    visual.highlight = highlight.GetComponent<Image>();
                    visual.morph = highlight.GetComponent<HouseMorph>();
                    if (visual.morph == null) visual.morph = highlight.gameObject.AddComponent<HouseMorph>();
                    highlight.gameObject.SetActive(true);
                }
                if (card != null) card.gameObject.SetActive(true);
                if (tab.Find("Icon") is RectTransform icon)
                {
                    visual.icon = icon;
                    // Builder đã nâng icon của tab đang chọn lên: lấy vị trí gốc (lúc chưa chọn) làm mốc.
                    visual.iconBaseY = icon.anchoredPosition.y - (selected ? SelectedIconRaise * FigmaScale : 0f);
                }
                Transform label = tab.Find("Label");
                visual.label = label != null ? label.GetComponent<Text>() : null;
                visual.labelOutline = visual.label != null ? visual.label.GetComponent<Outline>() : null;
                tabs[i] = visual;
                Apply(visual);
            }
            RefreshLocks();
        }

        /// <summary>Tab đang được chọn (đích của chuyển động đang chạy nếu có).</summary>
        public Destination SelectedDestination
        {
            get { EnsureTabs(); return selectedDestination; }
        }

        /// <summary>Mức biến hình hiện tại của tab: 0 = ô xanh, 1 = nhà vàng (dùng cho test).</summary>
        public float GetTabProgress(Destination destination)
        {
            EnsureTabs();
            TabVisual visual = tabs[(int)destination];
            return visual != null ? visual.progress : 0f;
        }

        /// <summary>
        /// Tô sáng tab đang mở. animate = true: chạy chuyển động (tab cũ biến về ô xanh, tab mới biến thành nhà vàng);
        /// false: đổi ngay. onDone gọi khi xong (ngay lập tức nếu không có chuyển động).
        /// </summary>
        public void SetSelected(Destination destination, bool animate = false, Action onDone = null)
        {
            EnsureTabs();
            selectedDestination = destination;
            float duration = animate && isActiveAndEnabled ? GameFeelConfig.Current.navMorphDuration : 0f;
            if (morphRoutine != null) StopCoroutine(morphRoutine);
            morphRoutine = null;

            var from = new float[tabs.Length];
            var to = new float[tabs.Length];
            bool changes = false;
            for (int i = 0; i < tabs.Length; i++)
            {
                from[i] = tabs[i] != null ? tabs[i].progress : 0f;
                to[i] = (Destination)i == destination ? 1f : 0f;
                if (!Mathf.Approximately(from[i], to[i])) changes = true;
            }
            if (duration <= 0f || !changes)
            {
                Blend(from, to, 1f);
                onDone?.Invoke();
                return;
            }
            morphRoutine = StartCoroutine(MorphRoutine(from, to, duration, onDone));
        }

        private IEnumerator MorphRoutine(float[] from, float[] to, float duration, Action onDone)
        {
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                Blend(from, to, Ease.OutCubic(time / duration));
                yield return null;
            }
            Blend(from, to, 1f);
            morphRoutine = null;
            onDone?.Invoke();
        }

        /// <summary>Đặt mức biến hình mọi tab = từ → đến theo t (0–1) rồi vẽ lại.</summary>
        private void Blend(float[] from, float[] to, float t)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                tabs[i].progress = Mathf.Lerp(from[i], to[i], t);
                Apply(tabs[i]);
            }
            RefreshLocks(); // giữ màu xám của tab đang khóa
        }

        /// <summary>
        /// Xem trước một khoảnh khắc của chuyển động (dùng khi chụp ảnh trong Editor): tab "from" ở mức 1 − t, tab "to" ở mức t.
        /// </summary>
        public void PreviewTransition(Destination from, Destination to, float t)
        {
            EnsureTabs();
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null) continue;
                tabs[i].progress = (Destination)i == to ? t : (Destination)i == from ? 1f - t : 0f;
                Apply(tabs[i]);
            }
            RefreshLocks();
        }

        /// <summary>
        /// Vẽ một tab theo mức biến hình p: đổi màu xanh → vàng ở phần đầu, mái nâng dần, icon nhô lên, chữ đổi sang nâu vàng.
        /// </summary>
        private static void Apply(TabVisual visual)
        {
            float p = visual.progress;
            float blend = Mathf.Clamp01(p / GameFeelConfig.Current.navColorBlendEnd);
            blend = blend * blend * (3f - 2f * blend); // smoothstep
            if (visual.card != null)
            {
                visual.card.color = new Color(1f, 1f, 1f, 1f - blend);
                visual.card.enabled = blend < 0.999f;
            }
            if (visual.highlight != null)
            {
                visual.highlight.color = new Color(1f, 1f, 1f, blend);
                visual.highlight.enabled = blend > 0.001f;
            }
            if (visual.morph != null) visual.morph.SetProgress(p);
            if (visual.icon != null)
            {
                Vector2 position = visual.icon.anchoredPosition;
                position.y = visual.iconBaseY + SelectedIconRaise * FigmaScale * p;
                visual.icon.anchoredPosition = position;
            }
            if (visual.label != null)
            {
                visual.label.color = Color.Lerp(NormalLabel, SelectedLabel, p);
                if (visual.labelOutline != null) visual.labelOutline.enabled = p < 0.5f;
            }
        }

        // ---------- Khóa tab ----------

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
            SetLocked(workshopButton, Destination.Workshop, !IsUnlocked(Destination.Workshop));
            SetLocked(rankingButton, Destination.Ranking, !IsUnlocked(Destination.Ranking));
        }

        private void SetLocked(Button button, Destination destination, bool locked)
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
            bool isSelected = tabs != null && selectedDestination == destination && tabs[(int)destination] != null
                              && tabs[(int)destination].progress > 0.5f;
            if (label != null && !isSelected)
            {
                label.color = locked ? LockedLabel : NormalLabel;
                Outline outline = label.GetComponent<Outline>();
                if (outline != null) outline.enabled = !locked;
            }
        }

        // ---------- Bấm tab ----------

        private void Start()
        {
            GameServices.EnsureInitialized();
            EnsureTabs();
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
            if (navigating) return;               // đang chuyển động để sang scene khác: bỏ qua lần bấm thêm
            string current = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            switch (destination)
            {
                case Destination.Shop:
                    if (current != SceneNames.Store) MorphThenLoad(destination, () => GameServices.Scenes.Load(SceneNames.Store));
                    break;
                case Destination.Home:
                    if (current != SceneNames.MainMenu) MorphThenLoad(destination, () => GameServices.Scenes.Load(SceneNames.MainMenu));
                    break;
                case Destination.Workshop:
                    OpenWorkshopTab(destination, WorkshopTab.Brew, current);
                    break;
                case Destination.Inventory:
                    OpenWorkshopTab(destination, WorkshopTab.Inventory, current);
                    break;
                case Destination.Ranking:
                    popup?.Show("Ranking", "Bảng xếp hạng chưa có trong bản chạy thử.\n(Sắp có)", ("Đã hiểu", popup.Hide));
                    break;
            }
        }

        private void OpenWorkshopTab(Destination destination, WorkshopTab tab, string current)
        {
            if (current == SceneNames.Workshop && WorkshopTabRequested != null)
            {
                WorkshopTabRequested(tab); // controller đổi nội dung và gọi SetSelected(animate: true)
                return;
            }
            MorphThenLoad(destination, () => WorkshopNavigation.Open(tab));
        }

        /// <summary>Chạy chuyển động sang tab đích rồi mới nạp scene (scene mới sẽ bắt đầu ở đúng trạng thái đích).</summary>
        private void MorphThenLoad(Destination destination, Action load)
        {
            navigating = true;
            SetSelected(destination, true, () =>
            {
                navigating = false;
                load();
            });
        }
    }
}
