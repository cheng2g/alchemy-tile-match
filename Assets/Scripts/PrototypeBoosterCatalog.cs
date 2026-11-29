public static class PrototypeBoosterCatalog
{
    public const int Undo = 0;
    public const int Shuffle = 1;
    public const int Reserve = 2;

    public sealed class Booster
    {
        public readonly string Name;
        public readonly int UnlockLevel;
        public readonly int Price;
        public readonly string Description;

        public Booster(string name, int unlockLevel, int price, string description)
        {
            Name = name;
            UnlockLevel = unlockLevel;
            Price = price;
            Description = description;
        }
    }

    private static readonly Booster[] Boosters =
    {
        new Booster("Undo", 2, 60, "Return the latest unmatched Tray tile"),
        new Booster("Shuffle", 4, 120, "Shuffle selectable Board herbs"),
        new Booster("Reverse", 7, 300, "Move up to 3 rightmost Tray tiles")
    };

    public static int Count => Boosters.Length;
    public static Booster Get(int index) => index >= 0 && index < Boosters.Length ? Boosters[index] : null;
}
