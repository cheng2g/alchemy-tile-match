using System.Collections.Generic;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Dữ liệu game giả cho test: 2 Herb, 1 Potion, 2 Booster, 10 Level.</summary>
    internal sealed class FakeCatalog : IGameCatalog
    {
        private readonly Dictionary<ItemKind, List<string>> ids = new Dictionary<ItemKind, List<string>>
        {
            { ItemKind.Herb, new List<string> { "moon_mint", "dawn_flower" } },
            { ItemKind.Potion, new List<string> { "healing_potion" } },
            { ItemKind.Booster, new List<string> { "undo", "shuffle" } }
        };

        public int FinalLevel { get; set; } = 10;
        public int StartingGold { get; set; }
        public int MaxLives { get; set; } = 5;
        public int StartingBoosterCount { get; set; }

        public bool Contains(ItemKind kind, string id) => id != null && ids[kind].Contains(id);
        public IReadOnlyList<string> GetIds(ItemKind kind) => ids[kind];
    }
}
