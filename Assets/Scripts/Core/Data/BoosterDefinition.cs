using System;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Mã của 5 Booster (docs/BOOSTER_SYSTEM.md). Dùng thay cho chuỗi viết tay trong code gameplay.</summary>
    public static class BoosterIds
    {
        public const string Undo = "undo";
        public const string Shuffle = "shuffle";
        public const string Reserve = "reserve";
        public const string MagicMatch = "magic_match";
        public const string ExtraSlot = "extra_slot";
    }

    /// <summary>Một dòng trong bảng Booster (docs/BOOSTER_SYSTEM.md, mục 1).</summary>
    [Serializable]
    public sealed class BoosterDefinition
    {
        public string id;
        public string displayName;
        [Tooltip("Mô tả ngắn hiện trong popup mở khóa và Store.")]
        [TextArea] public string description;
        [Tooltip("Dòng mô tả trên màn \"Booster Unlocked!\" (theo Figma, màn 09–13).")]
        [TextArea] public string unlockText;
        [Min(1)] public int unlockLevel = 1;
        [Tooltip("Giá một lần mua, tính bằng Gold.")]
        [Min(0)] public int price;
        [Tooltip("Số lượt nhận được mỗi lần mua.")]
        [Min(1)] public int amountPerPurchase = 3;
        public Sprite icon;
    }
}
