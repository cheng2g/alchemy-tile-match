using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Một Tile đã chuẩn hóa: tâm Tile tính bằng ô (1 ô = kích thước 1 Tile), trục x sang phải, trục y hướng lên.
    /// </summary>
    public sealed class TileDefinition
    {
        public string Id { get; }
        public string HerbId { get; }
        public int Layer { get; }
        public float X { get; }
        public float Y { get; }
        /// <summary>0 = không có Glue.</summary>
        public int GlueGroup { get; }

        public TileDefinition(string id, string herbId, int layer, float x, float y, int glueGroup)
        {
            Id = id;
            HerbId = herbId;
            Layer = layer;
            X = x;
            Y = y;
            GlueGroup = glueGroup;
        }
    }

    /// <summary>Level đã đọc và kiểm tra hợp lệ, dùng để tạo LevelSession. Không đổi sau khi tạo.</summary>
    public sealed class LevelDefinition
    {
        /// <summary>Hai Tile được xem là chồng lên nhau khi tâm cách nhau dưới 1 ô theo cả hai trục.</summary>
        public const float OverlapDistance = 0.999f;

        public int LevelId { get; }
        public string Name { get; }
        public IReadOnlyList<TileDefinition> Tiles { get; }

        public LevelDefinition(int levelId, string name, IReadOnlyList<TileDefinition> tiles)
        {
            LevelId = levelId;
            Name = name ?? string.Empty;
            Tiles = tiles ?? Array.Empty<TileDefinition>();
        }

        /// <summary>Hai vị trí Tile có chồng lên nhau không (quy tắc che phủ, không xét Layer).</summary>
        public static bool Overlaps(float ax, float ay, float bx, float by) =>
            Math.Abs(ax - bx) < OverlapDistance && Math.Abs(ay - by) < OverlapDistance;
    }
}
