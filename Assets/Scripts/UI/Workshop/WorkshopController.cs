using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Scene Workshop chứa 2 màn riêng (theo Figma, xác nhận 30/11/2026): Workshop (Brew) và Inventory (Herbs / Potions),
    /// chuyển qua lại bằng thanh điều hướng dưới (Shop / Workshop / Home / Inventory), KHÔNG có hàng tab Brew/Inventory.
    /// Recipes là POPUP mở từ nút Recipes trên màn Brew.
    /// Chỉ hiển thị và gọi WorkshopService; không chứa luật.
    /// Bố cục theo các màn Figma "04 / Workshop – Brew", "15–16 / Inventory", "Workshop / Recipes" (bản tạm, chưa dùng art Figma).
    /// </summary>
    public sealed class WorkshopController : MonoBehaviour
    {
        private static readonly Color TabNormal = new Color(0.30f, 0.22f, 0.42f);
        private static readonly Color TabSelected = new Color(0.95f, 0.75f, 0.35f);
        private static readonly Color NavNormal = new Color(0.12f, 0.45f, 0.42f);

        [Header("Thanh điều hướng dưới")]
        [SerializeField] private NavigationBarView navigationBar;
        [SerializeField] private Button shopNavButton;
        [SerializeField] private Button workshopNavButton;
        [SerializeField] private Button homeNavButton;
        [SerializeField] private Button inventoryNavButton;
        [SerializeField] private GameObject brewPanel;
        [SerializeField] private GameObject inventoryPanel;

        [Header("Brew")]
        [SerializeField] private GameObject brewLockedOverlay;
        [SerializeField] private Text brewLockedText;
        [SerializeField] private ItemCellView[] slotCells = new ItemCellView[WorkshopService.SlotCount];
        [SerializeField] private Button brewButton;
        [SerializeField] private Text brewFeedbackText;
        [SerializeField] private RectTransform ingredientContainer;
        [Tooltip("Vạc pha chế: nảy lên khi pha thành công.")]
        [SerializeField] private RectTransform cauldron;
        [Tooltip("Vầng sáng (FX_Workshop_BrewAura) hiện lên rồi tắt khi pha thành công.")]
        [SerializeField] private Image brewAura;
        [Tooltip("Dấu \"?\" trên vạc (Figma \"Mystery potion\"); khi tổ hợp khớp công thức thì hiện lọ Potion.")]
        [SerializeField] private Text mysteryText;
        [SerializeField] private Image mysteryPotion;
        [SerializeField] private ScrollRect ingredientScroll;
        [SerializeField] private Button moreIngredientsButton;
        [SerializeField] private Sprite slotEmptySprite;
        [SerializeField] private Sprite slotFilledSprite;
        [SerializeField] private ItemCellView stockCellPrefab;
        [SerializeField] private NewPotionPopup newPotionPopup;
        [SerializeField] private Sprite tabSelectedSprite;
        [SerializeField] private Sprite tabNormalSprite;
        [Tooltip("Số ô tối thiểu của lưới Inventory (Figma hiện lưới 4 × 6 kể cả ô trống).")]
        [SerializeField] private int inventoryMinCells = 24;

        [Header("Inventory")]
        [SerializeField] private Button herbsSubTabButton;
        [SerializeField] private Button potionsSubTabButton;
        [SerializeField] private RectTransform inventoryContainer;
        [SerializeField] private Text inventoryHintText;

        [Header("Recipes (popup)")]
        [SerializeField] private Button recipesButton;
        [SerializeField] private GameObject recipesPopupRoot;
        [SerializeField] private Button recipesCloseButton;
        [SerializeField] private RectTransform recipeContainer;
        [SerializeField] private Text recipesLockedText;

        [Header("Prefab và popup")]
        [SerializeField] private ItemCellView itemCellPrefab;
        [SerializeField] private RecipeRowView recipeRowPrefab;
        [SerializeField] private MessagePopup messagePopup;
        [SerializeField] private SellPotionPopup sellPopup;

        private readonly List<ItemCellView> ingredientCells = new List<ItemCellView>();
        private readonly List<ItemCellView> inventoryCells = new List<ItemCellView>();
        private readonly List<RecipeRowView> recipeRows = new List<RecipeRowView>();
        private WorkshopService workshop;
        private PlayerProgress progress;
        private GameDatabase database;
        private WorkshopTab currentTab;
        private bool showPotions;
        private bool brewing;

        /// <summary>Logic Workshop của scene (dùng cho test).</summary>
        public WorkshopService Workshop => workshop;
        public WorkshopTab CurrentTab => currentTab;
        public bool IsRecipesOpen => UIAnim.IsOpen(recipesPopupRoot);

        private void Start()
        {
            GameServices.EnsureInitialized();
            progress = GameServices.Progress;
            database = GameServices.Database;
            if (progress == null || database == null)
            {
                Debug.LogError("[Workshop] Chưa khởi tạo được dữ liệu game.");
                return;
            }
            workshop = new WorkshopService(database, progress);
            progress.Changed += RefreshAll;

            // Người chơi bấm tab Workshop/Inventory trên thanh điều hướng: đổi nội dung kèm chuyển động của thanh (02/12/2026).
            if (navigationBar != null) navigationBar.WorkshopTabRequested = tab => ShowTab(tab, true);
            moreIngredientsButton?.onClick.AddListener(ScrollIngredients);
            shopNavButton?.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.Store));
            workshopNavButton?.onClick.AddListener(() => ShowTab(WorkshopTab.Brew));
            homeNavButton?.onClick.AddListener(() => GameServices.Scenes.Load(SceneNames.MainMenu));
            inventoryNavButton?.onClick.AddListener(() => ShowTab(WorkshopTab.Inventory));
            recipesButton?.onClick.AddListener(OpenRecipes);
            recipesCloseButton?.onClick.AddListener(CloseRecipes);
            herbsSubTabButton?.onClick.AddListener(() => { showPotions = false; RefreshInventory(); });
            potionsSubTabButton?.onClick.AddListener(() => { showPotions = true; RefreshInventory(); });
            brewButton?.onClick.AddListener(Brew);
            for (int i = 0; i < slotCells.Length; i++)
            {
                int index = i;
                slotCells[i]?.Set(null, -1, "+", () => RemoveSlot(index));
            }

            messagePopup?.Hide();
            recipesPopupRoot?.SetActive(false);
            SetFeedback(string.Empty);
            ShowTab(WorkshopNavigation.ConsumeRequestedTab());
        }

        private void OnDestroy()
        {
            if (progress != null) progress.Changed -= RefreshAll;
            if (navigationBar != null) navigationBar.WorkshopTabRequested = null;
            foreach (Button button in new[] { shopNavButton, workshopNavButton, homeNavButton, inventoryNavButton,
                         recipesButton, recipesCloseButton, herbsSubTabButton, potionsSubTabButton, brewButton, moreIngredientsButton })
                button?.onClick.RemoveAllListeners();
        }

        /// <summary>Chuyển giữa màn Workshop (Brew) và Inventory, tô sáng nút tương ứng ở thanh dưới.</summary>
        public void ShowTab(WorkshopTab tab, bool animateNavigation = false)
        {
            currentTab = tab;
            brewPanel?.SetActive(tab == WorkshopTab.Brew);
            inventoryPanel?.SetActive(tab == WorkshopTab.Inventory);
            SetNavColor(workshopNavButton, tab == WorkshopTab.Brew);
            SetNavColor(inventoryNavButton, tab == WorkshopTab.Inventory);
            navigationBar?.SetSelected(tab == WorkshopTab.Brew ? NavigationBarView.Destination.Workshop : NavigationBarView.Destination.Inventory,
                animateNavigation);
            if (tab != WorkshopTab.Brew) CloseRecipes();
            RefreshAll();
        }

        /// <summary>Vẽ lại tab đang mở (và popup Recipes nếu đang mở) theo dữ liệu hiện tại.</summary>
        private void RefreshAll()
        {
            if (workshop == null) return;
            switch (currentTab)
            {
                case WorkshopTab.Brew: RefreshBrew(); break;
                case WorkshopTab.Inventory: RefreshInventory(); break;
            }
            if (IsRecipesOpen) RefreshRecipes();
        }

        /// <summary>Mở popup Recipes (nút Recipes trên màn Workshop).</summary>
        public void OpenRecipes()
        {
            if (recipesPopupRoot == null) return;
            RefreshRecipes();
            recipesPopupRoot.transform.SetAsLastSibling();
            UIAnim.ShowPopup(recipesPopupRoot); // animation mở (ANIMATION_SPEC 1.3)
        }

        /// <summary>Đóng popup Recipes, trở lại màn đang xem.</summary>
        public void CloseRecipes() => UIAnim.HidePopup(recipesPopupRoot);

        // ---------- Brew ----------

        private void RefreshBrew()
        {
            bool unlocked = workshop.IsWorkshopUnlocked;
            brewLockedOverlay?.SetActive(!unlocked);
            if (brewLockedText != null)
                brewLockedText.text = $"Workshop mở sau khi thắng Level {database.WorkshopUnlockLevel}.";

            for (int i = 0; i < slotCells.Length; i++)
            {
                if (slotCells[i] == null) continue;
                int index = i;
                if (i < workshop.Slots.Count)
                {
                    HerbDefinition herb = database.GetHerb(workshop.Slots[i]);
                    slotCells[i].SetBackground(slotFilledSprite);
                    slotCells[i].Set(herb?.icon, -1, herb?.displayName, () => RemoveSlot(index));
                }
                else
                {
                    // Ô trống dùng ảnh Figma có sẵn dấu "+".
                    slotCells[i].SetBackground(slotEmptySprite);
                    slotCells[i].Set(null, -1, slotEmptySprite != null ? null : "+", null);
                }
            }
            PotionDefinition preview = workshop.Slots.Count >= WorkshopService.MinIngredients ? workshop.FindMatchingRecipe() : null;
            if (mysteryPotion != null)
            {
                mysteryPotion.sprite = preview?.icon;
                mysteryPotion.enabled = preview != null && preview.icon != null;
            }
            if (mysteryText != null) mysteryText.enabled = preview == null || preview.icon == null;
            if (brewButton != null) brewButton.interactable = unlocked && workshop.Slots.Count >= WorkshopService.MinIngredients;

            var herbs = new List<HerbDefinition>();
            foreach (HerbDefinition herb in database.Herbs)
                if (workshop.IsHerbAvailable(herb)) herbs.Add(herb);
            EnsureCells(ingredientCells, ingredientContainer, herbs.Count, stockCellPrefab != null ? stockCellPrefab : itemCellPrefab);
            for (int i = 0; i < herbs.Count; i++)
            {
                HerbDefinition herb = herbs[i];
                int free = workshop.GetFreeHerbCount(herb.id);
                ingredientCells[i].Set(herb.icon, free, herb.displayName, () => AddIngredient(herb), free <= 0);
            }
        }

        /// <summary>Chạm Herb: đặt vào ô trống; hết Herb thì hiện popup Missing Ingredients.</summary>
        private void AddIngredient(HerbDefinition herb)
        {
            switch (workshop.TryAddIngredient(herb.id))
            {
                case AddIngredientResult.Added:
                    Sfx.Play(SoundId.ButtonClick);
                    SetFeedback(string.Empty);
                    break;
                case AddIngredientResult.NotEnoughHerb:
                    Sfx.Play(SoundId.Invalid);
                    messagePopup?.ShowWithIcon("Không đủ Herb", $"{herb.displayName} ×{workshop.GetFreeHerbCount(herb.id)}\n" +
                        "Bạn đã hết nguyên liệu này.\nChơi Level để thu thập thêm Herb.", herb.icon, ("Đã hiểu", () => messagePopup.Hide()));
                    break;
                case AddIngredientResult.SlotsFull:
                    SetFeedback("Đã đủ 3 ô. Chạm vào một ô để bỏ Herb ra.");
                    break;
                case AddIngredientResult.WorkshopLocked:
                    SetFeedback($"Workshop mở sau khi thắng Level {database.WorkshopUnlockLevel}.");
                    break;
            }
            RefreshBrew();
        }

        private void RemoveSlot(int index)
        {
            if (workshop.RemoveIngredientAt(index)) RefreshBrew();
        }

        /// <summary>Bấm Brew: pha nếu khớp công thức đã mở; sai thì báo và giữ nguyên Herb.</summary>
        private void Brew()
        {
            if (brewing) return; // chặn bấm liên tục
            BrewResult result = workshop.Brew();
            switch (result.Outcome)
            {
                case BrewOutcome.Brewed:
                    StartCoroutine(PlayBrewFeedback(result));
                    break;
                case BrewOutcome.NoMatchingRecipe:
                    Sfx.Play(SoundId.Invalid);
                    SetFeedback("Không có công thức phù hợp. Herb vẫn còn trong kho — bấm Recipes để xem công thức.");
                    break;
                case BrewOutcome.TooFewIngredients:
                    SetFeedback($"Cần ít nhất {WorkshopService.MinIngredients} nguyên liệu.");
                    break;
                case BrewOutcome.NotEnoughHerb:
                    SetFeedback("Không đủ Herb để pha.");
                    break;
                case BrewOutcome.WorkshopLocked:
                    SetFeedback($"Workshop mở sau khi thắng Level {database.WorkshopUnlockLevel}.");
                    break;
            }
            RefreshBrew();
        }

        /// <summary>Phản hồi khi pha thành công: nút Brew nảy nhẹ, thông báo; lần đầu thì hiện popup New Potion.</summary>
        private IEnumerator PlayBrewFeedback(BrewResult result)
        {
            brewing = true;
            Sfx.Play(SoundId.BrewPotion);
            SetFeedback($"Đã pha {result.Potion.displayName}!");
            // Lần đầu pha → màn "NEW POTION"; Potion đã từng pha → màn "POTION BREWED!" (người dùng 01/12/2026).
            if (newPotionPopup != null)
            {
                if (result.IsNewPotion) newPotionPopup.Show(result.Potion);
                else newPotionPopup.ShowBrewed(result.Potion);
            }
            else if (result.IsNewPotion)
            {
                messagePopup?.ShowWithIcon("Potion mới", $"{result.Potion.displayName}\nPotion mới đã có trong bộ sưu tập!",
                    result.Potion.icon, ("Nhận", () => messagePopup.Hide()));
            }

            // Hiệu ứng phản hồi khi pha (CLAUDE.md mục 7): vạc nảy, vầng sáng phép thuật lóe lên rồi tắt.
            const float duration = 0.6f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                float bump = Mathf.Sin(k * Mathf.PI);
                if (cauldron != null) cauldron.localScale = Vector3.one * (1f + 0.15f * bump);
                if (brewAura != null)
                {
                    brewAura.color = new Color(1f, 1f, 1f, bump);
                    brewAura.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * k);
                }
                yield return null;
            }
            if (cauldron != null) cauldron.localScale = Vector3.one;
            if (brewAura != null) brewAura.color = new Color(1f, 1f, 1f, 0f);
            Sfx.Play(SoundId.PotionComplete);
            brewing = false;
        }

        // ---------- Inventory ----------

        private void RefreshInventory()
        {
            SetSubTab(herbsSubTabButton, !showPotions);
            SetSubTab(potionsSubTabButton, showPotions);
            var entries = new List<(Sprite icon, int count, string name, System.Action click)>();
            if (showPotions)
            {
                foreach (PotionDefinition potion in database.Potions)
                {
                    int count = progress.GetCount(ItemKind.Potion, potion.id);
                    if (count <= 0) continue;
                    PotionDefinition captured = potion;
                    entries.Add((potion.icon, count, potion.displayName, () => OpenSell(captured)));
                }
            }
            else
            {
                foreach (HerbDefinition herb in database.Herbs)
                {
                    int count = progress.GetCount(ItemKind.Herb, herb.id);
                    if (count > 0) entries.Add((herb.icon, count, herb.displayName, null));
                }
            }

            // Lưới luôn có ít nhất 24 ô (4 × 6), ô thừa để trống như Figma.
            int cellCount = Mathf.Max(inventoryMinCells, Mathf.CeilToInt(entries.Count / 4f) * 4);
            EnsureCells(inventoryCells, inventoryContainer, cellCount, itemCellPrefab);
            for (int i = 0; i < cellCount; i++)
            {
                if (i < entries.Count) inventoryCells[i].Set(entries[i].icon, entries[i].count, entries[i].name, entries[i].click);
                else inventoryCells[i].Set(null, -1, null, null);
            }

            if (inventoryHintText != null)
                inventoryHintText.text = entries.Count == 0
                    ? (showPotions ? "Chưa có Potion. Pha Potion ở tab Brew." : "Chưa có Herb. Thắng Level để nhận Herb.")
                    : (showPotions ? "Chạm vào Potion để bán." : string.Empty);
        }

        private void OpenSell(PotionDefinition potion)
        {
            int owned = progress.GetCount(ItemKind.Potion, potion.id);
            sellPopup?.Show(potion, owned, (id, quantity) =>
            {
                int gold = workshop.Sell(id, quantity);
                if (gold < 0) Debug.LogWarning($"[Workshop] Không bán được {quantity} {id}.");
                else
                {
                    Sfx.Play(SoundId.SellPotion);
                    Sfx.Play(SoundId.GoldReceive);
                }
                return gold;
            });
        }

        // ---------- Recipes (popup) ----------

        private void RefreshRecipes()
        {
            bool unlocked = workshop.IsWorkshopUnlocked;
            if (recipesLockedText != null)
            {
                recipesLockedText.gameObject.SetActive(!unlocked);
                recipesLockedText.text = $"Công thức mở cùng Workshop, sau khi thắng Level {database.WorkshopUnlockLevel}.";
            }
            int count = database.Potions.Count;
            while (recipeRows.Count < count && recipeRowPrefab != null && recipeContainer != null)
                {
                RecipeRowView row = Instantiate(recipeRowPrefab, recipeContainer);
                ButtonPressFeedback.AttachAll(row.gameObject); // prefab cũ chưa gắn thì gắn lúc chạy
                recipeRows.Add(row);
            }
            for (int i = 0; i < recipeRows.Count; i++)
            {
                PotionDefinition potion = i < count ? database.Potions[i] : null;
                recipeRows[i].gameObject.SetActive(potion != null);
                if (potion == null) continue;
                if (workshop.IsRecipeUnlocked(potion)) recipeRows[i].ShowUnlocked(potion, database, progress);
                else recipeRows[i].ShowLocked(potion);
            }
        }

        // ---------- Tiện ích ----------

        /// <summary>Tạo thêm ô nếu thiếu và ẩn ô thừa.</summary>
        private void EnsureCells(List<ItemCellView> cells, RectTransform container, int count, ItemCellView prefab)
        {
            if (prefab == null || container == null) return;
            while (cells.Count < count)
            {
                ItemCellView cell = Instantiate(prefab, container);
                ButtonPressFeedback.AttachAll(cell.gameObject);
                cells.Add(cell);
            }
            for (int i = 0; i < cells.Count; i++) cells[i].gameObject.SetActive(i < count);
        }

        private void SetFeedback(string message)
        {
            if (brewFeedbackText != null) brewFeedbackText.text = message;
        }

        private static void SetNavColor(Button button, bool selected)
        {
            if (button != null && button.targetGraphic != null)
                button.targetGraphic.color = selected ? TabSelected : NavNormal;
        }

        /// <summary>Tab Herbs/Potions (Figma Inventory): tab chọn nền kem chữ xanh đậm, tab thường nền xanh đậm chữ kem.</summary>
        private void SetSubTab(Button button, bool selected)
        {
            if (button == null) return;
            if (button.targetGraphic is Image image && tabSelectedSprite != null && tabNormalSprite != null)
            {
                image.sprite = selected ? tabSelectedSprite : tabNormalSprite;
                image.color = Color.white;
            }
            else SetTabColor(button, selected);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.color = selected ? new Color(0.1f, 0.32f, 0.29f) : new Color(1f, 0.95f, 0.8f);
                Outline outline = label.GetComponent<Outline>();
                if (outline != null) outline.enabled = !selected;
            }
        }

        /// <summary>Mũi tên bên phải danh sách nguyên liệu: cuộn sang trang kế (về đầu khi hết).</summary>
        private void ScrollIngredients()
        {
            if (ingredientScroll == null) return;
            float next = ingredientScroll.horizontalNormalizedPosition + 0.5f;
            ingredientScroll.horizontalNormalizedPosition = next > 1.01f ? 0f : Mathf.Clamp01(next);
        }

        private static void SetTabColor(Button button, bool selected)
        {
            if (button != null && button.targetGraphic != null)
                button.targetGraphic.color = selected ? TabSelected : TabNormal;
        }
    }
}
