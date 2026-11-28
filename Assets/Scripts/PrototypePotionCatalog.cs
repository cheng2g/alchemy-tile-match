using System;

public static class PrototypePotionCatalog
{
    public sealed class Recipe
    {
        public readonly string Name;
        public readonly int UnlockLevel;
        public readonly int SellGold;
        public readonly int[] Ingredients;

        public Recipe(string name, int unlockLevel, int sellGold, params int[] ingredients)
        {
            if (ingredients == null || ingredients.Length != GameplayPrototypeModel.HerbIds.Length)
                throw new ArgumentException("Recipe needs one quantity per Herb.");
            Name = name;
            UnlockLevel = unlockLevel;
            SellGold = sellGold;
            Ingredients = ingredients;
        }
    }

    private static readonly Recipe[] Recipes =
    {
        new Recipe("Healing Potion", 1, 50, 2, 1, 0, 0, 0, 0),
        new Recipe("Cooling Potion", 2, 60, 1, 0, 1, 0, 0, 1),
        new Recipe("Vitality Potion", 3, 80, 0, 2, 0, 1, 0, 0),
        new Recipe("Energy Potion", 6, 100, 0, 0, 0, 2, 1, 0),
        new Recipe("Focus Elixir", 9, 130, 1, 0, 1, 0, 0, 1)
    };

    public static int Count => Recipes.Length;
    public static Recipe Get(int index) => index >= 0 && index < Recipes.Length ? Recipes[index] : null;
}
