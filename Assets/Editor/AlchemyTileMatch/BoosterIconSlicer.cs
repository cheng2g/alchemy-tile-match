using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace AlchemyTileMatch.EditorTools
{
    /// <summary>
    /// Cắt sheet icon Booster lấy từ Figma (ảnh gốc của các instance "Gameplay/BoosterIcon/*", 5 icon xếp ngang:
    /// Undo, Shuffle, Reserve, Magic Match, Extra Slot) thành 5 file PNG riêng, chỉ có ký hiệu, nền trong suốt.
    /// Ảnh Booster cũ trong Art/FigmaGameplay đã dính sẵn nền nút và số "3" nên không dùng làm icon.
    /// Không ghi đè file đã có.
    /// </summary>
    public static class BoosterIconSlicer
    {
        public const string SheetPath = "Assets/Art/Icons/Boosters/Source/BoosterIcons_FigmaSheet.png";
        public const string OutputFolder = "Assets/Art/Icons/Boosters";
        public static readonly string[] IconNames =
        {
            "ICO_Booster_Undo", "ICO_Booster_Shuffle", "ICO_Booster_Reserve", "ICO_Booster_MagicMatch", "ICO_Booster_ExtraSlot"
        };

        private const byte AlphaThreshold = 40;
        private const int MinSegmentWidth = 20;
        private const int Padding = 12;

        [MenuItem("Tools/Alchemy Tile Match/Slice Booster Icons", priority = 12)]
        private static void SliceFromMenu() => Slice();

        /// <summary>Cắt sheet thành 5 icon. Trả về false nếu thiếu sheet hoặc không tìm đúng 5 icon.</summary>
        public static bool Slice()
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogError($"[BoosterIconSlicer] Không tìm thấy {SheetPath}.");
                return false;
            }

            var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!sheet.LoadImage(File.ReadAllBytes(SheetPath)))
            {
                Debug.LogError($"[BoosterIconSlicer] Không đọc được {SheetPath}.");
                return false;
            }

            Color32[] pixels = sheet.GetPixels32();
            int width = sheet.width, height = sheet.height;
            List<(int start, int end)> segments = FindColumnSegments(pixels, width, height);
            if (segments.Count != IconNames.Length)
            {
                Debug.LogError($"[BoosterIconSlicer] Tìm thấy {segments.Count} icon trong sheet, cần {IconNames.Length}. Không cắt.");
                Object.DestroyImmediate(sheet);
                return false;
            }

            Directory.CreateDirectory(OutputFolder);
            for (int i = 0; i < segments.Count; i++)
            {
                string path = $"{OutputFolder}/{IconNames[i]}.png";
                if (File.Exists(path))
                {
                    Debug.Log($"[BoosterIconSlicer] {path} đã có, giữ nguyên.");
                    continue;
                }
                (int minY, int maxY) = FindRowBounds(pixels, width, height, segments[i].start, segments[i].end);
                File.WriteAllBytes(path, CropToSquare(pixels, width, segments[i].start, segments[i].end, minY, maxY));
                AssetDatabase.ImportAsset(path);
                ConfigureSprite(path);
                Debug.Log($"[BoosterIconSlicer] Đã tạo {path}.");
            }
            Object.DestroyImmediate(sheet);
            AssetDatabase.Refresh();
            return true;
        }

        /// <summary>Các dải cột liên tục có pixel không trong suốt (mỗi dải là một icon).</summary>
        private static List<(int, int)> FindColumnSegments(Color32[] pixels, int width, int height)
        {
            var segments = new List<(int, int)>();
            int start = -1;
            for (int x = 0; x <= width; x++)
            {
                bool filled = x < width && ColumnHasAlpha(pixels, width, height, x);
                if (filled && start < 0) start = x;
                if (!filled && start >= 0)
                {
                    if (x - start > MinSegmentWidth) segments.Add((start, x - 1));
                    start = -1;
                }
            }
            return segments;
        }

        private static bool ColumnHasAlpha(Color32[] pixels, int width, int height, int x)
        {
            for (int y = 0; y < height; y++)
                if (pixels[y * width + x].a > AlphaThreshold) return true;
            return false;
        }

        private static (int, int) FindRowBounds(Color32[] pixels, int width, int height, int x0, int x1)
        {
            int minY = height, maxY = -1;
            for (int y = 0; y < height; y++)
                for (int x = x0; x <= x1; x++)
                    if (pixels[y * width + x].a > AlphaThreshold)
                    {
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                        break;
                    }
            return (minY, maxY);
        }

        /// <summary>Cắt vùng icon, đặt giữa một ảnh vuông trong suốt có lề, trả về PNG.</summary>
        private static byte[] CropToSquare(Color32[] pixels, int width, int x0, int x1, int y0, int y1)
        {
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            int size = Mathf.Max(w, h) + Padding * 2;
            var output = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var clear = new Color32[size * size];
            output.SetPixels32(clear);
            int offsetX = (size - w) / 2, offsetY = (size - h) / 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    output.SetPixel(offsetX + x, offsetY + y, pixels[(y0 + y) * width + (x0 + x)]);
            output.Apply();
            byte[] png = output.EncodeToPNG();
            Object.DestroyImmediate(output);
            return png;
        }

        /// <summary>Import dạng Sprite (Single), giữ trong suốt.</summary>
        private static void ConfigureSprite(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true; // thu nhỏ mịn (UiArt.ConfigureQuality)
            importer.SaveAndReimport();
        }
    }
}
