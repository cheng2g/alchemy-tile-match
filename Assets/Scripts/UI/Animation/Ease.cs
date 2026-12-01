using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Các hàm "đường cong chuyển động" (easing) dùng cho animation UI (docs/ANIMATION_SPEC.md mục 2).
    /// Đầu vào t là tiến độ thời gian 0 → 1 (0 = bắt đầu, 1 = kết thúc). Đầu ra là tiến độ quãng đường:
    /// 0 = đứng ở điểm đầu, 1 = tới điểm cuối. Hàm khác nhau cho cảm giác nhanh/chậm khác nhau dù cùng thời gian.
    /// </summary>
    public static class Ease
    {
        /// <summary>
        /// Ease-out bậc 3: đi rất nhanh lúc đầu rồi chậm dần khi gần tới đích (như vật bị đẩy rồi dừng lại).
        /// Công thức 1 − (1 − t)³: (1 − t)³ giảm nhanh về 0 nên kết quả tiến nhanh về 1 ngay từ đầu.
        /// Dùng cho trục X khi Tile bay vào Tray, bảng popup phóng to.
        /// </summary>
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inverse = 1f - t;
            return 1f - inverse * inverse * inverse;
        }

        /// <summary>
        /// Ease-in bậc 3: bắt đầu chậm rồi nhanh dần (như vật rơi tự do).
        /// Công thức t³: t nhỏ thì t³ rất nhỏ (gần như đứng yên), t gần 1 thì tăng vọt.
        /// Dùng cho trục Y khi Tile bay vào Tray, tia lửa rơi và mờ dần.
        /// </summary>
        public static float InCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        /// <summary>
        /// Ease-in-out bậc 3: chậm lúc đầu, nhanh ở giữa, chậm lúc cuối (chuyển động mềm cả hai đầu).
        /// Nửa đầu dùng 4t³ (ease-in), nửa sau dùng 1 − (−2t + 2)³ / 2 (ease-out), hai nửa nối liền ở t = 0.5.
        /// Dùng cho pha "lắng" của popup và nút (1.05 → 1.00).
        /// </summary>
        public static float InOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.5f) return 4f * t * t * t;
            float f = -2f * t + 2f;
            return 1f - f * f * f * 0.5f;
        }

        /// <summary>
        /// Ease-out có vượt đích (back): lao quá đích một chút rồi lùi về đúng đích.
        /// Công thức 1 + (c + 1)(t − 1)³ + c(t − 1)², c = 1.70158 cho mức vượt khoảng 10%.
        /// Có sẵn cho trường hợp cần nảy; style "Tiết chế" hiện KHÔNG dùng cho Tile.
        /// </summary>
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            t = Mathf.Clamp01(t);
            float x = t - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        /// <summary>
        /// Ease-out bậc 2: giống OutCubic nhưng hãm nhẹ hơn. Giữ cho các lần Tile dồn chỗ trong Tray,
        /// Undo, Reserve (cùng đường cong cũ của TileView.MoveTo trước khi có spec).
        /// </summary>
        public static float OutQuad(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }
    }
}
