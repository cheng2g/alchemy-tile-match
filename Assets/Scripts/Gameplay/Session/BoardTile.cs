namespace AlchemyTileMatch
{
    /// <summary>Trạng thái Tile (GAMEPLAY_SYSTEM.md mục 3).</summary>
    public enum TileState
    {
        /// <summary>Trên Board, đang bị Tile ở Layer trên che.</summary>
        Blocked,
        /// <summary>Trên Board, người chơi chọn được.</summary>
        Selectable,
        /// <summary>Đã rời Board, đang nằm trong Tray.</summary>
        Selected,
        /// <summary>Đã bị Match 3 tiêu thụ.</summary>
        Removed
    }

    /// <summary>Một Tile trong lượt chơi. Chỉ LevelSession được đổi trạng thái.</summary>
    public sealed class BoardTile
    {
        public string Id { get; }
        public string HerbId { get; }
        public int Layer { get; }
        public float X { get; }
        public float Y { get; }
        public int GlueGroup { get; }

        public TileState State { get; internal set; }

        /// <summary>Tile còn lại trong nhóm Glue; null khi không có Glue hoặc Glue đã gỡ.</summary>
        public BoardTile GluePartner { get; internal set; }

        /// <summary>Tile còn nằm trên Board (chưa vào Tray, chưa bị tiêu thụ).</summary>
        public bool IsOnBoard => State == TileState.Blocked || State == TileState.Selectable;

        internal BoardTile(TileDefinition definition)
        {
            Id = definition.Id;
            HerbId = definition.HerbId;
            Layer = definition.Layer;
            X = definition.X;
            Y = definition.Y;
            GlueGroup = definition.GlueGroup;
            State = TileState.Selectable;
        }
    }
}
