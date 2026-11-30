using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Đọc JSON level thành LevelDefinition và kiểm tra hợp lệ.
    /// Lỗi (errors) làm level không chơi được: Herb không tồn tại, mã Tile trùng, Tile cùng Layer chồng nhau,
    /// nhóm Glue không đủ 2 Tile, số Tile của một Herb không chia hết cho 3.
    /// </summary>
    public static class LevelParser
    {
        /// <summary>Kích thước 1 ô của định dạng pixel (file level cũ).</summary>
        public const float PixelCellWidth = 150f;
        public const float PixelCellHeight = 190f;

        /// <summary>
        /// Đọc level từ JSON. resolveHerbId đổi tên Herb trong file (tên hiển thị hoặc mã) thành mã Herb;
        /// trả về null nếu không tìm thấy. Trả về false khi có lỗi; chi tiết nằm trong errors.
        /// </summary>
        public static bool TryParse(string json, Func<string, string> resolveHerbId,
            out LevelDefinition level, List<string> errors)
        {
            level = null;
            errors ??= new List<string>();
            if (resolveHerbId == null) throw new ArgumentNullException(nameof(resolveHerbId));

            if (string.IsNullOrWhiteSpace(json))
            {
                errors.Add("File level rỗng.");
                return false;
            }

            LevelFileData file;
            try { file = JsonUtility.FromJson<LevelFileData>(json); }
            catch (Exception exception)
            {
                errors.Add("JSON không hợp lệ: " + exception.Message);
                return false;
            }

            if (file?.tiles == null || file.tiles.Length == 0)
            {
                errors.Add("Level không có Tile nào.");
                return false;
            }

            bool cellFormat = !string.IsNullOrEmpty(file.schema);
            float cellTileSize = file.board != null && file.board.tileSize > 0f ? file.board.tileSize : 1f;
            var tiles = new List<TileDefinition>(file.tiles.Length);
            var ids = new HashSet<string>();
            var herbCounts = new Dictionary<string, int>();
            var glueMembers = new Dictionary<int, List<string>>();

            for (int i = 0; i < file.tiles.Length; i++)
            {
                LevelTileData data = file.tiles[i];
                if (data == null) { errors.Add($"Tile #{i} bị null."); continue; }

                string id = string.IsNullOrWhiteSpace(data.id) ? $"tile_{i}" : data.id;
                if (!ids.Add(id)) errors.Add($"Trùng mã Tile '{id}'.");

                string herbId = resolveHerbId(data.herb);
                if (herbId == null)
                {
                    errors.Add($"Tile '{id}': Herb '{data.herb}' không có trong GameDatabase.");
                    continue;
                }
                if (data.layer < 0) errors.Add($"Tile '{id}' có Layer âm ({data.layer}).");

                float x, y;
                if (cellFormat)
                {
                    // Gốc là góc trên-trái, trục y hướng lên: tâm = (x + 1/2, y − 1/2) theo kích thước Tile.
                    x = (data.x + cellTileSize * 0.5f) / cellTileSize;
                    y = (data.y - cellTileSize * 0.5f) / cellTileSize;
                }
                else
                {
                    x = data.x / PixelCellWidth;
                    y = data.y / PixelCellHeight;
                }

                tiles.Add(new TileDefinition(id, herbId, data.layer, x, y, Math.Max(0, data.glueGroup)));
                herbCounts[herbId] = herbCounts.TryGetValue(herbId, out int count) ? count + 1 : 1;
                if (data.glueGroup > 0)
                {
                    if (!glueMembers.TryGetValue(data.glueGroup, out List<string> members))
                        glueMembers[data.glueGroup] = members = new List<string>();
                    members.Add(id);
                }
            }

            CheckSameLayerOverlap(tiles, errors);

            foreach (KeyValuePair<int, List<string>> group in glueMembers)
                if (group.Value.Count != 2)
                    errors.Add($"Nhóm Glue {group.Key} có {group.Value.Count} Tile (cần đúng 2): {string.Join(", ", group.Value)}.");

            foreach (KeyValuePair<string, int> herb in herbCounts)
                if (herb.Value % 3 != 0)
                    errors.Add($"Herb '{herb.Key}' có {herb.Value} Tile, không chia hết cho 3 nên không thể dọn hết Board.");

            if (errors.Count > 0) return false;

            string name = !string.IsNullOrEmpty(file.levelName) ? file.levelName : file.name;
            level = new LevelDefinition(file.levelId, name, tiles);
            return true;
        }

        /// <summary>Các Tile cùng Layer không được chồng lên nhau (GAMEPLAY_SYSTEM.md mục 2).</summary>
        private static void CheckSameLayerOverlap(List<TileDefinition> tiles, List<string> errors)
        {
            for (int i = 0; i < tiles.Count; i++)
                for (int j = i + 1; j < tiles.Count; j++)
                {
                    TileDefinition a = tiles[i];
                    TileDefinition b = tiles[j];
                    if (a.Layer == b.Layer && LevelDefinition.Overlaps(a.X, a.Y, b.X, b.Y))
                        errors.Add($"Tile '{a.Id}' và '{b.Id}' cùng Layer {a.Layer} nhưng chồng lên nhau.");
                }
        }
    }
}
