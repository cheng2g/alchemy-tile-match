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
        // Ingredient order follows GameplayPrototypeModel.HerbIds:
        // Moon Mint, Dawn Flower, Crystal Dew, Vital Root, Ember Mushroom, Night Berry,
        // Chamomile, Turmeric, Ginger, Rose.
        // Recipes, prices and unlock level (Workshop opens at Level 5; each Recipe unlocks when its Herbs are available) follow docs/HERB_AND_POTION.md.
        new Recipe("Healing Potion", 5, 50, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0),
        new Recipe("Cooling Potion", 5, 60, 1, 0, 2, 0, 0, 0, 0, 0, 0, 0),
        new Recipe("Vitality Potion", 5, 80, 0, 2, 0, 1, 0, 0, 0, 0, 0, 0),
        new Recipe("Energy Potion", 6, 100, 0, 0, 0, 2, 1, 0, 0, 0, 0, 0),
        new Recipe("Focus Elixir", 7, 130, 1, 0, 1, 0, 0, 1, 0, 0, 0, 0),
        new Recipe("Calming Potion", 5, 60, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0),
        new Recipe("Golden Tonic", 5, 90, 0, 0, 0, 1, 0, 0, 0, 2, 0, 0),
        new Recipe("Warming Potion", 5, 70, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0),
        new Recipe("Rose Elixir", 6, 120, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1),
        new Recipe("Harmony Potion", 7, 150, 0, 0, 0, 0, 1, 1, 0, 0, 0, 1)
    };

    public static int Count => Recipes.Length;
    public static Recipe Get(int index) => index >= 0 && index < Recipes.Length ? Recipes[index] : null;
}
