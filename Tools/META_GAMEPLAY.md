# Meta gameplay prototype

Open `Assets/Scenes/GameplayPrototype.unity` in portrait Game view and press Play. Tap **Workshop** below the tray. The Workshop shows unlocked Herb quantities, five recipes, Potion quantities, and Gold. Brew is enabled only when a recipe is unlocked and all required Herb is owned. Sell is enabled only when a Potion is owned. The Level Complete popup also opens the Workshop before Continue, and the final completion screen keeps it accessible.

Level rewards are credited once on completion. Brewing subtracts Herb and adds one Potion; selling subtracts one Potion and adds the recipe's fixed Gold price. Progress, Herb, Potion, and Gold share the existing PlayerPrefs save model. The Editor menu **Tools → Alchemy Tile Match → Reset Prototype Progress** clears this local test save after confirmation.

Run the offline checks from the project root:

```powershell
dotnet run --project Tools/CoreGameplayCheck/CoreGameplayCheck.csproj
```

The recipes and prices follow the [Alchemy Tile Match GDD](https://docs.google.com/document/d/11rubSUZB5zdLQ3a6JNinQ6JH1rX7Ozg7abFsO9-mvJs/edit). Booster purchase and use are covered in [BOOSTERS.md](BOOSTERS.md), UI motion in [UI_ANIMATION.md](UI_ANIMATION.md), prototype sound in [AUDIO.md](AUDIO.md), and placeholder spark effects in [EFFECTS.md](EFFECTS.md). Final Workshop art remains a later polish task. Unity Play Mode is needed to verify touch input, popup layering, audio mixing, visual effects, and the actual PlayerPrefs read/write path.
