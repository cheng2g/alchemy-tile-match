public static class PrototypeHerbCatalog
{
    public sealed class Herb
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int UnlockLevel;

        public Herb(string id, string name, int unlockLevel)
        {
            Id = id;
            Name = name;
            UnlockLevel = unlockLevel;
        }
    }

    private static readonly Herb[] Herbs =
    {
        // Order matches GameplayPrototypeModel.HerbIds and the save data arrays.
        // The first six entries keep their old index so existing saves stay valid.
        // Unlock levels follow docs/HERB_AND_POTION.md.
        new Herb("moon_mint", "Moon Mint", 1),
        new Herb("dawn_flower", "Dawn Flower", 1),
        new Herb("crystal_dew", "Crystal Dew", 2),
        new Herb("vital_root", "Vital Root", 3),
        new Herb("ember_mushroom", "Ember Mushroom", 6),
        new Herb("night_berry", "Night Berry", 7),
        new Herb("chamomile", "Chamomile", 2),
        new Herb("turmeric", "Turmeric", 3),
        new Herb("ginger", "Ginger", 4),
        new Herb("rose", "Rose", 6)
    };

    public static int Count => Herbs.Length;
    public static Herb Get(int index) => index >= 0 && index < Herbs.Length ? Herbs[index] : null;
}
