using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn Daily Tasks (Figma "Daily Tasks / Editable UI"): đồng hồ còn lại của tuần, thanh mốc Hoa với 5 phần thưởng,
    /// 4 nhiệm vụ của ngày đang xem, 7 tab ngày. Nhấn nhiệm vụ đã xong hoặc mốc đủ Hoa để nhận thưởng; ngày chưa tới bị khóa.
    /// Tiến độ cập nhật từ sự kiện gameplay (GameplayController gọi DailyTaskService.Report). Luật nằm trong DailyTaskService.
    /// </summary>
    public sealed class DailyTasksPopup : MonoBehaviour
    {
        /// <summary>Mốc trên thanh Hoa cách đều nhau (Figma): vạch đầu ở x 272, mỗi vạch cách 128; thanh bắt đầu ở x 161 (px Figma).</summary>
        private const float BarStartX = 161f, FirstTickX = 272f, TickStep = 128f;

        [SerializeField] private GameObject root;
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text timerText;
        [SerializeField] private Text flowerCountText;
        [SerializeField] private RectTransform milestoneFill;
        [SerializeField] private Text[] milestoneThresholds;
        [Tooltip("Icon + chữ số lượng phía trên mỗi vạch mốc.")]
        [SerializeField] private RewardSlotView[] milestoneRewards;
        [SerializeField] private Button[] milestoneButtons;
        [SerializeField] private GameObject[] milestoneClaimedMarks;
        [Tooltip("Vầng sáng vàng sau icon mốc đã đủ Hoa nhưng chưa nhận.")]
        [SerializeField] private GameObject[] milestoneGlows;
        [SerializeField] private QuestRowView[] rows;
        [SerializeField] private DayTabView[] tabs;
        [Tooltip("Nút debug \"Qua ngày kế tiếp\": chỉ hiện trong Editor hoặc development build (test 7 ngày).")]
        [SerializeField] private Button debugNextDayButton;

        private RewardIconSet icons;
        private int viewDay = 1;
        private int shownCurrentDay;
        private float nextTimerUpdate;

        public bool IsOpen => UIAnim.IsOpen(root);

        /// <summary>Ngày đang xem (1–7), dùng cho test.</summary>
        public int ViewDay => viewDay;

        private void Awake()
        {
            openButton?.onClick.AddListener(Show);
            closeButton?.onClick.AddListener(Hide);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i].Button?.onClick.AddListener(() => ClaimTask(index));
            }
            for (int i = 0; i < milestoneButtons.Length; i++)
            {
                int index = i;
                milestoneButtons[i]?.onClick.AddListener(() => ClaimMilestone(index));
            }
            for (int i = 0; i < tabs.Length; i++)
            {
                int day = i + 1;
                tabs[i].Button?.onClick.AddListener(() => SelectDay(day));
            }
            if (debugNextDayButton != null)
            {
                // Chỉ cho test: bản phát hành (không phải development build) ẩn hẳn nút này.
                bool debugAllowed = Application.isEditor || Debug.isDebugBuild;
                debugNextDayButton.gameObject.SetActive(debugAllowed);
                if (debugAllowed) debugNextDayButton.onClick.AddListener(DebugNextDay);
            }
            if (root != null) root.SetActive(false);
        }

        /// <summary>Nút debug: sang ngày kế tiếp của sự kiện rồi xem ngày đó.</summary>
        public void DebugNextDay()
        {
            DailyTaskService service = GameServices.DailyTasks;
            if (service == null) return;
            service.DebugAdvanceDay();
            viewDay = service.CurrentDay;
            Refresh();
        }

        private void OnDestroy()
        {
            openButton?.onClick.RemoveListener(Show);
            closeButton?.onClick.RemoveListener(Hide);
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < nextTimerUpdate) return;
            nextTimerUpdate = Time.unscaledTime + 1f;
            DailyTaskService service = GameServices.DailyTasks;
            if (service == null) return;
            if (service.CurrentDay != shownCurrentDay) { viewDay = service.CurrentDay; Refresh(); } // qua ngày/tuần mới khi đang mở
            if (timerText != null) timerText.text = FormatTimeLeft(service.TimeLeftInWeek);
        }

        /// <summary>Mở màn ở ngày hôm nay.</summary>
        public void Show()
        {
            if (root == null || GameServices.DailyTasks == null) return;
            GameServices.DailyTasks.StartIfNeeded(); // lần đầu mở popup = ngày bắt đầu sự kiện 7 ngày
            viewDay = GameServices.DailyTasks.CurrentDay;
            Refresh();
            root.transform.SetAsLastSibling();
            UIAnim.ShowPopup(root);
        }

        public void Hide() => UIAnim.HidePopup(root);

        /// <summary>Đổi sang xem nhiệm vụ của một ngày (ngày chưa tới thì bị khóa, không đổi).</summary>
        public void SelectDay(int day)
        {
            DailyTaskService service = GameServices.DailyTasks;
            if (service == null || day < 1 || day > DailyTaskService.DaysPerWeek) return;
            if (service.GetDayState(day) == TaskDayState.Locked) return;
            viewDay = day;
            Refresh();
        }

        /// <summary>"2d 14h": số ngày và giờ còn lại của tuần.</summary>
        public static string FormatTimeLeft(TimeSpan left) => $"{(int)left.TotalDays} ngày {left.Hours} giờ";

        /// <summary>Vẽ lại toàn bộ màn theo dữ liệu hiện tại.</summary>
        public void Refresh()
        {
            DailyTaskService service = GameServices.DailyTasks;
            if (service == null) return;
            if (icons == null) icons = RewardIconSet.Load();
            shownCurrentDay = service.CurrentDay;
            if (viewDay < 1 || viewDay > shownCurrentDay) viewDay = shownCurrentDay;
            nextTimerUpdate = 0f;
            if (timerText != null) timerText.text = FormatTimeLeft(service.TimeLeftInWeek);

            int flowers = service.Flowers;
            if (flowerCountText != null) flowerCountText.text = flowers.ToString();
            RefreshMilestones(service, flowers);

            List<DailyTaskView> tasks = service.GetTasks(viewDay);
            for (int i = 0; i < rows.Length; i++)
            {
                if (i < tasks.Count) rows[i].Bind(tasks[i], icons);
                else rows[i].Hide();
            }
            // Nhiệm vụ của ngày đã qua vẫn nhận thưởng được; ngày hôm nay và ngày đã qua đều dùng chung luật CanClaim.
            for (int i = 0; i < tabs.Length; i++)
                tabs[i].Bind(i + 1, service.GetDayState(i + 1), i + 1 == viewDay);
        }

        private void RefreshMilestones(DailyTaskService service, int flowers)
        {
            IReadOnlyList<FlowerMilestone> milestones = service.Milestones;
            for (int i = 0; i < milestoneRewards.Length; i++)
            {
                bool exists = i < milestones.Count;
                milestoneRewards[i].gameObject.SetActive(exists);
                if (milestoneThresholds[i] != null) milestoneThresholds[i].gameObject.SetActive(exists);
                if (!exists)
                {
                    if (milestoneGlows[i] != null) milestoneGlows[i].SetActive(false);
                    if (milestoneClaimedMarks[i] != null) milestoneClaimedMarks[i].SetActive(false);
                    if (milestoneButtons[i] != null) milestoneButtons[i].interactable = false;
                    continue;
                }
                milestoneRewards[i].Bind(service.GetMilestoneReward(i), icons); // Booster chưa mở khóa hiện dạng Gold
                milestoneThresholds[i].text = milestones[i].flowers.ToString();
                bool claimed = service.IsMilestoneClaimed(i);
                bool claimable = service.IsMilestoneReached(i) && !claimed;
                if (milestoneClaimedMarks[i] != null) milestoneClaimedMarks[i].SetActive(claimed);
                if (milestoneGlows[i] != null) milestoneGlows[i].SetActive(claimable);
                if (milestoneButtons[i] != null) milestoneButtons[i].interactable = claimable;
            }

            if (milestoneFill != null)
            {
                float width = MilestoneFillWidth(flowers, milestones);
                milestoneFill.gameObject.SetActive(width > 0f);
                milestoneFill.sizeDelta = new Vector2(width * NavigationBarView.FigmaScale, milestoneFill.sizeDelta.y);
            }
        }

        /// <summary>
        /// Chiều rộng phần tô xanh (px Figma) theo số Hoa. Các mốc nằm cách đều trên thanh (không tỉ lệ theo giá trị):
        /// 0 → mốc 1 chiếm đoạn từ đầu thanh tới vạch đầu, mỗi mốc kế tiếp chiếm một đoạn 128 px.
        /// </summary>
        public static float MilestoneFillWidth(int flowers, IReadOnlyList<FlowerMilestone> milestones)
        {
            if (milestones == null || milestones.Count == 0 || flowers <= 0) return 0f;
            float previousFlowers = 0f, previousX = BarStartX;
            for (int i = 0; i < milestones.Count; i++)
            {
                float tickX = FirstTickX + TickStep * i;
                if (flowers <= milestones[i].flowers)
                {
                    float span = Mathf.Max(1f, milestones[i].flowers - previousFlowers);
                    return Mathf.Lerp(previousX, tickX, (flowers - previousFlowers) / span) - BarStartX;
                }
                previousFlowers = milestones[i].flowers;
                previousX = tickX;
            }
            return previousX - BarStartX;
        }

        private void ClaimTask(int index)
        {
            DailyTaskService service = GameServices.DailyTasks;
            if (service == null) return;
            List<DailyTaskView> tasks = service.GetTasks(viewDay);
            if (index >= tasks.Count || !tasks[index].CanClaim) return;
            if (service.TryClaimTask(viewDay, tasks[index].Definition.id, out IReadOnlyList<RewardItem> rewards))
            {
                Sfx.Play(PlaysGold(rewards) ? SoundId.GoldReceive : SoundId.PotionComplete);
                Refresh();
            }
        }

        private void ClaimMilestone(int index)
        {
            DailyTaskService service = GameServices.DailyTasks;
            if (service == null) return;
            if (service.TryClaimMilestone(index, out RewardItem reward))
            {
                Sfx.Play(reward.kind == RewardKind.Gold ? SoundId.GoldReceive : SoundId.PotionComplete);
                Refresh();
            }
        }

        private static bool PlaysGold(IReadOnlyList<RewardItem> rewards)
        {
            foreach (RewardItem reward in rewards)
                if (reward.kind == RewardKind.Gold) return true;
            return false;
        }
    }
}
