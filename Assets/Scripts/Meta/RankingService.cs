using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Điểm của một người chơi thật lấy từ Unity Leaderboards.</summary>
    public readonly struct OnlineScore
    {
        public readonly string PlayerId;
        public readonly string Name;
        public readonly int Level;
        public readonly long UpdatedUtc;

        public OnlineScore(string playerId, string name, int level, long updatedUtc)
        {
            PlayerId = playerId;
            Name = name;
            Level = level;
            UpdatedUtc = updatedUtc;
        }
    }

    /// <summary>Một dòng trên bảng Ranking đã xếp hạng.</summary>
    public sealed class RankingEntry
    {
        public int Rank;
        public string Name;
        public Sprite Avatar;
        public int Level;
        /// <summary>Mốc UTC (giây Unix) đạt Lv hiện tại; nhỏ hơn = đạt trước = đứng trên khi cùng Lv.</summary>
        public long ReachedUtc;
        public bool IsPlayer;
        public bool IsOnline;
        /// <summary>Thứ tự phụ cố định khi trùng cả Lv lẫn mốc thời gian.</summary>
        internal int Order;
    }

    /// <summary>
    /// Bảng Ranking: chỉ người chơi thật trên Unity Leaderboards + dòng "You" (người dùng bỏ người chơi ảo 03/12/2026).
    /// Điểm = số Level đã thắng, cùng Lv thì ai đạt trước đứng trên. Logic thuần, không gọi mạng.
    /// </summary>
    public sealed class RankingService
    {
        public const string PlayerDisplayName = "You";

        private readonly GameDatabase database;
        private readonly PlayerProgress progress;
        private readonly Func<DateTime> clock;

        public RankingService(GameDatabase database, PlayerProgress progress, Func<DateTime> clock = null)
        {
            this.database = database;
            this.progress = progress;
            this.clock = clock ?? (() => DateTime.UtcNow);
        }

        private RankingConfig Config => database != null ? database.Ranking : new RankingConfig();
        private int MaxLevel => database != null && database.FinalLevel > 0 ? database.FinalLevel : 10;

        public long NowUtc => new DateTimeOffset(DateTime.SpecifyKind(clock(), DateTimeKind.Utc)).ToUnixTimeSeconds();

        /// <summary>
        /// Xếp hạng người chơi thật (bỏ dòng online của chính mình, bỏ người chưa thắng Level nào) + người chơi.
        /// Trả về danh sách đã sắp xếp, Rank tính từ 1. online = null (mất mạng / đang tải): chỉ có dòng người chơi.
        /// </summary>
        public List<RankingEntry> Build(IReadOnlyList<OnlineScore> online = null, string ownPlayerId = null)
        {
            var entries = new List<RankingEntry>();
            if (online != null)
            {
                int order = 0;
                foreach (OnlineScore score in online)
                {
                    if (!string.IsNullOrEmpty(ownPlayerId) && score.PlayerId == ownPlayerId) continue;
                    int level = Mathf.Clamp(score.Level, 0, MaxLevel);
                    if (level <= 0) continue;
                    entries.Add(new RankingEntry
                    {
                        Name = CleanName(score.Name), Avatar = PickAvatar(score.PlayerId), Level = level,
                        ReachedUtc = score.UpdatedUtc, IsOnline = true, Order = 1 + order++
                    });
                }
            }

            entries.Add(PlayerEntry());
            entries.Sort(Compare);
            for (int i = 0; i < entries.Count; i++) entries[i].Rank = i + 1;
            return entries;
        }

        private RankingEntry PlayerEntry()
        {
            int level = progress != null ? progress.HighestCompletedLevel : 0;
            // Save cũ chưa có mốc đạt Level: coi như vừa đạt (đứng sau người cùng Lv đã có trên bảng).
            long reached = progress != null && progress.LevelReachedUtc > 0 ? progress.LevelReachedUtc : NowUtc;
            return new RankingEntry
            {
                Name = PlayerDisplayName, Avatar = Config.playerAvatar, Level = level, ReachedUtc = reached,
                IsPlayer = true, Order = 0
            };
        }

        private static int Compare(RankingEntry a, RankingEntry b)
        {
            int byLevel = b.Level.CompareTo(a.Level);
            if (byLevel != 0) return byLevel;
            int byTime = a.ReachedUtc.CompareTo(b.ReachedUtc);
            if (byTime != 0) return byTime;
            return a.Order.CompareTo(b.Order);
        }

        /// <summary>Tên Unity tự sinh có dạng "Ten#1234": bỏ phần "#số" cho gọn; trống thì "Player".</summary>
        public static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Player";
            int hash = name.LastIndexOf('#');
            string clean = hash > 0 ? name.Substring(0, hash) : name;
            return clean.Trim();
        }

        /// <summary>Người chơi thật không có avatar riêng: chọn một avatar có sẵn cố định theo PlayerId.</summary>
        private Sprite PickAvatar(string playerId)
        {
            List<Sprite> avatars = Config.avatars;
            if (avatars == null || avatars.Count == 0) return Config.playerAvatar;
            int hash = 0;
            if (!string.IsNullOrEmpty(playerId))
                foreach (char c in playerId) hash = unchecked(hash * 31 + c);
            Sprite avatar = avatars[Math.Abs(hash % avatars.Count)];
            return avatar != null ? avatar : Config.playerAvatar;
        }
    }
}
