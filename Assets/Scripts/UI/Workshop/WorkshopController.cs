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
        public bool IsRecipesOpen => recipesPopupRoot != null && recipesPopupRoot.activeSelf;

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
            foreach (Button button in new[] { shopNavButton, workshopNavButton, homeNavButton, inventoryNavButton,
                         recipesButton, recipesCloseButton, herbsSubTabButton, potionsSubTabButton, brewButton })
                button?.onClick.RemoveAllListeners();
        }

        /// <summary>Chuyển giữa màn Workshop (Brew) và Inventory, tô sáng nút tương ứng ở thanh dưới.</summary>
        public void ShowTab(WorkshopTab tab)
        {
            currentTab = tab;
            brewPanel?.SetActive(tab == WorkshopTab.Brew);
            inventoryPanel?.SetActive(tab == WorkshopTab.Inventory);
            SetNavColor(workshopNavButton, tab == WorkshopTab.Brew);
            SetNavColor(inventoryNavButton, tab == WorkshopTab.Inventory);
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
            recipesPopupRoot.SetActive(true);
            recipesPopupRoot.transform.SetAsLastSibling();
        }

        /// <summary>Đóng popup Recipes, trở lại màn đang xem.</summary>
        public void CloseRecipes() => recipesPopupRoot?.SetActive(false);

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
                    slotCells[i].Set(herb?.icon, -1, herb?.displayName, () => RemoveSlot(index));
                }
                else slotCells[i].Set(null, -1, "+", null);
            }
            if (brewButton != null) brewButton.interactable = unlocked && workshop.Slots.Count >= WorkshopService.MinIngredients;

            var herbs = new List<HerbDefinition>();
            foreach (HerbDefinition herb in database.Herbs)
                if (workshop.IsHerbAvailable(herb)) herbs.Add(herb);
            EnsureCells(ingredientCells, ingredientContainer, herbs.Count);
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
            if (result.IsNewPotion) Sfx.Play(SoundId.Unlock);
            if (result.IsNewPotion)
                messagePopup?.ShowWithIcon("New Potion", $"{result.Potion.displayName}\nPotion mới đã có trong bộ sưu tập!",
                    result.Potion.icon, ("Nhận", () => messagePopup.Hide()));

            if (brewButton != null)
            {
                Transform target = brewButton.transform;
                for (float t = 0f; t < 0.3f; t += Time.deltaTime)
                {
                    target.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t / 0.3f * Mathf.PI));
                    yield return null;
                }
                target.localScale = Vector3.one;
            }
            Sfx.Play(SoundId.PotionComplete);
            brewing = false;
        }

        // ---------- Inventory ----------

        private void RefreshInventory()
        {
            SetTabColor(herbsSubTabButton, !showPotions);
            SetTabColor(potionsSubTabButton, showPotions);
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

            EnsureCells(inventoryCells, inventoryContainer, entries.Count);
            for (int i = 0; i < entries.Count; i++)
                inventoryCells[i].Set(entries[i].icon, entries[i].count, entries[i].name, entries[i].click);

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
                recipeRows.Add(Instantiate(recipeRowPrefab, recipeContainer));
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
        private void EnsureCells(List<ItemCellView> cells, RectTransform container, int count)
        {
            if (itemCellPrefab == null || container == null) return;
            while (cells.Count < count) cells.Add(Instantiate(itemCellPrefab, container));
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

        private static void SetTabColor(Button button, bool selected)
        {
            if (button != null && button.targetGraphic != null)
                button.targetGraphic.color = selected ? TabSelected : TabNormal;
        }
    }
}
