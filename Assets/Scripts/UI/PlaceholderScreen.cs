using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn hình tạm cho các scene chưa có UI thật (Giai đoạn 1).
    /// Hiển thị Level hiện tại và Gold để kiểm tra Save và dịch vụ chạy đúng ở mọi scene.
    /// Sẽ được thay bằng UI theo Figma ở các giai đoạn sau.
    /// </summary>
    public sealed class PlaceholderScreen : MonoBehaviour
    {
        [SerializeField] private Text statusText;

        private PlayerProgress subscribedProgress;

        /// <summary>Gán ô chữ trạng thái (Editor script dùng khi dựng scene).</summary>
        public void SetStatusText(Text text) => statusText = text;

        /// <summary>Đăng ký nhận thay đổi tiến trình và hiển thị lần đầu.</summary>
        private void OnEnable()
        {
            GameServices.EnsureInitialized();
            subscribedProgress = GameServices.Progress;
            if (subscribedProgress != null) subscribedProgress.Changed += Refresh;
            Refresh();
        }

        /// <summary>Hủy đăng ký để không bị gọi sau khi scene đóng.</summary>
        private void OnDisable()
        {
            if (subscribedProgress != null) subscribedProgress.Changed -= Refresh;
            subscribedProgress = null;
        }

        /// <summary>Cập nhật dòng trạng thái.</summary>
        private void Refresh()
        {
            if (statusText == null) return;
            PlayerProgress progress = GameServices.Progress;
            if (progress == null)
            {
                statusText.text = "Chưa có dữ liệu người chơi.";
                return;
            }

            string level = progress.IsFinished
                ? $"Đã qua hết {progress.FinalLevel} level"
                : $"Level hiện tại: {progress.CurrentLevel}/{progress.FinalLevel}";
            statusText.text = $"{level}\nGold: {progress.Gold}";
        }
    }
}
