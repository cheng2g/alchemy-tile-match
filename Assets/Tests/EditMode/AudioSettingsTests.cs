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
            Assert.AreEqual(0.2f, restored.MusicVolume, 1e-4);
            Assert.AreEqual(0.75f, restored.SfxVolume, 1e-4);
        }

        [Test]
        public void OldSave_MusicVolumeLoweredTo20Percent()
        {
            Assert.IsTrue(SaveSerializer.TryFromJson("{\"saveVersion\":1,\"audio\":{\"musicVolume\":0.45}}", out SaveData data, out _));
            Assert.AreEqual(SaveData.CurrentVersion, data.saveVersion);
            Assert.AreEqual(0.2f, new PlayerProgress(data, new FakeCatalog()).MusicVolume, 1e-4);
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
        public void FindSoundStart_SkipsLeadingSilence()
        {
            const int frequency = 1000, channels = 2;
            var data = new float[1000 * channels]; // 1 giây, tiếng bắt đầu ở 0,2 s
            for (int frame = 200; frame < 1000; frame++) data[frame * channels + 1] = 0.5f;
            Assert.AreEqual(195, AudioManager.FindSoundStart(data, channels, frequency), "Lùi 5 ms trước tiếng");
        }

        [Test]
        public void ButtonClickFile_HasLeadingSilenceToTrim()
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/SFX/" + SoundId.ButtonClick);
            Assume.That(clip, Is.Not.Null, "Chưa có file ButtonClick");
            clip.LoadAudioData();
            var data = new float[clip.samples * clip.channels];
            Assert.IsTrue(clip.GetData(data, 0));
            int start = AudioManager.FindSoundStart(data, clip.channels, clip.frequency);
            Debug.Log($"[Test] ButtonClick: cắt {start / (float)clip.frequency:0.000} s đầu / {clip.length:0.000} s");
            Assert.Greater(start, 0, "File tileclick.mp3 có đoạn lặng ở đầu");
        }

        [Test]
        public void FindSoundStart_KeepsClipWithoutSilence()
        {
            var data = new float[1000];
            for (int i = 3; i < data.Length; i++) data[i] = 0.5f;
            Assert.AreEqual(0, AudioManager.FindSoundStart(data, 1, 1000), "Lặng < 10 ms thì không cắt");
            Assert.AreEqual(0, AudioManager.FindSoundStart(new float[500], 1, 1000), "Toàn im lặng thì không cắt");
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
