using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>Trạng thái một lượt chơi Level (ROADMAP Giai đoạn 2).</summary>
    public enum LevelState
    {
        Ready,
        Playing,
        /// <summary>Logic đã xử lý xong; UI đang chạy animation. Không nhận thao tác mới.</summary>
        Processing,
        Paused,
        Win,
        Failed
    }

    /// <summary>Lý do một lần chọn Tile bị từ chối.</summary>
    public enum SelectionRejectReason
    {
        None,
        NotPlaying,
        TileNotFound,
        TileNotSelectable,
        GluePartnerNotSelectable,
        TrayFull
    }

    /// <summary>Loại một bước trong kết quả chọn Tile.</summary>
    public enum SelectionStepKind
    {
        /// <summary>Một Tile vào Tray.</summary>
        MovedToTray,
        /// <summary>3 Tile cùng loại ghép và bị xóa.</summary>
        Matched
    }

    /// <summary>
    /// Một bước để UI phát animation theo đúng thứ tự logic đã xử lý.
    /// TraySnapshot là thứ tự Tile trong Tray ngay sau bước này.
    /// </summary>
    public sealed class SelectionStep
    {
        public SelectionStepKind Kind { get; }
        public IReadOnlyList<BoardTile> Tiles { get; }
        public IReadOnlyList<BoardTile> TraySnapshot { get; }
        /// <summary>Herb nhận được (chỉ có ở bước Matched).</summary>
        public string RewardHerbId { get; }

        public SelectionStep(SelectionStepKind kind, IReadOnlyList<BoardTile> tiles,
            IReadOnlyList<BoardTile> traySnapshot, string rewardHerbId = null)
        {
            Kind = kind;
            Tiles = tiles;
            TraySnapshot = traySnapshot;
            RewardHerbId = rewardHerbId;
        }
    }

    /// <summary>Kết quả của LevelSession.TrySelect.</summary>
    public sealed class SelectionResult
    {
        public bool Accepted => RejectReason == SelectionRejectReason.None;
        public SelectionRejectReason RejectReason { get; }
        public IReadOnlyList<SelectionStep> Steps { get; }
        /// <summary>Trạng thái Level sau khi UI gọi CompleteProcessing.</summary>
        public LevelState Outcome { get; }

        private SelectionResult(SelectionRejectReason reason, IReadOnlyList<SelectionStep> steps, LevelState outcome)
        {
            RejectReason = reason;
            Steps = steps;
            Outcome = outcome;
        }

        internal static SelectionResult Rejected(SelectionRejectReason reason, LevelState current) =>
            new SelectionResult(reason, new SelectionStep[0], current);

        internal static SelectionResult Done(IReadOnlyList<SelectionStep> steps, LevelState outcome) =>
            new SelectionResult(SelectionRejectReason.None, steps, outcome);
    }
}
