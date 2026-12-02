using System;
using System.Collections.Generic;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Một nguyên liệu trong công thức: mã Herb và số lượng cần.</summary>
    [Serializable]
    public sealed class IngredientAmount
    {
        public string herbId;
        [Min(1)] public int amount = 1;
    }

    /// <summary>Một dòng trong bảng Potion (docs/HERB_AND_POTION.md, mục 4).</summary>
    [Serializable]
    public sealed class PotionDefinition
    {
        public string id;
        public string displayName;
        [Min(0)] public int sellPrice;
        [Min(1)] public int unlockLevel = 1;
        public List<IngredientAmount> ingredients = new List<IngredientAmount>();
        public Sprite icon;
        [Tooltip("Ảnh nguyên khung (gồm lề trong suốt, lọ nằm giữa như Figma) cho màn nhận Potion. Trống thì dùng icon.")]
        public Sprite fullIcon;
    }
}
