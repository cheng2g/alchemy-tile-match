using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Tiến trình và tài sản của người chơi (Logic thuần, không dùng Unity object).
    /// Mọi thay đổi đi qua lớp này để kiểm tra hợp lệ; sau mỗi thay đổi phát sự kiện Changed
    /// (SaveService lắng nghe để ghi save, UI lắng nghe để cập nhật).
    /// </summary>
    public sealed class PlayerProgress
    {
        private readonly IGameCatalog catalog;
        private readonly Dictionary<ItemKind, Dictionary<string, int>> counts = new Dictionary<ItemKind, Dictionary<string, int>>();
        private readonly HashSet<string> discoveredPotions = new HashSet<string>();
        private readonly HashSet<string> introducedBoosters = new HashSet<string>();
        private readonly HashSet<string> boosterTutorialsDone = new HashSet<string>();
        private int highestCompletedLevel;
        private int gold;
        private int lives;
        private bool tutorialDone;
        private bool brewTutorialDone;
        private long lifeRegenStartUtc;
        private long levelReachedUtc;
        private AudioSettingsData audio = new AudioSettingsData();
        private EngagementData engagement = new EngagementData();

        /// <summary>
        /// Trạng thái Login Reward và Daily Tasks. Chỉ LoginRewardService và DailyTaskService được sửa; sau khi sửa phải
        /// gọi NotifyEngagementChanged để ghi save và cập nhật giao diện.
        /// </summary>
        public EngagementData Engagement => engagement;

        /// <summary>Báo trạng thái Login Reward / Daily Tasks đã đổi (ghi save, cập nhật UI).</summary>
        public void NotifyEngagementChanged() => NotifyChanged();

        /// <summary>Phát ra sau mỗi thay đổi hợp lệ.</summary>
        public event Action Changed;

        /// <summary>Tạo tiến trình từ dữ liệu save; dữ liệu sai sẽ được làm sạch.</summary>
        public PlayerProgress(SaveData data, IGameCatalog catalog)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Apply(data ?? SaveData.CreateNew(catalog));
        }

        public int FinalLevel => catalog.FinalLevel;

        /// <summary>Level cao nhất đã hoàn thành (0 = chưa qua level nào).</summary>
        public int HighestCompletedLevel => highestCompletedLevel;

        /// <summary>Level tiếp theo cần chơi. Bằng FinalLevel + 1 khi đã qua hết.</summary>
        public int CurrentLevel => highestCompletedLevel + 1;

        /// <summary>Đã hoàn thành toàn bộ level.</summary>
        public bool IsFinished => highestCompletedLevel >= catalog.FinalLevel;

        public int Gold => gold;

        /// <summary>Life đã lưu (chưa tính phần hồi theo thời gian; dùng LifeService để có số đúng).</summary>
        public int Lives => lives;
        public int MaxLives => catalog.MaxLives;

        /// <summary>Đã xem hướng dẫn chơi ở Level 1.</summary>
        public bool TutorialDone => tutorialDone;

        /// <summary>Đánh dấu đã xem hướng dẫn (không hiện lại).</summary>
        public void MarkTutorialDone()
        {
            if (tutorialDone) return;
            tutorialDone = true;
            NotifyChanged();
        }

        /// <summary>Đã xem hướng dẫn pha chế ở Workshop.</summary>
        public bool BrewTutorialDone => brewTutorialDone;

        /// <summary>Đánh dấu đã xem hướng dẫn pha chế (không hiện lại).</summary>
        public void MarkBrewTutorialDone()
        {
            if (brewTutorialDone) return;
            brewTutorialDone = true;
            NotifyChanged();
        }
        /// <summary>Mốc UTC (giây Unix) bắt đầu đếm hồi Life; 0 khi đầy.</summary>
        public long LifeRegenStartUtc => lifeRegenStartUtc;

        /// <summary>Ghi trạng thái Life (chỉ LifeService và công cụ debug gọi). Giá trị được giới hạn 0..MaxLives.</summary>
        public void SetLifeState(int newLives, long regenStartUtc)
        {
            int clamped = Mathf.Clamp(newLives, 0, catalog.MaxLives);
            long start = clamped >= catalog.MaxLives ? 0 : Math.Max(0, regenStartUtc);
            if (clamped == lives && start == lifeRegenStartUtc) return;
            lives = clamped;
            lifeRegenStartUtc = start;
            NotifyChanged();
        }

        public bool MusicEnabled => audio.musicEnabled;
        public bool SfxEnabled => audio.sfxEnabled;
        public float MusicVolume => audio.musicVolume;
        public float SfxVolume => audio.sfxVolume;
        public bool VibrationEnabled => audio.vibrationEnabled;

        // ---------- Level ----------

        /// <summary>Level đã hoàn thành (không chơi lại được).</summary>
        public bool IsLevelCompleted(int level) => level >= 1 && level <= highestCompletedLevel;

        /// <summary>Level được phép chơi: chỉ level tiếp theo, mở khóa tuyến tính.</summary>
        public bool IsLevelPlayable(int level) => !IsFinished && level == CurrentLevel;

        /// <summary>
        /// Người chơi đã tới Level này (đã qua hoặc đang ở Level đó).
        /// Dùng để kiểm tra nội dung "mở khóa tại Level N".
        /// </summary>
        public bool HasReachedLevel(int level) => level >= 1 && level <= Math.Min(CurrentLevel, catalog.FinalLevel);

        /// <summary>Đánh dấu hoàn thành Level. Chỉ chấp nhận Level đang được phép chơi.</summary>
        public bool CompleteLevel(int level)
        {
            if (!IsLevelPlayable(level))
            {
                Debug.LogWarning($"[Progress] Không thể hoàn thành Level {level} (Level hiện tại: {CurrentLevel}).");
                return false;
            }
            highestCompletedLevel = level;
            StampLevelReached(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            NotifyChanged();
            return true;
        }

        // ---------- Ranking ----------

        /// <summary>Mốc UTC (giây Unix) đạt Level cao nhất hiện tại; 0 = chưa có (chưa thắng Level hoặc save cũ).</summary>
        public long LevelReachedUtc => levelReachedUtc;

        /// <summary>Ghi mốc đạt Level (không phát Changed; người gọi tự phát).</summary>
        private void StampLevelReached(long nowUtc) => levelReachedUtc = nowUtc;

        /// <summary>CHỈ DÙNG CHO TEST: đặt mốc đạt Level.</summary>
        public void SetLevelReachedUtcForTests(long reachedUtc)
        {
            levelReachedUtc = Math.Max(0, reachedUtc);
            NotifyChanged();
        }

        /// <summary>Công cụ debug: đặt Level hiện tại (các level trước coi như đã qua).</summary>
        public void SetCurrentLevelForDebug(int level)
        {
            highestCompletedLevel = Mathf.Clamp(level - 1, 0, catalog.FinalLevel);
            if (highestCompletedLevel > 0) StampLevelReached(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            NotifyChanged();
        }

        // ---------- Gold ----------

        /// <summary>Cộng Gold. Từ chối số âm hoặc bằng 0.</summary>
        public bool AddGold(int amount)
        {
            if (amount <= 0) return Reject($"Cộng Gold không hợp lệ: {amount}.");
            gold = SafeAdd(gold, amount);
            NotifyChanged();
            return true;
        }

        /// <summary>Trừ Gold nếu đủ. Không thay đổi gì khi không đủ.</summary>
        public bool TrySpendGold(int amount)
        {
            if (amount <= 0) return Reject($"Trừ Gold không hợp lệ: {amount}.");
            if (gold < amount) return false;
            gold -= amount;
            NotifyChanged();
            return true;
        }

        /// <summary>Công cụ debug: đặt số Gold.</summary>
        public void SetGoldForDebug(int amount)
        {
            gold = Math.Max(0, amount);
            NotifyChanged();
        }

        // ---------- Herb / Potion / Booster ----------

        /// <summary>Số lượng hiện có của một vật phẩm (0 nếu mã không tồn tại).</summary>
        public int GetCount(ItemKind kind, string id)
        {
            return id != null && counts[kind].TryGetValue(id, out int count) ? count : 0;
        }

        /// <summary>Cộng vật phẩm. Từ chối mã không có trong dữ liệu hoặc số lượng không dương.</summary>
        public bool AddItem(ItemKind kind, string id, int amount)
        {
            if (!catalog.Contains(kind, id)) return Reject($"{kind} '{id}' không có trong dữ liệu game.");
            if (amount <= 0) return Reject($"Cộng {kind} '{id}' số lượng không hợp lệ: {amount}.");
            counts[kind][id] = SafeAdd(GetCount(kind, id), amount);
            NotifyChanged();
            return true;
        }

        /// <summary>Trừ vật phẩm nếu đủ. Không thay đổi gì khi không đủ.</summary>
        public bool TrySpendItem(ItemKind kind, string id, int amount)
        {
            if (!catalog.Contains(kind, id)) return Reject($"{kind} '{id}' không có trong dữ liệu game.");
            if (amount <= 0) return Reject($"Trừ {kind} '{id}' số lượng không hợp lệ: {amount}.");
            int current = GetCount(kind, id);
            if (current < amount) return false;
            SetCountInternal(kind, id, current - amount);
            NotifyChanged();
            return true;
        }

        /// <summary>Công cụ debug: đặt số lượng một vật phẩm.</summary>
        public bool SetItemCountForDebug(ItemKind kind, string id, int count)
        {
            if (!catalog.Contains(kind, id)) return Reject($"{kind} '{id}' không có trong dữ liệu game.");
            SetCountInternal(kind, id, Math.Max(0, count));
            NotifyChanged();
            return true;
        }

        // ---------- Potion đã khám phá ----------

        /// <summary>Potion này đã từng được pha thành công chưa.</summary>
        public bool IsPotionDiscovered(string potionId) => potionId != null && discoveredPotions.Contains(potionId);

        /// <summary>Đánh dấu Potion đã khám phá. Trả về true nếu đây là lần đầu (dùng để hiện popup New Potion).</summary>
        public bool MarkPotionDiscovered(string potionId)
        {
            if (!catalog.Contains(ItemKind.Potion, potionId)) return Reject($"Potion '{potionId}' không có trong dữ liệu game.");
            if (!discoveredPotions.Add(potionId)) return false;
            NotifyChanged();
            return true;
        }

        // ---------- Booster đã giới thiệu ----------

        /// <summary>Booster này đã hiện popup mở khóa và tặng lượt chưa.</summary>
        public bool IsBoosterIntroduced(string boosterId) => boosterId != null && introducedBoosters.Contains(boosterId);

        /// <summary>Đánh dấu Booster đã giới thiệu. Trả về true nếu là lần đầu.</summary>
        public bool MarkBoosterIntroduced(string boosterId)
        {
            if (!catalog.Contains(ItemKind.Booster, boosterId)) return Reject($"Booster '{boosterId}' không có trong dữ liệu game.");
            if (!introducedBoosters.Add(boosterId)) return false;
            NotifyChanged();
            return true;
        }

        /// <summary>Đã xem xong hướng dẫn dùng thử Booster này chưa.</summary>
        public bool IsBoosterTutorialDone(string boosterId) => boosterId != null && boosterTutorialsDone.Contains(boosterId);

        /// <summary>Đánh dấu đã xem xong hướng dẫn dùng thử Booster. Trả về true nếu là lần đầu.</summary>
        public bool MarkBoosterTutorialDone(string boosterId)
        {
            if (!catalog.Contains(ItemKind.Booster, boosterId)) return Reject($"Booster '{boosterId}' không có trong dữ liệu game.");
            if (!boosterTutorialsDone.Add(boosterId)) return false;
            NotifyChanged();
            return true;
        }

        // ---------- Audio ----------

        /// <summary>Đổi cài đặt âm thanh; âm lượng được giới hạn trong 0..1.</summary>
        public void SetAudioSettings(bool musicEnabled, bool sfxEnabled, float musicVolume, float sfxVolume)
        {
            audio = new AudioSettingsData
            {
                musicEnabled = musicEnabled,
                sfxEnabled = sfxEnabled,
                musicVolume = Mathf.Clamp01(musicVolume),
                sfxVolume = Mathf.Clamp01(sfxVolume),
                vibrationEnabled = audio.vibrationEnabled
            };
            NotifyChanged();
        }

        /// <summary>Bật/tắt âm thanh hiệu ứng (giữ nguyên âm lượng).</summary>
        public void SetSfxEnabled(bool enabled) => SetAudioSettings(audio.musicEnabled, enabled, audio.musicVolume, audio.sfxVolume);

        /// <summary>Bật/tắt nhạc nền (giữ nguyên âm lượng).</summary>
        public void SetMusicEnabled(bool enabled) => SetAudioSettings(enabled, audio.sfxEnabled, audio.musicVolume, audio.sfxVolume);

        /// <summary>Bật/tắt rung.</summary>
        public void SetVibrationEnabled(bool enabled)
        {
            if (audio.vibrationEnabled == enabled) return;
            audio.vibrationEnabled = enabled;
            NotifyChanged();
        }

        // ---------- Save ----------

        /// <summary>Tạo bản sao dữ liệu hiện tại để ghi save.</summary>
        public SaveData CreateSnapshot()
        {
            var data = new SaveData
            {
                saveVersion = SaveData.CurrentVersion,
                highestCompletedLevel = highestCompletedLevel,
                gold = gold,
                lives = lives,
                tutorialDone = tutorialDone,
                brewTutorialDone = brewTutorialDone,
                lifeRegenStartUtc = lifeRegenStartUtc,
                levelReachedUtc = levelReachedUtc,
                audio = new AudioSettingsData
                {
                    musicEnabled = audio.musicEnabled,
                    sfxEnabled = audio.sfxEnabled,
                    musicVolume = audio.musicVolume,
                    sfxVolume = audio.sfxVolume,
                    vibrationEnabled = audio.vibrationEnabled
                }
            };

            data.engagement = engagement.Clone();
            foreach (string id in catalog.GetIds(ItemKind.Potion))
                if (discoveredPotions.Contains(id)) data.discoveredPotions.Add(id);
            foreach (string id in catalog.GetIds(ItemKind.Booster))
                if (introducedBoosters.Contains(id)) data.introducedBoosters.Add(id);
            foreach (string id in catalog.GetIds(ItemKind.Booster))
                if (boosterTutorialsDone.Contains(id)) data.boosterTutorialsDone.Add(id);

            foreach (ItemKind kind in AllKinds)
            {
                List<ItemCount> list = data.GetList(kind);
                // Ghi theo thứ tự trong bảng dữ liệu để file save dễ đọc và ổn định.
                foreach (string id in catalog.GetIds(kind))
                    if (counts[kind].TryGetValue(id, out int count) && count > 0)
                        list.Add(new ItemCount(id, count));
            }
            return data;
        }

        /// <summary>Thay toàn bộ dữ liệu (dùng khi xóa save hoặc nạp lại).</summary>
        public void ReplaceAll(SaveData data)
        {
            Apply(data ?? SaveData.CreateNew(catalog));
            NotifyChanged();
        }

        private static readonly ItemKind[] AllKinds = { ItemKind.Herb, ItemKind.Potion, ItemKind.Booster };

        /// <summary>Nạp dữ liệu save và làm sạch: level ngoài khoảng, số âm, mã không tồn tại, mã trùng.</summary>
        private void Apply(SaveData data)
        {
            if (data.highestCompletedLevel < 0 || data.highestCompletedLevel > catalog.FinalLevel)
                Debug.LogWarning($"[Progress] Level trong save không hợp lệ ({data.highestCompletedLevel}), đã giới hạn lại.");
            highestCompletedLevel = Mathf.Clamp(data.highestCompletedLevel, 0, catalog.FinalLevel);
            gold = Math.Max(0, data.gold);
            tutorialDone = data.tutorialDone;
            brewTutorialDone = data.brewTutorialDone;
            lives = data.lives < 0 ? catalog.MaxLives : Math.Min(data.lives, catalog.MaxLives);
            lifeRegenStartUtc = lives >= catalog.MaxLives ? 0 : Math.Max(0, data.lifeRegenStartUtc);
            levelReachedUtc = highestCompletedLevel > 0 ? Math.Max(0, data.levelReachedUtc) : 0;

            AudioSettingsData savedAudio = data.audio ?? new AudioSettingsData();
            audio = new AudioSettingsData
            {
                musicEnabled = savedAudio.musicEnabled,
                sfxEnabled = savedAudio.sfxEnabled,
                musicVolume = Mathf.Clamp01(savedAudio.musicVolume),
                sfxVolume = Mathf.Clamp01(savedAudio.sfxVolume),
                vibrationEnabled = savedAudio.vibrationEnabled
            };

            engagement = (data.engagement ?? new EngagementData()).Sanitized();

            introducedBoosters.Clear();
            if (data.introducedBoosters != null)
                foreach (string id in data.introducedBoosters)
                    if (catalog.Contains(ItemKind.Booster, id)) introducedBoosters.Add(id);
            boosterTutorialsDone.Clear();
            if (data.boosterTutorialsDone != null)
                foreach (string id in data.boosterTutorialsDone)
                    if (catalog.Contains(ItemKind.Booster, id)) boosterTutorialsDone.Add(id);
            discoveredPotions.Clear();
            if (data.discoveredPotions != null)
                foreach (string id in data.discoveredPotions)
                    if (catalog.Contains(ItemKind.Potion, id)) discoveredPotions.Add(id);

            foreach (ItemKind kind in AllKinds)
            {
                var map = new Dictionary<string, int>();
                counts[kind] = map;
                foreach (ItemCount item in data.GetList(kind))
                {
                    if (item == null || item.count <= 0) continue;
                    if (!catalog.Contains(kind, item.id))
                    {
                        Debug.LogWarning($"[Progress] Bỏ {kind} '{item.id}' trong save vì không có trong dữ liệu game.");
                        continue;
                    }
                    map[item.id] = SafeAdd(map.TryGetValue(item.id, out int existing) ? existing : 0, item.count);
                }
            }
        }

        /// <summary>Đặt số lượng; xóa khỏi bảng khi về 0.</summary>
        private void SetCountInternal(ItemKind kind, string id, int count)
        {
            if (count <= 0) counts[kind].Remove(id);
            else counts[kind][id] = count;
        }

        /// <summary>Cộng hai số không âm, chặn tràn số ở int.MaxValue.</summary>
        private static int SafeAdd(int a, int b) => (int)Math.Min((long)a + b, int.MaxValue);

        /// <summary>Ghi cảnh báo và trả về false.</summary>
        private static bool Reject(string message)
        {
            Debug.LogWarning("[Progress] " + message);
            return false;
        }

        /// <summary>Phát sự kiện Changed; lỗi trong một listener không làm hỏng thao tác.</summary>
        private void NotifyChanged()
        {
            try { Changed?.Invoke(); }
            catch (Exception exception) { Debug.LogException(exception); }
        }
    }
}
