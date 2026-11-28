public static class PrototypeHerbCatalog
{
    public sealed class Herb
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Rarity;
        public readonly int UnlockLevel;

        public Herb(string id, string name, string rarity, int unlockLevel)
        {
            Id = id;
            Name = name;
            Rarity = rarity;
            UnlockLevel = unlockLevel;
        }
    }

    private static readonly Herb[] Herbs =
    {
        new Herb("moon_mint", "Moon Mint", "Common", 1),
        new Herb("dawn_flower", "Dawn Flower", "Common", 1),
        new Herb("crystal_dew", "Crystal Dew", "Common", 1),
        new Herb("vital_root", "Vital Root", "Uncommon", 3),
        new Herb("ember_mushroom", "Ember Mushroom", "Uncommon", 6),
        new Herb("night_berry", "Night Berry", "Rare", 9)
    };

    public static int Count => Herbs.Length;
    public static Herb Get(int index) => index >= 0 && index < Herbs.Length ? Herbs[index] : null;
}
