# Booster prototype

Open `Assets/Scenes/GameplayPrototype.unity` and play in a 9:16 Game view. The **BOOSTERS** button opens the placeholder shop and Reserve tray. Booster quantities and Gold are saved with level progress. Existing saves receive an empty Booster inventory.

| Booster | Unlock | Cost | Effect |
| --- | ---: | ---: | --- |
| Undo | Level 2 | 30 Gold | Returns the latest unmatched Tray tile to its Board position and original layer. Matched tiles cannot be undone. |
| Shuffle | Level 4 | 60 Gold | Rearranges Herb types among currently selectable Board tiles, preserving the type counts, positions, and layers. |
| Reserve | Level 7 | 80 Gold | Moves up to three rightmost Tray tiles into three temporary slots. Return them one at a time from the Booster panel. A second Reserve cannot be used while those slots hold tiles. |

At seven Tray slots, the game resolves a possible Match first. If the Tray remains full, **Tray Full** offers Undo or Reserve when one is owned, or the shop when one can be bought. Shuffle cannot rescue a full Tray. **Give Up** ends the run. A successful Booster use consumes one item; Retry restores the initial Board, Herb layout, Tray, Reserve, match count, and input state, but does not refund used items or Gold.

## Verification

`dotnet run --project Tools/CoreGameplayCheck/CoreGameplayCheck.csproj --no-restore` checks unlocks, prices, purchases, save migration, Undo, Shuffle, Reserve, full Tray rescue, and Retry along with earlier gameplay and economy checks. `dotnet build Assembly-CSharp-Editor.csproj --no-restore` checks Unity runtime and Editor C# compilation when Unity's generated project files are current.

The Unity scene and Booster UI still need an interactive Play Mode pass for placement and clicks on a portrait Game view. A batch Unity launch exited before project import because the project lockfile was held by another process; the offline C# build and model checks passed.
