using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Nạp level từ Resources/Levels/level_XX.json và đổi tên Herb sang mã qua GameDatabase.</summary>
    public static class LevelLoader
    {
        /// <summary>Đường dẫn Resources của một level, ví dụ "Levels/level_01".</summary>
        public static string GetResourcePath(int levelNumber) => $"Levels/level_{levelNumber:00}";

        /// <summary>Nạp level. Trả về false và danh sách lỗi nếu thiếu file hoặc dữ liệu sai.</summary>
        public static bool TryLoad(int levelNumber, GameDatabase database, out LevelDefinition level, List<string> errors)
        {
            level = null;
            errors ??= new List<string>();
            if (database == null)
            {
                errors.Add("Thiếu GameDatabase.");
                return false;
            }

            string path = GetResourcePath(levelNumber);
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                errors.Add($"Không tìm thấy Resources/{path}.json.");
                return false;
            }

            bool ok = LevelParser.TryParse(asset.text, database.FindHerbId, out level, errors);
            if (ok && level.LevelId != levelNumber)
                Debug.LogWarning($"[Level] File {path} khai báo levelId = {level.LevelId}, khác số level {levelNumber}.");
            return ok;
        }
    }
}
