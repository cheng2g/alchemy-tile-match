using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Bộ icon phần thưởng dùng chung cho Login Reward và Daily Tasks (khung vàng nền xanh theo Figma): đồng xu, đóa Hoa,
    /// 5 Booster, và icon từng loại nhiệm vụ. Asset Assets/Resources/RewardIconSet.asset do builder tạo.
    /// </summary>
    public sealed class RewardIconSet : ScriptableObject
    {
        public const string ResourcePath = "RewardIconSet";

        [Serializable]
        public sealed class BoosterIcon
        {
            public string boosterId;
            public Sprite sprite;
        }

        [SerializeField] private Sprite gold;
        [SerializeField] private Sprite flower;
        [SerializeField] private List<BoosterIcon> boosters = new List<BoosterIcon>();
        [Tooltip("Icon từng loại nhiệm vụ, theo thứ tự enum DailyTaskType.")]
        [SerializeField] private Sprite[] taskIcons = new Sprite[0];

        private static RewardIconSet cached;

        /// <summary>Nạp bộ icon từ Resources (null nếu chưa dựng asset).</summary>
        public static RewardIconSet Load()
        {
            if (cached == null) cached = Resources.Load<RewardIconSet>(ResourcePath);
            return cached;
        }

        /// <summary>Icon của một phần thưởng (null nếu thiếu).</summary>
        public Sprite Get(RewardItem reward)
        {
            if (reward == null) return null;
            switch (reward.kind)
            {
                case RewardKind.Gold: return gold;
                case RewardKind.Flower: return flower;
                default:
                    foreach (BoosterIcon icon in boosters)
                        if (icon.boosterId == reward.boosterId) return icon.sprite;
                    return null;
            }
        }

        /// <summary>Icon của loại nhiệm vụ.</summary>
        public Sprite GetTaskIcon(DailyTaskType type)
        {
            int index = (int)type;
            return index >= 0 && index < taskIcons.Length ? taskIcons[index] : null;
        }

        /// <summary>Chữ số lượng dạng "x100".</summary>
        public static string AmountText(RewardItem reward) => reward == null ? string.Empty : "x" + reward.amount;

        /// <summary>Chỉ dùng cho Editor script.</summary>
        public void EditorSet(Sprite goldIcon, Sprite flowerIcon, List<BoosterIcon> boosterIcons, Sprite[] taskIconList)
        {
            gold = goldIcon;
            flower = flowerIcon;
            boosters = boosterIcons ?? new List<BoosterIcon>();
            taskIcons = taskIconList ?? new Sprite[0];
        }
    }
}
