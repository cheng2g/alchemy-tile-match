using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Art UI lấy từ Figma (Giai đoạn 6.3) và art có sẵn trong Assets/Art.
    /// Ảnh Figma xuất ở tỉ lệ 2x vào Assets/Art/UI/Figma/. Configure() cài import Sprite (Single) và viền 9-slice cho nút viên thuốc.
    /// Thiếu ảnh nào thì builder dùng khung mặc định của Unity như trước.
    /// </summary>
    public static class UiArt
    {
        public const string Folder = "Assets/Art/UI/Figma";
        public const string Tile = Folder + "/UI_Tile_Normal.png";
        public const string Tray = Folder + "/UI_Tray_SevenSlots.png";
        /// <summary>Tray 8 ô cho Extra Slot (Figma 516:11296, 2x), ô thứ 8 có chữ "+1".</summary>
        public const string TrayEightSlots = Folder + "/UI_Tray_EightSlots.png";
        public const string BackButton = Folder + "/UI_Button_Back.png";
        public const string SettingsButton = Folder + "/UI_Button_Settings.png";
        public const string CloseButton = Folder + "/UI_Button_Close.png";
        public const string PillTeal = Folder + "/UI_Button_PillTeal.png";
        public const string PillRed = Folder + "/UI_Button_PillRed.png";
        public const string PillCream = Folder + "/UI_Button_PillCream.png";
        public const string SettingsToggleBack = Folder + "/UI_Settings_ToggleBack.png";
        public const string SettingsIconSound = Folder + "/UI_Settings_IconSound.png";
        public const string SettingsIconMusic = Folder + "/UI_Settings_IconMusic.png";
        public const string SettingsIconVibration = Folder + "/UI_Settings_IconVibration.png";
        public const string RecipesBook = Folder + "/ICO_Recipes_OpenBook.png";
        public const string ShopSectionFrame = Folder + "/UI_Shop_SectionFrame.png";
        public const string ShopCreamRibbon = Folder + "/UI_Shop_CreamRibbon.png";
        public const string ShopRefillRibbon = Folder + "/UI_Shop_RefillRibbon.png";
        public const string ShopDivider = Folder + "/UI_Shop_Divider.png";
        public const string CoinsBag = Folder + "/ICO_Coins_Pack_Bag.png";
        public const string UnlockAura = Folder + "/FX_Unlock_Aura.png";
        /// <summary>Khung vàng nền xanh của màn Booster Unlocked (ảnh xuất từ Figma "PNL_Booster_Unlock_Backplate", 1 sprite).</summary>
        public const string BoosterUnlockBackplate = Folder + "/UI_BoosterUnlock_Backplate.png";
        // ----- Login Reward và Daily Tasks (ảnh xuất từ Figma 02/12/2026) -----
        public const string EngagementFolder = Folder + "/Engagement";
        public const string LoginBoard = EngagementFolder + "/Login_PopupBoard.png";
        public const string RewardCoin = EngagementFolder + "/Reward_Coin.png";
        public const string RewardUndo = EngagementFolder + "/Reward_Undo.png";
        public const string RewardShuffle = EngagementFolder + "/Reward_Shuffle.png";
        public const string RewardReserve = EngagementFolder + "/Reward_Reserve.png";
        public const string RewardMagicMatch = EngagementFolder + "/Reward_MagicMatch.png";
        public const string RewardExtraSlot = EngagementFolder + "/Reward_ExtraSlot.png";
        public const string DailyHeader = EngagementFolder + "/Daily_Header.png";
        public const string DailyGarden = EngagementFolder + "/Daily_Garden.png";
        public const string DailyShelf = EngagementFolder + "/Daily_Shelf.png";
        public const string DailyFlowerBadge = EngagementFolder + "/Daily_FlowerBadge.png";
        public const string DailyFlowerReward = EngagementFolder + "/Daily_FlowerReward.png";
        public const string QuestTiles = EngagementFolder + "/Quest_Tiles.png";
        public const string QuestBackpack = EngagementFolder + "/Quest_Backpack.png";
        public const string QuestScroll = EngagementFolder + "/Quest_Scroll.png";
        public const string DayPennant = EngagementFolder + "/Day_Pennant.png";
        public const string DayPennantCurrent = EngagementFolder + "/Day_PennantCurrent.png";
        public const string ArrowMore = Folder + "/UI_Arrow_More.png";
        public const string SlotEmpty = Folder + "/UI_Workshop_SlotEmpty.png";
        public const string InventoryBag = Folder + "/ICO_Inventory_Bag.png";
        /// <summary>Nền nút tắt bên phải xuất từ Figma (ảnh BTN_SideMenu_Backplate cũ lệch so với bản Figma dùng).</summary>
        public const string SideMenuBackplate = Folder + "/UI_SideMenu_Backplate.png";
        /// <summary>Thanh Loading xuất từ Figma "Loading / Polished gold and aqua progress" (2x): khung vàng + rãnh xanh đậm.</summary>
        public const string LoadingFrame = Folder + "/UI_Loading_Frame.png";
        /// <summary>Phần chạy xanh ngọc (kèm quầng sáng 10 px mỗi phía), kéo giãn ngang theo tiến trình.</summary>
        public const string LoadingFill = Folder + "/UI_Loading_Fill.png";
        public const string LoadingGloss = Folder + "/UI_Loading_Gloss.png";
        public const string LoadingLeadingEdge = Folder + "/UI_Loading_LeadingEdge.png";
        public const string LoadingSparkles = Folder + "/UI_Loading_Sparkles.png";
        /// <summary>Logo game trên màn Loading: ảnh gốc của Figma "Art / Logo" (284:5460), 1536 × 1024, nền trong suốt.</summary>
        public const string LoadingLogo = Folder + "/UI_Loading_Logo.png";
        // ----- Ranking (Figma "Ranking / Global leaderboard"): avatar người chơi ảo và cúp top 3 -----
        public const string AvatarFolder = "Assets/Art/Avatar";
        public const string AvatarLuna = AvatarFolder + "/Luna the pink moon witch.png";
        public const string AvatarFlora = AvatarFolder + "/Flora the Forest Elf-3.png";
        public const string AvatarMilo = AvatarFolder + "/Milo the Smiling Starry Wizard-4.png";
        public const string AvatarIvy = AvatarFolder + "/Ivy the Cheerful Alchemist-1.png";
        public const string AvatarNova = AvatarFolder + "/Nova the cheerful star witch-8.png";
        public const string AvatarHazel = AvatarFolder + "/Hazel the cheerful herbalist-6.png";
        public const string AvatarFinn = AvatarFolder + "/Finn, the cheerful alchemist-7.png";
        public const string AvatarAria = AvatarFolder + "/Aria, the violet-haired witch-5.png";
        public const string TrophyGold = AvatarFolder + "/Blank gold leaderboard trophy-11.png";
        public const string TrophySilver = AvatarFolder + "/Silver leaderboard trophy cup-9.png";
        public const string TrophyBronze = AvatarFolder + "/Polished bronze leaderboard trophy cup-10.png";

        /// <summary>Phần chạy (930 × 122, 2x): giữ nguyên đầu bo tròn + quầng sáng (61 px) khi kéo giãn.</summary>
        private static readonly Vector4 LoadingFillBorder = new Vector4(61f, 0f, 61f, 0f);
        /// <summary>Vệt bóng (846 × 24, 2x): đầu bo tròn 12 px.</summary>
        private static readonly Vector4 LoadingGlossBorder = new Vector4(12f, 0f, 12f, 0f);
        public const string PopupPanel = "Assets/Art/Panel/PNL_ConfirmLeave.png";
        public const string PlayButton = "Assets/Art/Button/BTN_Home_Play_Backplate.png";
        public const string LoadingBackground = "Assets/Art/Background/BG_Loading_Master.png";
        /// <summary>Nền nút Booster KHÔNG có số (cần người dùng tạo; ảnh Figma hiện có dính số "3").</summary>
        public const string BoosterBase = "Assets/Art/Button/BTN_Booster_Base.png";

        /// <summary>Ảnh nút viên thuốc xuất ở 2x: viền trái/phải và trên/dưới (pixel) giữ nguyên khi kéo giãn.</summary>
        private static readonly Vector4 PillBorder = new Vector4(125f, 60f, 125f, 60f);

        /// <summary>Khung mục Shop (ảnh 2x 1682 × 520): viền 9-slice.</summary>
        private static readonly Vector4 SectionBorder = new Vector4(90f, 90f, 90f, 90f);

        /// <summary>Hệ số pixelsPerUnitMultiplier cho ảnh 2x khi dùng Image.Type.Sliced.</summary>
        public const float SlicedMultiplier = 2f;

        /// <summary>Cài import cho các ảnh UI Figma: Sprite Single, có mipmap (xem ConfigureQuality); nút viên thuốc có viền 9-slice.</summary>
        public static void Configure()
        {
            foreach (string path in new[] { Tile, Tray, TrayEightSlots, BackButton, SettingsButton, CloseButton, PillTeal, PillRed, PillCream,
                         SettingsToggleBack, SettingsIconSound, SettingsIconMusic, SettingsIconVibration, RecipesBook, ShopSectionFrame,
                         ShopCreamRibbon, ShopRefillRibbon, ShopDivider, CoinsBag, UnlockAura, BoosterUnlockBackplate, ArrowMore, SlotEmpty, InventoryBag, SideMenuBackplate,
                         LoadingFrame, LoadingFill, LoadingGloss, LoadingLeadingEdge, LoadingSparkles, LoadingLogo,
                         LoginBoard, RewardCoin, RewardUndo, RewardShuffle, RewardReserve, RewardMagicMatch, RewardExtraSlot,
                         DailyHeader, DailyGarden, DailyShelf, DailyFlowerBadge, DailyFlowerReward,
                         QuestTiles, QuestBackpack, QuestScroll, DayPennant, DayPennantCurrent,
                         AvatarLuna, AvatarFlora, AvatarMilo, AvatarIvy, AvatarNova, AvatarHazel, AvatarFinn, AvatarAria,
                         TrophyGold, TrophySilver, TrophyBronze })
            {
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                {
                    Debug.LogWarning($"[UiArt] Không tìm thấy {path}.");
                    continue;
                }
                bool pill = path == PillTeal || path == PillRed || path == PillCream;
                bool frame = path == ShopSectionFrame;
                Vector4? border = pill ? PillBorder : frame ? SectionBorder
                    : path == LoadingFill ? LoadingFillBorder : path == LoadingGloss ? LoadingGlossBorder : (Vector4?)null;
                bool changed = importer.textureType != TextureImporterType.Sprite ||
                               importer.spriteImportMode != SpriteImportMode.Single ||
                               (border.HasValue && importer.spriteBorder != border.Value);
                if (!changed) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                if (border.HasValue) importer.spriteBorder = border.Value;
                importer.SaveAndReimport();
            }
            ConfigureQuality();
        }

        /// <summary>
        /// Chất lượng hiển thị cho mọi ảnh trong Assets/Art (người dùng 30/11/2026: ảnh bị vỡ răng cưa).
        /// Ảnh nguồn lớn (icon 1254 px) hiển thị chỉ ~100 px: bật Mip Maps (lọc Kaiser cho nét) + Trilinear để thu nhỏ mịn,
        /// nén chất lượng cao. Chỉ đổi cài đặt import (.meta), không sửa ảnh gốc.
        /// </summary>
        public static void ConfigureQuality()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                if (importer.textureType != TextureImporterType.Sprite) continue;
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings(AndroidPlatform);
                int androidMaxSize = path.Contains("/Background/") ? AndroidBackgroundMaxSize : AndroidMaxSize;
                // Nút viên thuốc 9-slice không dùng Mip Maps: ở nút nhỏ (− / + khi bán Potion) đoạn giữa bị ép rất hẹp,
                // GPU lấy mip mờ và hiện vạch sẫm giữa nút (người dùng 08/12/2026).
                bool mipmaps = path != PillTeal && path != PillRed && path != PillCream;
                FilterMode filter = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
                bool changed = importer.mipmapEnabled != mipmaps || importer.mipmapFilter != TextureImporterMipFilter.KaiserFilter ||
                               importer.filterMode != filter ||
                               importer.textureCompression != TextureImporterCompression.CompressedHQ ||
                               !android.overridden || android.format != AndroidTextureFormat || android.maxTextureSize != androidMaxSize;
                if (!changed) continue;
                importer.mipmapEnabled = mipmaps;
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                importer.filterMode = filter;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                android.overridden = true;
                android.format = AndroidTextureFormat;
                android.maxTextureSize = androidMaxSize;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
        }

        private const string AndroidPlatform = "Android";

        /// <summary>
        /// Ảnh trên Android (04/12/2026: APK 258 MB). Unity chỉ nén ảnh có Mip Maps khi kích thước là lũy thừa 2
        /// ("Only POT texture can be compressed if mip-maps are enabled"), nên ảnh 1254 px bị lưu RGBA32 không nén.
        /// Giới hạn 1024 px trên Android: ảnh vuông 1254 thu về 1024×1024 (lũy thừa 2) và được nén ASTC 6x6, giữ Mip Maps;
        /// ảnh không vuông chỉ nhỏ lại (vẫn RGBA32). Ảnh nền màn hình giữ 2048. Ảnh gốc và bản PC không đổi.
        /// </summary>
        private const TextureImporterFormat AndroidTextureFormat = TextureImporterFormat.ASTC_6x6;
        private const int AndroidMaxSize = 1024;
        private const int AndroidBackgroundMaxSize = 2048;

        /// <summary>Hậu tố tên mảnh Sprite phủ toàn ảnh (thêm vào ảnh Sprite Mode = Multiple).</summary>
        public const string FullFrameSuffix = "_FullFrame";

        /// <summary>
        /// Ảnh trong Assets/Art để Sprite Mode = Multiple, Unity tự cắt sát hình (bỏ lề trong suốt không đều), nên đặt vào khung
        /// Figma thì hình to hơn và lệch (người dùng 30/11/2026: icon thanh điều hướng lệch). Trả về mảnh phủ toàn ảnh giống Figma,
        /// tạo thêm mảnh "_FullFrame" nếu chưa có (chỉ thêm vào .meta, giữ nguyên các mảnh cũ và ảnh gốc).
        /// </summary>
        public static Sprite FullFrame(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return sprite;
            Texture2D texture = sprite.texture;
            if (sprite.rect.width >= texture.width - 1 && sprite.rect.height >= texture.height - 1) return sprite;
            string path = AssetDatabase.GetAssetPath(texture);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.spriteImportMode != SpriteImportMode.Multiple)
                return sprite;
            string fullName = System.IO.Path.GetFileNameWithoutExtension(path) + FullFrameSuffix;
            Sprite existing = FindByName(path, fullName);
            if (existing != null) return existing;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var rects = new System.Collections.Generic.List<SpriteRect>(provider.GetSpriteRects())
            {
                new SpriteRect
                {
                    name = fullName,
                    rect = new Rect(0f, 0f, width, height),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = GUID.Generate()
                }
            };
            provider.SetSpriteRects(rects.ToArray());
            var nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameProvider != null)
            {
                var pairs = new System.Collections.Generic.List<SpriteNameFileIdPair>(nameProvider.GetNameFileIdPairs());
                pairs.Add(new SpriteNameFileIdPair(fullName, rects[rects.Count - 1].spriteID));
                nameProvider.SetNameFileIdPairs(pairs);
            }
            provider.Apply();
            importer.SaveAndReimport();
            Sprite created = FindByName(path, fullName);
            if (created == null) Debug.LogWarning($"[UiArt] Không tạo được mảnh toàn ảnh cho {path}.");
            return created != null ? created : sprite;
        }

        private static Sprite FindByName(string path, string spriteName)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite && sprite.name == spriteName) return sprite;
            return null;
        }

        /// <summary>Nạp Sprite (lấy mảnh lớn nhất nếu ảnh bị cắt nhiều mảnh). Trả về null nếu không có.</summary>
        public static Sprite Load(string path)
        {
            Sprite best = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite && !sprite.name.EndsWith(FullFrameSuffix) && (best == null || sprite.rect.width * sprite.rect.height > best.rect.width * best.rect.height))
                    best = sprite;
            return best;
        }
    }
}
