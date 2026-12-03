using System;
using System.Collections.Generic;

namespace AlchemyTileMatch
{
    /// <summary>Số lượng của một vật phẩm, lưu theo mã thay vì theo vị trí trong mảng.</summary>
    [Serializable]
    public sealed class ItemCount
    {
        public string id;
        public int count;

        public ItemCount() { }

        public ItemCount(string id, int count)
        {
            this.id = id;
            this.count = count;
        }
    }

    /// <summary>Cài đặt âm thanh được lưu.</summary>
    [Serializable]
    public sealed class AudioSettingsData
    {
        public bool musicEnabled = true;
        public bool sfxEnabled = true;
        /// <summary>Âm lượng nhạc nền. 0.2 từ 01/12/2026 (người dùng yêu cầu giảm xuống 20%); save v1 được nâng lên.</summary>
        public float musicVolume = 0.2f;
        public float sfxVolume = 0.75f;
        /// <summary>Rung (Settings). Thêm 30/11/2026; save cũ thiếu trường này đọc thành bật.</summary>
        public bool vibrationEnabled = true;
    }

    /// <summary>
    /// Dữ liệu ghi xuống file save (JSON). Chỉ chứa dữ liệu, không chứa logic.
    /// Chưa có Life vì luật Life chưa chốt (ROADMAP mục 3).
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>Phiên bản định dạng save hiện tại. Tăng lên khi đổi cấu trúc và thêm bước nâng cấp trong SaveSerializer.</summary>
        public const int CurrentVersion = 3;

        // Mặc định 0 để nhận ra file thiếu trường saveVersion. Save mới tạo bằng CreateNew().
        public int saveVersion;
        public int highestCompletedLevel;
        public int gold;
        public List<ItemCount> herbs = new List<ItemCount>();
        public List<ItemCount> potions = new List<ItemCount>();
        public List<ItemCount> boosters = new List<ItemCount>();
        /// <summary>Potion đã từng pha thành công (popup New Potion chỉ hiện lần đầu). Thêm 30/11/2026, save cũ thiếu trường này đọc thành rỗng.</summary>
        public List<string> discoveredPotions = new List<string>();
        /// <summary>Số Life. -1 = đầy (save mới hoặc save cũ chưa có trường này). Thêm 30/11/2026.</summary>
        public int lives = -1;
        /// <summary>Đã xem hướng dẫn chơi ở Level 1 (Figma "Tutorial / 1–2"). Thêm 30/11/2026.</summary>
        public bool tutorialDone;
        /// <summary>Mốc giờ UTC (giây Unix) bắt đầu đếm hồi Life tiếp theo; 0 = Life đầy, không đếm.</summary>
        public long lifeRegenStartUtc;
        /// <summary>Booster đã hiện popup giới thiệu và đã tặng 1 lượt (chỉ 1 lần). Thêm 30/11/2026.</summary>
        public List<string> introducedBoosters = new List<string>();
        /// <summary>Booster đã xem xong hướng dẫn dùng thử (bàn tay chỉ nút Booster). Thêm 03/12/2026; save cũ thiếu = chưa xem.</summary>
        public List<string> boosterTutorialsDone = new List<string>();
        /// <summary>Đã xem hướng dẫn pha chế ở Workshop (bàn tay chỉ Herb rồi nút Brew). Thêm 03/12/2026; save cũ thiếu = chưa xem.</summary>
        public bool brewTutorialDone;
        public AudioSettingsData audio = new AudioSettingsData();
        /// <summary>Login Reward và Daily Tasks. Thêm ở save v3 (02/12/2026); save cũ thiếu trường này đọc thành trạng thái ban đầu.</summary>
        public EngagementData engagement = new EngagementData();
        /// <summary>Ranking: mốc UTC (giây Unix) đạt Level cao nhất hiện tại; cùng Lv thì ai đạt trước đứng trên. 0 = chưa có. Thêm 03/12/2026.</summary>
        public long levelReachedUtc;

        /// <summary>Tạo save mới cho người chơi lần đầu, dùng giá trị khởi đầu trong dữ liệu game.</summary>
        public static SaveData CreateNew(IGameCatalog catalog)
        {
            var data = new SaveData { saveVersion = CurrentVersion };
            if (catalog == null) return data;

            data.gold = Math.Max(0, catalog.StartingGold);
            if (catalog.StartingBoosterCount > 0)
                foreach (string boosterId in catalog.GetIds(ItemKind.Booster))
                    data.boosters.Add(new ItemCount(boosterId, catalog.StartingBoosterCount));
            return data;
        }

        /// <summary>Lấy danh sách vật phẩm theo loại.</summary>
        public List<ItemCount> GetList(ItemKind kind)
        {
            switch (kind)
            {
                case ItemKind.Herb: return herbs ??= new List<ItemCount>();
                case ItemKind.Potion: return potions ??= new List<ItemCount>();
                default: return boosters ??= new List<ItemCount>();
            }
        }
    }
}
