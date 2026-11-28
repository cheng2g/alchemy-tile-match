using System;
using System.IO;
using System.Linq;
using System.Text.Json;

class Program
{
    static GameplayPrototypeLevelData Data(int id) =>
        JsonSerializer.Deserialize<GameplayPrototypeLevelData>(
            File.ReadAllText($"Assets/Resources/Levels/level_{id:00}.json"),
            new JsonSerializerOptions { IncludeFields = true });

    static GameplayPrototypeModel Model(int id) => new GameplayPrototypeModel(Data(id));

    static void Check(bool value, string name)
    {
        if (!value) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
    }

    static void Select(GameStateManager state, GameplayPrototypeModel model, params string[] ids)
    {
        foreach (string id in ids)
            if (!state.TrySelect(model.Tiles.Single(tile => tile.Id == id)))
                throw new Exception("Could not select " + id);
    }

    static void Win(GameplayPrototypeModel model, GameStateManager state)
    {
        if (model.LevelId == 1)
        {
            Select(state, model, "t01", "t04", "b01", "t02", "t05", "b02",
                "t03", "t06", "b03", "b04", "b07", "b10", "b05", "b08", "b11",
                "b06", "b09", "b12");
        }
        else
        {
            foreach (int layer in model.Tiles.Select(tile => tile.Layer).Distinct().OrderByDescending(x => x))
            {
                foreach (var group in model.Tiles.Where(tile => tile.Layer == layer).GroupBy(tile => tile.Herb))
                    foreach (var tile in group)
                        if (!state.TrySelect(tile)) throw new Exception("Unsolvable tile: " + tile.Id);
            }
        }
        Check(state.State == PrototypeGameState.Complete && model.RemainingTileCount == 0 &&
              model.Tray.Count == 0, $"level {model.LevelId} solvable without booster");
    }

    static void Main()
    {
        int[] counts = { 18, 27, 30, 36, 42, 36, 45, 42, 48, 54 };
        int[] herbTypes = { 3, 3, 4, 4, 4, 5, 5, 5, 6, 6 };
        int[] layerCounts = { 2, 2, 3, 3, 4, 3, 3, 4, 4, 5 };
        var progress = new PrototypeProgress();
        for (int id = 1; id <= 10; id++)
        {
            var model = Model(id);
            Check(model.Tiles.Count == counts[id - 1] &&
                  model.Tiles.Select(tile => tile.Herb).Distinct().Count() == herbTypes[id - 1] &&
                  model.Tiles.Select(tile => tile.Layer).Distinct().Count() == layerCounts[id - 1] &&
                  model.Tiles.All(tile => progress.IsHerbUnlocked(tile.Herb)),
                  $"level {id} data matches GDD overview");
            Check(progress.CanPlay(id) && !progress.CanPlay(id + 1),
                $"only current level {id} playable");
            var state = new GameStateManager(model);
            Win(model, state);
            if (id == 1)
                Check(model.Collected.Take(6).SequenceEqual(new[] { 2, 2, 2, 0, 0, 0 }) &&
                      model.Collected.Skip(6).All(x => x == 0),
                    "level 1 awards exactly three starting herbs");
            Check(progress.Complete(id, model.Collected), $"level {id} completion recorded");
            Check(!progress.Complete(id, model.Collected) && progress.IsCompleted(id),
                $"level {id} cannot replay or award twice");
        }
        Check(progress.IsFinished && progress.CurrentLevel == 11 && !progress.CanPlay(10),
            "all ten levels finish the prototype");
        Check(progress.HerbInventory.Sum() == counts.Sum() / 3,
            "saved herb rewards equal all matches");
        var restored = new PrototypeProgress(progress.Snapshot());
        Check(restored.IsFinished && restored.HerbInventory.SequenceEqual(progress.HerbInventory),
            "progress snapshot restores current level and herbs");
        var fresh = new PrototypeProgress();
        Check(fresh.IsHerbUnlocked(0) && !fresh.IsHerbUnlocked(3) &&
              fresh.IsRecipeUnlocked(0) && !fresh.IsRecipeUnlocked(1),
            "starting content unlocks");
        Check(new PrototypeProgress(new PrototypeSaveData { highestCompletedLevel = 2 })
              .IsHerbUnlocked(3), "Vital Root unlocks at level 3");
        Check(new PrototypeProgress(new PrototypeSaveData { highestCompletedLevel = 5 })
              .IsHerbUnlocked(4), "Ember Mushroom unlocks at level 6");
        Check(new PrototypeProgress(new PrototypeSaveData { highestCompletedLevel = 8 })
              .IsHerbUnlocked(5), "Night Berry unlocks at level 9");
        Check(new PrototypeProgress(new PrototypeSaveData { highestCompletedLevel = 999 })
              .CurrentLevel == 1, "corrupt completion count resets safely");

        var first = Model(1);
        var firstState = new GameStateManager(first);
        Check(first.IsBlocked(first.Tiles.Single(tile => tile.Id == "b01")), "layer block at start");
        Select(firstState, first, "t01", "t04", "t02", "t05", "t03", "t06");
        Check(first.Tray.Count == 6 && firstState.State == PrototypeGameState.Playing,
            "three-herb tray remains playable at six slots");
        Select(firstState, first, "b01");
        Check(first.Collected[0] == 1 && first.Tray.Count == 4 &&
              firstState.State == PrototypeGameState.Playing,
              "seventh selection matches before fail check");

        var third = Model(3);
        var thirdState = new GameStateManager(third);
        Select(thirdState, third, "L03_2_01", "L03_2_03", "L03_2_05",
            "L03_2_02", "L03_2_04", "L03_2_06",
            "L03_1_01", "L03_1_05", "L03_1_02", "L03_1_06",
            "L03_1_03", "L03_1_07", "L03_1_04");
        Check(thirdState.State == PrototypeGameState.Failed && third.Tray.Count == 7,
            "level 3 has reachable full-tray failure");
        Check(!thirdState.TrySelect(third.Tiles.Single(tile => tile.Id == "L03_1_08")),
            "input locked after failure");
        thirdState.Retry();
        Check(thirdState.State == PrototypeGameState.Playing && third.RemainingTileCount == 30 &&
              third.Tray.Count == 0 && third.Collected.All(x => x == 0),
            "retry restores level 3 board, tray, rewards and input");

        Check(PrototypePotionCatalog.Count == 5 &&
              PrototypePotionCatalog.Get(0).Ingredients.SequenceEqual(new[] { 2, 1, 0, 0, 0, 0 }) &&
              PrototypePotionCatalog.Get(4).Ingredients.SequenceEqual(new[] { 1, 0, 1, 0, 0, 1 }) &&
              Enumerable.Range(0, 5).All(i => PrototypePotionCatalog.Get(i).Ingredients.Skip(6).All(x => x == 0)) &&
              new[] { 50, 60, 80, 100, 130 }.SequenceEqual(
                  Enumerable.Range(0, 5).Select(i => PrototypePotionCatalog.Get(i).SellGold)),
            "five GDD recipes and prices");
        Check(PrototypeHerbCatalog.Count == 6 &&
              Enumerable.Range(0, 6).All(i =>
                  PrototypeHerbCatalog.Get(i).Name == GameplayPrototypeModel.HerbIds[i]) &&
              PrototypeHerbCatalog.Get(3).Id == "vital_root" &&
              PrototypeHerbCatalog.Get(5).Rarity == "Rare",
            "six Herb IDs, names and rarities match inventory data");
        var emptyEconomy = new PrototypeProgress();
        Check(!emptyEconomy.Brew(0) && !emptyEconomy.Sell(0) &&
              !emptyEconomy.Brew(4) && !emptyEconomy.Brew(-1) &&
              emptyEconomy.Gold == 0 && emptyEconomy.PotionInventory.All(x => x == 0),
            "locked or unfunded transactions leave inventory unchanged");
        Check(emptyEconomy.MissingHerbs(0).Take(6).SequenceEqual(new[] { 2, 1, 0, 0, 0, 0 }) &&
              emptyEconomy.MissingHerbs(0).Skip(6).All(x => x == 0),
            "missing Herb quantities identify exact recipe shortage");

        var economy = new PrototypeProgress();
        int[] brewAtLevel = { 1, 2, 3, 6, 9 };
        for (int id = 1; id <= 9; id++)
        {
            var board = Model(id);
            Win(board, new GameStateManager(board));
            Check(economy.Complete(id, board.Collected), $"economy receives level {id} reward");
            int recipe = Array.IndexOf(brewAtLevel, id);
            if (recipe < 0) continue;
            int[] before = economy.HerbInventory;
            int[] ingredients = PrototypePotionCatalog.Get(recipe).Ingredients;
            Check(economy.CanBrew(recipe) && economy.Brew(recipe) &&
                  economy.PotionQuantity(recipe) == 1 &&
                  Enumerable.Range(0, before.Length).All(i =>
                      economy.HerbQuantity(i) == before[i] - ingredients[i]),
                $"recipe {recipe} brews and consumes exact herbs");
            var savedPotion = new PrototypeProgress(economy.Snapshot());
            Check(savedPotion.PotionQuantity(recipe) == 1 && savedPotion.Gold == economy.Gold,
                $"recipe {recipe} potion persists before sale");
            int previousGold = economy.Gold;
            Check(economy.Sell(recipe) && economy.Gold == previousGold +
                  PrototypePotionCatalog.Get(recipe).SellGold &&
                  economy.PotionQuantity(recipe) == 0 && !economy.Sell(recipe),
                $"recipe {recipe} sells once for fixed Gold");
        }
        Check(economy.Gold == 420, "all five potion sales total 420 Gold");
        var restoredEconomy = new PrototypeProgress(economy.Snapshot());
        Check(restoredEconomy.Gold == 420 &&
              restoredEconomy.HerbInventory.SequenceEqual(economy.HerbInventory) &&
              restoredEconomy.PotionInventory.SequenceEqual(economy.PotionInventory),
            "Herb, Potion, Gold and progress survive save roundtrip");
        var oldSave = new PrototypeSaveData { highestCompletedLevel = 1, potionInventory = null };
        Check(new PrototypeProgress(oldSave).PotionInventory.All(x => x == 0),
            "level-system save migrates to empty Potion inventory");
        var oldAudioSave = new PrototypeSaveData
        {
            highestCompletedLevel = 2, audioSettingsVersion = 0,
            musicEnabled = false, sfxEnabled = false,
            musicVolume = 0f, sfxVolume = 0f
        };
        var migratedAudio = new PrototypeProgress(oldAudioSave);
        Check(migratedAudio.MusicEnabled && migratedAudio.SfxEnabled &&
              Math.Abs(migratedAudio.MusicVolume - 0.45f) < 0.001f &&
              Math.Abs(migratedAudio.SfxVolume - 0.75f) < 0.001f,
            "older save receives audible default settings");
        migratedAudio.SetMusicEnabled(false);
        migratedAudio.SetSfxEnabled(false);
        migratedAudio.SetMusicVolume(0.25f);
        migratedAudio.SetSfxVolume(2f);
        migratedAudio.SetMusicVolume(float.NaN);
        var restoredAudio = new PrototypeProgress(migratedAudio.Snapshot());
        Check(!restoredAudio.MusicEnabled && !restoredAudio.SfxEnabled &&
              Math.Abs(restoredAudio.MusicVolume - 0.25f) < 0.001f &&
              Math.Abs(restoredAudio.SfxVolume - 1f) < 0.001f &&
              restoredAudio.HighestCompletedLevel == 2,
            "audio toggles and clamped volumes survive save roundtrip");

        Check(PrototypeBoosterCatalog.Count == 3 &&
              PrototypeBoosterCatalog.Get(0).Price == 30 &&
              PrototypeBoosterCatalog.Get(1).Price == 60 &&
              PrototypeBoosterCatalog.Get(2).Price == 80,
            "three GDD Booster prices");
        var shopper = new PrototypeProgress(new PrototypeSaveData
        {
            highestCompletedLevel = 1, gold = 50
        });
        Check(shopper.IsBoosterUnlocked(PrototypeBoosterCatalog.Undo) &&
              !shopper.IsBoosterUnlocked(PrototypeBoosterCatalog.Shuffle) &&
              !shopper.IsBoosterUnlocked(PrototypeBoosterCatalog.Reserve),
            "Booster unlock milestones begin at Level 2");
        Check(shopper.BuyBooster(PrototypeBoosterCatalog.Undo) && shopper.Gold == 20 &&
              shopper.BoosterQuantity(PrototypeBoosterCatalog.Undo) == 1 &&
              !shopper.BuyBooster(PrototypeBoosterCatalog.Undo),
            "buying Undo spends 30 Gold once");
        Check(shopper.UseBooster(PrototypeBoosterCatalog.Undo) &&
              !shopper.UseBooster(PrototypeBoosterCatalog.Undo) &&
              shopper.BoosterQuantity(PrototypeBoosterCatalog.Undo) == 0,
            "successful use consumes exactly one Undo");
        var reserveShopper = new PrototypeProgress(new PrototypeSaveData
        {
            highestCompletedLevel = 6, gold = 200
        });
        Check(reserveShopper.CanBuyBooster(PrototypeBoosterCatalog.Reserve) &&
              reserveShopper.BuyBooster(PrototypeBoosterCatalog.Reserve) &&
              reserveShopper.Gold == 120 &&
              new PrototypeProgress(reserveShopper.Snapshot()).BoosterQuantity(
                  PrototypeBoosterCatalog.Reserve) == 1,
            "Reserve unlock, purchase and save roundtrip");
        Check(new PrototypeProgress(new PrototypeSaveData { boosterInventory = null })
              .BoosterInventory.All(x => x == 0),
            "older save migrates to empty Booster inventory");

        var undoBoard = Model(1);
        var undoState = new GameStateManager(undoBoard);
        Select(undoState, undoBoard, "t01");
        Check(undoState.TryUndo() && undoBoard.RemainingTileCount == 18 &&
              undoBoard.Tray.Count == 0 && undoBoard.Collected.All(x => x == 0),
            "Undo returns the last unmatched tile to its Board layer");
        Select(undoState, undoBoard, "t01", "t04", "b01");
        Check(!undoState.TryUndo() && undoBoard.Collected[0] == 1,
            "Undo cannot reclaim tiles consumed by Match 3");

        var shuffleBoard = Model(3);
        var shuffleState = new GameStateManager(shuffleBoard);
        Select(shuffleState, shuffleBoard, "L03_2_01");
        var blockedTile = shuffleBoard.Tiles.Single(tile => tile.Id == "L03_1_02");
        int blockedHerb = blockedTile.Herb;
        var selectedTile = shuffleBoard.Tiles.Single(tile => tile.Id == "L03_2_01");
        int selectedHerb = selectedTile.Herb;
        int[] herbCountsBefore = Enumerable.Range(0, 6)
            .Select(i => shuffleBoard.Tiles.Count(tile => tile.Herb == i)).ToArray();
        Check(shuffleState.TryShuffle(new Random(7)) &&
              blockedTile.Herb == blockedHerb && selectedTile.Herb == selectedHerb &&
              shuffleBoard.Tray.Count == 1 &&
              Enumerable.Range(0, 6).All(i =>
                  shuffleBoard.Tiles.Count(tile => tile.Herb == i) == herbCountsBefore[i]) &&
              shuffleBoard.Tiles.Any(tile => !tile.Taken && tile.Herb != tile.InitialHerb),
            "Shuffle changes only selectable herbs and preserves all counts");
        shuffleState.Retry();
        Check(shuffleBoard.Tiles.All(tile => tile.Herb == tile.InitialHerb) &&
              shuffleBoard.Tray.Count == 0,
            "Retry restores original Herb layout after Shuffle");

        var reserveBoard = Model(3);
        var reserveState = new GameStateManager(reserveBoard);
        Select(reserveState, reserveBoard, "L03_2_01", "L03_2_03", "L03_2_02");
        Check(reserveState.TryReserve() && reserveBoard.Tray.Count == 0 &&
              reserveBoard.ReservedTiles.Count == 3 && !reserveState.TryReserve() &&
              reserveBoard.Collected.All(x => x == 0),
            "Reserve moves rightmost Tray tiles once without matching");
        Select(reserveState, reserveBoard, "L03_2_05");
        Check(reserveState.TryReturnReserved(0) && reserveState.TryReturnReserved(0) &&
              reserveBoard.Collected[0] == 1 && reserveBoard.ReservedTiles.Count == 1,
            "returning Reserved tiles can form a normal Match 3");
        reserveState.Retry();
        Check(reserveBoard.ReservedTiles.Count == 0 && reserveBoard.Tray.Count == 0 &&
              reserveBoard.RemainingTileCount == 30 && reserveBoard.Collected.All(x => x == 0),
            "Retry clears Reserve and match rewards");

        var rescueBoard = Model(3);
        var rescueState = new GameStateManager(rescueBoard, () => rescueBoard.CanUndo);
        Select(rescueState, rescueBoard, "L03_2_01", "L03_2_03", "L03_2_05",
            "L03_2_02", "L03_2_04", "L03_2_06",
            "L03_1_01", "L03_1_05", "L03_1_02", "L03_1_06",
            "L03_1_03", "L03_1_07", "L03_1_04");
        Check(rescueState.State == PrototypeGameState.TrayFull &&
              !rescueState.TryShuffle(new Random(3)) && rescueState.TryUndo() &&
              rescueState.State == PrototypeGameState.Playing && rescueBoard.Tray.Count == 6,
            "Tray Full offers Undo rescue; Shuffle cannot rescue a full Tray");
        var declineBoard = Model(3);
        var declineState = new GameStateManager(declineBoard, () => declineBoard.CanUndo);
        Select(declineState, declineBoard, "L03_2_01", "L03_2_03", "L03_2_05",
            "L03_2_02", "L03_2_04", "L03_2_06",
            "L03_1_01", "L03_1_05", "L03_1_02", "L03_1_06",
            "L03_1_03", "L03_1_07", "L03_1_04");
        declineState.DeclineRescue();
        Check(declineState.State == PrototypeGameState.Failed && !declineState.TryUndo(),
            "declining available rescue ends the level");
    }
}
