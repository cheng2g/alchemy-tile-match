using System.IO;
using UnityEditor;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Tạo các khung UI đơn giản (bo góc, viền, gradient) đúng màu và bán kính đọc từ Figma, lưu thành PNG 9-slice
    /// trong Assets/Art/UI/Generated. Dùng cho những khung mà ảnh xuất từ Figma dính sẵn chữ hoặc số (ô pha chế, nền nút Booster...).
    /// File trong thư mục này do công cụ tạo, được ghi đè mỗi lần chạy.
    /// </summary>
    public static class ProceduralUiSprites
    {
        public const string Folder = "Assets/Art/UI/Generated";

        public const string SlotFilled = Folder + "/UI_Gen_SlotFilled.png";
        public const string StockCell = Folder + "/UI_Gen_StockCell.png";
        public const string FrameGold = Folder + "/UI_Gen_FrameGoldTealCream.png";
        public const string ResourceBody = Folder + "/UI_Gen_ResourceBody.png";
        public const string InventoryCell = Folder + "/UI_Gen_InventoryCell.png";
        public const string InventoryPanel = Folder + "/UI_Gen_InventoryPanel.png";
        public const string TabSelected = Folder + "/UI_Gen_TabSelected.png";
        public const string TabNormal = Folder + "/UI_Gen_TabNormal.png";
        public const string NavCard = Folder + "/UI_Gen_NavCard.png";
        /// <summary>Nền thanh điều hướng (Figma "Navigation / Gold rim" + "Teal surface"), 2x.</summary>
        public const string NavBar = Folder + "/UI_Gen_NavBar.png";
        public const string CreamBadge = Folder + "/UI_Gen_CreamBadge.png";
        public const string HeaderPill = Folder + "/UI_Gen_HeaderPill.png";
        public const string BoosterBase = Folder + "/UI_Gen_BoosterBase.png";
        public const string RedBadge = Folder + "/UI_Gen_RedBadge.png";
        public const string GreenPlus = Folder + "/UI_Gen_GreenPlus.png";
        public const string CreamCircle = Folder + "/UI_Gen_CreamCircle.png";
        /// <summary>Tam giác vàng bo tròn của nút Chơi (Figma "Icon / Play triangle (level)"), 90 × 99 đơn vị Figma, vẽ 3x.</summary>
        public const string PlayTriangle = Folder + "/UI_Gen_PlayTriangle.png";
        /// <summary>Bông hoa cắt từ ảnh nền nút Chơi, đặt đè lên tam giác (Figma "Decor / Flower on top").</summary>
        public const string PlayFlower = Folder + "/UI_Gen_PlayFlower.png";
        /// <summary>Túi xu cắt từ ảnh Figma ICO_Coins_Pack_Bag (ảnh gốc gồm 4 icon; Figma chỉ hiện góc trên-trái).</summary>
        public const string CoinsBagCrop = Folder + "/UI_Gen_CoinsBag.png";
        /// <summary>Ổ khóa nhỏ cho tab điều hướng chưa mở (vàng viền nâu, theo phong cách bo tròn của game).</summary>
        public const string LockIcon = Folder + "/UI_Gen_Lock.png";
        /// <summary>Hình chữ nhật bo góc trắng 9-slice, tô màu bằng Image.color (khung, thẻ, thanh của Login Reward / Daily Tasks).</summary>
        public const string RoundRect = Folder + "/UI_Gen_RoundRect.png";
        /// <summary>Vòng tròn xanh lá có dấu tích trắng (thẻ ngày / nhiệm vụ đã nhận).</summary>
        public const string CheckBadge = Folder + "/UI_Gen_CheckBadge.png";
        /// <summary>Dấu tích xanh lá viền tối (tab ngày đã nhận hết thưởng).</summary>
        public const string CheckMark = Folder + "/UI_Gen_CheckMark.png";
        /// <summary>Bàn tay chỉ của hướng dẫn chơi: đầu ngón trỏ ở (0.38, 0.95) của ảnh.</summary>
        public const string HandPointer = Folder + "/UI_Gen_HandPointer.png";
        // ----- Ranking (Figma "UI / Ranking / Row": 850 × 110, bo 30, viền #fff7cc 4 px, gradient dọc) — ảnh 2x -----
        public const string RankRowGold = Folder + "/UI_Gen_RankRowGold.png";
        public const string RankRowSilver = Folder + "/UI_Gen_RankRowSilver.png";
        public const string RankRowBronze = Folder + "/UI_Gen_RankRowBronze.png";
        public const string RankRowRegular = Folder + "/UI_Gen_RankRowRegular.png";
        public const string RankRowYou = Folder + "/UI_Gen_RankRowYou.png";
        /// <summary>Viền vàng avatar (Figma "Avatar / Gold rim" #ebad45, 102 × 102, bo 26).</summary>
        public const string RankAvatarRim = Folder + "/UI_Gen_RankAvatarRim.png";
        /// <summary>Nền dòng "You" ghim đáy (Figma "Backing / Pinned player row": #0f2e2b 90%, viền #f2c759 90% 3 px, bo 30).</summary>
        public const string RankPinnedBacking = Folder + "/UI_Gen_RankPinnedBacking.png";
        /// <summary>Lớp mờ cuối danh sách (Figma "Fade / Bottom of list": #0f2e2b 0% → 85%).</summary>
        public const string RankFade = Folder + "/UI_Gen_RankFade.png";
        /// <summary>Thanh cuộn (Figma "Scroll / Track" #856e3d, "Scroll / Thumb" #ffde87, rộng 7, bo 3).</summary>
        public const string RankScrollTrack = Folder + "/UI_Gen_RankScrollTrack.png";
        public const string RankScrollThumb = Folder + "/UI_Gen_RankScrollThumb.png";
        /// <summary>Viền 9-slice của ảnh dòng Ranking (pixel ảnh 2x).</summary>
        public const float RankRowBorder = 68f;
        /// <summary>Bán kính góc (pixel ảnh) của RoundRect; Image.pixelsPerUnitMultiplier = RoundRectCorner / bán kính cần (px Canvas).</summary>
        public const float RoundRectCorner = 56f;

        private struct Layer
        {
            public float Left, Top, Right, Bottom, Radius, Border;
            public Color FillTop, FillBottom, BorderColor;

            public Layer(float inset, float radius, Color top, Color bottom, float border = 0f, Color borderColor = default)
            {
                Left = Top = Right = Bottom = inset;
                Radius = radius;
                FillTop = top;
                FillBottom = bottom;
                Border = border;
                BorderColor = borderColor;
            }
        }

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        [MenuItem("Tools/Alchemy Tile Match/Generate UI Frames", priority = 13)]
        public static void GenerateAll()
        {
            Directory.CreateDirectory(Folder);
            // Ô pha chế đã có Herb (Figma "Ingredient slot": viền vàng #d9a845 6px, gradient #05917a → #054d45, bo 40) — 2x.
            Write(SlotFilled, 200, 200, 60, new Layer(0, 80, Hex("#d9a845"), Hex("#d9a845")),
                new Layer(12, 70, Hex("#05917a"), Hex("#054d45")));
            // Ô nguyên liệu trong kho (Figma "Ingredient / Stock": nền #267d69, viền #d9a845 4px, bo 28) — 2x.
            Write(StockCell, 160, 160, 56, new Layer(0, 56, Hex("#d9a845"), Hex("#d9a845")),
                new Layer(8, 48, Hex("#267d69"), Hex("#267d69")));
            // Khung 3 lớp vàng / xanh / kem (Figma "Frame / Gold, Teal, Cream").
            Write(FrameGold, 200, 200, 80,
                new Layer(0, 52, Hex("#ffde73"), Hex("#ffde73")),
                new Layer(5, 47, Hex("#d9a845"), Hex("#d9a845")),
                new Layer(10, 43, Hex("#fff5cf"), Hex("#fff5cf")),
                new Layer(12, 41, Hex("#0a5c4f"), Hex("#0a5c4f")),
                new Layer(22, 34, Hex("#d9a845"), Hex("#d9a845")),
                new Layer(25, 31, Hex("#fff5cf"), Hex("#fff5cf")));
            // Thân ô Life / Gold (Figma "Resource / Rim + Body").
            Write(ResourceBody, 160, 120, 50, new Layer(0, 40, Hex("#ffe7a3"), Hex("#e8b85a")),
                new Layer(6, 34, Hex("#1d5e55"), Hex("#123f3a")));
            // Ô Inventory (Figma "15/16 Inventory": nền xanh lá nhạt, viền nhạt).
            Write(InventoryCell, 120, 120, 40, new Layer(0, 26, Hex("#c9dfb0"), Hex("#c9dfb0")),
                new Layer(3, 23, Hex("#e8f2d6"), Hex("#d3e6bc")));
            // Khung lớn Inventory: viền vàng, nền kem.
            Write(InventoryPanel, 200, 200, 70, new Layer(0, 46, Hex("#f2c45c"), Hex("#d9a845")),
                new Layer(8, 40, Hex("#2a6b5f"), Hex("#2a6b5f")),
                new Layer(14, 34, Hex("#fbf3d8"), Hex("#f4e9c4")));
            // Tab đang chọn (kem) và tab thường (xanh đậm).
            Write(TabSelected, 160, 120, 50, new Layer(0, 40, Hex("#f2c45c"), Hex("#c98f2e")),
                new Layer(6, 34, Hex("#fff8df"), Hex("#f3e4b8")));
            Write(TabNormal, 160, 120, 50, new Layer(0, 40, Hex("#f2c45c"), Hex("#c98f2e")),
                new Layer(6, 34, Hex("#1f5a52"), Hex("#123f3a")));
            // Tab điều hướng thường (Figma "Tab / Rim + Teal": rim #8cddc5, gradient #83e8cf → #075c59, bo 27) — 2x.
            // Thanh điều hướng: viền vàng bo 52 (gradient #fff6c9 → #de9b25), mặt xanh bo 46 lùi 8 px (#66cbb2 → #175d5b) — 2x.
            Write(NavBar, 400, 300, 120, new Layer(0, 104, Hex("#ffe07b"), Hex("#de9b25")) { Bottom = 0 },
                new Layer(0, 92, Hex("#66cbb2"), Hex("#175d5b")) { Top = 16 });
            Write(NavCard, 180, 180, 64, new Layer(0, 54, Hex("#125651"), Hex("#125651")),
                new Layer(2, 52, Hex("#b9f4dc"), Hex("#8cddc5")),
                new Layer(10, 46, Hex("#83e8cf"), Hex("#075c59")));
            // Nhãn kem (nhãn Level, "Đã thu thập").
            Write(CreamBadge, 160, 100, 46, new Layer(0, 34, Hex("#e0b863"), Hex("#c99a45")),
                new Layer(4, 30, Hex("#fff6dc"), Hex("#f6e7bd")));
            // Dải tiêu đề xanh viền vàng (Figma "Ingredients / Header").
            Write(HeaderPill, 180, 110, 52, new Layer(0, 50, Hex("#ffe08a"), Hex("#d9a845")),
                new Layer(6, 44, Hex("#14776a"), Hex("#0a4f46")));
            // Nền nút Booster KHÔNG có số (Figma "Gameplay/Booster/Base": viền vàng, mặt xanh, bo tròn).
            Write(BoosterBase, 200, 200, 70, new Layer(0, 46, Hex("#b97a22"), Hex("#8a5512")),
                new Layer(0, 46, Hex("#fff1c2"), Hex("#f5d58a")) { Bottom = 10 },
                new Layer(8, 40, Hex("#f6c552"), Hex("#d99a2c")) { Bottom = 18 },
                new Layer(18, 32, Hex("#3fc1a6"), Hex("#0d6a5c")) { Bottom = 28 });
            Write(RedBadge, 96, 96, 0, new Layer(0, 48, Hex("#ffd36a"), Hex("#e8a93a")),
                new Layer(6, 42, Hex("#ef4b4b"), Hex("#b8141c")));
            Write(GreenPlus, 96, 96, 0, new Layer(0, 22, Hex("#fff3cb"), Hex("#e8cf8e")),
                new Layer(5, 17, Hex("#6cc04a"), Hex("#3f8c2a")));
            Write(CreamCircle, 128, 128, 0, new Layer(0, 64, Hex("#fff5cf"), Hex("#f1dfa6")));
            WritePlayTriangle(PlayTriangle);
            WritePlayFlower(PlayFlower);
            WriteLock(LockIcon, 96, 112);
            Write(RoundRect, 128, 128, RoundRectCorner, new Layer(0, RoundRectCorner, Color.white, Color.white));
            WriteCheck(CheckBadge, 96, true);
            WriteCheck(CheckMark, 96, false);
            WriteHand(HandPointer, 192);
            WriteRankingSprites();
            CropFromTop(UiArt.CoinsBag, CoinsBagCrop, 50, 0, 580, 620);
            AssetDatabase.Refresh();
            Configure();
            Debug.Log($"[ProceduralUiSprites] Đã tạo khung UI trong {Folder}.");
        }

        /// <summary>Chỉ tạo lại 2 ảnh của nút Chơi ở Home (không đụng các khung UI khác).</summary>
        public static void GeneratePlayButtonSprites()
        {
            Directory.CreateDirectory(Folder);
            WritePlayTriangle(PlayTriangle);
            WritePlayFlower(PlayFlower);
            AssetDatabase.Refresh();
            SetBorder(PlayTriangle, 0);
            SetBorder(PlayFlower, 0);
        }

        /// <summary>Cài import Sprite Single + viền 9-slice cho các ảnh vừa tạo.</summary>
        public static void Configure()
        {
            SetBorder(SlotFilled, 60);
            SetBorder(StockCell, 56);
            SetBorder(FrameGold, 80);
            SetBorder(ResourceBody, 50);
            SetBorder(InventoryCell, 40);
            SetBorder(InventoryPanel, 70);
            SetBorder(TabSelected, 50);
            SetBorder(TabNormal, 50);
            SetBorder(NavCard, 64);
            SetBorder(NavBar, 120);
            SetBorder(CreamBadge, 46);
            SetBorder(HeaderPill, 52);
            SetBorder(BoosterBase, 70);
            SetBorder(RedBadge, 0);
            SetBorder(GreenPlus, 0);
            SetBorder(CreamCircle, 0);
            SetBorder(PlayTriangle, 0);
            SetBorder(PlayFlower, 0);
            SetBorder(CoinsBagCrop, 0);
            SetBorder(LockIcon, 0);
            SetBorder(RoundRect, RoundRectCorner);
            SetBorder(CheckBadge, 0);
            SetBorder(CheckMark, 0);
            SetBorder(HandPointer, 0);
            foreach (string row in new[] { RankRowGold, RankRowSilver, RankRowBronze, RankRowRegular, RankRowYou })
                SetBorder(row, RankRowBorder);
            SetBorder(RankAvatarRim, 0);
            SetBorder(RankPinnedBacking, RankRowBorder);
            SetBorder(RankFade, 0);
            SetBorder(RankScrollTrack, 6);
            SetBorder(RankScrollThumb, 6);
        }

        /// <summary>Ảnh cho màn Ranking (Figma "Ranking / Global leaderboard"), vẽ ở 2x.</summary>
        private static void WriteRankingSprites()
        {
            Color rim = Hex("#fff7cc");
            void Row(string path, string top, string bottom) =>
                Write(path, 400, 220, RankRowBorder, new Layer(0, 60, Hex(top), Hex(bottom), 8, rim));
            Row(RankRowGold, "#fff5a3", "#ffc928");
            Row(RankRowSilver, "#f2faff", "#a9c6e7");
            Row(RankRowBronze, "#ffe3bf", "#ffad68");
            Row(RankRowRegular, "#fff9eb", "#ffe9bb");
            Row(RankRowYou, "#7bffe1", "#16d5b6");
            Write(RankAvatarRim, 204, 204, 0, new Layer(0, 52, Hex("#ebad45"), Hex("#ebad45")));
            Color backing = new Color(15f / 255f, 46f / 255f, 43f / 255f, 0.9f);
            Write(RankPinnedBacking, 400, 284, RankRowBorder, new Layer(0, 60, backing, backing, 6, new Color(242f / 255f, 199f / 255f, 89f / 255f, 0.9f)));
            Write(RankFade, 8, 180, 0, new Layer(0, 0, new Color(15f / 255f, 46f / 255f, 43f / 255f, 0f), new Color(15f / 255f, 46f / 255f, 43f / 255f, 0.85f)));
            Write(RankScrollTrack, 14, 40, 6, new Layer(0, 6, Hex("#856e3d"), Hex("#856e3d")));
            Write(RankScrollThumb, 14, 40, 6, new Layer(0, 6, Hex("#ffde87"), Hex("#ffde87")));
        }

        /// <summary>Cắt vùng (x, y tính từ đỉnh, w, h) của ảnh nguồn ra file mới; ảnh nguồn giữ nguyên.</summary>
        private static void CropFromTop(string source, string target, int x, int yFromTop, int w, int h)
        {
            if (!File.Exists(source))
            {
                Debug.LogWarning($"[ProceduralUiSprites] Thiếu {source}, bỏ qua cắt ảnh.");
                return;
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(source));
            w = Mathf.Min(w, texture.width - x);
            h = Mathf.Min(h, texture.height - yFromTop);
            Color[] pixels = texture.GetPixels(x, texture.height - yFromTop - h, w, h);
            Object.DestroyImmediate(texture);
            Save(target, w, h, pixels);
        }

        private static void SetBorder(string path, float border)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.spriteBorder = new Vector4(border, border, border, border);
            importer.SaveAndReimport();
        }

        /// <summary>Vẽ các lớp hình chữ nhật bo góc chồng lên nhau (khử răng cưa 1px) và lưu PNG.</summary>
        private static void Write(string path, int width, int height, float sliceBorder, params Layer[] layers)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                Color result = Color.clear;
                float px = x + 0.5f, py = height - (y + 0.5f); // py: từ đỉnh xuống
                foreach (Layer layer in layers)
                {
                    float x0 = layer.Left, y0 = layer.Top, x1 = width - layer.Right, y1 = height - layer.Bottom;
                    float coverage = RoundedRectCoverage(px, py, x0, y0, x1, y1, layer.Radius);
                    if (coverage <= 0f) continue;
                    float t = Mathf.InverseLerp(y0, y1, py);
                    Color c = Color.Lerp(layer.FillTop, layer.FillBottom, t);
                    if (layer.Border > 0f)
                    {
                        float inner = RoundedRectCoverage(px, py, x0 + layer.Border, y0 + layer.Border, x1 - layer.Border,
                            y1 - layer.Border, Mathf.Max(0f, layer.Radius - layer.Border));
                        c = Color.Lerp(layer.BorderColor, c, inner);
                    }
                    c.a *= coverage;
                    result = Blend(result, c);
                }
                pixels[y * width + x] = result;
            }
            Save(path, width, height, pixels);
        }

        /// <summary>
        /// Tam giác vàng bo tròn (người dùng duyệt 08/12/2026): bóng đổ, viền nâu, mặt gradient vàng → cam, vệt sáng.
        /// Toạ độ theo đơn vị Figma trong nút 540 × 216; ảnh phủ vùng (133, 80) – (223, 179).
        /// </summary>
        private static void WritePlayTriangle(string path)
        {
            const int width = 270, height = 297;
            const float scale = 3f;
            Vector2 a = new Vector2(148f, 95f), b = new Vector2(208f, 128f), c = new Vector2(148f, 161f);
            Color rim = Hex("#9a4f0a"), top = Hex("#ffe869"), bottom = Hex("#ffa412");
            Color shadow = new Color(0f, 0.16f, 0.16f, 0.27f), shine = new Color(1f, 1f, 1f, 0.67f);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2(133f + (x + 0.5f) / scale, 80f + (height - (y + 0.5f)) / scale); // y: từ đỉnh xuống
                float d = TriangleDistance(p, a, b, c);
                float Cover(float distance) => Mathf.Clamp01(0.5f - distance * scale);
                Color col = WithAlpha(shadow, Cover(TriangleDistance(p - new Vector2(0f, 3f), a, b, c) - 15f));
                col = Blend(col, WithAlpha(rim, Cover(d - 15f)));
                col = Blend(col, WithAlpha(Color.Lerp(top, bottom, Mathf.InverseLerp(83.5f, 172.5f, p.y)), Cover(d - 11.5f)));
                col = Blend(col, WithAlpha(shine, Cover(DistanceToSegment(p, new Vector2(145f, 92f), new Vector2(164f, 101f)) - 1.75f)));
                pixels[y * width + x] = col;
            }
            Save(path, width, height, pixels);
        }

        /// <summary>Khoảng cách có dấu tới tam giác (âm = bên trong).</summary>
        private static float TriangleDistance(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float distance = Mathf.Min(DistanceToSegment(p, a, b), Mathf.Min(DistanceToSegment(p, b, c), DistanceToSegment(p, c, a)));
            float Side(Vector2 from, Vector2 to) => (to.x - from.x) * (p.y - from.y) - (to.y - from.y) * (p.x - from.x);
            float s1 = Side(a, b), s2 = Side(b, c), s3 = Side(c, a);
            bool inside = (s1 >= 0f && s2 >= 0f && s3 >= 0f) || (s1 <= 0f && s2 <= 0f && s3 <= 0f);
            return inside ? -distance : distance;
        }

        /// <summary>
        /// Cắt bông hoa khỏi ảnh nền nút Chơi bằng mặt nạ các hình tròn (cánh + nhụy); ảnh gốc giữ nguyên.
        /// Toạ độ tính trên ảnh gốc rộng 1983 px, tính từ đỉnh: vùng cắt (362, 576) – (548, 752).
        /// </summary>
        private static void WritePlayFlower(string path)
        {
            if (!File.Exists(UiArt.PlayButton))
            {
                Debug.LogError($"[ProceduralUiSprites] Thiếu {UiArt.PlayButton}, không cắt được bông hoa của nút Chơi.");
                return;
            }
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(UiArt.PlayButton));
            float k = source.width / 1983f;
            var circles = new[]
            {
                new Vector3(457, 616, 36), new Vector3(512, 658, 32), new Vector3(496, 652, 32), new Vector3(405, 650, 40),
                new Vector3(486, 709, 37), new Vector3(426, 711, 38), new Vector3(456, 662, 44)
            };
            int left = Mathf.RoundToInt(362f * k), top = Mathf.RoundToInt(576f * k);
            int width = Mathf.RoundToInt(186f * k), height = Mathf.RoundToInt(176f * k);
            Color[] pixels = source.GetPixels(left, source.height - top - height, width, height);
            Object.DestroyImmediate(source);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var p = new Vector2((left + x + 0.5f) / k, (top + height - (y + 0.5f)) / k);
                float coverage = 0f;
                foreach (Vector3 circle in circles)
                    coverage = Mathf.Max(coverage, Mathf.Clamp01(0.5f - (Vector2.Distance(p, new Vector2(circle.x, circle.y)) - circle.z) * k));
                pixels[y * width + x].a *= coverage;
            }
            Save(path, width, height, pixels);
        }

        /// <summary>
        /// Ổ khóa: quai (vòng cung + 2 chân) màu kem viền nâu, thân bo tròn vàng gradient viền nâu, lỗ khóa nâu đậm.
        /// Toạ độ tính từ đỉnh ảnh xuống.
        /// </summary>
        private static void WriteLock(string path, int width, int height)
        {
            Color outline = Hex("#7a4a12"), shackle = Hex("#fff1c4"), top = Hex("#ffd86b"), bottom = Hex("#d99a2c"),
                shine = new Color(1f, 1f, 1f, 0.55f), hole = Hex("#5a3208");
            const float cx = 48f, cy = 44f, ring = 20.5f;
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float px = x + 0.5f, py = height - (y + 0.5f);
                // Quai: nửa vòng trên + hai chân thẳng xuống thân.
                float shackleDist = py < cy
                    ? Mathf.Abs(Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy)) - ring)
                    : Mathf.Min(Mathf.Abs(px - (cx - ring)), Mathf.Abs(px - (cx + ring)));
                if (py > 62f) shackleDist = 99f;
                Color col = Color.clear;
                col = Blend(col, WithAlpha(outline, Mathf.Clamp01(0.5f - (shackleDist - 8.5f))));
                col = Blend(col, WithAlpha(shackle, Mathf.Clamp01(0.5f - (shackleDist - 4.5f))));
                // Thân.
                col = Blend(col, WithAlpha(outline, RoundedRectCoverage(px, py, 10f, 50f, 86f, 108f, 18f)));
                col = Blend(col, WithAlpha(Color.Lerp(top, bottom, Mathf.InverseLerp(55f, 103f, py)),
                    RoundedRectCoverage(px, py, 15f, 55f, 81f, 103f, 13f)));
                col = Blend(col, WithAlpha(shine, RoundedRectCoverage(px, py, 22f, 60f, 74f, 67f, 3.5f)));
                // Lỗ khóa: tròn + khe.
                float keyHead = Mathf.Clamp01(0.5f - (Vector2.Distance(new Vector2(px, py), new Vector2(cx, 79f)) - 7f));
                float keySlot = RoundedRectCoverage(px, py, cx - 3.5f, 80f, cx + 3.5f, 95f, 3.5f);
                col = Blend(col, WithAlpha(hole, Mathf.Max(keyHead, keySlot)));
                pixels[y * width + x] = col;
            }
            Save(path, width, height, pixels);
        }

        /// <summary>
        /// Dấu tích: withCircle = vòng tròn xanh lá (#4cc82f, viền #2f8d1e) có dấu tích trắng;
        /// không có vòng = dấu tích xanh lá (#6bd41f) viền tối cho dễ thấy trên nền xanh.
        /// </summary>
        private static void WriteCheck(string path, int size, bool withCircle)
        {
            Vector2 a = new Vector2(0.27f, 0.50f), b = new Vector2(0.43f, 0.34f), c = new Vector2(0.74f, 0.70f);
            Color green = Hex("#4cc82f"), darkGreen = Hex("#2f8d1e"), plain = Hex("#6bd41f");
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                float segment = Mathf.Min(DistanceToSegment(p, a, b), DistanceToSegment(p, b, c));
                float half = withCircle ? 0.075f : 0.085f;
                float tick = Mathf.Clamp01((half - segment) * size + 0.5f);
                float outer = Mathf.Clamp01((half + 0.04f - segment) * size + 0.5f);
                Color color = Color.clear;
                if (withCircle)
                {
                    float radius = Vector2.Distance(p, new Vector2(0.5f, 0.5f));
                    color = Blend(color, WithAlpha(darkGreen, Mathf.Clamp01((0.49f - radius) * size + 0.5f)));
                    color = Blend(color, WithAlpha(green, Mathf.Clamp01((0.44f - radius) * size + 0.5f)));
                    color = Blend(color, WithAlpha(Color.white, tick));
                }
                else
                {
                    color = Blend(color, WithAlpha(darkGreen, outer));
                    color = Blend(color, WithAlpha(plain, tick));
                }
                pixels[y * size + x] = color;
            }
            Save(path, size, size, pixels);
        }

        /// <summary>
        /// Bàn tay hoạt hình chỉ lên: lòng bàn tay bo tròn, ngón trỏ duỗi, ngón cái và 2 đốt ngón gập; nền kem #fff3df, viền nâu #7a4a1d.
        /// </summary>
        private static void WriteHand(string path, int size)
        {
            Color fill = Hex("#fff3df"), outline = Hex("#7a4a1d");
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                // Bàn tay chỉ: nắm tay, ngón trỏ giơ thẳng lên, 3 ngón còn lại gập thành các mấu tròn chồng nhau bên phải,
                // ngón cái ép chéo phía trước nắm tay. Mỗi bộ phận có viền riêng, vẽ chồng từ sau ra trước nên tự có nếp ngăn.
                Color color = Color.clear;
                void Part(float d)
                {
                    color = Blend(color, WithAlpha(outline, Mathf.Clamp01(0.5f - (d - 0.02f) * size)));
                    color = Blend(color, WithAlpha(fill, Mathf.Clamp01(0.5f - d * size)));
                }
                Part(RoundBoxDistance(p, new Vector2(0.52f, 0.30f), new Vector2(0.30f, 0.24f), 0.14f));       // nắm tay
                Part(Vector2.Distance(p, new Vector2(0.74f, 0.50f)) - 0.075f);                                // ngón út gập
                Part(Vector2.Distance(p, new Vector2(0.63f, 0.54f)) - 0.08f);                                 // ngón áp út gập
                Part(Vector2.Distance(p, new Vector2(0.52f, 0.56f)) - 0.085f);                                // ngón giữa gập
                Part(DistanceToSegment(p, new Vector2(0.37f, 0.45f), new Vector2(0.37f, 0.87f)) - 0.075f);    // ngón trỏ giơ lên
                Part(DistanceToSegment(p, new Vector2(0.30f, 0.21f), new Vector2(0.40f, 0.31f)) - 0.095f);    // ngón cái
                pixels[y * size + x] = color;
            }
            Save(path, size, size, pixels);
        }

        private static float RoundBoxDistance(Vector2 p, Vector2 center, Vector2 half, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)) - (half - new Vector2(radius, radius));
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 from, Vector2 to)
        {
            Vector2 edge = to - from;
            float t = Mathf.Clamp01(Vector2.Dot(p - from, edge) / edge.sqrMagnitude);
            return Vector2.Distance(p, from + edge * t);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a *= alpha;
            return color;
        }

        private static float RoundedRectCoverage(float px, float py, float x0, float y0, float x1, float y1, float radius)
        {
            if (x1 <= x0 || y1 <= y0) return 0f;
            radius = Mathf.Min(radius, (x1 - x0) * 0.5f, (y1 - y0) * 0.5f);
            float cx = Mathf.Clamp(px, x0 + radius, x1 - radius);
            float cy = Mathf.Clamp(py, y0 + radius, y1 - radius);
            float dist = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy)) - radius;
            return Mathf.Clamp01(0.5f - dist);
        }

        private static Color Blend(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0f) return Color.clear;
            Color rgb = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            rgb.a = a;
            return rgb;
        }

        private static void Save(string path, int width, int height, Color[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }
    }
}
