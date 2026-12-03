using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Một dòng nhiệm vụ: tên, thanh tiến độ, thưởng Hoa + vật phẩm. Nhấn dòng đã xong để nhận thưởng.</summary>
    public sealed class QuestRowView : MonoBehaviour
    {
        private static readonly Color NormalBorder = new Color(0.788f, 0.545f, 0.318f);  // #c98b51
        private static readonly Color NormalFill = new Color(1f, 0.941f, 0.835f);         // #fff0d5
        private static readonly Color DoneBorder = new Color(0.569f, 0.769f, 0.314f);     // #91c450
        private static readonly Color DoneFill = new Color(0.91f, 0.973f, 0.722f);        // #e8f8b8

        [SerializeField] private Image border;
        [SerializeField] private Image background;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private Image taskIcon;
        [SerializeField] private Text title;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Text progressText;
        [SerializeField] private RewardSlotView flowerSlot;
        [SerializeField] private RewardSlotView itemSlot;
        [SerializeField] private GameObject checkBadge;
        [SerializeField] private Button button;

        /// <summary>Chiều rộng tối đa của phần tô xanh (đơn vị Canvas).</summary>
        [SerializeField] private float fillMaxWidth;

        public Button Button => button;

        public void Bind(DailyTaskView task, RewardIconSet icons)
        {
            gameObject.SetActive(true);
            DailyTaskDefinition definition = task.Definition;
            if (taskIcon != null)
            {
                Sprite sprite = icons != null ? icons.GetTaskIcon(definition.type) : null;
                taskIcon.sprite = sprite;
                taskIcon.enabled = sprite != null;
            }
            if (title != null) title.text = TitleOf(definition);
            if (progressText != null) progressText.text = $"{task.Progress}/{task.Target}";
            if (fill != null)
            {
                float ratio = task.Target > 0 ? Mathf.Clamp01(task.Progress / (float)task.Target) : 0f;
                fill.gameObject.SetActive(ratio > 0f);
                fill.sizeDelta = new Vector2(fillMaxWidth * ratio, fill.sizeDelta.y);
            }

            // Thưởng: Điểm (Hoa) trước, vật phẩm còn lại sau (Figma: "x20 + Booster"). Dùng thưởng thực nhận
            // (Booster chưa mở khóa đã quy ra Gold) để người chơi thấy đúng thứ sẽ nhận.
            RewardItem flower = null, item = null;
            foreach (RewardItem reward in task.Rewards ?? definition.rewards)
            {
                if (reward.kind == RewardKind.Flower && flower == null) flower = reward;
                else if (item == null) item = reward;
            }
            flowerSlot?.Bind(flower, icons);
            itemSlot?.Bind(item, icons);

            bool done = task.Completed;
            if (border != null) border.color = done ? DoneBorder : NormalBorder;
            if (background != null) background.color = done ? DoneFill : NormalFill;
            if (content != null) content.alpha = task.Claimed ? 0.5f : 1f;
            if (checkBadge != null) checkBadge.SetActive(task.Claimed);
            if (button != null) button.interactable = task.CanClaim;
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Tên nhiệm vụ theo loại và mục tiêu (Figma: "MATCH 30 TILES"...).</summary>
        public static string TitleOf(DailyTaskDefinition definition)
        {
            int target = definition.target;
            switch (definition.type)
            {
                case DailyTaskType.MatchTiles: return $"GHÉP {target} TILE";
                case DailyTaskType.CompleteLevels: return $"HOÀN THÀNH {target} LEVEL";
                case DailyTaskType.UseBooster: return $"DÙNG {target} BOOSTER";
                case DailyTaskType.PlayLevel: return $"CHƠI {target} LEVEL";
                case DailyTaskType.CraftPotion: return $"CHẾ {target} POTION";
                case DailyTaskType.SellPotion: return $"BÁN {target} POTION";
                default: return definition.id.ToUpperInvariant();
            }
        }
    }
}
