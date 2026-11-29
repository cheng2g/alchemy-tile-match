# UI animation prototype

The portrait `GameplayPrototype` scene creates its UI at runtime. Selecting a tile now shows a short tile flight from its Board position to the destination Tray slot. A Match shows a brief `MATCH +1 HERB` cue. Level Complete, Level Failed, and Tray Full popups fade in after that cue. The animation uses unscaled time and a transparent input shield, so one tile selection finishes before another UI action can start.

The model still resolves Match, rewards, and Win/Fail in the same turn. Animation only changes presentation; it does not delay or duplicate the underlying transaction. No art asset or external tween package is required.

## Play Mode checks

1. Open `Assets/Scenes/GameplayPrototype.unity`, set the Game view to 1080×1920, and press Play.
2. Tap an available tile. Verify it flies into the correct grouped Tray slot and further taps do not register during the flight.
3. Make a Match. Verify the Match cue appears once, the Tray clears the three matching tiles, and the Herb count increases once.
4. Complete or fail a level. Verify the result popup appears after the last tile animation, blocks gameplay, and Continue or Retry still work.
5. At Level 2 or later, try Undo after a selection, then Retry. Verify the returned tile and input state are correct.

The C# runtime and Editor assemblies compile offline. Unity Play Mode visual and pointer checks remain pending while the project lockfile is held by another process.
