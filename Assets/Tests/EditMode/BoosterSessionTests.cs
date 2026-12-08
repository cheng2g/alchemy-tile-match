using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra 5 Booster trong LevelSession (BOOSTER_SYSTEM.md, quyết định 30/11/2026).</summary>
    public sealed class BoosterSessionTests
    {
        private static TileDefinition T(string id, string herb, float x, float y = 0f, int layer = 0, int glue = 0) =>
            new TileDefinition(id, herb, layer, x, y, glue);

        private static LevelSession Start(params TileDefinition[] tiles)
        {
            var session = new LevelSession(new LevelDefinition(1, "test", tiles));
            session.Start();
            return session;
        }

        private static SelectionResult Done(LevelSession session, SelectionResult result)
        {
            if (result.Accepted) session.CompleteProcessing();
            return result;
        }

        private static SelectionResult Pick(LevelSession s, string id) => Done(s, s.TrySelect(id));

        // ---------- Undo ----------

        [Test]
        public void Undo_ReturnsLastTileToBoard()
        {
            var s = Start(T("a1", "a", 0), T("b1", "b", 1), T("a2", "a", 2), T("a3", "a", 3), T("b2", "b", 4), T("b3", "b", 5));
            Pick(s, "a1");
            Pick(s, "b1");
            Assert.IsTrue(s.CanUndo);
            SelectionResult result = Done(s, s.TryUndo());
            Assert.AreEqual(SelectionStepKind.ReturnedToBoard, result.Steps[0].Kind);
            Assert.AreEqual(TileState.Selectable, s.GetTile("b1").State);
            CollectionAssert.AreEqual(new[] { "a1" }, s.Tray.Select(t => t.Id).ToArray());
        }

        [Test]
        public void Undo_CannotRestoreMatchedTile()
        {
            var s = Start(T("a1", "a", 0), T("a2", "a", 1), T("a3", "a", 2), T("b1", "b", 3), T("b2", "b", 4), T("b3", "b", 5));
            Pick(s, "a1");
            Pick(s, "a2");
            Pick(s, "a3"); // ghép 3 → Tile bị tiêu thụ
            Assert.IsFalse(s.CanUndo);
            Assert.AreEqual(SelectionRejectReason.BoosterNotAvailable, s.TryUndo().RejectReason);
        }

        [Test]
        public void Undo_GluePair_ReturnsBothAndRestoresGlue()
        {
            var s = Start(T("g1", "a", 0, 0, 0, 1), T("g2", "b", 1, 0, 0, 1), T("a2", "a", 2), T("a3", "a", 3), T("b2", "b", 4), T("b3", "b", 5));
            Pick(s, "g1");
            Done(s, s.TryUndo());
            Assert.AreEqual(0, s.Tray.Count);
            Assert.AreSame(s.GetTile("g2"), s.GetTile("g1").GluePartner);
        }

        [Test]
        public void Undo_ReturnsTileUnderTileAboveAsBlocked()
        {
            var s = Start(T("low", "a", 0), T("top", "b", 0.5f, 0.5f, 1), T("a2", "a", 3), T("a3", "a", 4), T("b2", "b", 5), T("b3", "b", 6));
            Pick(s, "top");
            Assert.AreEqual(TileState.Selectable, s.GetTile("low").State);
            Done(s, s.TryUndo());
            Assert.AreEqual(TileState.Blocked, s.GetTile("low").State, "Tile trở về che lại Tile bên dưới");
        }

        // ---------- Shuffle ----------

        [Test]
        public void Shuffle_KeepsCountsPositionsAndTray()
        {
            var tiles = new List<TileDefinition>();
            string[] herbs = { "a", "b", "c" };
            for (int i = 0; i < 9; i++) tiles.Add(T("t" + i, herbs[i % 3], i, 0, i % 2));
            var s = Start(tiles.ToArray());
            Pick(s, "t1");
            var before = s.Tiles.Where(t => t.IsOnBoard).GroupBy(t => t.HerbId).ToDictionary(g => g.Key, g => g.Count());

            SelectionResult result = Done(s, s.TryShuffle(new System.Random(7)));
            Assert.IsTrue(result.Accepted);
            var after = s.Tiles.Where(t => t.IsOnBoard).GroupBy(t => t.HerbId).ToDictionary(g => g.Key, g => g.Count());
            CollectionAssert.AreEquivalent(before, after);
            Assert.AreEqual("b", s.GetTile("t1").HerbId, "Tile trong Tray không đổi");
            Assert.AreEqual(1f, s.GetTile("t1").X);
        }

        [Test]
        public void Shuffle_NotAvailableWithOneHerbType()
        {
            var s = Start(T("1", "a", 0), T("2", "a", 1), T("3", "a", 2));
            Assert.IsFalse(s.CanShuffle);
        }

        // ---------- Reserve ----------

        [Test]
        public void Reserve_MovesRightmostThree_AndReturnsOneByOne()
        {
            var s = Start(T("a1", "a", 0), T("b1", "b", 1), T("c1", "c", 2), T("d1", "d", 3),
                T("a2", "a", 4), T("a3", "a", 5), T("b2", "b", 6), T("b3", "b", 7), T("c2", "c", 8), T("c3", "c", 9),
                T("d2", "d", 10), T("d3", "d", 11));
            foreach (string id in new[] { "a1", "b1", "c1", "d1" }) Pick(s, id);

            SelectionResult result = Done(s, s.TryReserve());
            Assert.AreEqual(SelectionStepKind.MovedToReserve, result.Steps[0].Kind);
            CollectionAssert.AreEqual(new[] { "a1" }, s.Tray.Select(t => t.Id).ToArray());
            CollectionAssert.AreEqual(new[] { "b1", "c1", "d1" }, s.Reserve.Select(t => t.Id).ToArray());
            Assert.AreEqual(TileState.Reserved, s.GetTile("c1").State);
            Assert.IsFalse(s.CanReserve, "Reserve còn Tile thì không lưu thêm");

            Done(s, s.TryReturnFromReserve("c1"));
            Assert.AreEqual(2, s.Reserve.Count);
            Assert.IsTrue(s.Tray.Any(t => t.Id == "c1"));
        }

        [Test]
        public void Reserve_TilesDoNotMatch_AndBlockWinUntilReturned()
        {
            var s = Start(T("a1", "a", 0), T("a2", "a", 1), T("a3", "a", 2));
            Pick(s, "a1");
            Pick(s, "a2");
            Done(s, s.TryReserve());
            Assert.AreEqual(2, s.Reserve.Count);
            Pick(s, "a3"); // 1 Tile "a" trong Tray + 2 trong Reserve → chưa ghép
            Assert.AreEqual(LevelState.Playing, s.State);
            Done(s, s.TryReturnFromReserve("a1"));
            SelectionResult last = Done(s, s.TryReturnFromReserve("a2"));
            Assert.AreEqual(LevelState.Win, last.Outcome);
        }

        // ---------- Chơi tiếp ----------

        /// <summary>4 loại, mỗi loại 6 Tile; chọn theo thứ tự này không tạo bộ 3 nào trong 8 lần chọn đầu.</summary>
        private static LevelSession StartForPlayOn()
        {
            var tiles = new List<TileDefinition>();
            string[] herbs = { "a", "b", "c", "d" };
            for (int i = 0; i < 24; i++) tiles.Add(T(herbs[i % 4] + (i / 4 + 1), herbs[i % 4], i));
            return Start(tiles.ToArray());
        }

        private static string[] Ids(IEnumerable<BoardTile> tiles) => tiles.Select(t => t.Id).ToArray();

        [Test]
        public void PlayOn_FullTray_MovesRightmostThreeToReserve_AndContinues()
        {
            var s = StartForPlayOn();
            Assert.IsFalse(s.CanPlayOn, "Đang chơi thì không dùng được");
            foreach (string id in new[] { "a1", "b1", "c1", "d1", "a2", "b2", "c2" }) Pick(s, id);
            Assert.AreEqual(LevelState.Failed, s.State);
            Assert.IsTrue(s.CanPlayOn);
            string[] trayBefore = Ids(s.Tray);

            SelectionResult result = Done(s, s.TryPlayOn());
            Assert.IsTrue(result.Accepted);
            Assert.AreEqual(LevelState.Playing, s.State);
            Assert.AreEqual(SelectionStepKind.MovedToReserve, result.Steps[0].Kind);
            CollectionAssert.AreEqual(trayBefore.Take(4).ToArray(), Ids(s.Tray));
            CollectionAssert.AreEqual(trayBefore.Skip(4).ToArray(), Ids(s.Reserve));
        }

        [Test]
        public void PlayOn_OnlyOncePerSession()
        {
            var s = StartForPlayOn();
            foreach (string id in new[] { "a1", "b1", "c1", "d1", "a2", "b2", "c2" }) Pick(s, id);
            Done(s, s.TryPlayOn());
            // Tray còn a1 a2 b1 b2; thêm 3 Tile không tạo bộ 3 để đầy lại.
            foreach (string id in new[] { "c3", "c4", "d2" }) Pick(s, id);
            Assert.AreEqual(LevelState.Failed, s.State);
            Assert.IsFalse(s.CanPlayOn);
            Assert.IsFalse(s.TryPlayOn().Accepted);
        }

        [Test]
        public void PlayOn_StacksOnReserveBoosterTiles_TopMustBeTakenFirst()
        {
            var s = StartForPlayOn();
            foreach (string id in new[] { "a1", "b1", "c1" }) Pick(s, id);
            Done(s, s.TryReserve());
            foreach (string id in new[] { "a2", "b2", "c2", "d1", "a3", "b3", "c3" }) Pick(s, id);
            Assert.AreEqual(LevelState.Failed, s.State);
            Done(s, s.TryPlayOn());

            Assert.AreEqual(6, s.Reserve.Count);
            BoardTile bottom = s.GetTile("a1");
            BoardTile top = s.Reserve.Single(t => t.ReserveSlot == bottom.ReserveSlot && t != bottom);
            Assert.IsTrue(s.IsCoveredInReserve(bottom));
            Assert.IsFalse(s.IsCoveredInReserve(top));
            Assert.AreEqual(1, s.ReserveDepth(top));
            Assert.AreEqual(SelectionRejectReason.TileNotSelectable, s.TryReturnFromReserve("a1").RejectReason);

            Done(s, s.TryReturnFromReserve(top.Id));
            Assert.IsFalse(s.IsCoveredInReserve(bottom), "Lấy Tile trên thì Tile dưới mở ra");
            Assert.IsTrue(Done(s, s.TryReturnFromReserve("a1")).Accepted);
        }

        // ---------- Magic Match ----------

        [Test]
        public void MagicMatch_PrefersHerbWithPairInTray_TakesCoveredTile()
        {
            var s = Start(T("a1", "a", 0), T("a2", "a", 1), T("b1", "b", 2),
                T("a3", "a", 4, 0, 0), T("cover", "c", 4, 0.5f, 1), T("b2", "b", 6), T("b3", "b", 7),
                T("c2", "c", 8), T("c3", "c", 9));
            Pick(s, "b1");
            Pick(s, "a1");
            Pick(s, "a2");
            Assert.AreEqual(TileState.Blocked, s.GetTile("a3").State);

            SelectionResult result = Done(s, s.TryMagicMatch());
            Assert.AreEqual("a", result.Steps[0].RewardHerbId);
            Assert.AreEqual(TileState.Removed, s.GetTile("a3").State, "Magic lấy cả Tile bị che");
            CollectionAssert.AreEqual(new[] { "b1" }, s.Tray.Select(t => t.Id).ToArray());
            Assert.AreEqual(1, s.CollectedHerbs["a"]);
        }

        [Test]
        public void MagicMatch_TrayEmpty_PicksHerbWithMostTiles()
        {
            var s = Start(T("a1", "a", 0), T("a2", "a", 1), T("a3", "a", 2),
                T("b1", "b", 3), T("b2", "b", 4), T("b3", "b", 5), T("b4", "b", 6), T("b5", "b", 7), T("b6", "b", 8));
            SelectionResult result = Done(s, s.TryMagicMatch());
            Assert.AreEqual("b", result.Steps[0].RewardHerbId);
            Assert.AreEqual(3, s.Tiles.Count(t => t.HerbId == "b" && t.State == TileState.Removed));
        }

        [Test]
        public void MagicMatch_Tie_UsesHerbEnteredTrayFirst()
        {
            var s = Start(T("b1", "b", 0), T("a1", "a", 1), T("a2", "a", 2), T("a3", "a", 3), T("b2", "b", 4), T("b3", "b", 5));
            Pick(s, "b1");
            Pick(s, "a1");
            Assert.AreEqual("b", Done(s, s.TryMagicMatch()).Steps[0].RewardHerbId);
        }

        // ---------- Extra Slot ----------

        [Test]
        public void ExtraSlot_IncreasesTrayToEight_OncePerSession()
        {
            var tiles = new List<TileDefinition>();
            string[] herbs = { "a", "b", "c", "d", "e", "f", "g", "h" };
            for (int i = 0; i < 24; i++) tiles.Add(T("t" + i, herbs[i % 8], i));
            var s = Start(tiles.ToArray());
            Done(s, s.TryExtraSlot());
            Assert.AreEqual(8, s.TrayCapacity);
            Assert.IsFalse(s.CanExtraSlot);
            Assert.AreEqual(SelectionRejectReason.BoosterNotAvailable, s.TryExtraSlot().RejectReason);

            for (int i = 0; i < 7; i++) Pick(s, "t" + i);
            Assert.AreEqual(LevelState.Playing, s.State, "7 Tile chưa đầy Tray 8 ô");
            Pick(s, "t7");
            Assert.AreEqual(LevelState.Failed, s.State);

            var retry = new LevelSession(s.Definition);
            Assert.AreEqual(LevelSession.DefaultTrayCapacity, retry.TrayCapacity, "Retry trở về 7 ô");
        }

        [Test]
        public void Boosters_RejectedWhenNotPlaying()
        {
            var s = new LevelSession(new LevelDefinition(1, "t", new[] { T("1", "a", 0), T("2", "a", 1), T("3", "a", 2) }));
            Assert.AreEqual(SelectionRejectReason.NotPlaying, s.TryExtraSlot().RejectReason);
            s.Start();
            s.Pause();
            Assert.AreEqual(SelectionRejectReason.NotPlaying, s.TryMagicMatch().RejectReason);
        }
    }
}
