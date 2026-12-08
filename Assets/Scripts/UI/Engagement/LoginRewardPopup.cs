using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn Login Reward (Figma "Login Reward / Layered UI"): lịch 7 ngày, nút NHẬN chỉ bật cho ngày hôm nay.
    /// Nhận quà: trao thưởng, lưu ngày đã nhận, cập nhật lịch (ghi chú "UNITY NOTE — Login Reward"). Luật nằm trong LoginRewardService.
    /// </summary>
    public sealed class LoginRewardPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button claimButton;
        [SerializeField] private Text claimLabel;
        [SerializeField] private LoginDayCardView[] days;

        private RewardIconSet icons;

        public bool IsOpen => UIAnim.IsOpen(root);

        private void Awake()
        {
            openButton?.onClick.AddListener(Show);
            closeButton?.onClick.AddListener(Hide);
            claimButton?.onClick.AddListener(Claim);
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy()
        {
            openButton?.onClick.RemoveListener(Show);
            closeButton?.onClick.RemoveListener(Hide);
            claimButton?.onClick.RemoveListener(Claim);
        }

        /// <summary>Mở màn và vẽ lịch theo trạng thái hiện tại.</summary>
        public void Show()
        {
            if (root == null) return;
            Refresh();
            root.transform.SetAsLastSibling();
            UIAnim.ShowPopup(root);
        }

        public void Hide() => UIAnim.HidePopup(root);

        /// <summary>Vẽ lại 7 thẻ ngày và nút NHẬN.</summary>
        public void Refresh()
        {
            LoginRewardService service = GameServices.LoginReward;
            if (service == null) return;
            if (icons == null) icons = RewardIconSet.Load();
            for (int i = 0; i < days.Length; i++)
                days[i].Bind(service.GetRewards(i + 1), service.GetState(i + 1), icons);
            if (claimButton != null) claimButton.interactable = service.CanClaim;
            if (claimLabel != null) claimLabel.text = service.CanClaim ? "NHẬN" : "ĐÃ NHẬN";
        }

        private void Claim()
        {
            LoginRewardService service = GameServices.LoginReward;
            if (service == null || !service.TryClaim(out System.Collections.Generic.IReadOnlyList<RewardItem> rewards)) return;
            bool hasGold = false;
            foreach (RewardItem reward in rewards) hasGold |= reward.kind == RewardKind.Gold;
            Sfx.Play(hasGold ? SoundId.GoldReceive : SoundId.PotionComplete);
            Refresh();
        }
    }
}
