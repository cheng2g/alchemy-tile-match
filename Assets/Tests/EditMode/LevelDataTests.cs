using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra LevelParser và 10 file level thật trong Resources/Levels.</summary>
    public sealed class LevelDataTests
    {
        private GameDatabase database;

        [OneTimeSetUp]
        public void Load() => database = Resources.Load<GameDatabase>(GameDatabase.ResourcePath);

        private static string Resolve(string name) =>
            name == "Moon Mint" || name == "moon_mint" ? "moon_mint" : name == "Rose" ? "rose" : null;

        [Test]
        public void PixelFormat_ConvertsToCells()
        {
            const string json = "{\"levelId\":3,\"tiles\":[" +
                                "{\"id\":\"a\",\"herb\":\"Moon Mint\",\"layer\":0,\"x\":-150,\"y\":190}," +
                                "{\"id\":\"b\",\"herb\":\"Moon Mint\",\"layer\":1,\"x\":-75,\"y\":95}," +
                                "{\"id\":\"c\",\"herb\":\"moon_mint\",\"layer\":0,\"x\":150,\"y\":0}]}";
            var errors = new List<string>();
            Assert.IsTrue(LevelParser.TryParse(json, Resolve, out LevelDefinition level, errors), string.Join("\n", errors));
            TileDefinition a = level.Tiles[0];
            Assert.AreEqual(-1f, a.X, 1e-4);
            Assert.AreEqual(1f, a.Y, 1e-4);
            Assert.AreEqual("moon_mint", level.Tiles[2].HerbId);
            Assert.AreEqual(0, a.GlueGroup, "Thiếu glueGroup vẫn đọc được");
        }

        [Test]
        public void CellFormat_UsesTopLeftOrigin()
        {
            const string json = "{\"schema\":\"AlchemyTileMatch.Level.v1\",\"levelId\":1,\"board\":{\"cols\":8,\"rows\":10,\"tileSize\":1}," +
                                "\"tiles\":[{\"id\":\"a\",\"herb\":\"Rose\",\"x\":1.5,\"y\":7,\"layer\":0,\"glueGroup\":0}," +
                                "{\"id\":\"b\",\"herb\":\"Rose\",\"x\":2.5,\"y\":7,\"layer\":0,\"glueGroup\":0}," +
                                "{\"id\":\"c\",\"herb\":\"Rose\",\"x\":3.5,\"y\":7,\"layer\":0,\"glueGroup\":0}]}";
            var errors = new List<string>();
            Assert.IsTrue(LevelParser.TryParse(json, Resolve, out LevelDefinition level, errors), string.Join("\n", errors));
            Assert.AreEqual(2f, level.Tiles[0].X, 1e-4);
            Assert.AreEqual(6.5f, level.Tiles[0].Y, 1e-4);
        }

        [Test]
        public void Parser_ReportsBadData()
        {
            const string json = "{\"tiles\":[" +
                                "{\"id\":\"a\",\"herb\":\"Moon Mint\",\"layer\":0,\"x\":0,\"y\":0,\"glueGroup\":4}," +
                                "{\"id\":\"a\",\"herb\":\"Moon Mint\",\"layer\":0,\"x\":75,\"y\":0}," +
                                "{\"id\":\"c\",\"herb\":\"Unknown\",\"layer\":0,\"x\":600,\"y\":0}]}";
            var errors = new List<string>();
            Assert.IsFalse(LevelParser.TryParse(json, Resolve, out _, errors));
            Assert.IsTrue(errors.Any(e => e.Contains("Trùng mã")));
            Assert.IsTrue(errors.Any(e => e.Contains("Unknown")));
            Assert.IsTrue(errors.Any(e => e.Contains("chồng lên nhau")));
            Assert.IsTrue(errors.Any(e => e.Contains("Nhóm Glue 4")));
            Assert.IsTrue(errors.Any(e => e.Contains("không chia hết cho 3")));
        }

        [Test]
        public void AllTenLevels_LoadWithoutErrors()
        {
            for (int level = 1; level <= 10; level++)
            {
                var errors = new List<string>();
                bool ok = LevelLoader.TryLoad(level, database, out LevelDefinition definition, errors);
                Assert.IsTrue(ok, $"Level {level}:\n" + string.Join("\n", errors));
                Assert.Greater(definition.Tiles.Count, 0);
            }
        }

        [Test]
        public void LevelOne_UsesMoonMintAndDawnFlower_AndIsWinnable()
        {
            Assert.IsTrue(LevelLoader.TryLoad(1, database, out LevelDefinition level, new List<string>()));
            CollectionAssert.AreEquivalent(new[] { "moon_mint", "dawn_flower" },
                level.Tiles.Select(t => t.HerbId).Distinct().ToArray());
            Assert.AreEqual(LevelState.Win, GreedyPlay(level), "Bot đơn giản phải thắng được Level 1");
        }

        [Test]
        public void LevelFour_HasGlueGroups()
        {
            Assert.IsTrue(LevelLoader.TryLoad(4, database, out LevelDefinition level, new List<string>()));
            var session = new LevelSession(level);
            Assert.Greater(session.Tiles.Count(t => t.GluePartner != null), 0);
        }

        /// <summary>
        /// Bot chơi tham lam: ưu tiên Tile cùng loại với Tile đang có nhiều nhất trong Tray. Trả về trạng thái kết thúc.
        /// Dùng để phát hiện level chắc chắn không thể thắng, không phải để đo độ khó.
        /// </summary>
        public static LevelState GreedyPlay(LevelDefinition level)
        {
            var session = new LevelSession(level);
            session.Start();
            for (int guard = 0; guard < 1000 && session.State == LevelState.Playing; guard++)
            {
                BoardTile best = null;
                int bestScore = int.MinValue;
                foreach (BoardTile tile in session.Tiles)
                {
                    if (!session.CanSelect(tile)) continue;
                    int score = session.Tray.Count(t => t.HerbId == tile.HerbId) * 10 + tile.Layer;
                    if (tile.GluePartner != null) score -= 5;
                    if (score > bestScore) { bestScore = score; best = tile; }
                }
                if (best == null) break;
                session.TrySelect(best.Id);
                session.CompleteProcessing();
            }
            return session.State;
        }
    }
}
