using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Hướng dẫn chơi trực tiếp, hai kiểu dùng chung lớp phủ tối, vầng sáng, bàn tay và bong bóng chữ:
    /// - Level 1: bàn tay chỉ lần lượt 3 Tile cùng loại (đang chọn được), người chơi chạm đúng Tile được chỉ để đưa xuống Tray
    ///   và tự ghép 3. Chạm Tile khác bị chặn (xử lý ở GameplayController qua AllowsTap).
    /// - Booster (Level 6–10, người dùng 03/12/2026, học theo game mẫu): khi Booster mới dùng được lần đầu, màn tối lại, chỉ sáng
    ///   nút Booster, bàn tay chỉ vào nút và bong bóng chữ nằm ngay trên nút. Chạm Tile và các Booster khác bị chặn cho tới khi bấm.
    /// - Chuỗi nút giao diện (Workshop pha chế, 03/12/2026): chỉ lần lượt từng Herb rồi nút Brew; lớp phủ tối tự chặn chạm ngoài ô sáng.
    /// Component này chỉ lo phần hiển thị và thứ tự các bước; luật chơi nằm ở LevelSession.
    /// Mọi Graphic ở đây tắt raycast để không chặn chạm xuống Board hay nút.
    /// </summary>
    public sealed class BoardTutorial : MonoBehaviour
    {
        private const float FinalMessageSeconds = 4.5f;
        private const float DelayBeforeFinalMessage = 0.9f;
        private const float TileVisibleRatio = 0.92f;
        private const float OverscanUnits = 600f;
        /// <summary>Khoảng cách (đơn vị Canvas) giữa bong bóng chữ và đỉnh nút Booster: đủ để bong bóng nằm trên Tray, không che Tile trong Tray.</summary>
        private const float BubbleGapAboveButton = 250f;
        /// <summary>Lề hai bên màn hình khi đặt bong bóng chữ trên nút Booster.</summary>
        private const float BubbleSideMargin = 24f;
        /// <summary>Khoảng cách (đơn vị Canvas) giữa bong bóng chữ Level 1 và đỉnh Tray.</summary>
        private const float BubbleGapAboveTray = 30f;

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
            "Chạm vào ô để đưa xuống khay",
            "Tiếp tục chạm ô giống vậy nhé!",
            "Thêm một ô nữa là ghép được rồi!"
        };
        [SerializeField] private string finalMessage = "Tuyệt! Ba ô giống nhau tự ghép lại và cho bạn Herb. Đừng để khay đầy nhé!";

        private readonly List<string> targets = new List<string>();
        private readonly List<Func<RectTransform>> guideTargets = new List<Func<RectTransform>>();
        private readonly List<string> guideMessages = new List<string>();
        private Func<string, RectTransform> findTileRect;
        private RectTransform buttonTarget;
        /// <summary>Hướng dẫn Level 1: bong bóng chữ nằm ngay trên khung này (Tray); null thì giữ vị trí dựng trong scene.</summary>
        private RectTransform bubbleBase;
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

        /// <summary>Tile đang được chỉ (null nếu hết bước hoặc đang chỉ nút Booster); dùng cho test.</summary>
        public string CurrentTargetId => IsActive && buttonTarget == null && step < targets.Count ? targets[step] : null;

        /// <summary>Booster đang được chỉ (null nếu không ở kiểu hướng dẫn Booster).</summary>
        public string PointedBoosterId { get; private set; }

        /// <summary>Đang ở kiểu hướng dẫn chuỗi nút giao diện (Workshop).</summary>
        public bool IsGuide => IsActive && guideTargets.Count > 0;

        /// <summary>Bước hiện tại của kiểu hướng dẫn chuỗi nút (-1 nếu không ở kiểu này); dùng cho test.</summary>
        public int GuideStep => IsGuide ? step : -1;

        /// <summary>Nút đang được chỉ ở kiểu hướng dẫn chuỗi nút (null nếu không ở kiểu này); dùng cho test.</summary>
        public RectTransform CurrentGuideTarget => IsGuide ? CurrentTarget() : null;

        private void Awake() => SetVisible(false);

        /// <summary>
        /// Bắt đầu: targetIds là 3 Tile (cùng loại, đang chọn được) theo thứ tự chỉ; onFinished gọi khi xong (đánh dấu đã xem).
        /// bubbleAbove: bong bóng chữ đặt ngay trên khung này (Tray) để không đè tiêu đề Level trên máy có tai thỏ.
        /// </summary>
        public void Begin(IReadOnlyList<string> targetIds, Func<string, RectTransform> tileRectLookup, Action onFinished,
            RectTransform bubbleAbove = null)
        {
            ResetState();
            bubbleBase = bubbleAbove;
            targets.AddRange(targetIds);
            findTileRect = tileRectLookup;
            finished = onFinished;
            IsActive = targets.Count > 0;
            SaveBubbleHome();
            SetVisible(IsActive);
            ShowStep();
            RefreshLayout();
        }

        /// <summary>
        /// Hướng dẫn Booster: chỉ vào nút Booster (button) với lời nhắn message. Kết thúc khi gọi Finish (người chơi đã dùng Booster).
        /// </summary>
        public void BeginBooster(string boosterId, RectTransform button, string message, Action onFinished)
        {
            ResetState();
            if (button == null) return;
            buttonTarget = button;
            PointedBoosterId = boosterId;
            finished = onFinished;
            IsActive = true;
            SaveBubbleHome();
            SetVisible(true);
            if (bubbleText != null) bubbleText.text = message;
            UpdateSpotlight();
        }

        /// <summary>
        /// Hướng dẫn chuỗi nút giao diện (Workshop pha chế, người dùng 03/12/2026): mỗi bước chỉ vào stepTargets[i] (lấy lại mỗi khung
        /// hình vì ô có thể được tạo lại) kèm lời nhắn messages[i]. Lớp phủ tối chặn chạm ở mọi chỗ trừ ô sáng, nên chỉ bấm được nút
        /// đang được chỉ. Controller gọi AdvanceGuide sau mỗi lần bấm đúng; hết bước thì tự kết thúc và gọi onFinished.
        /// </summary>
        public void BeginGuide(IReadOnlyList<Func<RectTransform>> stepTargets, IReadOnlyList<string> messages, Action onFinished)
        {
            ResetState();
            if (stepTargets == null || stepTargets.Count == 0) return;
            guideTargets.AddRange(stepTargets);
            if (messages != null) guideMessages.AddRange(messages);
            finished = onFinished;
            IsActive = true;
            SaveBubbleHome();
            SetDimBlocksTouches(true);
            ShowGuideStep();
        }

        /// <summary>Sang bước tiếp theo của hướng dẫn chuỗi nút; hết bước thì kết thúc (đánh dấu đã xem).</summary>
        public void AdvanceGuide()
        {
            if (!IsGuide) return;
            step++;
            if (step >= guideTargets.Count) Finish();
            else ShowGuideStep();
        }

        private void ShowGuideStep()
        {
            SetVisible(true);
            if (bubbleText != null && guideMessages.Count > 0)
                bubbleText.text = guideMessages[Mathf.Min(step, guideMessages.Count - 1)];
            ApplyLayout(Time.unscaledTime, false);
        }

        /// <summary>Bật/tắt việc 4 mảnh phủ tối chặn chạm (chỉ kiểu hướng dẫn chuỗi nút).</summary>
        private void SetDimBlocksTouches(bool block)
        {
            if (dimPieces == null) return;
            foreach (RectTransform piece in dimPieces)
                if (piece != null && piece.TryGetComponent(out Image image)) image.raycastTarget = block;
        }

        /// <summary>Huỷ hướng dẫn (đổi Level / chơi lại) mà không đánh dấu đã xem.</summary>
        public void Cancel()
        {
            ResetState();
            SetVisible(false);
        }

        /// <summary>Chạm Tile này có hợp lệ không? Đang chỉ nút Booster thì mọi Tile bị chặn; hết bước hoặc không hướng dẫn thì hợp lệ.</summary>
        public bool AllowsTap(string tileId)
        {
            if (!IsActive || showingFinal) return true;
            if (buttonTarget != null) return false;
            // Đã chạm đủ 3 Tile thì người chơi chơi tự do (lời kết chỉ là nhắc thêm).
            return step >= targets.Count || targets[step] == tileId;
        }

        /// <summary>Bấm Booster này có hợp lệ không? Đang chỉ nút Booster thì chỉ nút đó được bấm.</summary>
        public bool AllowsBooster(string boosterId) => !IsActive || buttonTarget == null || PointedBoosterId == boosterId;

        /// <summary>Người chơi chạm sai: bong bóng lắc nhẹ để nhắc.</summary>
        public void NudgeWrongTap() => shakeTimer = 0.35f;

        /// <summary>Gọi sau khi một lần chạm được chấp nhận; sang bước tiếp theo hoặc chờ hiện lời kết.</summary>
        public void NotifyTapped(string tileId)
        {
            if (!IsActive || showingFinal || buttonTarget != null || step >= targets.Count || targets[step] != tileId) return;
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

        /// <summary>Kết thúc ngay (hết giờ lời kết hoặc đã dùng Booster được chỉ): ẩn mọi thứ và báo đã xem xong.</summary>
        public void Finish()
        {
            if (!IsActive) return;
            Action callback = finished;
            ResetState();
            SetVisible(false);
            callback?.Invoke();
        }

        private void ResetState()
        {
            targets.Clear();
            guideTargets.Clear();
            guideMessages.Clear();
            SetDimBlocksTouches(false);
            findTileRect = null;
            buttonTarget = null;
            bubbleBase = null;
            PointedBoosterId = null;
            finished = null;
            // Trả bong bóng về chỗ trong scene để kiểu hướng dẫn khác không dùng lại vị trí trên Tray / trên nút.
            if (bubbleHomeSaved && bubble != null) bubble.anchoredPosition = bubbleHome;
            step = 0;
            showingFinal = false;
            delayTimer = 0f;
            IsActive = false;
        }

        private void SaveBubbleHome()
        {
            if (bubbleHomeSaved || bubble == null) return;
            bubbleHome = bubble.anchoredPosition;
            bubbleHomeSaved = true;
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

        /// <summary>Tile hoặc nút Booster đang được chỉ.</summary>
        private RectTransform CurrentTarget()
        {
            if (buttonTarget != null) return buttonTarget;
            if (guideTargets.Count > 0) return step < guideTargets.Count ? guideTargets[step]?.Invoke() : null;
            return findTileRect != null && step < targets.Count ? findTileRect(targets[step]) : null;
        }

        /// <summary>
        /// Phủ đen cả màn trừ ô sáng quanh Tile (hoặc nút) đang được chỉ: 4 mảnh chữ nhật (trên, dưới, trái, phải) bao ô sáng,
        /// tính theo toạ độ cục bộ của lớp hướng dẫn (lớp này phủ kín Canvas).
        /// </summary>
        private void UpdateSpotlight()
        {
            if (dimPieces == null || dimPieces.Length < 4) return;
            RectTransform target = CurrentTarget();
            if (target == null) return;
            Rect hole = LocalBox(target, buttonTarget != null || guideTargets.Count > 0 ? 1f : TileVisibleRatio);
            hole.xMin -= spotlightPadding; hole.yMin -= spotlightPadding; hole.xMax += spotlightPadding; hole.yMax += spotlightPadding;
            // Mở rộng lớp phủ vượt mép màn để chắc chắn phủ kín mọi tỉ lệ màn hình.
            var layer = (RectTransform)transform;
            Rect all = layer.rect;
            all.xMin -= OverscanUnits; all.yMin -= OverscanUnits; all.xMax += OverscanUnits; all.yMax += OverscanUnits;
            // 0 = trên, 1 = dưới, 2 = trái, 3 = phải.
            PlacePiece(dimPieces[0], all.xMin, hole.yMax, all.width, all.yMax - hole.yMax);
            PlacePiece(dimPieces[1], all.xMin, all.yMin, all.width, hole.yMin - all.yMin);
            PlacePiece(dimPieces[2], all.xMin, hole.yMin, hole.xMin - all.xMin, hole.height);
            PlacePiece(dimPieces[3], hole.xMax, hole.yMin, all.xMax - hole.xMax, hole.height);
        }

        /// <summary>Khung của target trong toạ độ cục bộ lớp hướng dẫn, thu nhỏ quanh tâm theo ratio (ô Tile lớn hơn phần Tile nhìn thấy).</summary>
        private Rect LocalBox(RectTransform target, float ratio)
        {
            var layer = (RectTransform)transform;
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 low = layer.InverseTransformPoint(corners[0]);
            Vector2 high = layer.InverseTransformPoint(corners[2]);
            Vector2 center = (low + high) * 0.5f;
            Vector2 half = (high - low) * 0.5f * ratio;
            return Rect.MinMaxRect(center.x - half.x, center.y - half.y, center.x + half.x, center.y + half.y);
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

            if (buttonTarget == null && guideTargets.Count == 0 && !showingFinal && step >= targets.Count)
            {
                delayTimer -= Time.unscaledDeltaTime;
                if (delayTimer <= 0f) ShowFinal();
                return;
            }
            if (showingFinal)
            {
                PlaceBubble(null, time, true);
                finalTimer -= Time.unscaledDeltaTime;
                if (finalTimer <= 0f) Finish();
                return;
            }

            ApplyLayout(time, true);
        }

        /// <summary>Đặt lại lớp phủ, vòng sáng, bàn tay, bong bóng theo vị trí hiện tại của Tile/nút (gọi lại khi Canvas đổi kích thước, ví dụ lúc chụp ảnh).</summary>
        public void RefreshLayout()
        {
            if (!IsActive) return;
            if (showingFinal) PlaceBubble(null, Time.unscaledTime, false);
            else if (buttonTarget != null || IsGuide || step < targets.Count) ApplyLayout(Time.unscaledTime, false);
        }

        private void ApplyLayout(float time, bool animate)
        {
            RectTransform target = CurrentTarget();
            UpdateSpotlight();
            if (target != null)
            {
                float pulse = 1f + 0.06f * Mathf.Sin(time * 6f);
                // Tâm thật của khung: nút dựng theo toạ độ Figma có pivot góc trên trái, target.position là góc chứ không phải tâm.
                Vector3 center = target.TransformPoint(target.rect.center);
                if (ring != null)
                {
                    ring.position = center;
                    ring.sizeDelta = target.rect.size * 1.12f * pulse;
                }
                if (hand != null)
                {
                    float tap = Mathf.Abs(Mathf.Sin(time * 3.5f));
                    if (buttonTarget != null)
                    {
                        // Nút Booster nằm sát đáy màn: lật tay, ngón trỏ chỉ từ trên xuống tâm nút.
                        hand.localEulerAngles = new Vector3(0f, 0f, 180f);
                        hand.position = center + new Vector3(0f, (target.rect.height * 0.05f + 14f * tap) * target.lossyScale.y, 0f);
                    }
                    else
                    {
                        // Ngón trỏ chạm vào tâm Tile rồi nhấn xuống nhẹ theo nhịp.
                        hand.localEulerAngles = Vector3.zero;
                        hand.position = center + new Vector3(0f, (-target.rect.height * 0.05f - 14f * tap) * target.lossyScale.y, 0f); // đơn vị cục bộ → thế giới
                    }
                }
            }

            PlaceBubble(target, time, animate);
        }

        /// <summary>Đặt bong bóng chữ: trên nút Booster, trên Tray (Level 1) hoặc chỗ dựng trong scene; lắc khi chạm sai.</summary>
        private void PlaceBubble(RectTransform target, float time, bool animate)
        {
            if (bubble != null && bubbleHomeSaved)
            {
                float shake = 0f;
                if (animate && shakeTimer > 0f)
                {
                    shakeTimer -= Time.unscaledDeltaTime;
                    shake = Mathf.Sin(time * 60f) * 14f * Mathf.Clamp01(shakeTimer / 0.35f);
                }
                Vector2 home = bubbleHome;
                if (buttonTarget != null && target != null)
                {
                    Rect box = LocalBox(target, 1f);
                    home = BubbleAbove(box.center.x, box.yMax + BubbleGapAboveButton);
                }
                else if (bubbleBase != null)
                {
                    // Căn giữa theo ngang: toạ độ truyền vào là vị trí pivot của bong bóng, không phải tâm.
                    Rect box = LocalBox(bubbleBase, 1f);
                    home = BubbleAbove(box.center.x + (bubble.pivot.x - 0.5f) * bubble.rect.width, box.yMax + BubbleGapAboveTray);
                }
                bubble.anchoredPosition = home + new Vector2(shake, 0f);
            }
        }

        /// <summary>
        /// anchoredPosition để bong bóng chữ có đáy ở bottom và pivot ở pivotX (toạ độ cục bộ lớp hướng dẫn), giữ trong mép màn hình.
        /// </summary>
        private Vector2 BubbleAbove(float pivotX, float bottom)
        {
            var layer = (RectTransform)transform;
            var parent = (RectTransform)bubble.parent;
            Vector2 size = bubble.rect.size;
            float halfLayer = layer.rect.width * 0.5f;
            float x = Mathf.Clamp(pivotX, -halfLayer + BubbleSideMargin + size.x * (bubble.pivot.x),
                halfLayer - BubbleSideMargin - size.x * (1f - bubble.pivot.x));
            Vector3 world = layer.TransformPoint(new Vector3(x, bottom + size.y * bubble.pivot.y, 0f));
            Vector2 local = parent.InverseTransformPoint(world);
            // anchoredPosition tính từ điểm neo; quy đổi từ toạ độ cục bộ của parent.
            Vector2 anchorRef = Vector2.Scale(parent.rect.size, (bubble.anchorMin + bubble.anchorMax) * 0.5f) + parent.rect.min;
            return local - anchorRef;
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
