# Visual effects prototype

`PrototypeVisualEffects` draws short, noninteractive UI spark bursts from simple rectangles. It creates no sprite assets or particle package dependency. Bursts appear when a tile reaches the Tray, a Match resolves, a Booster is bought or used, a Reserved tile returns, a Potion is brewed or sold, and the level enters Complete, Failed, or Tray Full. Effects use unscaled time, fade out in 0.38 seconds, and destroy their temporary UI objects. Retry and level changes clear any remaining effects.

The effects are presentation only. Match resolution, item consumption, rewards, Win/Fail, and saved progress continue to be handled by the existing model and controller.

## Verification

- Offline runtime and Editor C# build: passed with zero warnings or errors.
- Existing CoreGameplayCheck suite: passed, including Match timing, Booster, Retry, reward, and save cases.
- Unity Play Mode still needs visual inspection at 1080×1920: check spark positions for Board → Tray, Workshop, Booster shop and end popups; confirm no particle catches touches and no visual remains after Retry/Continue. The project lockfile is currently held by another process, preventing an Editor pass here.
