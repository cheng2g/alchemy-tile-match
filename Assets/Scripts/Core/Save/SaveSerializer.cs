using System;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Chuyển SaveData sang JSON và ngược lại, kèm kiểm tra phiên bản và nâng cấp save cũ.</summary>
    public static class SaveSerializer
    {
        /// <summary>Chuyển SaveData sang chuỗi JSON.</summary>
        public static string ToJson(SaveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return JsonUtility.ToJson(data, true);
        }

        /// <summary>
        /// Đọc SaveData từ JSON. Trả về false và lý do trong error khi chuỗi rỗng, hỏng,
        /// hoặc là save của phiên bản game mới hơn.
        /// </summary>
        public static bool TryFromJson(string json, out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "File save rỗng.";
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception exception)
            {
                error = "JSON không hợp lệ: " + exception.Message;
                return false;
            }

            if (data == null)
            {
                error = "JSON không đọc được thành SaveData.";
                return false;
            }

            if (data.saveVersion > SaveData.CurrentVersion)
            {
                error = $"Save phiên bản {data.saveVersion} mới hơn phiên bản game hỗ trợ ({SaveData.CurrentVersion}).";
                data = null;
                return false;
            }

            Upgrade(data);
            return true;
        }

        /// <summary>
        /// Nâng cấp save cũ lên phiên bản hiện tại, từng bước một.
        /// Khi tăng CurrentVersion, thêm một nhánh "if (data.saveVersion == N)" ở đây.
        /// </summary>
        private static void Upgrade(SaveData data)
        {
            // Phiên bản 0: file thiếu trường saveVersion. Các trường còn lại cùng cấu trúc với v1;
            // giá trị sai sẽ được PlayerProgress làm sạch khi nạp.
            if (data.saveVersion < 1) data.saveVersion = 1;
            // v1 → v2: nhạc nền giảm xuống 20%. Game chưa có thanh chỉnh âm lượng nên âm lượng cũ luôn là mặc định 0.45.
            if (data.saveVersion == 1)
            {
                if (data.audio != null) data.audio.musicVolume = 0.2f;
                data.saveVersion = 2;
            }
            // v2 → v3: thêm Login Reward và Daily Tasks (engagement); thiếu thì bắt đầu từ trạng thái ban đầu.
            if (data.saveVersion == 2)
            {
                data.engagement ??= new EngagementData();
                data.saveVersion = 3;
            }
        }
    }
}
