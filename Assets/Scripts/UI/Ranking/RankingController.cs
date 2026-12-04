using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Màn Ranking (Figma "Ranking / Global leaderboard"): danh sách cuộn tối đa 30 dòng, dòng "You" ghim ở đáy.
    /// Chỉ người chơi thật (người dùng bỏ người chơi ảo 03/12/2026): hiện ngay dòng "You", gửi điểm, tải người chơi thật
    /// từ Firebase Firestore rồi vẽ lại. Không tải được thì chỉ có dòng "You" và một dòng chữ báo lỗi.
    /// </summary>
    public sealed class RankingController : MonoBehaviour
    {
        [SerializeField] private RankingRowView[] rows;
        [SerializeField] private RankingRowView pinnedRow;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private RectTransform content;
        [SerializeField] private Text statusText;
        /// <summary>Nền dòng theo RankingRowView.Style: Gold, Silver, Bronze, Regular, You.</summary>
        [SerializeField] private Sprite[] rowBackgrounds = new Sprite[5];
        /// <summary>Cúp vàng, bạc, đồng.</summary>
        [SerializeField] private Sprite[] trophies = new Sprite[3];
        /// <summary>Chiều cao một dòng + khoảng cách (đơn vị Canvas) để tính chiều cao nội dung cuộn.</summary>
        [SerializeField] private float rowStep = 137.7f;
        [SerializeField] private float rowHeight = 126.2f;

        private List<RankingEntry> lastEntries;
        private bool destroyed;

        public IReadOnlyList<RankingEntry> Entries => lastEntries;
        /// <summary>Đang chờ máy chủ (test chờ cờ này tắt).</summary>
        public bool IsLoading { get; private set; }

        private void Start()
        {
            GameServices.EnsureInitialized();
            Show(null, null);
            _ = LoadOnlineAsync();
        }

        private void OnDestroy() => destroyed = true;

        /// <summary>Vẽ bảng từ dữ liệu người thật (null = chỉ dòng người chơi).</summary>
        public void Show(IReadOnlyList<OnlineScore> online, string ownPlayerId)
        {
            RankingService service = GameServices.Ranking;
            if (service == null) return;
            lastEntries = service.Build(online, ownPlayerId);
            int count = rows != null ? rows.Length : 0;
            for (int i = 0; i < count; i++)
                rows[i]?.Bind(i < lastEntries.Count ? lastEntries[i] : null, rowBackgrounds, trophies);
            RankingEntry player = lastEntries.Find(e => e.IsPlayer);
            pinnedRow?.Bind(player, rowBackgrounds, trophies, pinned: true);
            if (content != null)
            {
                int shown = Mathf.Min(count, lastEntries.Count);
                content.sizeDelta = new Vector2(content.sizeDelta.x, shown > 0 ? (shown - 1) * rowStep + rowHeight : 0f);
            }
        }

        private async Task LoadOnlineAsync()
        {
            OnlineLeaderboard online = GameServices.Online;
            if (online == null || !OnlineLeaderboard.Enabled) return;
            IsLoading = true;
            SetStatus("Đang tải bảng xếp hạng...");
            int limit = rows != null && rows.Length > 0 ? rows.Length : 30;
            // Gửi lại điểm hiện tại (chỉ ghi khi cao hơn điểm trên máy chủ) để bù lần thắng lúc mất mạng.
            if (GameServices.Progress != null && GameServices.Progress.HighestCompletedLevel > 0)
                await online.SubmitAsync(GameServices.Progress.HighestCompletedLevel);
            List<OnlineScore> scores = await online.FetchTopAsync(limit);
            IsLoading = false;
            if (destroyed) return;
            if (scores == null)
            {
                SetStatus(!OnlineLeaderboard.SdkInstalled
                    ? online.LastError
                    : (online.LastError ?? "Không kết nối được máy chủ xếp hạng.") + " Kiểm tra mạng rồi mở lại.");
                return;
            }
            SetStatus(null);
            Show(scores, online.PlayerId);
        }

        private void SetStatus(string message)
        {
            if (statusText == null) return;
            statusText.text = message ?? "";
            statusText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }
    }
}
