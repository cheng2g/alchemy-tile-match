using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Một dòng trong tab Recipes (theo Figma "Workshop / Recipes"): tối đa 3 nguyên liệu kèm "có/cần"
    /// (đỏ khi thiếu) → Potion. Không hiện giá bán (người dùng 03/12/2026). ShowLocked ("?") giữ cho thiết kế tự mở công thức
    /// trong GDD; bản hiện tại không dùng (WorkshopController hiện đủ mọi công thức).
    /// </summary>
    public sealed class RecipeRowView : MonoBehaviour
    {
        private static readonly Color EnoughColor = new Color(0.2f, 0.55f, 0.25f);
        private static readonly Color MissingColor = new Color(0.8f, 0.15f, 0.15f);

        [SerializeField] private Image[] ingredientIcons = new Image[3];
        [SerializeField] private Text[] ingredientTexts = new Text[3];
        [SerializeField] private Image potionIcon;
        [SerializeField] private Text potionText;
        [Tooltip("Dấu + giữa nguyên liệu 1–2 và 2–3; ẩn khi công thức không có nguyên liệu phía sau.")]
        [SerializeField] private Text[] plusSigns = new Text[2];

        /// <summary>Hiện công thức đã mở.</summary>
        public void ShowUnlocked(PotionDefinition potion, GameDatabase database, PlayerProgress progress)
        {
            for (int i = 0; i < ingredientIcons.Length; i++)
            {
                bool used = potion.ingredients != null && i < potion.ingredients.Count;
                IngredientAmount ingredient = used ? potion.ingredients[i] : null;
                HerbDefinition herb = used ? database.GetHerb(ingredient.herbId) : null;
                SetIcon(ingredientIcons[i], herb?.icon, used);
                if (i < ingredientTexts.Length && ingredientTexts[i] != null)
                {
                    Text text = ingredientTexts[i];
                    text.enabled = used;
                    if (!used) continue;
                    int owned = progress.GetCount(ItemKind.Herb, ingredient.herbId);
                    string name = herb?.icon == null ? (herb?.displayName ?? ingredient.herbId) + "\n" : string.Empty;
                    text.text = $"{name}{owned}/{ingredient.amount}";
                    text.color = owned >= ingredient.amount ? EnoughColor : MissingColor;
                }
            }
            int count = potion.ingredients?.Count ?? 0;
            for (int i = 0; i < plusSigns.Length; i++)
                if (plusSigns[i] != null) plusSigns[i].enabled = i + 1 < count;
            SetIcon(potionIcon, potion.icon, true);
            if (potionText != null) potionText.text = potion.displayName;
        }

        /// <summary>Hiện công thức chưa mở: "?" và Level cần thắng.</summary>
        public void ShowLocked(PotionDefinition potion)
        {
            for (int i = 0; i < ingredientIcons.Length; i++)
            {
                SetIcon(ingredientIcons[i], null, false);
                if (i < ingredientTexts.Length && ingredientTexts[i] != null)
                {
                    ingredientTexts[i].enabled = true;
                    ingredientTexts[i].text = "?";
                    ingredientTexts[i].color = Color.gray;
                }
            }
            foreach (Text plus in plusSigns)
                if (plus != null) plus.enabled = true;
            SetIcon(potionIcon, null, false);
            if (potionText != null) potionText.text = $"Chưa khám phá\n(thắng Level {potion.unlockLevel})";
        }

        private static void SetIcon(Image image, Sprite sprite, bool visible)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = visible && sprite != null;
            image.preserveAspect = true;
        }
    }
}
