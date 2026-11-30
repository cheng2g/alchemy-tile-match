using System;

namespace AlchemyTileMatch
{
    /// <summary>Popup dùng chung cho Life: hết Life (Figma "13 / Out of lives") và hồi đầy bằng Gold.</summary>
    public static class LifePopups
    {
        /// <summary>
        /// Popup hết Life: nút Refill (trả Gold hồi đầy) và nút đóng.
        /// onRefilled gọi khi hồi thành công; onClose gọi khi người chơi đóng mà không hồi.
        /// </summary>
        public static void ShowOutOfLives(MessagePopup popup, LifeService lives, Action onRefilled, Action onClose)
        {
            if (popup == null || lives == null) return;
            string countdown = LifeService.FormatCountdown(lives.SecondsUntilNextLife);
            popup.Show("Hết Life",
                $"Bạn đã hết Life.\nLife tiếp theo sau {countdown}, hoặc hồi đầy {lives.MaxLives} Life bằng {lives.RefillCost} Gold.",
                ($"Hồi đầy ({lives.RefillCost} Gold)", () => TryRefill(popup, lives, onRefilled, onClose)),
                ("Đóng", () => { popup.Hide(); onClose?.Invoke(); }));
        }

        /// <summary>Popup xác nhận hồi đầy Life khi Life chưa hết (nút "+" ở MainMenu, mục Lives ở Store).</summary>
        public static void ShowRefillOffer(MessagePopup popup, LifeService lives, Action onRefilled)
        {
            if (popup == null || lives == null) return;
            if (lives.IsFull)
            {
                popup.Show("Life đã đầy", $"Bạn đang có {lives.MaxLives}/{lives.MaxLives} Life.", ("Đã hiểu", popup.Hide));
                return;
            }
            popup.Show("Hồi đầy Life", $"Đang có {lives.Lives}/{lives.MaxLives} Life.\nHồi đầy bằng {lives.RefillCost} Gold?",
                ($"Hồi đầy ({lives.RefillCost} Gold)", () => TryRefill(popup, lives, onRefilled, null)),
                ("Hủy", popup.Hide));
        }

        private static void TryRefill(MessagePopup popup, LifeService lives, Action onRefilled, Action onClose)
        {
            switch (lives.TryRefill())
            {
                case LifeRefillResult.Refilled:
                    popup.Show("Đã hồi Life", $"Life đã đầy {lives.MaxLives}/{lives.MaxLives}!",
                        ("Tiếp tục", () => { popup.Hide(); onRefilled?.Invoke(); }));
                    break;
                case LifeRefillResult.AlreadyFull:
                    popup.Hide();
                    onRefilled?.Invoke();
                    break;
                case LifeRefillResult.NotEnoughGold:
                    popup.Show("Không đủ Gold", $"Cần {lives.RefillCost} Gold để hồi Life.\nBán Potion ở Inventory để có thêm Gold.",
                        ("Đã hiểu", () => { popup.Hide(); onClose?.Invoke(); }));
                    break;
            }
        }
    }
}
