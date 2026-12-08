using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Audio Manager duy nhất của game (AUDIO_SYSTEM.md mục 5), nằm trên GameObject [GameServices]:
    /// - Phát BGM theo scene (Menu cho MainMenu/Workshop/Store, Gameplay cho Gameplay), không phát trùng.
    /// - Phát SFX, chặn cùng một âm phát dồn dập (&lt; 60 ms).
    /// - Áp dụng cài đặt Âm thanh / Nhạc ngay khi đổi; rung khi bật Rung (chỉ trên điện thoại).
    /// - Nhạc và hiệu ứng đi qua hai nhóm Music / SFX của Audio Mixer (Resources/Audio/GameAudio.mixer);
    ///   thiếu mixer hoặc tham số thì chỉnh âm lượng thẳng trên AudioSource.
    /// - Dùng file thật nếu có trong Resources/Audio/SFX/{SoundId} và Resources/Audio/BGM/{MusicId}; không có thì dùng âm tạm.
    /// - Mọi Button trong scene tự phát tiếng ButtonClick.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const float MinRepeatInterval = 0.06f;

        /// <summary>Đường dẫn mixer trong Resources, tên nhóm và tên tham số đã Expose trong cửa sổ Audio Mixer.</summary>
        public const string MixerPath = "Audio/GameAudio";
        public const string MusicGroupName = "Music";
        public const string SfxGroupName = "SFX";
        public const string MusicVolumeParameter = "MusicVolume";
        public const string SfxVolumeParameter = "SfxVolume";

        /// <summary>Mức dB coi là tắt hẳn (đáy của thanh trượt Audio Mixer).</summary>
        public const float SilentDecibels = -80f;

        private readonly Dictionary<SoundId, AudioClip> effects = new Dictionary<SoundId, AudioClip>();
        private readonly Dictionary<MusicId, AudioClip> music = new Dictionary<MusicId, AudioClip>();
        private readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();
        private readonly List<AudioClip> generated = new List<AudioClip>();
        private readonly HashSet<Button> clickAttached = new HashSet<Button>();
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private PlayerProgress subscribed;
        private AudioMixer mixer;
        private float sfxLevel = 1f;

        /// <summary>Hạ nhạc nền khi cần nghe rõ một hiệu ứng (người dùng 08/12/2026, âm pha chế thành công).</summary>
        public const float DuckedMusicFactor = 0.25f;
        private const float DuckFadeDown = 0.1f;
        private const float DuckFadeUp = 0.6f;
        private float musicBaseVolume = 1f;
        private float duckStart;
        private float duckLength = -1f;

        /// <summary>BGM đang phát.</summary>
        public MusicId CurrentMusic { get; private set; } = MusicId.None;

        private void Awake()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            RouteToMixer();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        /// <summary>Đưa hai AudioSource vào nhóm Music / SFX của mixer; thiếu thì cảnh báo, âm vẫn phát bình thường.</summary>
        private void RouteToMixer()
        {
            mixer = Resources.Load<AudioMixer>(MixerPath);
            if (mixer == null)
            {
                Debug.LogWarning($"[Audio] Chưa có Audio Mixer 'Resources/{MixerPath}.mixer'.");
                return;
            }
            musicSource.outputAudioMixerGroup = FindGroup(MusicGroupName);
            sfxSource.outputAudioMixerGroup = FindGroup(SfxGroupName);
        }

        private AudioMixerGroup FindGroup(string groupName)
        {
            foreach (AudioMixerGroup group in mixer.FindMatchingGroups(string.Empty))
                if (group.name == groupName) return group;
            Debug.LogWarning($"[Audio] Mixer không có nhóm '{groupName}'.");
            return null;
        }

        private void Start()
        {
            subscribed = GameServices.Progress;
            if (subscribed != null) subscribed.Changed += ApplySettings;
            ApplySettings();
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (subscribed != null) subscribed.Changed -= ApplySettings;
            foreach (AudioClip clip in generated) if (clip != null) Destroy(clip);
        }

        /// <summary>Phát một âm thanh hiệu ứng (bỏ qua nếu tắt Âm thanh hoặc vừa phát cùng âm).</summary>
        public void Play(SoundId id)
        {
            if (sfxSource == null || sfxLevel <= 0f) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < MinRepeatInterval) return;
            lastPlayed[id] = now;
            AudioClip clip = GetEffect(id);
            if (clip != null) sfxSource.PlayOneShot(clip, VolumeScale(id));
        }

        /// <summary>Phát hiệu ứng và hạ nhạc nền trong lúc nó kêu, hết thì nhạc to lại. Tắt Âm thanh thì nhạc giữ nguyên.</summary>
        public void PlayOverMusic(SoundId id)
        {
            if (sfxSource == null || sfxLevel <= 0f) return;
            Play(id);
            AudioClip clip = GetEffect(id);
            if (clip == null) return;
            duckStart = Time.unscaledTime;
            duckLength = clip.length;
        }

        /// <summary>Hệ số nhân âm lượng nhạc nền sau elapsed giây kể từ khi phát hiệu ứng dài length giây (1 = bình thường).</summary>
        public static float DuckFactor(float elapsed, float length)
        {
            if (elapsed < length)
                return Mathf.Lerp(1f, DuckedMusicFactor, elapsed / DuckFadeDown);
            return Mathf.Lerp(DuckedMusicFactor, 1f, (elapsed - length) / DuckFadeUp);
        }

        private void Update()
        {
            if (duckLength < 0f || musicSource == null) return;
            float elapsed = Time.unscaledTime - duckStart;
            musicSource.volume = musicBaseVolume * DuckFactor(elapsed, duckLength);
            if (elapsed >= duckLength + DuckFadeUp) duckLength = -1f;
        }

        /// <summary>Âm lượng riêng từng âm so với mức Âm thanh chung (1 = giữ nguyên).</summary>
        public static float VolumeScale(SoundId id)
        {
            switch (id)
            {
                case SoundId.ButtonClick: return 0.8f; // tiếng "pop" khi bấm nút hơi to (người dùng 01/12/2026)
                // Hạ về cùng độ to với tiếng chạm Tile (đo đoạn to nhất 200 ms của từng file, người dùng 08/12/2026).
                case SoundId.UseBooster: return 0.67f;
                case SoundId.GoldReceive: return 0.7f;
                case SoundId.LevelFailed: return 0.77f;
                case SoundId.LevelComplete: return 0.91f;
                default: return 1f;
            }
        }

        /// <summary>Đổi nhạc nền; cùng bản đang phát thì giữ nguyên.</summary>
        public void PlayMusic(MusicId id)
        {
            if (musicSource == null || CurrentMusic == id) return;
            CurrentMusic = id;
            AudioClip clip = id == MusicId.None ? null : GetMusic(id);
            // Hai khu vực dùng chung một bản nhạc thì phát tiếp, không quay lại từ đầu khi đổi scene.
            if (clip != null && clip == musicSource.clip && musicSource.isPlaying) return;
            musicSource.Stop();
            musicSource.clip = clip;
            if (musicSource.clip != null) musicSource.Play();
        }

        /// <summary>Rung ngắn nếu bật Rung (chỉ trên Android/iOS).</summary>
        public void Vibrate()
        {
            if (GameServices.Progress == null || !GameServices.Progress.VibrationEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        /// <summary>Áp dụng bật/tắt và âm lượng từ tiến trình người chơi.</summary>
        public void ApplySettings()
        {
            PlayerProgress progress = GameServices.Progress;
            if (progress == null || musicSource == null) return;
            sfxLevel = progress.SfxEnabled ? progress.SfxVolume : 0f;
            SetLevel(musicSource, MusicVolumeParameter, progress.MusicEnabled ? progress.MusicVolume : 0f);
            SetLevel(sfxSource, SfxVolumeParameter, sfxLevel);
        }

        /// <summary>Đặt âm lượng qua tham số của mixer; không đặt được thì đặt trên AudioSource.</summary>
        private void SetLevel(AudioSource source, string parameter, float level)
        {
            bool viaMixer = source.outputAudioMixerGroup != null && mixer.SetFloat(parameter, ToDecibels(level));
            float volume = viaMixer ? 1f : level;
            if (source == musicSource) musicBaseVolume = volume; // Update nhân thêm hệ số khi đang hạ nhạc
            source.volume = volume;
        }

        /// <summary>Đổi âm lượng 0–1 sang dB của Audio Mixer (1 = 0 dB, 0 = tắt hẳn).</summary>
        public static float ToDecibels(float level) =>
            level <= 0.0001f ? SilentDecibels : Mathf.Min(0f, 20f * Mathf.Log10(level));

        /// <summary>Đổi BGM theo scene và gắn tiếng click cho các Button của scene.</summary>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Màn Loading (scene Boot, cả khi bấm Play vào Level) không có nhạc nền (người dùng 01/12/2026).
            if (scene.name == SceneNames.Boot) PlayMusic(MusicId.None);
            else if (scene.name == SceneNames.Gameplay) PlayMusic(MusicId.Gameplay);
            else if (scene.name == SceneNames.MainMenu || scene.name == SceneNames.Workshop || scene.name == SceneNames.Store)
                PlayMusic(MusicId.Menu);

            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                AttachClick(button);
                ButtonPressFeedback.Attach(button); // scene chưa dựng lại vẫn có phản hồi nhấn (ANIMATION_SPEC 1.4)
            }
        }

        /// <summary>Gắn tiếng click cho một Button (dùng cho Button tạo lúc chạy, ví dụ ô Inventory).</summary>
        public void AttachClick(Button button)
        {
            clickAttached.RemoveWhere(b => b == null); // bỏ Button của scene cũ đã bị hủy
            if (button == null) return;
            // Tile trên Board đã có tiếng TileSelect riêng (GameplayController); gắn thêm ButtonClick sẽ phát 2 lần.
            if (button.GetComponentInParent<TileView>(true) != null) return;
            if (!clickAttached.Add(button)) return;
            button.onClick.AddListener(() => Play(SoundId.ButtonClick));
        }

        private AudioClip GetEffect(SoundId id)
        {
            if (effects.TryGetValue(id, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>("Audio/SFX/" + id);
            if (clip == null)
            {
                clip = PlaceholderAudio.CreateEffect(id);
                generated.Add(clip);
            }
            else if (TrimsLeadingSilence(id))
            {
                AudioClip trimmed = TrimLeadingSilence(clip);
                if (trimmed != clip) generated.Add(trimmed);
                clip = trimmed;
            }
            effects[id] = clip;
            return clip;
        }

        /// <summary>
        /// Tiếng bấm nút / chạm Tile (tileclick.mp3) có ~0,2 s im lặng ở đầu file làm bấm có cảm giác trễ (người dùng 01/12/2026).
        /// Tiếng pha xong cũng có ~0,16 s lặng làm tiếng ra sau popup (người dùng 08/12/2026).
        /// Cắt đoạn lặng khi nạp, không sửa file gốc.
        /// </summary>
        private static bool TrimsLeadingSilence(SoundId id) =>
            id == SoundId.ButtonClick || id == SoundId.TileSelect || id == SoundId.PotionComplete;

        /// <summary>Ngưỡng coi là im lặng (biên độ tuyệt đối, ~ -34 dB).</summary>
        public const float SilenceThreshold = 0.02f;

        /// <summary>Tạo bản sao clip bỏ đoạn im lặng đầu; không cắt được (clip nén, không có đoạn lặng) thì trả về clip gốc.</summary>
        private static AudioClip TrimLeadingSilence(AudioClip clip)
        {
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad) return clip;
            if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData()) return clip;
            var data = new float[clip.samples * clip.channels];
            if (!clip.GetData(data, 0)) return clip;
            int start = FindSoundStart(data, clip.channels, clip.frequency);
            if (start <= 0) return clip;

            int frames = clip.samples - start;
            var trimmedData = new float[frames * clip.channels];
            Array.Copy(data, start * clip.channels, trimmedData, 0, trimmedData.Length);
            AudioClip trimmed = AudioClip.Create(clip.name, frames, clip.channels, clip.frequency, false);
            trimmed.SetData(trimmedData, 0);
            return trimmed;
        }

        /// <summary>
        /// Vị trí (theo khung mẫu) bắt đầu có tiếng, lùi lại 5 ms để không mất đầu tiếng.
        /// Trả về 0 nếu đoạn lặng ngắn hơn 10 ms hoặc cả clip im lặng.
        /// </summary>
        public static int FindSoundStart(float[] data, int channels, int frequency)
        {
            if (data == null || channels <= 0) return 0;
            int first = -1;
            for (int i = 0; i < data.Length; i++)
                if (Mathf.Abs(data[i]) > SilenceThreshold) { first = i / channels; break; }
            if (first < 0) return 0;
            int start = Mathf.Max(0, first - Mathf.RoundToInt(frequency * 0.005f));
            return start < frequency * 0.01f ? 0 : start;
        }

        private AudioClip GetMusic(MusicId id)
        {
            if (music.TryGetValue(id, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>("Audio/BGM/" + id);
            // Chưa có nhạc riêng cho Gameplay thì dùng chung nhạc nền Menu (AUDIO_SYSTEM.md: cho phép dùng chung BGM).
            if (clip == null && id != MusicId.Menu) clip = Resources.Load<AudioClip>("Audio/BGM/" + MusicId.Menu);
            if (clip == null)
            {
                clip = PlaceholderAudio.CreateMusic(id);
                generated.Add(clip);
            }
            music[id] = clip;
            return clip;
        }
    }

    /// <summary>Lối tắt phát âm thanh từ mọi nơi; không lỗi khi AudioManager chưa có (ví dụ trong test).</summary>
    public static class Sfx
    {
        public static void Play(SoundId id) => GameServices.Audio?.Play(id);
        public static void PlayOverMusic(SoundId id) => GameServices.Audio?.PlayOverMusic(id);
        public static void Vibrate() => GameServices.Audio?.Vibrate();
    }
}
