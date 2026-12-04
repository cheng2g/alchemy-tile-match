using System;

namespace AlchemyTileMatch
{
    /// <summary>Kết quả hồi Life bằng Gold.</summary>
    public enum LifeRefillResult
    {
        Refilled,
        AlreadyFull,
        NotEnoughGold
    }

    /// <summary>
    /// Hệ thống Life (không dùng Unity object). Quy tắc xác nhận 30/11/2026:
    /// - Tối đa 5 Life, người chơi mới đầy.
    /// - Trừ 1 Life khi thua Level hoặc rời Level giữa chừng; thắng không trừ.
    /// - Tự hồi 1 Life mỗi 30 phút theo giờ thật (tính cả khi tắt game).
    /// - 0 Life thì không vào được Level; trả 250 Gold để hồi đầy (chỉ khi chưa đầy).
    /// Thời gian lấy qua utcNow để test được.
    /// </summary>
    public sealed class LifeService
    {
        private static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        private readonly GameDatabase database;
        private readonly PlayerProgress progress;
        private readonly Func<DateTime> utcNow;

        public LifeService(GameDatabase database, PlayerProgress progress, Func<DateTime> utcNow = null)
        {
            this.database = database ? database : throw new ArgumentNullException(nameof(database));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            this.utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        public int MaxLives => database.MaxLives;
        public int RefillCost => database.LifeRefillCost;
        private long RegenSeconds => Math.Max(1, database.LifeRegenMinutes) * 60L;
        private long Now => (long)(utcNow() - Epoch).TotalSeconds;

        /// <summary>Số Life hiện tại sau khi tính phần đã hồi theo thời gian.</summary>
        public int Lives
        {
            get
            {
                Refresh();
                return progress.Lives;
            }
        }

        public bool IsFull => Lives >= MaxLives;
        public bool HasLife => Lives > 0;

        /// <summary>Số giây tới khi hồi Life tiếp theo; 0 khi đầy.</summary>
        public long SecondsUntilNextLife
        {
            get
            {
                Refresh();
                if (progress.Lives >= MaxLives) return 0;
                return Math.Max(0, progress.LifeRegenStartUtc + RegenSeconds - Now);
            }
        }

        /// <summary>Cộng số Life đã hồi kể từ mốc đếm; giữ phần thời gian lẻ cho Life tiếp theo.</summary>
        public void Refresh()
        {
            int lives = progress.Lives;
            if (lives >= MaxLives) return;
            long now = Now;
            long start = progress.LifeRegenStartUtc;
            if (start <= 0 || start > now)
            {
                // Chưa có mốc hoặc đồng hồ máy bị chỉnh lùi: bắt đầu đếm lại từ bây giờ.
                progress.SetLifeState(lives, now);
                return;
            }
            long gained = (now - start) / RegenSeconds;
            if (gained <= 0) return;
            int newLives = (int)Math.Min(MaxLives, lives + gained);
            progress.SetLifeState(newLives, start + gained * RegenSeconds);
        }

        /// <summary>Trừ 1 Life (thua hoặc rời Level). Trả về false nếu đã hết Life.</summary>
        public bool TryLoseLife()
        {
            Refresh();
            int lives = progress.Lives;
            if (lives <= 0) return false;
            long start = lives >= MaxLives ? Now : progress.LifeRegenStartUtc;
            progress.SetLifeState(lives - 1, start);
            return true;
        }

        /// <summary>Trả Gold để hồi đầy Life. Không đủ Gold hoặc đã đầy thì không thay đổi gì.</summary>
        public LifeRefillResult TryRefill()
        {
            Refresh();
            if (progress.Lives >= MaxLives) return LifeRefillResult.AlreadyFull;
            if (RefillCost > 0 && !progress.TrySpendGold(RefillCost)) return LifeRefillResult.NotEnoughGold;
            progress.SetLifeState(MaxLives, 0);
            GameAnalytics.LifeRefill(RefillCost);
            return LifeRefillResult.Refilled;
        }

        /// <summary>Định dạng mm:ss cho đồng hồ đếm ngược.</summary>
        public static string FormatCountdown(long seconds)
        {
            seconds = Math.Max(0, seconds);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}
