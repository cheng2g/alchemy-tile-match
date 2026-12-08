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
        Removed,
        /// <summary>Đang nằm trong khu Reserve (Booster Reserve hoặc Chơi tiếp); không Match ở đây.</summary>
        Reserved
    }

    /// <summary>Một Tile trong lượt chơi. Chỉ LevelSession được đổi trạng thái.</summary>
    public sealed class BoardTile
    {
        public string Id { get; }
        /// <summary>Loại Herb. Chỉ Booster Shuffle được đổi (khi Tile còn trên Board).</summary>
        public string HerbId { get; internal set; }
        public int Layer { get; }
        public float X { get; }
        public float Y { get; }
        public int GlueGroup { get; }

        public TileState State { get; internal set; }

        /// <summary>Cột trong khu Reserve (0–2); chỉ có nghĩa khi State = Reserved.</summary>
        public int ReserveSlot { get; internal set; }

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
