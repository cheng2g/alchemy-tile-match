# Level System prototype

Open `Assets/Scenes/GameplayPrototype.unity`, set the Game view to 1080×1920 portrait, and press Play. The UI is created at runtime. `Gameplay_Data.unity` is an older landscape scene and is not used by this flow.

The game loads `Assets/Resources/Levels/level_01.json` through `level_10.json`. Each file is static level data. Level 1 uses the three starting herbs from the GDD. Levels 2–10 currently contain placeholder layouts for validating loading and progression; replace those layouts with authored Level Studio exports after playtesting.

On completion, the game saves the highest completed level and Herb rewards in PlayerPrefs. The same save now stores Potion quantities and Gold from the Workshop. Continue opens the next level. Completed levels cannot be replayed, failed levels can be retried, and Level Select shows `DONE`, `CURRENT`, or `LOCKED`. After Level 10, a final completion screen appears. To restart testing in the Editor, use **Tools → Alchemy Tile Match → Reset Prototype Progress**, then restart Play Mode.

Run the offline model checks from the project root:

```powershell
dotnet run --project Tools/CoreGameplayCheck/CoreGameplayCheck.csproj
```

These checks do not verify Unity pointer input, scene rendering, or PlayerPrefs read/write; verify those in Play Mode.
