using System;
using NUnit.Framework;
using UnityEngine;

namespace AlchemyTileMatch.Tests
{
    /// <summary>Kiểm tra cài đặt âm thanh/rung được lưu và âm thanh tạm tạo được cho mọi SoundId.</summary>
    public sealed class AudioSettingsTests
    {
        [Test]
        public void Toggles_AreSaved_AndKeepVolumes()
        {
            var progress = new PlayerProgress(null, new FakeCatalog());
            progress.SetSfxEnabled(false);
            progress.SetMusicEnabled(false);
            progress.SetVibrationEnabled(false);

            Assert.IsTrue(SaveSerializer.TryFromJson(SaveSerializer.ToJson(progress.CreateSnapshot()), out SaveData data, out _));
            var restored = new PlayerProgress(data, new FakeCatalog());
            Assert.IsFalse(restored.SfxEnabled);
            Assert.IsFalse(restored.MusicEnabled);
            Assert.IsFalse(restored.VibrationEnabled);
            Assert.AreEqual(0.45f, restored.MusicVolume, 1e-4);
            Assert.AreEqual(0.75f, restored.SfxVolume, 1e-4);
        }

        [Test]
        public void OldSaveWithoutVibration_DefaultsToOn()
        {
            Assert.IsTrue(SaveSerializer.TryFromJson("{\"saveVersion\":1,\"audio\":{\"musicEnabled\":false}}", out SaveData data, out _));
            var progress = new PlayerProgress(data, new FakeCatalog());
            Assert.IsTrue(progress.VibrationEnabled);
            Assert.IsFalse(progress.MusicEnabled);
        }

        [Test]
        public void ToggleRaisesChanged()
        {
            var progress = new PlayerProgress(null, new FakeCatalog());
            int calls = 0;
            progress.Changed += () => calls++;
            progress.SetVibrationEnabled(false);
            progress.SetVibrationEnabled(false); // không đổi thì không phát sự kiện
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void EverySound_HasPlaceholderClip()
        {
            foreach (SoundId id in Enum.GetValues(typeof(SoundId)))
            {
                AudioClip clip = PlaceholderAudio.CreateEffect(id);
                Assert.IsNotNull(clip, id.ToString());
                Assert.Greater(clip.samples, 0, id.ToString());
                UnityEngine.Object.DestroyImmediate(clip);
            }
            AudioClip music = PlaceholderAudio.CreateMusic(MusicId.Gameplay);
            Assert.Greater(music.length, 1f);
            UnityEngine.Object.DestroyImmediate(music);
        }
    }
}
