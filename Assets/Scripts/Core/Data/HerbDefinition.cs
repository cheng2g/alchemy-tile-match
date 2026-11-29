using System;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Một dòng trong bảng Herb (docs/HERB_AND_POTION.md, mục 2).</summary>
    [Serializable]
    public sealed class HerbDefinition
    {
        [Tooltip("Mã duy nhất, ví dụ moon_mint. Logic chỉ so sánh Herb bằng mã này.")]
        public string id;
        public string displayName;
        [Min(1)] public int unlockLevel = 1;
        public Sprite icon;
    }
}
