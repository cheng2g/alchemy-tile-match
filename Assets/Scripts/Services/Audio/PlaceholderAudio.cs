using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Tạo âm thanh tạm bằng code (chưa có file âm thanh thật, ROADMAP mục 2). Dựa trên PrototypeAudioManager.
    /// </summary>
    public static class PlaceholderAudio
    {
        private const int SampleRate = 22050;

        /// <summary>Tạo âm thanh tạm cho một hiệu ứng.</summary>
        public static AudioClip CreateEffect(SoundId id)
        {
            switch (id)
            {
                case SoundId.ButtonClick: return Sweep(id, 900f, 1100f, 0.05f, 0.14f);
                case SoundId.Invalid: return Sweep(id, 320f, 240f, 0.12f);
                case SoundId.TileSelect: return Sweep(id, 580f, 760f, 0.09f);
                case SoundId.TileMoveToTray: return Sweep(id, 700f, 640f, 0.06f, 0.12f);
                case SoundId.Match3: return Sweep(id, 530f, 1050f, 0.28f);
                case SoundId.HerbCollect: return Sweep(id, 880f, 1320f, 0.16f, 0.16f);
                case SoundId.TrayAlmostFull: return Sweep(id, 510f, 390f, 0.20f);
                case SoundId.BoosterUndo: return Sweep(id, 720f, 460f, 0.17f);
                case SoundId.BoosterShuffle: return Sweep(id, 420f, 780f, 0.22f);
                case SoundId.BoosterReserve: return Sweep(id, 490f, 620f, 0.20f);
                case SoundId.BoosterMagicMatch: return Sweep(id, 600f, 1400f, 0.35f);
                case SoundId.BoosterExtraSlot: return Sweep(id, 400f, 900f, 0.25f);
                case SoundId.LevelComplete: return Sweep(id, 440f, 880f, 0.50f);
                case SoundId.LevelFailed: return Sweep(id, 360f, 180f, 0.45f);
                case SoundId.BrewPotion: return Sweep(id, 330f, 660f, 0.25f);
                case SoundId.PotionComplete: return Sweep(id, 660f, 1100f, 0.36f);
                case SoundId.SellPotion: return Sweep(id, 680f, 950f, 0.20f);
                case SoundId.GoldReceive: return Sweep(id, 1200f, 1600f, 0.15f, 0.16f);
                case SoundId.Unlock: return Sweep(id, 520f, 1040f, 0.45f);
                default: return Sweep(id, 600f, 600f, 0.05f);
            }
        }

        /// <summary>Tạo vòng nhạc nền tạm 8 giây.</summary>
        public static AudioClip CreateMusic(MusicId id)
        {
            float[] notes = id == MusicId.Gameplay
                ? new[] { 261.63f, 329.63f, 392f, 329.63f, 293.66f, 349.23f, 440f, 349.23f }
                : new[] { 220f, 277.18f, 329.63f, 277.18f, 196f, 246.94f, 293.66f, 246.94f };
            const int seconds = 8;
            var samples = new float[SampleRate * seconds];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)SampleRate;
                float envelope = Mathf.Sin(Mathf.PI * (time % 1f));
                envelope *= envelope;
                float frequency = notes[Mathf.Min(notes.Length - 1, (int)time)];
                samples[i] = 0.055f * envelope *
                             (Mathf.Sin(2f * Mathf.PI * frequency * time) + 0.35f * Mathf.Sin(2f * Mathf.PI * frequency * 1.5f * time));
            }
            AudioClip clip = AudioClip.Create("BGM_" + id + "_Placeholder", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Tiếng "bíp" quét tần số từ from tới to.</summary>
        private static AudioClip Sweep(SoundId id, float from, float to, float seconds, float gain = 0.22f)
        {
            var samples = new float[Mathf.CeilToInt(SampleRate * seconds)];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)samples.Length;
                phase += 2f * Mathf.PI * Mathf.Lerp(from, to, t) / SampleRate;
                float envelope = Mathf.Min(1f, t * 25f) * (1f - t) * (1f - t);
                samples[i] = gain * envelope * (Mathf.Sin(phase) + 0.18f * Mathf.Sin(phase * 2f));
            }
            AudioClip clip = AudioClip.Create("SFX_" + id + "_Placeholder", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
