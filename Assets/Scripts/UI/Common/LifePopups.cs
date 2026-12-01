using System;

namespace AlchemyTileMatch
{
    /// <summary>Popup dùng chung cho Life theo Figma: "13 / Out of lives", hồi đầy bằng Gold, "Lives refilled".</summary>
    public static class LifePopups
    {
        private static UnityEngine.Sprite HeartIcon => FindIcon("ICO_Heart");

        /// <summary>
        /// Popup hết Life: trái tim, "0 / 5", đồng hồ Life tiếp theo, nút "Hồi đầy · 250" (xanh), nút "Chờ" (kem), nút X.
        /// onRefilled gọi khi hồi thành công; onClose gọi khi người chơi chờ hoặc đóng.
        /// </summary>
        public static void ShowOutOfLives(MessagePopup popup, LifeService lives, Action onRefilled, Action onClose)
        {
            if (popup == null || lives == null) return;
            Action close = () => { popup.Hide(); onClose?.Invoke(); };
            string countdown = LifeService.FormatCountdown(lives.SecondsUntilNextLife);
            popup.Present("Hết Life",
                $"{lives.Lives} / {lives.MaxLives}\nLife tiếp theo sau {countdown}\nHồi đầy {lives.MaxLives} Life",
                HeartIcon, null, null,
                new[]
                {
                    new MessagePopup.ButtonSpec($"Hồi đầy · {lives.RefillCost}", () => TryRefill(popup, lives, onRefilled, onClose)),
                    new MessagePopup.ButtonSpec("Chờ", close, MessagePopup.ButtonStyle.Cream)
                },
                close);
        }

        /// <summary>Popup hồi đầy Life khi chưa hết (nút + ở thanh trên, mục Lives ở Shop).</summary>
        public static void ShowRefillOffer(MessagePopup popup, LifeService lives, Action onRefilled)
        {
            if (popup == null || lives == null) return;
            if (lives.IsFull)
            {
                popup.Present("Life đã đầy", $"{lives.MaxLives} / {lives.MaxLives}", HeartIcon, null, null,
                    new[] { new MessagePopup.ButtonSpec("Đã hiểu", popup.Hide) }, popup.Hide);
                return;
            }
            popup.Present("Hồi đầy Life",
                $"{lives.Lives} / {lives.MaxLives}\nLife tiếp theo sau {LifeService.FormatCountdown(lives.SecondsUntilNextLife)}\nHồi đầy {lives.MaxLives} Life",
                HeartIcon, null, null,
                new[]
                {
                    new MessagePopup.ButtonSpec($"Hồi đầy · {lives.RefillCost}", () => TryRefill(popup, lives, onRefilled, null)),
                    new MessagePopup.ButtonSpec("Chờ", popup.Hide, MessagePopup.ButtonStyle.Cream)
                },
                popup.Hide);
        }

        private static void TryRefill(MessagePopup popup, LifeService lives, Action onRefilled, Action onClose)
        {
            switch (lives.TryRefill())
            {
                case LifeRefillResult.Refilled:
                    // Không phát tiếng nhận Gold: hồi Life là tiêu Gold (người dùng bỏ 01/12/2026).
                    // Figma "Home / Lives refilled".
                    popup.Present("Đã hồi Life", $"{lives.MaxLives} / {lives.MaxLives}\nLife đã được hồi đầy!", HeartIcon, null, null,
                        new[] { new MessagePopup.ButtonSpec("Tiếp tục", () => { popup.Hide(); onRefilled?.Invoke(); }) },
                        () => { popup.Hide(); onRefilled?.Invoke(); });
                    break;
                case LifeRefillResult.AlreadyFull:
                    popup.Hide();
                    onRefilled?.Invoke();
                    break;
                case LifeRefillResult.NotEnoughGold:
                    ShowNotEnoughGold(popup, lives.RefillCost, () => { popup.Hide(); onClose?.Invoke(); });
                    break;
            }
        }

        /// <summary>Popup "Không đủ Gold" (Figma "Popup / Not enough coins"): đồng xu, số Gold cần, nút đến Shop.</summary>
        public static void ShowNotEnoughGold(MessagePopup popup, int cost, Action onClose)
        {
            if (popup == null) return;
            Sfx.Play(SoundId.Invalid);
            int gold = GameServices.Progress?.Gold ?? 0;
            Action close = onClose ?? popup.Hide;
            bool inShop = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == SceneNames.Store;
            var buttons = inShop
                ? new[] { new MessagePopup.ButtonSpec("Đã hiểu", close) }
                : new[]
                {
                    new MessagePopup.ButtonSpec("Đến Shop", () => GameServices.Scenes?.Load(SceneNames.Store)),
                    new MessagePopup.ButtonSpec("Đã hiểu", close, MessagePopup.ButtonStyle.Cream)
                };
            popup.Present("Không đủ Gold", $"Cần {cost} Gold, bạn đang có {gold} Gold.\nBán Potion ở Inventory để có thêm Gold.",
                FindIcon("ICO_Coin"), null, null, buttons, close);
        }

        /// <summary>Icon dùng chung nạp từ GameDatabase.uiIcons (builder gán sẵn).</summary>
        public static UnityEngine.Sprite FindIcon(string name) => GameServices.Database != null ? GameServices.Database.GetUiIcon(name) : null;
    }
}
