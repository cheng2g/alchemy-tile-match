using System;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Cấu trúc file Resources/Levels/level_XX.json, dùng cho JsonUtility.
    /// Hỗ trợ 2 định dạng:
    /// - Định dạng ô (có "schema", do Level Tool xuất): x, y tính theo ô, gốc là góc trên-trái của Tile, trục y hướng lên.
    /// - Định dạng pixel (file cũ, không có "schema"): x, y là tâm Tile tính bằng pixel, gốc ở giữa Board,
    ///   mỗi ô rộng 150 × cao 190 pixel.
    /// </summary>
    [Serializable]
    public sealed class LevelFileData
    {
        public string schema;
        public int levelId;
        public string levelName;
        public string name;
        public LevelBoardData board;
        public int traySize;
        public LevelTileData[] tiles;
    }

    /// <summary>Thông tin lưới của định dạng ô.</summary>
    [Serializable]
    public sealed class LevelBoardData
    {
        public float cols;
        public float rows;
        public float step;
        public float tileSize = 1f;
        public string yAxis;
    }

    /// <summary>Một Tile trong file level. glueGroup = 0 nghĩa là không có Glue.</summary>
    [Serializable]
    public sealed class LevelTileData
    {
        public string id;
        public string herb;
        public int layer;
        public float x;
        public float y;
        public int glueGroup;
    }
}
