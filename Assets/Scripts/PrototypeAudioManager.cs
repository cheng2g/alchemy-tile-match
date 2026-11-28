using UnityEngine;

public enum PrototypeMusicMode { Gameplay, Workshop }

public enum PrototypeSound
{
    TileSelect, BlockedTile, Match, TrayAlmostFull, TrayWarning, Complete, Failed,
    Undo, Shuffle, Reserve, Brew, Sell, Buy
}

// Generated tones are temporary audio assets for testing the audio flow.
public sealed class PrototypeAudioManager : MonoBehaviour
{
    private const int SampleRate = 22050;
    private AudioSource musicSource;
    private AudioSource sfxSource;
    private AudioClip gameplayLoop;
    private AudioClip workshopLoop;
    private AudioClip[] effects;
    private PrototypeMusicMode currentMode;
    private bool hasMode;

    private void Awake()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        gameplayLoop = MakeLoop("Gameplay BGM Placeholder",
            new[] { 261.63f, 329.63f, 392f, 329.63f, 293.66f, 349.23f, 440f, 349.23f });
        workshopLoop = MakeLoop("Workshop BGM Placeholder",
            new[] { 220f, 277.18f, 329.63f, 277.18f, 196f, 246.94f, 293.66f, 246.94f });
        effects = new AudioClip[System.Enum.GetValues(typeof(PrototypeSound)).Length];
        effects[(int)PrototypeSound.TileSelect] = MakeEffect("Tile Select", 580f, 760f, 0.09f);
        effects[(int)PrototypeSound.BlockedTile] = MakeEffect("Blocked Tile", 320f, 260f, 0.11f);
        effects[(int)PrototypeSound.Match] = MakeEffect("Match", 530f, 1050f, 0.28f);
        effects[(int)PrototypeSound.TrayAlmostFull] = MakeEffect("Tray Almost Full", 510f, 390f, 0.18f);
        effects[(int)PrototypeSound.TrayWarning] = MakeEffect("Tray Warning", 390f, 275f, 0.30f);
        effects[(int)PrototypeSound.Complete] = MakeEffect("Level Complete", 440f, 880f, 0.48f);
        effects[(int)PrototypeSound.Failed] = MakeEffect("Level Failed", 360f, 180f, 0.42f);
        effects[(int)PrototypeSound.Undo] = MakeEffect("Undo", 720f, 460f, 0.17f);
        effects[(int)PrototypeSound.Shuffle] = MakeEffect("Shuffle", 420f, 780f, 0.22f);
        effects[(int)PrototypeSound.Reserve] = MakeEffect("Reserve", 490f, 620f, 0.20f);
        effects[(int)PrototypeSound.Brew] = MakeEffect("Brew Potion", 330f, 880f, 0.36f);
        effects[(int)PrototypeSound.Sell] = MakeEffect("Sell Potion", 680f, 950f, 0.20f);
        effects[(int)PrototypeSound.Buy] = MakeEffect("Buy Booster", 570f, 820f, 0.17f);
    }

    public void ApplySettings(PrototypeProgress progress)
    {
        musicSource.volume = progress.MusicEnabled ? progress.MusicVolume : 0f;
        sfxSource.volume = progress.SfxEnabled ? progress.SfxVolume : 0f;
    }

    public void SetMusicMode(PrototypeMusicMode mode)
    {
        if (hasMode && currentMode == mode) return;
        currentMode = mode;
        hasMode = true;
        musicSource.Stop();
        musicSource.clip = mode == PrototypeMusicMode.Gameplay ? gameplayLoop : workshopLoop;
        musicSource.Play();
    }

    public void Play(PrototypeSound sound)
    {
        int index = (int)sound;
        if (index >= 0 && index < effects.Length && sfxSource.volume > 0f)
            sfxSource.PlayOneShot(effects[index]);
    }

    private static AudioClip MakeLoop(string name, float[] notes)
    {
        const int seconds = 8;
        var samples = new float[SampleRate * seconds];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = i / (float)SampleRate;
            float beat = time % 1f;
            float envelope = Mathf.Sin(Mathf.PI * beat);
            envelope *= envelope;
            float frequency = notes[Mathf.Min(notes.Length - 1, (int)time)];
            samples[i] = 0.055f * envelope *
                (Mathf.Sin(2f * Mathf.PI * frequency * time) +
                 0.35f * Mathf.Sin(2f * Mathf.PI * frequency * 1.5f * time));
        }
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip MakeEffect(string name, float from, float to, float seconds)
    {
        var samples = new float[Mathf.CeilToInt(SampleRate * seconds)];
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)samples.Length;
            float frequency = Mathf.Lerp(from, to, t);
            phase += 2f * Mathf.PI * frequency / SampleRate;
            float envelope = Mathf.Min(1f, t * 25f) *
                (1f - t) * (1f - t);
            samples[i] = 0.22f * envelope *
                (Mathf.Sin(phase) + 0.18f * Mathf.Sin(phase * 2f));
        }
        AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
        Destroy(gameplayLoop);
        Destroy(workshopLoop);
        if (effects == null) return;
        foreach (AudioClip clip in effects) Destroy(clip);
    }
}
