using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Bảng dữ liệu Herb, Potion, Booster và các thông số tiến trình.
    /// Asset nằm tại Assets/Resources/GameDatabase.asset, tạo bằng menu
    /// Tools > Alchemy Tile Match > Create Game Database. Số liệu lấy từ docs, không hard-code trong logic.
    /// </summary>
    [CreateAssetMenu(menuName = "Alchemy Tile Match/Game Database", fileName = "GameDatabase")]
    public sealed class GameDatabase : ScriptableObject, IGameCatalog
    {
        /// <summary>Đường dẫn dùng cho Resources.Load.</summary>
        public const string ResourcePath = "GameDatabase";

        [Header("Tiến trình")]
        [SerializeField, Min(1)] private int finalLevel = 10;
        [Tooltip("Workshop và Recipe mở từ Level này (xác nhận 29/11/2026).")]
        [SerializeField, Min(1)] private int workshopUnlockLevel = 5;
        [Tooltip("Gold thưởng khi thắng một Level (tạm 10, xác nhận 29/11/2026). Nhận 1 lần vì Level đã qua không chơi lại.")]
        [SerializeField, Min(0)] private int levelWinGold = 10;

        [Header("Life (xác nhận 30/11/2026)")]
        [SerializeField, Min(1)] private int maxLives = 5;
        [Tooltip("Hồi 1 Life sau mỗi khoảng phút này (tính cả khi tắt game).")]
        [SerializeField, Min(1)] private int lifeRegenMinutes = 30;
        [Tooltip("Gold để hồi đầy Life.")]
        [SerializeField, Min(0)] private int lifeRefillCost = 250;

        [Header("Save mới (Gold và Booster ban đầu = 0, xác nhận 30/11/2026)")]
        [SerializeField, Min(0)] private int startingGold;
        [SerializeField, Min(0)] private int startingBoosterCount;

        [Header("Bảng dữ liệu")]
        [SerializeField] private List<HerbDefinition> herbs = new List<HerbDefinition>();
        [SerializeField] private List<PotionDefinition> potions = new List<PotionDefinition>();
        [SerializeField] private List<BoosterDefinition> boosters = new List<BoosterDefinition>();

        [Header("Icon giao diện dùng lúc chạy (trái tim, đồng xu...)")]
        [SerializeField] private List<UiIcon> uiIcons = new List<UiIcon>();

        /// <summary>Một icon giao diện theo tên file (ví dụ ICO_Heart).</summary>
        [System.Serializable]
        public sealed class UiIcon
        {
            public string key;
            public Sprite sprite;
        }

        private Dictionary<string, HerbDefinition> herbById;
        private Dictionary<string, PotionDefinition> potionById;
        private Dictionary<string, BoosterDefinition> boosterById;
        private readonly Dictionary<ItemKind, List<string>> idLists = new Dictionary<ItemKind, List<string>>();

        public int FinalLevel => finalLevel;
        public int WorkshopUnlockLevel => workshopUnlockLevel;
        public int LevelWinGold => levelWinGold;
        public int MaxLives => maxLives;
        public int LifeRegenMinutes => lifeRegenMinutes;
        public int LifeRefillCost => lifeRefillCost;
        public int StartingGold => startingGold;
        public int StartingBoosterCount => startingBoosterCount;
        public IReadOnlyList<HerbDefinition> Herbs => herbs;
        public IReadOnlyList<PotionDefinition> Potions => potions;
        public IReadOnlyList<BoosterDefinition> Boosters => boosters;

        /// <summary>Tìm Herb theo mã; trả về null nếu không có.</summary>
        public HerbDefinition GetHerb(string id)
        {
            EnsureLookups();
            return id != null && herbById.TryGetValue(id, out HerbDefinition herb) ? herb : null;
        }

        /// <summary>
        /// Đổi tên Herb trong file level (mã như "moon_mint" hoặc tên hiển thị như "Moon Mint") thành mã Herb.
        /// Không phân biệt hoa thường. Trả về null nếu không tìm thấy.
        /// </summary>
        public string FindHerbId(string nameOrId)
        {
            if (string.IsNullOrWhiteSpace(nameOrId)) return null;
            string key = nameOrId.Trim();
            if (GetHerb(key) != null) return key;
            foreach (HerbDefinition herb in herbs)
                if (herb != null && (string.Equals(herb.displayName, key, System.StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(herb.id, key, System.StringComparison.OrdinalIgnoreCase)))
                    return herb.id;
            return null;
        }

        /// <summary>Icon giao diện theo tên (ví dụ "ICO_Heart"); null nếu không có.</summary>
        public Sprite GetUiIcon(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (UiIcon icon in uiIcons)
                if (icon != null && icon.key == key) return icon.sprite;
            return null;
        }

        /// <summary>Tìm Potion theo mã; trả về null nếu không có.</summary>
        public PotionDefinition GetPotion(string id)
        {
            EnsureLookups();
            return id != null && potionById.TryGetValue(id, out PotionDefinition potion) ? potion : null;
        }

        /// <summary>Tìm Booster theo mã; trả về null nếu không có.</summary>
        public BoosterDefinition GetBooster(string id)
        {
            EnsureLookups();
            return id != null && boosterById.TryGetValue(id, out BoosterDefinition booster) ? booster : null;
        }

        /// <summary>Lấy tên hiển thị của một vật phẩm; trả về chính mã nếu không tìm thấy.</summary>
        public string GetDisplayName(ItemKind kind, string id)
        {
            string name = null;
            switch (kind)
            {
                case ItemKind.Herb: name = GetHerb(id)?.displayName; break;
                case ItemKind.Potion: name = GetPotion(id)?.displayName; break;
                case ItemKind.Booster: name = GetBooster(id)?.displayName; break;
            }
            return string.IsNullOrEmpty(name) ? id : name;
        }

        /// <inheritdoc />
        public bool Contains(ItemKind kind, string id)
        {
            switch (kind)
            {
                case ItemKind.Herb: return GetHerb(id) != null;
                case ItemKind.Potion: return GetPotion(id) != null;
                case ItemKind.Booster: return GetBooster(id) != null;
                default: return false;
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetIds(ItemKind kind)
        {
            EnsureLookups();
            return idLists.TryGetValue(kind, out List<string> ids) ? ids : new List<string>();
        }

        /// <summary>
        /// Kiểm tra dữ liệu theo docs/HERB_AND_POTION.md mục 6.
        /// errors: lỗi làm sai gameplay. warnings: thiếu thông tin nhưng vẫn chạy được (ví dụ thiếu icon).
        /// Trả về true khi không có lỗi.
        /// </summary>
        public bool Validate(List<string> errors, List<string> warnings)
        {
            errors ??= new List<string>();
            warnings ??= new List<string>();
            int errorCountBefore = errors.Count;

            if (workshopUnlockLevel > finalLevel)
                errors.Add($"Workshop mở ở Level {workshopUnlockLevel}, lớn hơn Level cuối {finalLevel}.");

            var herbIds = new HashSet<string>();
            for (int i = 0; i < herbs.Count; i++)
            {
                HerbDefinition herb = herbs[i];
                if (herb == null) { errors.Add($"Herb #{i} bị null."); continue; }
                CheckId("Herb", i, herb.id, herbIds, errors);
                CheckUnlockLevel("Herb", herb.id, herb.unlockLevel, errors);
                if (herb.icon == null) warnings.Add($"Herb '{herb.id}' chưa có icon.");
            }

            var potionIds = new HashSet<string>();
            for (int i = 0; i < potions.Count; i++)
            {
                PotionDefinition potion = potions[i];
                if (potion == null) { errors.Add($"Potion #{i} bị null."); continue; }
                CheckId("Potion", i, potion.id, potionIds, errors);
                CheckUnlockLevel("Potion", potion.id, potion.unlockLevel, errors);
                if (potion.sellPrice <= 0) errors.Add($"Potion '{potion.id}' có giá bán {potion.sellPrice}.");
                if (potion.icon == null) warnings.Add($"Potion '{potion.id}' chưa có icon.");

                int ingredientCount = potion.ingredients?.Count ?? 0;
                if (ingredientCount < 2 || ingredientCount > 3)
                    errors.Add($"Potion '{potion.id}' có {ingredientCount} nguyên liệu (cần 2–3).");
                if (potion.ingredients == null) continue;

                var usedHerbs = new HashSet<string>();
                foreach (IngredientAmount ingredient in potion.ingredients)
                {
                    if (ingredient == null) { errors.Add($"Potion '{potion.id}' có nguyên liệu null."); continue; }
                    if (!herbIds.Contains(ingredient.herbId))
                        errors.Add($"Potion '{potion.id}' dùng Herb không tồn tại: '{ingredient.herbId}'.");
                    if (ingredient.amount <= 0)
                        errors.Add($"Potion '{potion.id}': số lượng '{ingredient.herbId}' phải lớn hơn 0.");
                    if (!usedHerbs.Add(ingredient.herbId))
                        errors.Add($"Potion '{potion.id}' lặp nguyên liệu '{ingredient.herbId}'.");
                }
            }

            var boosterIds = new HashSet<string>();
            for (int i = 0; i < boosters.Count; i++)
            {
                BoosterDefinition booster = boosters[i];
                if (booster == null) { errors.Add($"Booster #{i} bị null."); continue; }
                CheckId("Booster", i, booster.id, boosterIds, errors);
                CheckUnlockLevel("Booster", booster.id, booster.unlockLevel, errors);
                if (booster.price <= 0) errors.Add($"Booster '{booster.id}' có giá {booster.price}.");
                if (booster.amountPerPurchase <= 0)
                    errors.Add($"Booster '{booster.id}' nhận {booster.amountPerPurchase} lượt mỗi lần mua.");
                if (booster.icon == null) warnings.Add($"Booster '{booster.id}' chưa có icon.");
            }

            return errors.Count == errorCountBefore;
        }

        /// <summary>Kiểm tra mã không rỗng và không trùng trong cùng bảng.</summary>
        private static void CheckId(string table, int index, string id, HashSet<string> seen, List<string> errors)
        {
            if (string.IsNullOrWhiteSpace(id)) errors.Add($"{table} #{index} chưa có mã.");
            else if (!seen.Add(id)) errors.Add($"{table} trùng mã '{id}'.");
        }

        /// <summary>Kiểm tra level mở khóa nằm trong 1..FinalLevel.</summary>
        private void CheckUnlockLevel(string table, string id, int level, List<string> errors)
        {
            if (level < 1 || level > finalLevel)
                errors.Add($"{table} '{id}' mở khóa ở Level {level}, ngoài khoảng 1–{finalLevel}.");
        }

        /// <summary>Tạo bảng tra cứu theo mã nếu chưa có. Mã trùng chỉ giữ dòng đầu tiên.</summary>
        private void EnsureLookups()
        {
            if (herbById != null) return;
            herbById = new Dictionary<string, HerbDefinition>();
            potionById = new Dictionary<string, PotionDefinition>();
            boosterById = new Dictionary<string, BoosterDefinition>();
            idLists.Clear();
            idLists[ItemKind.Herb] = new List<string>();
            idLists[ItemKind.Potion] = new List<string>();
            idLists[ItemKind.Booster] = new List<string>();

            foreach (HerbDefinition herb in herbs)
                if (herb != null && !string.IsNullOrEmpty(herb.id) && herbById.TryAdd(herb.id, herb))
                    idLists[ItemKind.Herb].Add(herb.id);
            foreach (PotionDefinition potion in potions)
                if (potion != null && !string.IsNullOrEmpty(potion.id) && potionById.TryAdd(potion.id, potion))
                    idLists[ItemKind.Potion].Add(potion.id);
            foreach (BoosterDefinition booster in boosters)
                if (booster != null && !string.IsNullOrEmpty(booster.id) && boosterById.TryAdd(booster.id, booster))
                    idLists[ItemKind.Booster].Add(booster.id);
        }

        /// <summary>Xóa bảng tra cứu để tạo lại khi dữ liệu thay đổi trong Inspector.</summary>
        private void OnValidate() => herbById = null;

        /// <summary>Xóa bảng tra cứu khi asset được nạp lại.</summary>
        private void OnEnable() => herbById = null;

#if UNITY_EDITOR
        /// <summary>Chỉ dùng cho Editor script: ghi danh sách icon giao diện.</summary>
        public void EditorSetUiIcons(List<UiIcon> icons) => uiIcons = icons ?? new List<UiIcon>();

        /// <summary>Chỉ dùng cho Editor script: ghi toàn bộ dữ liệu vào asset.</summary>
        public void EditorSetData(int final, int workshopLevel, int gold, int boosterCount,
            List<HerbDefinition> herbList, List<PotionDefinition> potionList, List<BoosterDefinition> boosterList,
            int winGold = 10)
        {
            finalLevel = final;
            workshopUnlockLevel = workshopLevel;
            levelWinGold = winGold;
            startingGold = gold;
            startingBoosterCount = boosterCount;
            herbs = herbList ?? new List<HerbDefinition>();
            potions = potionList ?? new List<PotionDefinition>();
            boosters = boosterList ?? new List<BoosterDefinition>();
            herbById = null;
        }
#endif
    }
}
