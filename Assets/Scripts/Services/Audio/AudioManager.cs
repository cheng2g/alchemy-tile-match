using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Audio Manager duy nhất của game (AUDIO_SYSTEM.md mục 5), nằm trên GameObject [GameServices]:
    /// - Phát BGM theo scene (Menu cho MainMenu/Workshop/Store, Gameplay cho Gameplay), không phát trùng.
    /// - Phát SFX, chặn cùng một âm phát dồn dập (&lt; 60 ms).
    /// - Áp dụng cài đặt Âm thanh / Nhạc ngay khi đổi; rung khi bật Rung (chỉ trên điện thoại).
    /// - Dùng file thật nếu có trong Resources/Audio/SFX/{SoundId} và Resources/Audio/BGM/{MusicId}; không có thì dùng âm tạm.
    /// - Mọi Button trong scene tự phát tiếng ButtonClick.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        private const float MinRepeatInterval = 0.06f;

        private readonly Dictionary<SoundId, AudioClip> effects = new Dictionary<SoundId, AudioClip>();
        private readonly Dictionary<MusicId, AudioClip> music = new Dictionary<MusicId, AudioClip>();
        private readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();
        private readonly List<AudioClip> generated = new List<AudioClip>();
        private readonly HashSet<Button> clickAttached = new HashSet<Button>();
        private AudioSource musicSource;
        private AudioSource sfxSource;
        private PlayerProgress subscribed;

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
            SceneManager.sceneLoaded += HandleSceneLoaded;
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
            if (sfxSource == null || sfxSource.volume <= 0f) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < MinRepeatInterval) return;
            lastPlayed[id] = now;
            AudioClip clip = GetEffect(id);
            if (clip != null) sfxSource.PlayOneShot(clip);
        }

        /// <summary>Đổi nhạc nền; cùng bản đang phát thì giữ nguyên.</summary>
        public void PlayMusic(MusicId id)
        {
            if (musicSource == null || CurrentMusic == id) return;
            CurrentMusic = id;
            musicSource.Stop();
            musicSource.clip = id == MusicId.None ? null : GetMusic(id);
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
            musicSource.volume = progress.MusicEnabled ? progress.MusicVolume : 0f;
            sfxSource.volume = progress.SfxEnabled ? progress.SfxVolume : 0f;
        }

        /// <summary>Đổi BGM theo scene và gắn tiếng click cho các Button của scene.</summary>
        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneNames.Gameplay) PlayMusic(MusicId.Gameplay);
            else if (scene.name == SceneNames.MainMenu || scene.name == SceneNames.Workshop || scene.name == SceneNames.Store)
                PlayMusic(MusicId.Menu);

            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AttachClick(button);
        }

        /// <summary>Gắn tiếng click cho một Button (dùng cho Button tạo lúc chạy, ví dụ ô Inventory).</summary>
        public void AttachClick(Button button)
        {
            clickAttached.RemoveWhere(b => b == null); // bỏ Button của scene cũ đã bị hủy
            if (button == null || !clickAttached.Add(button)) return;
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
            effects[id] = clip;
            return clip;
        }

        private AudioClip GetMusic(MusicId id)
        {
            if (music.TryGetValue(id, out AudioClip clip)) return clip;
            clip = Resources.Load<AudioClip>("Audio/BGM/" + id);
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
        public static void Vibrate() => GameServices.Audio?.Vibrate();
    }
}
