using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Logic một lượt chơi Level (C# thuần, không dùng Unity object): Board, Tray, Match 3, Glue, thắng/thua.
    /// Kết quả mỗi thao tác được tính xong ngay trong TrySelect; animation chỉ hiển thị lại, không quyết định kết quả.
    /// Retry = tạo LevelSession mới từ cùng LevelDefinition.
    /// Booster nằm trong LevelSession.Boosters.cs.
    /// </summary>
    public sealed partial class LevelSession
    {
        public const int DefaultTrayCapacity = 7;
        public const int MatchCount = 3;

        private readonly List<BoardTile> tiles = new List<BoardTile>();
        private readonly Dictionary<string, BoardTile> tileById = new Dictionary<string, BoardTile>();
        private readonly List<BoardTile> tray = new List<BoardTile>();
        private readonly Dictionary<string, int> collectedHerbs = new Dictionary<string, int>();
        /// <summary>Lịch sử chọn: mỗi phần tử là các Tile vào Tray trong một lần chạm (1 Tile, hoặc 2 Tile nếu là Glue).</summary>
        private readonly List<BoardTile[]> selectionHistory = new List<BoardTile[]>();
        private LevelState pendingOutcome;
        private LevelState stateBeforePause;

        /// <summary>Phát ra mỗi khi State đổi.</summary>
        public event Action<LevelState> StateChanged;

        public LevelDefinition Definition { get; }
        public IReadOnlyList<BoardTile> Tiles => tiles;
        public IReadOnlyList<BoardTile> Tray => tray;
        public int TrayCapacity { get; private set; }
        public LevelState State { get; private set; } = LevelState.Ready;

        /// <summary>Herb nhận được trong lượt chơi này (mỗi Match 3 = 1 Herb). Chỉ cộng vào Inventory khi thắng.</summary>
        public IReadOnlyDictionary<string, int> CollectedHerbs => collectedHerbs;

        /// <summary>Số Tile còn trên Board.</summary>
        public int BoardTileCount
        {
            get
            {
                int count = 0;
                foreach (BoardTile tile in tiles) if (tile.IsOnBoard) count++;
                return count;
            }
        }

        /// <summary>Tạo lượt chơi mới ở trạng thái Ready.</summary>
        public LevelSession(LevelDefinition definition, int trayCapacity = DefaultTrayCapacity)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            if (trayCapacity < MatchCount) throw new ArgumentOutOfRangeException(nameof(trayCapacity));
            TrayCapacity = trayCapacity;

            foreach (TileDefinition tileDefinition in definition.Tiles)
            {
                var tile = new BoardTile(tileDefinition);
                tiles.Add(tile);
                tileById[tile.Id] = tile;
            }
            LinkGlueGroups();
            RefreshBlocking();
        }

        /// <summary>Tìm Tile theo mã; null nếu không có.</summary>
        public BoardTile GetTile(string id) => id != null && tileById.TryGetValue(id, out BoardTile tile) ? tile : null;

        /// <summary>Ready → Playing.</summary>
        public bool Start()
        {
            if (State != LevelState.Ready) return false;
            SetState(LevelState.Playing);
            CheckNoMoveDeadlock();
            return true;
        }

        /// <summary>Tạm dừng khi đang Playing hoặc Processing.</summary>
        public bool Pause()
        {
            if (State != LevelState.Playing && State != LevelState.Processing) return false;
            stateBeforePause = State;
            SetState(LevelState.Paused);
            return true;
        }

        /// <summary>Tiếp tục sau khi tạm dừng.</summary>
        public bool Resume()
        {
            if (State != LevelState.Paused) return false;
            SetState(stateBeforePause);
            return true;
        }

        /// <summary>
        /// Chọn một Tile. Nếu Tile có Glue thì chọn cả nhóm: chỉ được khi cả 2 Tile đều Selectable,
        /// 2 Tile vào Tray lần lượt, Match được xử lý sau mỗi Tile; nếu Tray đầy trước khi Tile thứ hai vào thì thua.
        /// Khi được chấp nhận, State chuyển sang Processing cho đến khi gọi CompleteProcessing.
        /// </summary>
        public SelectionResult TrySelect(string tileId)
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);

            BoardTile tile = GetTile(tileId);
            if (tile == null) return SelectionResult.Rejected(SelectionRejectReason.TileNotFound, State);
            if (tile.State != TileState.Selectable) return SelectionResult.Rejected(SelectionRejectReason.TileNotSelectable, State);
            if (tray.Count >= TrayCapacity) return SelectionResult.Rejected(SelectionRejectReason.TrayFull, State);

            BoardTile partner = tile.GluePartner;
            if (partner != null && partner.State != TileState.Selectable)
                return SelectionResult.Rejected(SelectionRejectReason.GluePartnerNotSelectable, State);

            var steps = new List<SelectionStep>();
            var group = partner == null ? new[] { tile } : new[] { tile, partner };
            if (partner != null)
            {
                // Glue bị gỡ khi nhóm rời Board; trong Tray hai Tile hoạt động như Tile thường.
                tile.GluePartner = null;
                partner.GluePartner = null;
            }

            var moved = new List<BoardTile>(group.Length);
            foreach (BoardTile member in group)
            {
                if (tray.Count >= TrayCapacity) break; // Tray đầy, Tile còn lại của nhóm không vào được → thua.
                MoveToTray(member, steps);
                moved.Add(member);
                ResolveMatch(member.HerbId, steps);
            }
            selectionHistory.Add(moved.ToArray());

            // Nếu Tile thứ hai của nhóm Glue không vào được Tray thì Tray đã đầy: EvaluateOutcome trả về Failed.
            RefreshBlocking();
            pendingOutcome = EvaluateOutcome();
            SetState(LevelState.Processing);
            return SelectionResult.Done(steps, pendingOutcome);
        }

        /// <summary>UI gọi sau khi phát xong animation: Processing → Playing / Win / Failed.</summary>
        public void CompleteProcessing()
        {
            if (State == LevelState.Paused && stateBeforePause == LevelState.Processing)
            {
                stateBeforePause = pendingOutcome;
                return;
            }
            if (State != LevelState.Processing) return;
            SetState(pendingOutcome);
            if (State == LevelState.Playing) CheckNoMoveDeadlock();
        }

        /// <summary>Tile có chọn được ngay lúc này không (kể cả điều kiện Glue).</summary>
        public bool CanSelect(BoardTile tile) =>
            tile != null && tile.State == TileState.Selectable &&
            (tile.GluePartner == null || tile.GluePartner.State == TileState.Selectable);

        /// <summary>Đưa Tile vào Tray, ngay sau Tile cùng loại cuối cùng (gom Tile cùng loại cạnh nhau).</summary>
        private void MoveToTray(BoardTile tile, List<SelectionStep> steps)
        {
            int insertAt = tray.FindLastIndex(t => t.HerbId == tile.HerbId);
            insertAt = insertAt < 0 ? tray.Count : insertAt + 1;
            tray.Insert(insertAt, tile);
            tile.State = TileState.Selected;
            steps.Add(new SelectionStep(SelectionStepKind.MovedToTray, new[] { tile }, tray.ToArray()));
        }

        /// <summary>Nếu Tray có đủ 3 Tile cùng loại thì xóa 3 Tile đó và thưởng 1 Herb.</summary>
        private void ResolveMatch(string herbId, List<SelectionStep> steps)
        {
            var matched = new List<BoardTile>(MatchCount);
            foreach (BoardTile trayTile in tray)
            {
                if (trayTile.HerbId != herbId) continue;
                matched.Add(trayTile);
                if (matched.Count == MatchCount) break;
            }
            if (matched.Count < MatchCount) return;

            foreach (BoardTile matchedTile in matched)
            {
                tray.Remove(matchedTile);
                matchedTile.State = TileState.Removed;
            }
            collectedHerbs[herbId] = collectedHerbs.TryGetValue(herbId, out int count) ? count + 1 : 1;
            steps.Add(new SelectionStep(SelectionStepKind.Matched, matched, tray.ToArray(), herbId));
        }

        /// <summary>Thắng khi mọi Tile đã bị tiêu thụ (kể cả Reserve trống); thua khi Tray đầy; còn lại tiếp tục chơi.</summary>
        private LevelState EvaluateOutcome()
        {
            if (BoardTileCount == 0 && tray.Count == 0 && reserve.Count == 0) return LevelState.Win;
            if (tray.Count >= TrayCapacity) return LevelState.Failed;
            if (!HasAnyMove()) return LevelState.Failed;
            return LevelState.Playing;
        }

        /// <summary>
        /// Lưới an toàn cho dữ liệu level lỗi: còn Tile trên Board mà không Tile nào chọn được
        /// (ví dụ hai Tile Glue che nhau) thì báo lỗi và kết thúc lượt chơi thay vì kẹt game.
        /// </summary>
        private void CheckNoMoveDeadlock()
        {
            if (HasAnyMove()) return;
            Debug.LogError($"[Level] Level {Definition.LevelId}: còn {BoardTileCount} Tile nhưng không Tile nào chọn được. Kiểm tra dữ liệu level.");
            SetState(LevelState.Failed);
        }

        /// <summary>Còn nước đi: chọn được Tile trên Board, hoặc lấy được Tile từ Reserve về Tray; hết Tile thì coi như còn.</summary>
        private bool HasAnyMove()
        {
            if (BoardTileCount == 0 && reserve.Count == 0) return true;
            if (reserve.Count > 0 && tray.Count < TrayCapacity) return true;
            return HasAnySelectable();
        }

        /// <summary>Còn ít nhất một Tile (hoặc nhóm Glue) chọn được.</summary>
        private bool HasAnySelectable()
        {
            foreach (BoardTile tile in tiles)
                if (CanSelect(tile)) return true;
            return false;
        }

        /// <summary>Tính lại Blocked/Selectable: Tile bị che khi có Tile còn trên Board ở Layer cao hơn chồng lên nó.</summary>
        private void RefreshBlocking()
        {
            foreach (BoardTile tile in tiles)
            {
                if (!tile.IsOnBoard) continue;
                bool blocked = false;
                foreach (BoardTile other in tiles)
                {
                    if (other == tile || !other.IsOnBoard || other.Layer <= tile.Layer) continue;
                    if (!LevelDefinition.Overlaps(tile.X, tile.Y, other.X, other.Y)) continue;
                    blocked = true;
                    break;
                }
                tile.State = blocked ? TileState.Blocked : TileState.Selectable;
            }
        }

        /// <summary>Nối 2 Tile cùng nhóm Glue với nhau (LevelParser đã kiểm tra mỗi nhóm đúng 2 Tile).</summary>
        private void LinkGlueGroups()
        {
            var firstInGroup = new Dictionary<int, BoardTile>();
            foreach (BoardTile tile in tiles)
            {
                if (tile.GlueGroup <= 0) continue;
                if (firstInGroup.TryGetValue(tile.GlueGroup, out BoardTile first))
                {
                    first.GluePartner = tile;
                    tile.GluePartner = first;
                    firstInGroup.Remove(tile.GlueGroup);
                }
                else firstInGroup[tile.GlueGroup] = tile;
            }
            foreach (BoardTile lonely in firstInGroup.Values)
                Debug.LogWarning($"[Level] Tile '{lonely.Id}' có Glue nhóm {lonely.GlueGroup} nhưng thiếu Tile còn lại; coi như không có Glue.");
        }

        /// <summary>Đổi State và phát sự kiện.</summary>
        private void SetState(LevelState newState)
        {
            if (State == newState) return;
            State = newState;
            StateChanged?.Invoke(newState);
        }
    }
}
