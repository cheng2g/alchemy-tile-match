using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Một dòng Ranking (Figma component "UI / Ranking / Row"): nền theo kiểu (vàng / bạc / đồng / thường / You),
    /// cúp cho top 3, số hạng, avatar viền vàng, tên, "Lv. N".
    /// </summary>
    public sealed class RankingRowView : MonoBehaviour
    {
        public enum Style { Gold, Silver, Bronze, Regular, You }

        /// <summary>Số hạng top 3 nằm trên cúp: chữ nâu #593317 cỡ 42, không viền (Figma).</summary>
        private static readonly Color TrophyRankColor = new Color(0x59 / 255f, 0x33 / 255f, 0x17 / 255f);
        private static readonly Color RankColor = new Color(1f, 0xfc / 255f, 0xeb / 255f);

        [SerializeField] private Image background;
        [SerializeField] private Image trophy;
        [SerializeField] private Text rankText;
        [SerializeField] private Image avatar;
        [SerializeField] private Text nameText;
        [SerializeField] private Text levelText;
        [SerializeField] private int trophyRankFontSize = 48;
        [SerializeField] private int rankFontSize = 63;

        public Text NameText => nameText;
        public Text RankText => rankText;
        public Text LevelText => levelText;

        /// <summary>Hiện một dòng. backgrounds/trophies: sprite theo Style (5) và cúp vàng/bạc/đồng (3).</summary>
        public void Bind(RankingEntry entry, Sprite[] backgrounds, Sprite[] trophies, bool pinned = false)
        {
            if (entry == null)
            {
                gameObject.SetActive(false);
                return;
            }
            gameObject.SetActive(true);
            Style style = pinned || entry.IsPlayer ? Style.You
                : entry.Rank == 1 ? Style.Gold : entry.Rank == 2 ? Style.Silver : entry.Rank == 3 ? Style.Bronze : Style.Regular;
            if (background != null && backgrounds != null && (int)style < backgrounds.Length) background.sprite = backgrounds[(int)style];

            bool top3 = entry.Rank >= 1 && entry.Rank <= 3;
            if (trophy != null)
            {
                trophy.gameObject.SetActive(top3 && trophies != null && trophies.Length >= 3);
                if (trophy.gameObject.activeSelf)
                {
                    trophy.sprite = trophies[entry.Rank - 1];
                    trophy.enabled = trophy.sprite != null;
                }
            }
            if (rankText != null)
            {
                rankText.text = entry.Rank.ToString();
                rankText.color = top3 ? TrophyRankColor : RankColor;
                rankText.fontSize = top3 ? trophyRankFontSize : rankFontSize;
                Outline outline = rankText.GetComponent<Outline>();
                if (outline != null) outline.enabled = !top3;
            }
            if (avatar != null)
            {
                avatar.sprite = entry.Avatar;
                avatar.enabled = entry.Avatar != null;
            }
            if (nameText != null) nameText.text = entry.Name;
            if (levelText != null) levelText.text = "Lv. " + entry.Level;
        }
    }
}
