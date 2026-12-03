using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Tạo Assets/Resources/GameDatabase.asset với số liệu từ docs/HERB_AND_POTION.md và docs/BOOSTER_SYSTEM.md
    /// (cập nhật 29/11/2026). Đây là nơi duy nhất chứa số liệu gốc; sau khi tạo, chỉnh trực tiếp trong Inspector.
    /// </summary>
    public static class GameDatabaseBuilder
    {
        public const string AssetPath = "Assets/Resources/GameDatabase.asset";
        private const string ArtFolder = "Assets/Art";

        private const int FinalLevel = 10;
        private const int WorkshopUnlockLevel = 5;
        // CHƯA CHỐT (ROADMAP mục 3): tạm để 0, chỉnh trong Inspector khi có quyết định.
        private const int StartingGold = 0;
        private const int StartingBoosterCount = 0;
        // Thưởng thắng Level tạm 10 Gold (xác nhận 29/11/2026).
        private const int LevelWinGold = 10;

        /// <summary>Menu: tạo GameDatabase, hỏi trước khi ghi đè nếu đã có.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Create Game Database", priority = 10)]
        private static void CreateFromMenu()
        {
            bool exists = AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetPath) != null;
            bool overwrite = exists && EditorUtility.DisplayDialog("Game Database",
                "GameDatabase.asset đã tồn tại.\nGhi đè toàn bộ bằng số liệu trong docs? (Mọi chỉnh sửa trong Inspector sẽ mất.)",
                "Ghi đè", "Giữ nguyên");
            GameDatabase database = CreateOrUpdate(overwrite);
            Selection.activeObject = database;
            ValidateAndLog(database);
        }

        /// <summary>Menu: kiểm tra dữ liệu GameDatabase và in kết quả ra Console.</summary>
        [MenuItem("Tools/Alchemy Tile Match/Validate Game Database", priority = 11)]
        private static void ValidateFromMenu()
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetPath);
            if (database == null)
            {
                Debug.LogError($"[GameDatabase] Chưa có {AssetPath}. Chạy Create Game Database trước.");
                return;
            }
            ValidateAndLog(database);
        }

        /// <summary>
        /// Tạo asset nếu chưa có. Nếu đã có: chỉ ghi đè khi overwriteExisting = true.
        /// Trả về asset sau khi xử lý.
        /// </summary>
        public static GameDatabase CreateOrUpdate(bool overwriteExisting)
        {
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>(AssetPath);
            if (database != null && !overwriteExisting)
            {
                Debug.Log($"[GameDatabase] {AssetPath} đã có, giữ nguyên.");
                return database;
            }

            bool isNew = database == null;
            if (isNew)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath) ?? "Assets/Resources");
                database = ScriptableObject.CreateInstance<GameDatabase>();
            }

            database.EditorSetData(FinalLevel, WorkshopUnlockLevel, StartingGold, StartingBoosterCount,
                BuildHerbs(), BuildPotions(), BuildBoosters(), LevelWinGold);
            database.EditorSetUiIcons(BuildUiIcons());
            database.EditorSetEngagement(BuildEngagement());
            database.EditorSetRanking(BuildRanking());

            if (isNew) AssetDatabase.CreateAsset(database, AssetPath);
            else EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GameDatabase] Đã {(isNew ? "tạo" : "ghi đè")} {AssetPath}.");
            return database;
        }

        /// <summary>In lỗi và cảnh báo dữ liệu ra Console. Trả về true khi không có lỗi.</summary>
        public static bool ValidateAndLog(GameDatabase database)
        {
            var errors = new List<string>();
            var warnings = new List<string>();
            bool valid = database.Validate(errors, warnings);
            foreach (string error in errors) Debug.LogError("[GameDatabase] " + error);
            if (warnings.Count > 0)
                Debug.LogWarning($"[GameDatabase] {warnings.Count} cảnh báo:\n- " + string.Join("\n- ", warnings));
            Debug.Log($"[GameDatabase] Kiểm tra xong: {database.Herbs.Count} Herb, {database.Potions.Count} Potion, " +
                      $"{database.Boosters.Count} Booster, {errors.Count} lỗi, {warnings.Count} cảnh báo.");
            return valid;
        }

        /// <summary>Icon giao diện dùng lúc chạy (popup Life, Gold, trang trí).</summary>
        private static List<GameDatabase.UiIcon> BuildUiIcons()
        {
            var list = new List<GameDatabase.UiIcon>();
            foreach (string key in new[] { "ICO_Heart", "ICO_Coin", "ICO_Life_Broken", "ICO_P05_FocusElixir", "ICO_Chest",
                         "ICO_DailyTasks_Scroll", "ICO_Ranking_Trophy" })
                list.Add(new GameDatabase.UiIcon { key = key, sprite = FindSprite(key) });
            return list;
        }

        /// <summary>10 Herb theo HERB_AND_POTION.md mục 2.</summary>
        private static List<HerbDefinition> BuildHerbs()
        {
            return new List<HerbDefinition>
            {
                Herb("moon_mint", "Moon Mint", 1, "ICO_H01_MoonMint"),
                Herb("dawn_flower", "Dawn Flower", 1, "ICO_H02_DawnFlower"),
                Herb("crystal_dew", "Crystal Dew", 2, "ICO_H03_CrystalDew"),
                Herb("chamomile", "Chamomile", 2, "ICO_H08_Chamomile"),
                Herb("vital_root", "Vital Root", 3, "ICO_H04_VitalRoot"),
                Herb("turmeric", "Turmeric", 3, "ICO_H09_Turmeric"),
                Herb("ginger", "Ginger", 4, "ICO_H10_Ginger"),
                Herb("ember_mushroom", "Ember Mushroom", 6, "ICO_H05_EmberMushroom"),
                Herb("rose", "Rose", 6, "ICO_H13_Rose"),
                Herb("night_berry", "Night Berry", 7, "ICO_H06_NightBerry")
            };
        }

        /// <summary>10 Potion theo HERB_AND_POTION.md mục 4. Recipe mở theo Level có đủ Herb (5/6/7, xác nhận 29/11/2026). 5 Potion cuối cần người dùng tạo icon (ICO_P06..P10 trong Art/Icons/Potions).</summary>
        private static List<PotionDefinition> BuildPotions()
        {
            return new List<PotionDefinition>
            {
                Potion("healing_potion", "Healing Potion", 50, 5, "ICO_P01_HealingPotion", ("moon_mint", 2), ("dawn_flower", 1)),
                Potion("cooling_potion", "Cooling Potion", 60, 5, "ICO_P02_CoolingPotion", ("moon_mint", 1), ("crystal_dew", 2)),
                Potion("vitality_potion", "Vitality Potion", 80, 5, "ICO_P03_VitalityPotion", ("dawn_flower", 2), ("vital_root", 1)),
                Potion("energy_potion", "Energy Potion", 100, 6, "ICO_P04_EnergyPotion", ("vital_root", 2), ("ember_mushroom", 1)),
                Potion("focus_elixir", "Focus Elixir", 130, 7, "ICO_P05_FocusElixir", ("night_berry", 1), ("crystal_dew", 1), ("moon_mint", 1)),
                Potion("calming_potion", "Calming Potion", 60, 5, "ICO_P06_CalmingPotion", ("chamomile", 1), ("dawn_flower", 1)),
                Potion("golden_tonic", "Golden Tonic", 90, 5, "ICO_P07_GoldenTonic", ("turmeric", 2), ("vital_root", 1)),
                Potion("warming_potion", "Warming Potion", 70, 5, "ICO_P08_WarmingPotion", ("ginger", 1), ("turmeric", 1)),
                Potion("rose_elixir", "Rose Elixir", 120, 6, "ICO_P09_RoseElixir", ("rose", 1), ("chamomile", 1), ("crystal_dew", 1)),
                Potion("harmony_potion", "Harmony Potion", 150, 7, "ICO_P10_HarmonyPotion", ("night_berry", 1), ("rose", 1), ("ember_mushroom", 1))
            };
        }

        /// <summary>5 Booster theo BOOSTER_SYSTEM.md mục 1. Icon chỉ có ký hiệu, cắt từ sheet Figma (BoosterIconSlicer) trong Art/Icons/Boosters.</summary>
        /// <summary>
        /// Số liệu Login Reward và Daily Tasks theo Figma "Login Reward" / "Daily Tasks" (người dùng chốt 02/12/2026).
        /// Login Reward: icon từng ngày theo Figma; số lượng do mình đề xuất, người dùng đã đồng ý dùng.
        /// Daily Quest: 7 ngày × 4 nhiệm vụ theo docs/DAILY_QUEST.md mục 4; mốc Hoa 100, 285, 590, 810, 1100.
        /// </summary>
        private static EngagementConfig BuildEngagement()
        {
            RewardItem Gold(int n) => new RewardItem(RewardKind.Gold, n);
            RewardItem Flower(int n) => new RewardItem(RewardKind.Flower, n);
            RewardItem Booster(string id, int n = 1) => new RewardItem(RewardKind.Booster, n, id);
            LoginRewardDay Day(params RewardItem[] rewards) => new LoginRewardDay { rewards = new List<RewardItem>(rewards) };

            var config = new EngagementConfig();
            config.loginDays.Add(Day(Gold(100)));
            config.loginDays.Add(Day(Booster(BoosterIds.Undo)));
            config.loginDays.Add(Day(Booster(BoosterIds.Shuffle)));
            config.loginDays.Add(Day(Booster(BoosterIds.Reserve)));
            config.loginDays.Add(Day(Booster(BoosterIds.MagicMatch)));
            config.loginDays.Add(Day(Booster(BoosterIds.ExtraSlot)));
            config.loginDays.Add(Day(Gold(500), Booster(BoosterIds.MagicMatch)));

            // Daily Quest 7 ngày theo docs/DAILY_QUEST.md mục 3–4 (người dùng duyệt 03/12/2026).
            // Mỗi nhiệm vụ = Điểm (Hoa) + 1 phần thưởng. Tổng điểm 1.130.
            DailyTaskDefinition Quest(string id, DailyTaskType type, int target, int points, RewardItem reward) =>
                new DailyTaskDefinition { id = id, type = type, target = target, rewards = new List<RewardItem> { Flower(points), reward } };
            const DailyTaskType Match = DailyTaskType.MatchTiles, Play = DailyTaskType.PlayLevel, Win = DailyTaskType.CompleteLevels,
                Use = DailyTaskType.UseBooster, Craft = DailyTaskType.CraftPotion, Sell = DailyTaskType.SellPotion;
            var days = new[]
            {
                new[] { Quest("d1q1", Match, 15, 15, Gold(25)), Quest("d1q2", Play, 1, 20, Gold(25)),
                        Quest("d1q3", Win, 1, 25, Gold(50)), Quest("d1q4", Use, 1, 40, Booster(BoosterIds.Undo)) },
                new[] { Quest("d2q1", Match, 30, 20, Booster(BoosterIds.MagicMatch)), Quest("d2q2", Win, 1, 20, Gold(100)),
                        Quest("d2q3", Use, 1, 40, Booster(BoosterIds.Reserve)), Quest("d2q4", Play, 1, 30, Booster(BoosterIds.Shuffle)) },
                new[] { Quest("d3q1", Match, 40, 30, Gold(50)), Quest("d3q2", Play, 2, 30, Booster(BoosterIds.Shuffle)),
                        Quest("d3q3", Win, 1, 30, Gold(50)), Quest("d3q4", Use, 2, 50, Booster(BoosterIds.Undo)) },
                new[] { Quest("d4q1", Match, 45, 30, Gold(50)), Quest("d4q2", Win, 1, 40, Gold(75)),
                        Quest("d4q3", Craft, 1, 40, Booster(BoosterIds.Reserve)), Quest("d4q4", Use, 1, 50, Booster(BoosterIds.Shuffle)) },
                new[] { Quest("d5q1", Match, 50, 40, Gold(75)), Quest("d5q2", Win, 1, 40, Booster(BoosterIds.MagicMatch)),
                        Quest("d5q3", Sell, 2, 50, Gold(75)), Quest("d5q4", Use, 2, 50, Booster(BoosterIds.Undo)) },
                new[] { Quest("d6q1", Match, 60, 50, Gold(75)), Quest("d6q2", Win, 1, 40, Gold(75)),
                        Quest("d6q3", Craft, 2, 50, Booster(BoosterIds.Reserve)), Quest("d6q4", Use, 2, 60, Booster(BoosterIds.Shuffle)) },
                new[] { Quest("d7q1", Match, 70, 60, Gold(100)), Quest("d7q2", Win, 1, 50, Gold(100)),
                        Quest("d7q3", Sell, 3, 60, Booster(BoosterIds.ExtraSlot)), Quest("d7q4", Use, 3, 70, Booster(BoosterIds.Reserve)) }
            };
            foreach (DailyTaskDefinition[] quests in days)
                config.taskDays.Add(new DailyTaskDay { tasks = new List<DailyTaskDefinition>(quests) });

            config.milestones.Add(new FlowerMilestone { flowers = 100, reward = Gold(100) });
            config.milestones.Add(new FlowerMilestone { flowers = 285, reward = Booster(BoosterIds.Reserve) });
            config.milestones.Add(new FlowerMilestone { flowers = 590, reward = Booster(BoosterIds.Shuffle) });
            config.milestones.Add(new FlowerMilestone { flowers = 810, reward = Booster(BoosterIds.ExtraSlot) });
            config.milestones.Add(new FlowerMilestone { flowers = 1100, reward = Booster(BoosterIds.MagicMatch) });
            // Nhiệm vụ chưa làm được (chưa mở Booster/Workshop) đổi thành Ghép 15 Tile, giữ điểm và thưởng (mục 1).
            config.fallbackTaskType = DailyTaskType.MatchTiles;
            config.fallbackTaskTarget = 15;
            return config;
        }

        private static List<BoosterDefinition> BuildBoosters()
        {
            return new List<BoosterDefinition>
            {
                Booster(BoosterIds.Undo, "Undo", 6, 60, "ICO_Booster_Undo",
                    "Đưa Tile vừa chọn từ Tray về lại Board. Không hoàn tác Tile đã ghép.",
                    "Đưa Tile vừa chọn\ntừ Tray về lại Board!"),
                Booster(BoosterIds.Shuffle, "Shuffle", 7, 120, "ICO_Booster_Shuffle",
                    "Xáo loại Herb của mọi Tile trên Board, kể cả Tile bị che. Vị trí Tile giữ nguyên.",
                    "Xáo trộn các Tile\ncòn lại trên Board!"),
                Booster(BoosterIds.Reserve, "Reserve", 8, 300, "ICO_Booster_Reserve",
                    "Cất 3 Tile ngoài cùng bên phải của Tray sang khu Reserve. Chạm Tile trong Reserve để đưa lại Tray.",
                    "Cất tối đa 3 Tile\nvào khu Reserve!"),
                Booster(BoosterIds.MagicMatch, "Magic Match", 9, 240, "ICO_Booster_MagicMatch",
                    "Tự động hoàn thành một bộ Match 3, lấy cả Tile bị che. Nhận Herb như ghép thường.",
                    "Tự động ghép\nmột bộ 3 Tile!"),
                Booster(BoosterIds.ExtraSlot, "Extra Slot", 10, 450, "ICO_Booster_ExtraSlot",
                    "Tray tăng từ 7 lên 8 ô đến hết Level. Mỗi Level dùng 1 lần.",
                    "Thêm 1 ô chứa\ncho Tray!")
            };
        }

        private static HerbDefinition Herb(string id, string name, int unlockLevel, string iconFile) =>
            new HerbDefinition { id = id, displayName = name, unlockLevel = unlockLevel, icon = FindSprite(iconFile) };

        private static PotionDefinition Potion(string id, string name, int price, int unlockLevel, string iconFile,
            params (string herbId, int amount)[] ingredients) =>
            new PotionDefinition
            {
                id = id,
                displayName = name,
                sellPrice = price,
                unlockLevel = unlockLevel,
                icon = FindSprite(iconFile),
                // Ảnh Potion bị cắt nhiều mảnh; mảnh chính không cân giữa nên trên màn nhận Potion lọ lệch khỏi vầng sáng.
                fullIcon = UiArt.FullFrame(FindSprite(iconFile)),
                ingredients = ingredients.Select(i => new IngredientAmount { herbId = i.herbId, amount = i.amount }).ToList()
            };

        /// <summary>unlockText = dòng mô tả trên màn mở khóa Booster (dịch tiếng Việt từ Figma màn 09–13, người dùng 01/12/2026).</summary>
        private static BoosterDefinition Booster(string id, string name, int unlockLevel, int price, string iconFile, string description,
            string unlockText) =>
            new BoosterDefinition
            {
                id = id, displayName = name, unlockLevel = unlockLevel, price = price, amountPerPurchase = 3,
                description = description,
                unlockText = unlockText,
                icon = FindSprite(iconFile)
            };

        /// <summary>Tìm Sprite đầu tiên trong file ảnh có tên chỉ định ở Assets/Art. Trả về null và cảnh báo nếu không có.</summary>
        /// <summary>
        /// Ranking: chỉ người chơi thật (người dùng bỏ người chơi ảo 03/12/2026). 8 avatar có sẵn dùng cho người chơi thật khác.
        /// </summary>
        private static RankingConfig BuildRanking()
        {
            Sprite[] avatars =
            {
                UiArt.Load(UiArt.AvatarLuna), UiArt.Load(UiArt.AvatarFlora), UiArt.Load(UiArt.AvatarMilo), UiArt.Load(UiArt.AvatarIvy),
                UiArt.Load(UiArt.AvatarNova), UiArt.Load(UiArt.AvatarHazel), UiArt.Load(UiArt.AvatarFinn), UiArt.Load(UiArt.AvatarAria)
            };
            for (int i = 0; i < avatars.Length; i++)
                if (avatars[i] == null) Debug.LogWarning($"[GameDatabase] Ranking: thiếu ảnh avatar thứ {i + 1} trong {UiArt.AvatarFolder}.");
            var config = new RankingConfig { leaderboardId = "level_ranking", rowCount = 30, playerAvatar = FindSprite("AVT_Witch_Blonde_Framed") };
            config.avatars.AddRange(avatars.Where(a => a != null));
            return config;
        }

        public static Sprite FindSprite(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return null;
            foreach (string guid in AssetDatabase.FindAssets(fileName + " t:Texture2D", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) != fileName) continue;
                // Ảnh trong Art đang để Sprite Mode = Multiple và bị Unity tự cắt thành nhiều mảnh nhỏ;
                // lấy mảnh lớn nhất (toàn bộ hình) thay vì mảnh đầu tiên.
                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                    .Where(s => !s.name.EndsWith(UiArt.FullFrameSuffix)).ToArray(); // mảnh toàn ảnh chỉ dùng cho UI Figma
                Sprite sprite = sprites.OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
                if (sprites.Length > 1)
                    Debug.Log($"[GameDatabase] '{fileName}' có {sprites.Length} mảnh Sprite, dùng mảnh lớn nhất '{sprite?.name}'.");
                if (sprite != null) return sprite;
                Debug.LogWarning($"[GameDatabase] '{path}' không có Sprite (kiểm tra Texture Type = Sprite).");
                return null;
            }
            Debug.LogWarning($"[GameDatabase] Không tìm thấy ảnh '{fileName}' trong {ArtFolder}.");
            return null;
        }
    }
}
