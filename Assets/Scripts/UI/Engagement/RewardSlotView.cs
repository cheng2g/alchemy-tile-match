using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Một ô phần thưởng (icon + chữ số lượng) trong thẻ ngày hoặc dòng nhiệm vụ.</summary>
    public sealed class RewardSlotView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private Text amount;

        public void Bind(RewardItem reward, RewardIconSet icons)
        {
            gameObject.SetActive(reward != null);
            if (reward == null) return;
            if (icon != null)
            {
                Sprite sprite = icons != null ? icons.Get(reward) : null;
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            if (amount != null) amount.text = RewardIconSet.AmountText(reward);
        }
    }
}
