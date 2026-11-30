using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AlchemyTileMatch.Tests
{
    public sealed class LevelSessionTests
    {
        /// <summary>Tạo Tile; x, y tính bằng ô.</summary>
        private static TileDefinition T(string id, string herb, float x, float y = 0f, int layer = 0, int glue = 0) =>
            new TileDefinition(id, herb, layer, x, y, glue);

        private static LevelSession Start(params TileDefinition[] tiles)
        {
            var session = new LevelSession(new LevelDefinition(1, "test", tiles));
            session.Start();
            return session;
        }

        /// <summary>Chọn Tile và giả lập UI chạy xong animation.</summary>
        private static SelectionResult Pick(LevelSession session, string id)
        {
            SelectionResult result = session.TrySelect(id);
            if (result.Accepted) session.CompleteProcessing();
            return result;
        }

        [Test]
        public void UpperLayerBlocksOverlappingLowerTile()
        {
            var session = Start(T("low", "a", 0f), T("top", "a", 0.5f, 0.5f, 1), T("side", "a", 2f));
            Assert.AreEqual(TileState.Blocked, session.GetTile("low").State);
            Assert.AreEqual(TileState.Selectable, session.GetTile("top").State);

            Assert.AreEqual(SelectionRejectReason.TileNotSelectable, session.TrySelect("low").RejectReason);
            Pick(session, "top");
            Assert.AreEqual(TileState.Selectable, session.GetTile("low").State);
        }

        [Test]
        public void AdjacentTilesDoNotBlock()
        {
            var session = Start(T("a", "a", 0f), T("b", "a", 1f, 0f, 1), T("c", "a", 0f, 1f, 1));
            Assert.AreEqual(TileState.Selectable, session.GetTile("a").State);
        }

        [Test]
        public void ThreeOfAKind_AreRemoved_AndRewardOneHerb_ThenWin()
        {
            var session = Start(T("1", "mint", 0), T("2", "rose", 1), T("3", "mint", 2), T("4", "rose", 3),
                T("5", "mint", 4), T("6", "rose", 5));
            Pick(session, "1");
            Pick(session, "2");
            SelectionResult third = Pick(session, "3");
            CollectionAssert.AreEqual(new[] { "1", "3", "2" }, third.Steps[0].TraySnapshot.Select(t => t.Id).ToArray(),
                "Tile cùng loại được xếp cạnh nhau");

            SelectionResult match = Pick(session, "5");
            Assert.AreEqual(SelectionStepKind.Matched, match.Steps[1].Kind);
            Assert.AreEqual("mint", match.Steps[1].RewardHerbId);
            Assert.AreEqual(1, session.Tray.Count);
            Assert.AreEqual(TileState.Removed, session.GetTile("1").State);
            Assert.AreEqual(1, session.CollectedHerbs["mint"]);

            Pick(session, "4");
            SelectionResult last = Pick(session, "6");
            Assert.AreEqual(LevelState.Win, last.Outcome);
            Assert.AreEqual(LevelState.Win, session.State);
            Assert.AreEqual(1, session.CollectedHerbs["rose"]);
        }

        [Test]
        public void TrayFull_Fails()
        {
            var tiles = new List<TileDefinition>();
            string[] herbs = { "a", "b", "c", "d", "e", "f", "g" };
            for (int i = 0; i < 21; i++) tiles.Add(T("t" + i, herbs[i % 7], i * 1f));
            var session = Start(tiles.ToArray());
            for (int i = 0; i < 6; i++) Pick(session, "t" + i);
            Assert.AreEqual(LevelState.Playing, session.State);

            SelectionResult seventh = Pick(session, "t6");
            Assert.AreEqual(LevelState.Failed, seventh.Outcome);
            Assert.AreEqual(LevelState.Failed, session.State);
            Assert.AreEqual(SelectionRejectReason.NotPlaying, session.TrySelect("t7").RejectReason);
        }

        [Test]
        public void SeventhTileThatCompletesMatch_DoesNotFail()
        {
            var session = Start(T("a1", "a", 0), T("b", "b", 1), T("c", "c", 2), T("d", "d", 3), T("e", "e", 4),
                T("a2", "a", 5), T("a3", "a", 6), T("b2", "b", 7), T("b3", "b", 8), T("c2", "c", 9), T("c3", "c", 10),
                T("d2", "d", 11), T("d3", "d", 12), T("e2", "e", 13), T("e3", "e", 14));
            foreach (string id in new[] { "a1", "b", "c", "d", "e", "a2" }) Pick(session, id);
            Assert.AreEqual(6, session.Tray.Count);
            SelectionResult result = Pick(session, "a3");
            Assert.AreEqual(LevelState.Playing, result.Outcome);
            Assert.AreEqual(4, session.Tray.Count);
        }

        [Test]
        public void ProcessingBlocksNewSelection_UntilCompleted()
        {
            var session = Start(T("1", "a", 0), T("2", "a", 1), T("3", "a", 2));
            Assert.IsTrue(session.TrySelect("1").Accepted);
            Assert.AreEqual(LevelState.Processing, session.State);
            Assert.AreEqual(SelectionRejectReason.NotPlaying, session.TrySelect("2").RejectReason);
            session.CompleteProcessing();
            Assert.IsTrue(session.TrySelect("2").Accepted);
        }

        [Test]
        public void PauseAndResume()
        {
            var session = Start(T("1", "a", 0), T("2", "a", 1), T("3", "a", 2));
            Assert.IsTrue(session.Pause());
            Assert.AreEqual(SelectionRejectReason.NotPlaying, session.TrySelect("1").RejectReason);
            Assert.IsTrue(session.Resume());
            Assert.AreEqual(LevelState.Playing, session.State);
        }

        [Test]
        public void PauseDuringProcessing_ResumesToOutcome()
        {
            var session = Start(T("1", "a", 0), T("2", "a", 1), T("3", "a", 2));
            Pick(session, "1");
            Pick(session, "2");
            session.TrySelect("3");
            session.Pause();
            session.CompleteProcessing(); // animation chạy xong khi đang tạm dừng
            Assert.AreEqual(LevelState.Paused, session.State);
            session.Resume();
            Assert.AreEqual(LevelState.Win, session.State);
        }

        [Test]
        public void Glue_SelectsBothTiles_AndRemovesGlue()
        {
            var session = Start(T("g1", "a", 0, 0, 0, 1), T("g2", "b", 1, 0, 0, 1), T("a2", "a", 2), T("a3", "a", 3),
                T("b2", "b", 4), T("b3", "b", 5));
            Assert.AreSame(session.GetTile("g2"), session.GetTile("g1").GluePartner);

            SelectionResult result = Pick(session, "g2");
            Assert.AreEqual(2, result.Steps.Count(s => s.Kind == SelectionStepKind.MovedToTray));
            Assert.AreEqual("g2", result.Steps[0].Tiles[0].Id, "Tile được chạm vào Tray trước");
            Assert.AreEqual(2, session.Tray.Count);
            Assert.IsNull(session.GetTile("g1").GluePartner);
            Assert.IsNull(session.GetTile("g2").GluePartner);
        }

        [Test]
        public void Glue_NeedsBothTilesUncovered()
        {
            var session = Start(T("g1", "a", 0, 0, 0, 1), T("g2", "a", 1, 0, 0, 1), T("cover", "a", 1, 0.5f, 1));
            Assert.AreEqual(TileState.Selectable, session.GetTile("g1").State);
            Assert.AreEqual(SelectionRejectReason.GluePartnerNotSelectable, session.TrySelect("g1").RejectReason);
            Assert.IsFalse(session.CanSelect(session.GetTile("g1")));
            Pick(session, "cover");
            Assert.IsTrue(session.TrySelect("g1").Accepted);
        }

        [Test]
        public void Glue_WithOneFreeSlot_MatchFirstThenSecondTileEnters()
        {
            // Tray có 6 Tile, trong đó 2 Tile "a"; Glue (a, z): "a" vào → ghép 3 → còn chỗ cho "z".
            var session = Start(T("a1", "a", 0), T("a2", "a", 1), T("b1", "b", 2), T("b2", "b", 3), T("c1", "c", 4),
                T("c2", "c", 5), T("ga", "a", 6, 0, 0, 1), T("gz", "z", 7, 0, 0, 1),
                T("b3", "b", 8), T("c3", "c", 9), T("z2", "z", 10), T("z3", "z", 11));
            foreach (string id in new[] { "a1", "a2", "b1", "b2", "c1", "c2" }) Pick(session, id);
            SelectionResult result = Pick(session, "ga");
            Assert.AreEqual(LevelState.Playing, result.Outcome);
            Assert.AreEqual(5, session.Tray.Count);
            Assert.AreEqual(TileState.Selected, session.GetTile("gz").State);
        }

        [Test]
        public void Glue_WithOneFreeSlot_AndNoMatch_Fails()
        {
            var session = Start(T("a1", "a", 0), T("b1", "b", 1), T("c1", "c", 2), T("d1", "d", 3), T("e1", "e", 4),
                T("f1", "f", 5), T("g1", "x", 6, 0, 0, 1), T("g2", "y", 7, 0, 0, 1));
            foreach (string id in new[] { "a1", "b1", "c1", "d1", "e1", "f1" }) Pick(session, id);
            SelectionResult result = Pick(session, "g1");
            Assert.AreEqual(LevelState.Failed, result.Outcome);
            Assert.AreEqual(1, result.Steps.Count);
            Assert.IsTrue(session.GetTile("g2").IsOnBoard);
        }

        [Test]
        public void NoSelectableTile_IsReportedAsFailed()
        {
            // Dữ liệu lỗi: hai Tile Glue, mỗi Tile bị Tile của nhóm còn lại che.
            LogAssert.Expect(LogType.Error, new Regex("không Tile nào chọn được"));
            var session = Start(T("g1", "a", 0, 0, 1, 1), T("g2", "a", 3, 0, 0, 1), T("h1", "a", 3, 0.5f, 1, 2),
                T("h2", "a", 0, 0.5f, 0, 2));
            Assert.AreEqual(LevelState.Failed, session.State);
        }
    }
}
