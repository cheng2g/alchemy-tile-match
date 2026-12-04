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
        [Tooltip("Hướng dẫn pha chế lần đầu vào Workshop: bàn tay chỉ từng Herb của 1 công thức rồi nút Brew.")]
        [SerializeField] private BoardTutorial brewTutorial;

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
            if (tab == WorkshopTab.Brew) TryStartBrewTutorial();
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
                    if (brewTutorial != null && brewTutorial.IsGuide) brewTutorial.AdvanceGuide();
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
                    GameServices.DailyTasks?.Report(DailyTaskType.CraftPotion); // Daily Quest "Chế Potion": +1 chai
                    if (brewTutorial != null && brewTutorial.IsGuide) brewTutorial.AdvanceGuide(); // bước Brew là bước cuối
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
            SetFeedback(string.Empty); // pha thành công không hiện chữ "Đã pha ..." (người dùng 03/12/2026), popup Potion đã báo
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

            // Hiệu ứng phản hồi khi pha (CLAUDE.md mục 7): vạc nảy. Khói xoáy BrewAura đã bỏ (người dùng 03/12/2026).
            const float duration = 0.6f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float bump = Mathf.Sin(t / duration * Mathf.PI);
                if (cauldron != null) cauldron.localScale = Vector3.one * (1f + 0.15f * bump);
                yield return null;
            }
            if (cauldron != null) cauldron.localScale = Vector3.one;
            Sfx.Play(SoundId.PotionComplete);
            brewing = false;
        }

        // ---------- Hướng dẫn pha chế ----------

        /// <summary>Potion dùng để hướng dẫn pha chế (Moon Mint ×2 + Dawn Flower).</summary>
        public const string TutorialPotionId = "healing_potion";

        /// <summary>Đang hướng dẫn pha chế (dùng cho test).</summary>
        public BoardTutorial BrewTutorial => brewTutorial;

        /// <summary>
        /// Hướng dẫn pha chế lần đầu vào Workshop (người dùng 03/12/2026): chọn công thức đã mở đầu tiên mà người chơi đủ Herb,
        /// bàn tay chỉ lần lượt từng Herb (ô sáng duy nhất bấm được) rồi chỉ nút Brew. Pha xong thì đánh dấu đã xem.
        /// Người chơi đã từng pha Potion (save cũ) coi như đã biết, không hiện.
        /// </summary>
        private void TryStartBrewTutorial()
        {
            if (brewTutorial == null || brewTutorial.IsActive || progress.BrewTutorialDone) return;
            if (currentTab != WorkshopTab.Brew || !workshop.IsWorkshopUnlocked) return;
            foreach (PotionDefinition potion in database.Potions)
                if (progress.IsPotionDiscovered(potion.id))
                {
                    progress.MarkBrewTutorialDone();
                    return;
                }

            PotionDefinition recipe = null;
            List<string> sequence = null;
            // Hướng dẫn dùng Healing Potion (người dùng chọn 03/12/2026). Lỡ thiếu Herb thì lấy công thức khác đủ Herb,
            // ưu tiên Potion đã có icon để màn POTION MỚI có hình lọ.
            PotionDefinition healing = database.GetPotion(TutorialPotionId);
            sequence = BrewableSequence(healing);
            if (sequence != null) recipe = healing;
            else Debug.LogWarning($"[Workshop] Không đủ Herb pha {TutorialPotionId} cho hướng dẫn, dùng công thức khác.");
            for (int pass = 0; pass < 2 && recipe == null; pass++)
                foreach (PotionDefinition potion in database.Potions)
                {
                    if (pass == 0 && potion.icon == null) continue;
                    sequence = BrewableSequence(potion);
                    if (sequence != null) { recipe = potion; break; }
                }
            if (recipe == null)
            {
                Debug.LogWarning("[Workshop] Không có công thức nào đủ Herb để hướng dẫn pha chế; để lần sau.");
                return;
            }

            workshop.ClearSlots();
            RefreshBrew();
            Canvas.ForceUpdateCanvases(); // ô Herb vừa tạo cần có vị trí thật trước khi chỉ
            var targets = new List<System.Func<RectTransform>>();
            var messages = new List<string>();
            for (int i = 0; i < sequence.Count; i++)
            {
                HerbDefinition herb = database.GetHerb(sequence[i]);
                targets.Add(() => IngredientCellRect(herb));
                messages.Add(i == 0
                    ? $"Workshop đã mở khóa! Chạm {herb.displayName} để cho vào ô pha chế"
                    : $"Thêm {herb.displayName} nữa nào!");
            }
            targets.Add(() => brewButton != null ? (RectTransform)brewButton.transform : null);
            messages.Add($"Bấm Brew để pha {recipe.displayName}!");
            brewTutorial.BeginGuide(targets, messages, progress.MarkBrewTutorialDone);
        }

        /// <summary>Danh sách Herb (lặp theo số lượng) của công thức nếu đã mở và người chơi đủ Herb; ngược lại null.</summary>
        private List<string> BrewableSequence(PotionDefinition potion)
        {
            if (potion == null || potion.ingredients == null || !workshop.IsRecipeUnlocked(potion)) return null;
            var sequence = new List<string>();
            foreach (IngredientAmount ingredient in potion.ingredients)
            {
                HerbDefinition herb = database.GetHerb(ingredient.herbId);
                if (herb == null || !workshop.IsHerbAvailable(herb) || progress.GetCount(ItemKind.Herb, herb.id) < ingredient.amount) return null;
                for (int i = 0; i < ingredient.amount; i++) sequence.Add(herb.id);
            }
            return sequence.Count >= WorkshopService.MinIngredients && sequence.Count <= WorkshopService.SlotCount ? sequence : null;
        }

        /// <summary>Ô Herb trong khung Nguyên liệu; cuộn khung để ô nằm trọn trong vùng nhìn thấy.</summary>
        private RectTransform IngredientCellRect(HerbDefinition herb)
        {
            if (herb == null) return null;
            int index = 0;
            foreach (HerbDefinition h in database.Herbs)
            {
                if (!workshop.IsHerbAvailable(h)) continue;
                if (h == herb) break;
                index++;
            }
            if (index >= ingredientCells.Count || ingredientCells[index] == null) return null;
            var cell = (RectTransform)ingredientCells[index].transform;
            ScrollIntoView(cell);
            return cell;
        }

        private void ScrollIntoView(RectTransform cell)
        {
            if (ingredientScroll == null || ingredientScroll.content == null || ingredientScroll.viewport == null) return;
            RectTransform viewport = ingredientScroll.viewport;
            Vector3[] corners = new Vector3[4];
            cell.GetWorldCorners(corners);
            float cellMin = viewport.InverseTransformPoint(corners[0]).x;
            float cellMax = viewport.InverseTransformPoint(corners[2]).x;
            Rect view = viewport.rect;
            float shift = 0f;
            if (cellMin < view.xMin) shift = view.xMin - cellMin;
            else if (cellMax > view.xMax) shift = view.xMax - cellMax;
            if (Mathf.Abs(shift) < 0.5f) return;
            ingredientScroll.StopMovement();
            // Đổi độ dời từ toạ độ viewport sang toạ độ cha của content (anchoredPosition tính theo cha).
            Vector3 world = viewport.TransformVector(new Vector3(shift, 0f, 0f));
            Vector3 local = ingredientScroll.content.parent.InverseTransformVector(world);
            ingredientScroll.content.anchoredPosition += new Vector2(local.x, 0f);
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
                    GameServices.DailyTasks?.Report(DailyTaskType.SellPotion, quantity); // Daily Quest "Bán Potion": tính số chai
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
                // Bản hiện tại hiện đủ mọi công thức (người dùng 03/12/2026). GDD vẫn để người chơi tự mở công thức:
                // khi bật lại thì dùng ShowLocked cho công thức chưa mở (workshop.IsRecipeUnlocked). Luật pha không đổi.
                recipeRows[i].ShowUnlocked(potion, database, progress);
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
