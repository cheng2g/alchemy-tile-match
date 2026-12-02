using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Hướng dẫn chơi trực tiếp ở Level 1: bàn tay chỉ lần lượt 3 Tile cùng loại (đang chọn được), người chơi chạm đúng Tile được chỉ
    /// để đưa xuống Tray và tự ghép 3. Chạm Tile khác bị chặn (xử lý ở GameplayController qua AllowsTap).
    /// Component này chỉ lo phần hiển thị (bàn tay, vầng sáng, bong bóng chữ) và thứ tự các bước; luật chơi nằm ở LevelSession.
    /// Mọi Graphic ở đây tắt raycast để không chặn chạm xuống Board.
    /// </summary>
    public sealed class BoardTutorial : MonoBehaviour
    {
        private const float FinalMessageSeconds = 4.5f;
        private const float DelayBeforeFinalMessage = 0.9f;
        private const float TileVisibleRatio = 0.92f;
        private const float OverscanUnits = 600f;

        [SerializeField] private RectTransform hand;
        [SerializeField] private RectTransform ring;
        [SerializeField] private RectTransform bubble;
        [SerializeField] private Text bubbleText;
        [Tooltip("4 mảnh lớp phủ đen (trên, dưới, trái, phải) bao quanh Tile được chỉ; chỗ trống ở giữa để Tile sáng.")]
        [SerializeField] private RectTransform[] dimPieces = new RectTransform[4];
        /// <summary>Lề (đơn vị Canvas) mở rộng ô sáng quanh Tile.</summary>
        [SerializeField] private float spotlightPadding = 4f;
        [SerializeField] private string[] stepMessages =
        {
            "Chạm vào Tile để đưa xuống Tray",
            "Tiếp tục chạm Tile giống vậy nhé!",
            "Thêm một Tile nữa là ghép được rồi!"
        };
        [SerializeField] private string finalMessage = "Tuyệt! Ba Tile giống nhau tự ghép lại và cho bạn Herb. Đừng để Tray đầy nhé!";

        private readonly List<string> targets = new List<string>();
        private Func<string, RectTransform> findTileRect;
        private Action finished;
        private int step;
        private bool showingFinal;
        private float finalTimer;
        private float delayTimer;
        private float shakeTimer;
        private Vector2 bubbleHome;
        private bool bubbleHomeSaved;

        /// <summary>Đang hướng dẫn (còn bước chờ chạm hoặc đang hiện lời kết).</summary>
        public bool IsActive { get; private set; }

        /// <summary>Tile đang được chỉ (null nếu hết bước); dùng cho test.</summary>
        public string CurrentTargetId => IsActive && step < targets.Count ? targets[step] : null;

        private void Awake() => SetVisible(false);

        /// <summary>Bắt đầu: targetIds là 3 Tile (cùng loại, đang chọn được) theo thứ tự chỉ; onFinished gọi khi xong (đánh dấu đã xem).</summary>
        public void Begin(IReadOnlyList<string> targetIds, Func<string, RectTransform> tileRectLookup, Action onFinished)
        {
            targets.Clear();
            targets.AddRange(targetIds);
            findTileRect = tileRectLookup;
            finished = onFinished;
            step = 0;
            showingFinal = false;
            delayTimer = 0f;
            IsActive = targets.Count > 0;
            if (!bubbleHomeSaved && bubble != null)
            {
                bubbleHome = bubble.anchoredPosition;
                bubbleHomeSaved = true;
            }
            SetVisible(IsActive);
            ShowStep();
        }

        /// <summary>Huỷ hướng dẫn (đổi Level / chơi lại) mà không đánh dấu đã xem.</summary>
        public void Cancel()
        {
            IsActive = false;
            showingFinal = false;
            finished = null;
            SetVisible(false);
        }

        /// <summary>Chạm Tile này có hợp lệ không? Hết bước hoặc không hướng dẫn thì luôn hợp lệ.</summary>
        public bool AllowsTap(string tileId)
        {
            if (!IsActive || showingFinal) return true;
            // Đã chạm đủ 3 Tile thì người chơi chơi tự do (lời kết chỉ là nhắc thêm).
            return step >= targets.Count || targets[step] == tileId;
        }

        /// <summary>Người chơi chạm sai Tile: bong bóng lắc nhẹ để nhắc.</summary>
        public void NudgeWrongTap() => shakeTimer = 0.35f;

        /// <summary>Gọi sau khi một lần chạm được chấp nhận; sang bước tiếp theo hoặc chờ hiện lời kết.</summary>
        public void NotifyTapped(string tileId)
        {
            if (!IsActive || showingFinal || step >= targets.Count || targets[step] != tileId) return;
            step++;
            if (step < targets.Count)
            {
                ShowStep();
                return;
            }
            // Đủ 3 Tile: ẩn tay, đợi Tile bay xuống và ghép rồi mới hiện lời kết.
            SetVisible(false);
            delayTimer = DelayBeforeFinalMessage;
        }

        /// <summary>Kết thúc ngay (hết giờ lời kết): ẩn mọi thứ và báo đã xem xong.</summary>
        public void Finish()
        {
            if (!IsActive) return;
            IsActive = false;
            showingFinal = false;
            SetVisible(false);
            Action callback = finished;
            finished = null;
            callback?.Invoke();
        }

        private void ShowStep()
        {
            bool has = IsActive && step < targets.Count;
            SetVisible(has);
            if (has) UpdateSpotlight();
            if (has && bubbleText != null)
                bubbleText.text = stepMessages[Mathf.Min(step, stepMessages.Length - 1)];
        }

        private void SetVisible(bool visible)
        {
            if (hand != null) hand.gameObject.SetActive(visible);
            if (ring != null) ring.gameObject.SetActive(visible);
            if (bubble != null) bubble.gameObject.SetActive(visible);
            if (dimPieces != null)
                foreach (RectTransform piece in dimPieces)
                    if (piece != null) piece.gameObject.SetActive(visible);
        }

        /// <summary>
        /// Phủ đen cả màn trừ ô sáng quanh Tile đang được chỉ: 4 mảnh chữ nhật (trên, dưới, trái, phải) bao ô sáng,
        /// tính theo toạ độ cục bộ của lớp hướng dẫn (lớp này phủ kín Canvas).
        /// </summary>
        private void UpdateSpotlight()
        {
            if (dimPieces == null || dimPieces.Length < 4 || findTileRect == null || step >= targets.Count) return;
            RectTransform target = findTileRect(targets[step]);
            if (target == null) return;
            var layer = (RectTransform)transform;
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 low = layer.InverseTransformPoint(corners[0]);
            Vector2 high = layer.InverseTransformPoint(corners[2]);
            // Ô Tile (150) lớn hơn phần Tile nhìn thấy (~92%), thu lại cho khớp rồi cộng lề.
            Vector2 center = (low + high) * 0.5f;
            Vector2 half = (high - low) * 0.5f * TileVisibleRatio + new Vector2(spotlightPadding, spotlightPadding);
            Rect hole = Rect.MinMaxRect(center.x - half.x, center.y - half.y, center.x + half.x, center.y + half.y);
            // Mở rộng lớp phủ vượt mép màn để chắc chắn phủ kín mọi tỉ lệ màn hình.
            Rect all = layer.rect;
            all.xMin -= OverscanUnits; all.yMin -= OverscanUnits; all.xMax += OverscanUnits; all.yMax += OverscanUnits;
            // 0 = trên, 1 = dưới, 2 = trái, 3 = phải.
            PlacePiece(dimPieces[0], all.xMin, hole.yMax, all.width, all.yMax - hole.yMax);
            PlacePiece(dimPieces[1], all.xMin, all.yMin, all.width, hole.yMin - all.yMin);
            PlacePiece(dimPieces[2], all.xMin, hole.yMin, hole.xMin - all.xMin, hole.height);
            PlacePiece(dimPieces[3], hole.xMax, hole.yMin, all.xMax - hole.xMax, hole.height);
        }

        private static void PlacePiece(RectTransform piece, float x, float y, float width, float height)
        {
            if (piece == null) return;
            piece.anchorMin = piece.anchorMax = new Vector2(0.5f, 0.5f);
            piece.pivot = Vector2.zero;
            piece.anchoredPosition = new Vector2(x, y);
            piece.sizeDelta = new Vector2(Mathf.Max(0f, width), Mathf.Max(0f, height));
        }

        private void Update()
        {
            if (!IsActive) return;
            float time = Time.unscaledTime;

            if (!showingFinal && step >= targets.Count)
            {
                delayTimer -= Time.unscaledDeltaTime;
                if (delayTimer <= 0f) ShowFinal();
                return;
            }
            if (showingFinal)
            {
                finalTimer -= Time.unscaledDeltaTime;
                if (finalTimer <= 0f) Finish();
                return;
            }

            RectTransform target = findTileRect != null ? findTileRect(targets[step]) : null;
            UpdateSpotlight();
            if (target != null)
            {
                float pulse = 1f + 0.06f * Mathf.Sin(time * 6f);
                if (ring != null)
                {
                    ring.position = target.position;
                    ring.sizeDelta = target.rect.size * 1.12f * pulse;
                }
                if (hand != null)
                {
                    // Ngón trỏ chạm vào tâm Tile rồi nhấn xuống nhẹ theo nhịp.
                    float tap = Mathf.Abs(Mathf.Sin(time * 3.5f));
                    hand.position = target.position + new Vector3(0f, (-target.rect.height * 0.05f - 14f * tap) * target.lossyScale.y, 0f); // đơn vị cục bộ → thế giới
                }
            }

            if (bubble != null && bubbleHomeSaved)
            {
                float shake = 0f;
                if (shakeTimer > 0f)
                {
                    shakeTimer -= Time.unscaledDeltaTime;
                    shake = Mathf.Sin(time * 60f) * 14f * Mathf.Clamp01(shakeTimer / 0.35f);
                }
                bubble.anchoredPosition = bubbleHome + new Vector2(shake, 0f);
            }
        }

        private void ShowFinal()
        {
            showingFinal = true;
            finalTimer = FinalMessageSeconds;
            if (bubble != null) bubble.gameObject.SetActive(true);
            if (bubbleText != null) bubbleText.text = finalMessage;
        }
    }
}
