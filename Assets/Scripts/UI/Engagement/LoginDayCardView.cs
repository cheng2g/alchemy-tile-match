using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Một thẻ ngày của màn Login Reward (Figma "Login Reward / Day 2 — Day 1 claimed"): Locked = thẻ xanh mặc định,
    /// Today = tiêu đề và nền vàng + vầng sáng, Claimed = thẻ mờ + dấu tích xanh.
    /// </summary>
    public sealed class LoginDayCardView : MonoBehaviour
    {
        private static readonly Color LockedEnamel = new Color(0.075f, 0.678f, 0.62f);   // #13ad9e
        private static readonly Color LockedHeader = new Color(0.031f, 0.482f, 0.467f);  // #087b77
        private static readonly Color TodayEnamel = new Color(0.969f, 0.725f, 0.165f);   // #f7b92a
        private static readonly Color TodayHeader = new Color(0.898f, 0.596f, 0.133f);   // #e59822

        [SerializeField] private Image enamel;
        [SerializeField] private Image header;
        [SerializeField] private Image glow;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private GameObject checkBadge;
        [SerializeField] private RewardSlotView[] slots;

        public void Bind(System.Collections.Generic.IReadOnlyList<RewardItem> rewards, LoginDayState state, RewardIconSet icons)
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].Bind(i < rewards.Count ? rewards[i] : null, icons);

            bool today = state == LoginDayState.Today;
            if (enamel != null) enamel.color = today ? TodayEnamel : LockedEnamel;
            if (header != null) header.color = today ? TodayHeader : LockedHeader;
            if (glow != null) glow.gameObject.SetActive(today);
            if (content != null) content.alpha = state == LoginDayState.Claimed ? 0.5f : 1f;
            if (checkBadge != null) checkBadge.SetActive(state == LoginDayState.Claimed);
        }
    }
}
