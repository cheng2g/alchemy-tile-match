using System;

[Serializable]
public sealed class PrototypeSaveData
{
    public int highestCompletedLevel;
    public int[] herbInventory = new int[GameplayPrototypeModel.HerbIds.Length];
    public int[] potionInventory = new int[PrototypePotionCatalog.Count];
    public int[] boosterInventory = new int[PrototypeBoosterCatalog.Count];
    public int gold;
    public int audioSettingsVersion = 1;
    public bool musicEnabled = true;
    public bool sfxEnabled = true;
    public float musicVolume = 0.45f;
    public float sfxVolume = 0.75f;
}

// Progress is monotonic: completed levels cannot be replayed or rewarded twice.
public sealed class PrototypeProgress
{
    public const int FinalLevel = 10;

    private readonly PrototypeSaveData data;

    public int HighestCompletedLevel => data.highestCompletedLevel;
    public int CurrentLevel => data.highestCompletedLevel + 1;
    public bool IsFinished => HighestCompletedLevel == FinalLevel;
    public int[] HerbInventory => (int[])data.herbInventory.Clone();
    public int[] PotionInventory => (int[])data.potionInventory.Clone();
    public int[] BoosterInventory => (int[])data.boosterInventory.Clone();
    public int Gold => data.gold;
    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || data.gold < amount) return false;
        data.gold -= amount;
        return true;
    }
    public bool MusicEnabled => data.musicEnabled;
    public bool SfxEnabled => data.sfxEnabled;
    public float MusicVolume => data.musicVolume;
    public float SfxVolume => data.sfxVolume;

    public PrototypeProgress(PrototypeSaveData saved = null)
    {
        data = new PrototypeSaveData();
        if (saved == null || saved.highestCompletedLevel < 0 || saved.highestCompletedLevel > FinalLevel)
            return;

        data.highestCompletedLevel = saved.highestCompletedLevel;
        // Older saves may have fewer Herbs or Potions. New entries are appended at the end of
        // each catalog, so the shared prefix is copied and the new entries start at zero.
        if (saved.herbInventory != null)
        {
            int shared = Math.Min(saved.herbInventory.Length, data.herbInventory.Length);
            for (int i = 0; i < shared; i++)
                data.herbInventory[i] = Math.Max(0, saved.herbInventory[i]);
        }
        if (saved.potionInventory != null)
        {
            int shared = Math.Min(saved.potionInventory.Length, data.potionInventory.Length);
            for (int i = 0; i < shared; i++)
                data.potionInventory[i] = Math.Max(0, saved.potionInventory[i]);
        }
        if (saved.boosterInventory != null &&
            saved.boosterInventory.Length == PrototypeBoosterCatalog.Count)
        {
            for (int i = 0; i < data.boosterInventory.Length; i++)
                data.boosterInventory[i] = Math.Max(0, saved.boosterInventory[i]);
        }
        data.gold = Math.Max(0, saved.gold);
        if (saved.audioSettingsVersion >= 1)
        {
            data.musicEnabled = saved.musicEnabled;
            data.sfxEnabled = saved.sfxEnabled;
            data.musicVolume = SafeVolume(saved.musicVolume, 0.45f);
            data.sfxVolume = SafeVolume(saved.sfxVolume, 0.75f);
        }
    }

    private static float SafeVolume(float value, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback :
        Math.Max(0f, Math.Min(1f, value));

    public void SetMusicEnabled(bool enabled) => data.musicEnabled = enabled;
    public void SetSfxEnabled(bool enabled) => data.sfxEnabled = enabled;
    public void SetMusicVolume(float volume) =>
        data.musicVolume = SafeVolume(volume, data.musicVolume);
    public void SetSfxVolume(float volume) =>
        data.sfxVolume = SafeVolume(volume, data.sfxVolume);

    public bool CanPlay(int levelId) => !IsFinished && levelId == CurrentLevel;
    public bool IsCompleted(int levelId) => levelId > 0 && levelId <= HighestCompletedLevel;
    public bool IsHerbUnlocked(int herb) => PrototypeHerbCatalog.Get(herb) != null &&
        CurrentLevel >= PrototypeHerbCatalog.Get(herb).UnlockLevel;
    public bool IsRecipeUnlocked(int recipe) => PrototypePotionCatalog.Get(recipe) != null &&
        CurrentLevel >= PrototypePotionCatalog.Get(recipe).UnlockLevel;

    public int HerbQuantity(int herb) => herb >= 0 && herb < data.herbInventory.Length
        ? data.herbInventory[herb] : 0;
    public int PotionQuantity(int recipe) => recipe >= 0 && recipe < data.potionInventory.Length
        ? data.potionInventory[recipe] : 0;
    public int BoosterQuantity(int booster) => booster >= 0 && booster < data.boosterInventory.Length
        ? data.boosterInventory[booster] : 0;
    public bool IsBoosterUnlocked(int booster) => PrototypeBoosterCatalog.Get(booster) != null &&
        CurrentLevel >= PrototypeBoosterCatalog.Get(booster).UnlockLevel;

    public bool CanBuyBooster(int booster)
    {
        PrototypeBoosterCatalog.Booster item = PrototypeBoosterCatalog.Get(booster);
        return item != null && IsBoosterUnlocked(booster) && data.gold >= item.Price &&
            data.boosterInventory[booster] < int.MaxValue;
    }

    public bool BuyBooster(int booster)
    {
        if (!CanBuyBooster(booster)) return false;
        data.gold -= PrototypeBoosterCatalog.Get(booster).Price;
        data.boosterInventory[booster]++;
        return true;
    }

    public bool CanUseBooster(int booster) => IsBoosterUnlocked(booster) &&
        BoosterQuantity(booster) > 0;

    public bool UseBooster(int booster)
    {
        if (!CanUseBooster(booster)) return false;
        data.boosterInventory[booster]--;
        return true;
    }

    public int[] MissingHerbs(int recipe)
    {
        var missing = new int[data.herbInventory.Length];
        PrototypePotionCatalog.Recipe formula = PrototypePotionCatalog.Get(recipe);
        if (formula == null || !IsRecipeUnlocked(recipe)) return missing;
        for (int i = 0; i < missing.Length; i++)
            missing[i] = Math.Max(0, formula.Ingredients[i] - data.herbInventory[i]);
        return missing;
    }

    public bool CanBrew(int recipe)
    {
        PrototypePotionCatalog.Recipe formula = PrototypePotionCatalog.Get(recipe);
        if (formula == null || !IsRecipeUnlocked(recipe) ||
            data.potionInventory[recipe] == int.MaxValue) return false;
        for (int i = 0; i < data.herbInventory.Length; i++)
            if (data.herbInventory[i] < formula.Ingredients[i]) return false;
        return true;
    }

    public bool Brew(int recipe)
    {
        if (!CanBrew(recipe)) return false;
        int[] ingredients = PrototypePotionCatalog.Get(recipe).Ingredients;
        for (int i = 0; i < data.herbInventory.Length; i++)
            data.herbInventory[i] -= ingredients[i];
        data.potionInventory[recipe]++;
        return true;
    }

    public bool CanSell(int recipe)
    {
        PrototypePotionCatalog.Recipe formula = PrototypePotionCatalog.Get(recipe);
        return formula != null && data.potionInventory[recipe] > 0 &&
            data.gold <= int.MaxValue - formula.SellGold;
    }

    public bool Sell(int recipe)
    {
        if (!CanSell(recipe)) return false;
        data.potionInventory[recipe]--;
        data.gold += PrototypePotionCatalog.Get(recipe).SellGold;
        return true;
    }

    public bool Complete(int levelId, int[] collected)
    {
        if (!CanPlay(levelId) || collected == null ||
            collected.Length != data.herbInventory.Length)
            return false;
        foreach (int count in collected)
            if (count < 0) return false;
        for (int i = 0; i < collected.Length; i++)
            if (data.herbInventory[i] > int.MaxValue - collected[i]) return false;

        for (int i = 0; i < collected.Length; i++)
            data.herbInventory[i] += collected[i];
        data.highestCompletedLevel = levelId;
        return true;
    }

    public PrototypeSaveData Snapshot() => new PrototypeSaveData
    {
        highestCompletedLevel = data.highestCompletedLevel,
        herbInventory = (int[])data.herbInventory.Clone(),
        potionInventory = (int[])data.potionInventory.Clone(),
        boosterInventory = (int[])data.boosterInventory.Clone(),
        gold = data.gold,
        audioSettingsVersion = 1,
        musicEnabled = data.musicEnabled,
        sfxEnabled = data.sfxEnabled,
        musicVolume = data.musicVolume,
        sfxVolume = data.sfxVolume
    };
}
