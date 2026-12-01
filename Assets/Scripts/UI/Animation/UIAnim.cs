using System;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Lối gọi chung animation popup (docs/ANIMATION_SPEC.md mục 1.3) cho TẤT CẢ popup.
    /// root = GameObject gốc của popup (Image nền tối + con "Panel"). Thiếu PopupAnimator thì tự gắn
    /// (tự tìm nền tối và Panel), nên popup tạo lúc chạy hoặc scene cũ chưa dựng lại vẫn có animation.
    /// </summary>
    public static class UIAnim
    {
        /// <summary>Mở popup có animation (đang đóng dở thì mở lại).</summary>
        public static void ShowPopup(GameObject root)
        {
            if (root == null) return;
            Animator(root).Show();
        }

        /// <summary>
        /// Mở popup; nếu popup đang mở sẵn (thay nội dung = chuyển sang popup khác) thì crossfade:
        /// nền tối giữ nguyên, nội dung mới hiện dần (P3).
        /// </summary>
        public static void ShowOrSwapPopup(GameObject root)
        {
            if (root == null) return;
            Animator(root).Swap();
        }

        /// <summary>Đóng popup có animation; onHidden chạy sau khi popup đã tắt hẳn.</summary>
        public static void HidePopup(GameObject root, Action onHidden = null)
        {
            if (root == null)
            {
                onHidden?.Invoke();
                return;
            }
            Animator(root).Hide(onHidden);
        }

        /// <summary>Popup đang mở (đang chạy animation đóng thì coi như đã đóng).</summary>
        public static bool IsOpen(GameObject root)
        {
            if (root == null || !root.activeSelf) return false;
            PopupAnimator animator = root.GetComponent<PopupAnimator>();
            return animator == null || !animator.IsHiding;
        }

        private static PopupAnimator Animator(GameObject root)
        {
            PopupAnimator animator = root.GetComponent<PopupAnimator>();
            return animator != null ? animator : root.AddComponent<PopupAnimator>();
        }
    }
}
