using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Số liệu Ranking: bảng online Firebase Firestore, chỉ người chơi thật (người dùng bỏ người chơi ảo 03/12/2026),
    /// điểm = số Level đã thắng, cùng Lv thì ai đạt trước đứng trên.
    /// </summary>
    [Serializable]
    public sealed class RankingConfig
    {
        /// <summary>Tên collection Firestore chứa điểm (mỗi người chơi 1 document). Cấu hình index + Security Rules: docs/RANKING.md.</summary>
        public string leaderboardId = "level_ranking";
        /// <summary>Số dòng tối đa hiển thị (Figma: 30).</summary>
        [Min(1)] public int rowCount = 30;
        /// <summary>Avatar của người chơi ("You").</summary>
        public Sprite playerAvatar;
        /// <summary>Avatar cho người chơi thật khác (chưa có avatar riêng): chọn cố định theo PlayerId.</summary>
        public List<Sprite> avatars = new List<Sprite>();
    }
}
