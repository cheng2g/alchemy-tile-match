# Audio prototype

The runtime `PrototypeAudioManager` creates lightweight placeholder tones in memory. It plays a looping Gameplay cue, switches to a calmer Workshop cue while the Workshop is open, and plays SFX for tile selection, blocked tiles, Match, near-full/full Tray, Win/Fail, Boosters, brewing, selling, and Booster purchases. No external audio files or audio package are required yet.

Use **SOUND** at the top of gameplay, or **SOUND SETTINGS** on the final screen. Music and SFX can each be turned on or off and adjusted in 10% steps. Settings are saved in the existing PlayerPrefs progress record. Older saves receive audible defaults; changing audio settings does not reset level, inventory, Gold, or Booster progress.

## Checks

- `dotnet build Assembly-CSharp-Editor.csproj --no-restore`: runtime and Editor C# compile.
- `dotnet run --project Tools/CoreGameplayCheck/CoreGameplayCheck.csproj --no-restore`: old-save migration, settings roundtrip, volume bounds, and earlier gameplay checks.
- In Unity Play Mode, verify audio is audible on the device, toggles and volume changes apply immediately, switching into/out of Workshop changes BGM, and settings survive a Play Mode restart. Also check that repeated Match and popup sounds play once per event.

The procedural sounds are placeholders. Music and SFX mixing, device loudness, and interactive UI still require a Play Mode pass; the project lockfile is currently held by another process.
