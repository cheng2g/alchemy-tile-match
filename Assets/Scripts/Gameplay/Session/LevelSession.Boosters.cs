using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>
    /// 5 Booster trong một lượt chơi (docs/BOOSTER_SYSTEM.md, quyết định 30/11/2026).
    /// Lớp này chỉ thay đổi trạng thái Level; việc trừ lượt Booster trong kho do BoosterService/UI làm
    /// SAU KHI thao tác được chấp nhận. Mỗi thao tác chỉ chạy khi State = Playing và chuyển sang Processing như TrySelect.
    /// </summary>
    public sealed partial class LevelSession
    {
        /// <summary>Số cột của khu Reserve, cũng là số Tile mỗi lần cất.</summary>
        public const int ReserveCapacity = 3;
        /// <summary>Giá "Chơi tiếp" khi Tray đầy (người dùng xác nhận 07/12/2026).</summary>
        public const int PlayOnCost = 250;
        public const int ExtraSlotCapacity = DefaultTrayCapacity + 1;

        private readonly List<BoardTile> reserve = new List<BoardTile>();

        /// <summary>
        /// Tile đang nằm trong khu Reserve, theo thứ tự cất vào. Khu Reserve có 3 cột; Tile cất sau nằm chồng lên Tile
        /// cùng cột (tối đa 6 Tile khi đã dùng cả Booster Reserve và Chơi tiếp). Chỉ Tile trên cùng của cột lấy về được.
        /// </summary>
        public IReadOnlyList<BoardTile> Reserve => reserve;

        /// <summary>Extra Slot đã dùng trong lượt này (mỗi lượt chơi Level chỉ 1 lần).</summary>
        public bool ExtraSlotUsed { get; private set; }

        // ---------------- Undo ----------------

        /// <summary>Undo dùng được: lần chọn gần nhất còn Tile nằm trong Tray (chưa bị Match, chưa vào Reserve).</summary>
        public bool CanUndo => State == LevelState.Playing && GetUndoTiles().Count > 0;

        /// <summary>
        /// Undo: đưa Tile của lần chọn gần nhất từ Tray về vị trí cũ trên Board.
        /// Tile đã bị Match 3 tiêu thụ không khôi phục. Lần chọn là nhóm Glue mà cả 2 Tile còn trong Tray thì trả cả 2 và nối lại Glue.
        /// </summary>
        public SelectionResult TryUndo()
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);
            List<BoardTile> returning = GetUndoTiles();
            if (returning.Count == 0) return SelectionResult.Rejected(SelectionRejectReason.BoosterNotAvailable, State);

            BoardTile[] lastGroup = selectionHistory[selectionHistory.Count - 1];
            selectionHistory.RemoveAt(selectionHistory.Count - 1);
            foreach (BoardTile tile in returning)
            {
                tray.Remove(tile);
                tile.State = TileState.Selectable; // RefreshBlocking tính lại Blocked/Selectable
            }
            if (lastGroup.Length == 2 && returning.Count == 2 && lastGroup[0].GlueGroup > 0)
            {
                lastGroup[0].GluePartner = lastGroup[1];
                lastGroup[1].GluePartner = lastGroup[0];
            }
            RefreshBlocking();

            var steps = new List<SelectionStep>
            {
                new SelectionStep(SelectionStepKind.ReturnedToBoard, returning.ToArray(), tray.ToArray())
            };
            return Finish(steps);
        }

        private List<BoardTile> GetUndoTiles()
        {
            var result = new List<BoardTile>();
            if (selectionHistory.Count == 0) return result;
            foreach (BoardTile tile in selectionHistory[selectionHistory.Count - 1])
                if (tile.State == TileState.Selected && tray.Contains(tile)) result.Add(tile);
            return result;
        }

        // ---------------- Shuffle ----------------

        /// <summary>Shuffle dùng được khi trên Board còn ít nhất 2 loại Herb.</summary>
        public bool CanShuffle
        {
            get
            {
                if (State != LevelState.Playing) return false;
                string first = null;
                foreach (BoardTile tile in tiles)
                {
                    if (!tile.IsOnBoard) continue;
                    if (first == null) first = tile.HerbId;
                    else if (tile.HerbId != first) return true;
                }
                return false;
            }
        }

        /// <summary>
        /// Shuffle: xáo ngẫu nhiên loại Herb của mọi Tile trên Board (kể cả Tile bị che). Không đổi vị trí, Layer,
        /// trạng thái che phủ, Glue và Tile trong Tray/Reserve. Số lượng mỗi loại giữ nguyên.
        /// random = null thì dùng Random mới (test truyền Random có seed).
        /// </summary>
        public SelectionResult TryShuffle(Random random = null)
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);
            if (!CanShuffle) return SelectionResult.Rejected(SelectionRejectReason.BoosterNotAvailable, State);
            random ??= new Random();

            var boardTiles = new List<BoardTile>();
            foreach (BoardTile tile in tiles) if (tile.IsOnBoard) boardTiles.Add(tile);
            var herbs = new List<string>(boardTiles.Count);
            foreach (BoardTile tile in boardTiles) herbs.Add(tile.HerbId);

            // Xáo lại nếu ra đúng thứ tự cũ (thử tối đa 10 lần) để người chơi thấy Board thay đổi.
            List<string> original = new List<string>(herbs);
            for (int attempt = 0; attempt < 10; attempt++)
            {
                for (int i = herbs.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (herbs[i], herbs[j]) = (herbs[j], herbs[i]);
                }
                if (!SameOrder(herbs, original)) break;
            }
            for (int i = 0; i < boardTiles.Count; i++) boardTiles[i].HerbId = herbs[i];

            var steps = new List<SelectionStep>
            {
                new SelectionStep(SelectionStepKind.Shuffled, boardTiles.ToArray(), tray.ToArray())
            };
            return Finish(steps);
        }

        private static bool SameOrder(List<string> a, List<string> b)
        {
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // ---------------- Reserve ----------------

        /// <summary>Reserve dùng được khi khu Reserve đang trống và Tray có Tile.</summary>
        public bool CanReserve => State == LevelState.Playing && reserve.Count == 0 && tray.Count > 0;

        /// <summary>
        /// Reserve: chuyển tối đa 3 Tile ngoài cùng bên phải của Tray sang khu Reserve.
        /// Không lưu thêm khi Reserve còn Tile. Tile trong Reserve không Match; lấy về Tray từng Tile bằng TryReturnFromReserve.
        /// </summary>
        public SelectionResult TryReserve()
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);
            if (!CanReserve) return SelectionResult.Rejected(SelectionRejectReason.BoosterNotAvailable, State);

            return MoveRightmostToReserve();
        }

        /// <summary>Chuyển tối đa 3 Tile ngoài cùng bên phải của Tray vào Reserve: Tile thứ i vào cột i, chồng lên Tile đang có.</summary>
        private SelectionResult MoveRightmostToReserve()
        {
            int count = Math.Min(ReserveCapacity, tray.Count);
            var moved = tray.GetRange(tray.Count - count, count);
            tray.RemoveRange(tray.Count - count, count);
            for (int i = 0; i < moved.Count; i++)
            {
                moved[i].State = TileState.Reserved;
                moved[i].ReserveSlot = i;
                reserve.Add(moved[i]);
            }
            var steps = new List<SelectionStep>
            {
                new SelectionStep(SelectionStepKind.MovedToReserve, moved.ToArray(), tray.ToArray())
            };
            return Finish(steps);
        }

        /// <summary>Số Tile nằm dưới Tile này trong cùng cột Reserve (0 = đáy cột).</summary>
        public int ReserveDepth(BoardTile tile)
        {
            int depth = 0;
            foreach (BoardTile other in reserve)
            {
                if (other == tile) break;
                if (other.ReserveSlot == tile.ReserveSlot) depth++;
            }
            return depth;
        }

        /// <summary>Tile trong Reserve bị Tile cất sau (cùng cột) đè lên: chưa lấy về được.</summary>
        public bool IsCoveredInReserve(BoardTile tile)
        {
            for (int i = reserve.IndexOf(tile) + 1; i > 0 && i < reserve.Count; i++)
                if (reserve[i].ReserveSlot == tile.ReserveSlot) return true;
            return false;
        }

        // ---------------- Chơi tiếp ----------------

        /// <summary>Đã dùng "Chơi tiếp" trong lượt này (mỗi lượt chơi Level chỉ 1 lần).</summary>
        public bool PlayOnUsed { get; private set; }

        /// <summary>"Chơi tiếp" chỉ dùng khi thua vì Tray đầy và chưa dùng trong lượt này.</summary>
        public bool CanPlayOn => State == LevelState.Failed && !PlayOnUsed && tray.Count >= TrayCapacity;

        /// <summary>
        /// Chơi tiếp: rút 3 Tile ngoài cùng bên phải của Tray đầy lên khu Reserve rồi chơi tiếp lượt đang thua.
        /// Không phải Booster nên không tốn lượt Booster; việc trừ PlayOnCost Gold do UI làm trước khi gọi.
        /// </summary>
        public SelectionResult TryPlayOn()
        {
            if (!CanPlayOn) return SelectionResult.Rejected(SelectionRejectReason.BoosterNotAvailable, State);
            PlayOnUsed = true;
            return MoveRightmostToReserve();
        }

        /// <summary>
        /// Lấy một Tile từ Reserve về Tray (không tốn Booster). Cần Tray còn chỗ và Tile không bị Tile khác đè. Tile vào Tray như khi chọn từ Board
        /// (xếp cạnh Tile cùng loại, kiểm tra Match 3).
        /// </summary>
        public SelectionResult TryReturnFromReserve(string tileId)
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);
            BoardTile tile = GetTile(tileId);
            if (tile == null || !reserve.Contains(tile)) return SelectionResult.Rejected(SelectionRejectReason.TileNotFound, State);
            if (IsCoveredInReserve(tile)) return SelectionResult.Rejected(SelectionRejectReason.TileNotSelectable, State);
            if (tray.Count >= TrayCapacity) return SelectionResult.Rejected(SelectionRejectReason.TrayFull, State);

            reserve.Remove(tile);
            var steps = new List<SelectionStep>();
            MoveToTray(tile, steps);
            ResolveMatch(tile.HerbId, steps);
            return Finish(steps);
        }

        // ---------------- Magic Match ----------------

        /// <summary>Magic Match dùng được khi tìm được một loại Herb đủ Tile để hoàn thành Match 3.</summary>
        public bool CanMagicMatch => State == LevelState.Playing && FindMagicTarget(out _, out _) != null;

        /// <summary>
        /// Magic Match: tự hoàn thành 1 Match 3, lấy cả Tile bị che trên Board. Thứ tự ưu tiên:
        /// 1) loại có 2 Tile trong Tray; 2) loại có 1 Tile trong Tray; (cùng mức thì loại vào Tray sớm nhất);
        /// 3) Tray trống (hoặc không loại nào đủ Tile): loại còn nhiều Tile nhất trên Board.
        /// Thưởng 1 Herb như Match 3 thường. Tile trong Reserve không được dùng.
        /// </summary>
        public SelectionResult TryMagicMatch()
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);
            string herbId = FindMagicTarget(out List<BoardTile> fromTray, out List<BoardTile> fromBoard);
            if (herbId == null) return SelectionResult.Rejected(SelectionRejectReason.BoosterNotAvailable, State);

            var matched = new List<BoardTile>(MatchCount);
            foreach (BoardTile tile in fromTray)
            {
                tray.Remove(tile);
                tile.State = TileState.Removed;
                matched.Add(tile);
            }
            foreach (BoardTile tile in fromBoard)
            {
                if (tile.GluePartner != null)
                {
                    tile.GluePartner.GluePartner = null; // Tile kia của nhóm Glue trở thành Tile thường
                    tile.GluePartner = null;
                }
                tile.State = TileState.Removed;
                matched.Add(tile);
            }
            collectedHerbs[herbId] = collectedHerbs.TryGetValue(herbId, out int count) ? count + 1 : 1;
            RefreshBlocking();

            var steps = new List<SelectionStep>
            {
                new SelectionStep(SelectionStepKind.Matched, matched.ToArray(), tray.ToArray(), herbId)
            };
            return Finish(steps);
        }

        /// <summary>Tìm loại Herb cho Magic Match và các Tile sẽ dùng. Trả về null nếu không có.</summary>
        private string FindMagicTarget(out List<BoardTile> fromTray, out List<BoardTile> fromBoard)
        {
            fromTray = null;
            fromBoard = null;

            // Đếm Tile trong Tray theo thứ tự xuất hiện (loại vào Tray sớm nhất đứng trước).
            var order = new List<string>();
            var trayCount = new Dictionary<string, int>();
            foreach (BoardTile tile in tray)
            {
                if (!trayCount.ContainsKey(tile.HerbId)) { trayCount[tile.HerbId] = 0; order.Add(tile.HerbId); }
                trayCount[tile.HerbId]++;
            }

            for (int wanted = MatchCount - 1; wanted >= 1; wanted--)
                foreach (string herbId in order)
                    if (trayCount[herbId] == wanted && TryPickBoardTiles(herbId, MatchCount - wanted, out fromBoard))
                    {
                        fromTray = tray.FindAll(t => t.HerbId == herbId);
                        return herbId;
                    }

            // Tray trống hoặc không loại nào trong Tray đủ Tile: chọn loại còn nhiều Tile nhất trên Board.
            var boardOrder = new List<string>();
            var boardCount = new Dictionary<string, int>();
            foreach (BoardTile tile in tiles)
            {
                if (!tile.IsOnBoard) continue;
                if (!boardCount.ContainsKey(tile.HerbId)) { boardCount[tile.HerbId] = 0; boardOrder.Add(tile.HerbId); }
                boardCount[tile.HerbId]++;
            }
            // Sắp theo số Tile giảm dần; bằng nhau giữ thứ tự xuất hiện trong dữ liệu level.
            var ranked = new List<string>(boardOrder);
            ranked.Sort((a, b) => b == a ? 0 : boardCount[b] != boardCount[a]
                ? boardCount[b].CompareTo(boardCount[a])
                : boardOrder.IndexOf(a).CompareTo(boardOrder.IndexOf(b)));
            foreach (string herbId in ranked)
            {
                if (trayCount.ContainsKey(herbId)) continue; // loại trong Tray đã thử ở trên
                if (boardCount[herbId] < MatchCount) break;
                if (!TryPickBoardTiles(herbId, MatchCount, out fromBoard)) continue;
                fromTray = new List<BoardTile>();
                return herbId;
            }
            fromBoard = null;
            return null;
        }

        /// <summary>Chọn needed Tile của một loại trên Board: ưu tiên Tile chọn được, rồi Tile ở Layer cao hơn.</summary>
        private bool TryPickBoardTiles(string herbId, int needed, out List<BoardTile> picked)
        {
            var candidates = tiles.FindAll(t => t.IsOnBoard && t.HerbId == herbId);
            candidates.Sort((a, b) =>
            {
                int selectable = (b.State == TileState.Selectable).CompareTo(a.State == TileState.Selectable);
                return selectable != 0 ? selectable : b.Layer.CompareTo(a.Layer);
            });
            picked = candidates.Count >= needed ? candidates.GetRange(0, needed) : null;
            return picked != null;
        }

        // ---------------- Extra Slot ----------------

        /// <summary>Extra Slot dùng được 1 lần mỗi lượt chơi Level.</summary>
        public bool CanExtraSlot => State == LevelState.Playing && !ExtraSlotUsed;

        /// <summary>Extra Slot: Tray tăng từ 7 lên 8 ô đến hết lượt chơi. Retry/Level mới tạo LevelSession mới nên trở về 7.</summary>
        public SelectionResult TryExtraSlot()
        {
            if (State != LevelState.Playing) return SelectionResult.Rejected(SelectionRejectReason.NotPlaying, State);
            if (ExtraSlotUsed) return SelectionResult.Rejected(SelectionRejectReason.BoosterNotAvailable, State);
            ExtraSlotUsed = true;
            TrayCapacity = Math.Max(TrayCapacity, ExtraSlotCapacity);
            var steps = new List<SelectionStep>
            {
                new SelectionStep(SelectionStepKind.TrayExpanded, Array.Empty<BoardTile>(), tray.ToArray())
            };
            return Finish(steps);
        }

        // ---------------- Chung ----------------

        /// <summary>Tính kết quả, chuyển sang Processing và trả về kết quả cho UI.</summary>
        private SelectionResult Finish(List<SelectionStep> steps)
        {
            RefreshBlocking();
            pendingOutcome = EvaluateOutcome();
            SetState(LevelState.Processing);
            return SelectionResult.Done(steps, pendingOutcome);
        }
    }
}
