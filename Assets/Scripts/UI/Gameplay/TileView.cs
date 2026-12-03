using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Hiển thị một Tile (prefab Assets/Prefabs/Gameplay/TileView.prefab). Chỉ hiển thị và báo click;
    /// mọi luật chơi nằm trong LevelSession.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class TileView : MonoBehaviour
    {
        private static readonly Color GlueColor = new Color(1f, 0.6f, 0.15f, 1f);

        [SerializeField] private Image frame;
        [SerializeField] private Image icon;
        [SerializeField] private Text fallbackLabel;
        [SerializeField] private Image blockedShade;
        [SerializeField] private Outline glueOutline;
        [SerializeField] private Button button;

        private Action<string> clicked;

        public string TileId { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>Gán dữ liệu Tile. Khi không có icon thì hiện tên Herb để vẫn chơi được.</summary>
        public void Setup(string tileId, Sprite herbIcon, string herbName, Action<string> onClicked)
        {
            TileId = tileId;
            clicked = onClicked;
            gameObject.name = "Tile_" + tileId;

            if (icon != null)
            {
                icon.sprite = herbIcon;
                icon.enabled = herbIcon != null;
                icon.preserveAspect = true;
            }
            if (fallbackLabel != null)
            {
                fallbackLabel.text = herbIcon == null ? herbName : string.Empty;
                fallbackLabel.enabled = herbIcon == null;
            }
            if (button != null)
            {
                // Tile trong Tray bị tắt bấm; không để Unity làm mờ Tile (màu Disabled mặc định là xám nhạt).
                ColorBlock colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;
                button.onClick.RemoveListener(HandleClick);
                button.onClick.AddListener(HandleClick);
            }
            SetGlued(false);
            SetBlocked(false);
        }

        /// <summary>Đổi hình Herb (Booster Shuffle đổi loại Herb của Tile).</summary>
        public void SetHerb(Sprite herbIcon, string herbName)
        {
            if (icon != null)
            {
                icon.sprite = herbIcon;
                icon.enabled = herbIcon != null;
            }
            if (fallbackLabel != null)
            {
                fallbackLabel.text = herbIcon == null ? herbName : string.Empty;
                fallbackLabel.enabled = herbIcon == null;
            }
        }

        /// <summary>Đặt kích thước Tile (Board và Tray dùng chung một kích thước).</summary>
        public void SetSize(Vector2 size) => Rect.sizeDelta = size;

        private Coroutine revealRoutine;
        private float shadeAlpha = -1f; // alpha gốc của lớp tối (đọc lần đầu dùng)

        /// <summary>Lớp tối đang mờ dần (Tile vừa hết bị che), dùng cho test.</summary>
        public bool IsRevealing => revealRoutine != null;

        /// <summary>
        /// Làm tối Tile bị che (LevelSession vẫn là nơi quyết định Tile có chọn được không).
        /// animate = true: Tile vừa hết bị che thì sáng dần (ANIMATION_SPEC 1.5, P3) thay vì bật sáng ngay.
        /// </summary>
        public void SetBlocked(bool blocked, bool animate = false)
        {
            if (blockedShade == null) return;
            if (shadeAlpha < 0f) shadeAlpha = blockedShade.color.a;
            bool wasBlocked = blockedShade.enabled && revealRoutine == null;
            StopReveal();
            if (!blocked && animate && wasBlocked && isActiveAndEnabled)
            {
                revealRoutine = StartCoroutine(RevealRoutine());
                return;
            }
            blockedShade.enabled = blocked;
        }

        private IEnumerator RevealRoutine()
        {
            float duration = GameFeelConfig.Current.tileRevealDuration;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                SetShadeAlpha(Mathf.Lerp(shadeAlpha, 0f, Ease.OutCubic(time / duration)));
                yield return null;
            }
            revealRoutine = null;
            blockedShade.enabled = false;
            SetShadeAlpha(shadeAlpha);
        }

        /// <summary>Dừng sáng dần và đưa lớp tối về trạng thái chuẩn (tắt, alpha gốc).</summary>
        private void StopReveal()
        {
            if (revealRoutine == null) return;
            StopCoroutine(revealRoutine);
            revealRoutine = null;
            blockedShade.enabled = false;
            SetShadeAlpha(shadeAlpha);
        }

        private void SetShadeAlpha(float alpha)
        {
            Color color = blockedShade.color;
            color.a = alpha;
            blockedShade.color = color;
        }

        /// <summary>Hiện viền cam cho Tile có Glue.</summary>
        public void SetGlued(bool glued)
        {
            if (glueOutline == null) return;
            glueOutline.enabled = glued;
            glueOutline.effectColor = GlueColor;
        }

        /// <summary>Bật/tắt nhận click (Tile trong Tray không nhận click).</summary>
        public void SetInteractable(bool interactable)
        {
            if (button != null) button.interactable = interactable;
        }

        private float baseScale = 1f;
        private float scaleFrom = 1f;
        private float scaleStartElapsed;

        /// <summary>Tỉ lệ hiện tại của Tile (1 = cỡ Board; nhỏ hơn khi nằm trong Tray 8 ô đã thu nhỏ).</summary>
        public float BaseScale => baseScale;

        /// <summary>
        /// Đặt tỉ lệ đích của Tile; gọi trước MoveTo. Đang di chuyển thì đổi dần trong phần thời gian còn lại;
        /// đứng yên thì MoveTo kế tiếp đổi dần theo chuyển động (không giật cỡ lúc bắt đầu bay).
        /// </summary>
        public void SetBaseScale(float scale)
        {
            if (Mathf.Approximately(scale, baseScale)) return;
            scaleFrom = transform.localScale.x;
            scaleStartElapsed = moveElapsed; // đang bay giữa chừng: đổi cỡ trong phần thời gian còn lại
            baseScale = scale;
        }

        /// <summary>Đặt vị trí ngay, không animation.</summary>
        public void SnapTo(Vector2 position)
        {
            Rect.anchoredPosition = position;
        }

        /// <summary>Kiểu di chuyển (docs/ANIMATION_SPEC.md mục 1.1).</summary>
        public enum MoveStyle
        {
            /// <summary>Dồn chỗ trong Tray, về Board, vào/ra Reserve: ease-out cả hai trục.</summary>
            Shift,
            /// <summary>Bay vào Tray: trục X ease-out, trục Y ease-in (như rơi), không nảy, không phóng to.</summary>
            Fly
        }

        /// <summary>Khi đổi đích giữa lúc bay, phần bay còn lại không ngắn hơn chừng này (giây) để không giật.</summary>
        private const float MinRetargetDuration = 0.08f;

        private Coroutine moveRoutine;
        private Vector2 moveTarget;
        private MoveStyle moveStyle;
        private float moveDuration;
        private float moveElapsed;

        /// <summary>Tile đang di chuyển (chưa tới đích).</summary>
        public bool IsMoving => moveRoutine != null;

        /// <summary>
        /// Di chuyển tới target. Mỗi Tile chỉ có một chuyển động: gọi lại cùng đích thì giữ nguyên chuyển động đang chạy;
        /// đích khác thì đi tiếp từ chỗ đang đứng (không nhảy). Đang bay mà đổi đích thì vẫn bay nốt phần thời gian còn lại.
        /// Chạy theo thời gian thật (unscaled).
        /// </summary>
        public void MoveTo(Vector2 target, float duration, MoveStyle style = MoveStyle.Shift)
        {
            if (IsMoving)
            {
                if ((target - moveTarget).sqrMagnitude < 0.01f) return;
                StopCoroutine(moveRoutine);
                moveRoutine = null;
                if (moveStyle == MoveStyle.Fly)
                {
                    style = MoveStyle.Fly;
                    duration = Mathf.Max(moveDuration - moveElapsed, MinRetargetDuration);
                }
            }
            if (duration <= 0f || !isActiveAndEnabled || (Rect.anchoredPosition - target).sqrMagnitude < 0.01f)
            {
                Rect.anchoredPosition = target;
                transform.localScale = new Vector3(baseScale, baseScale, 1f);
                return;
            }
            scaleFrom = transform.localScale.x;
            scaleStartElapsed = 0f;
            moveTarget = target;
            moveStyle = style;
            moveDuration = duration;
            moveElapsed = 0f;
            moveRoutine = StartCoroutine(MoveRoutine(Rect.anchoredPosition));
        }

        private IEnumerator MoveRoutine(Vector2 start)
        {
            // Bước đầu không cộng deltaTime: đó là độ dài frame TRƯỚC lúc bắt đầu bay. Frame trước bị giật (vd. vừa nạp scene)
            // mà dài hơn lượt bay thì Tile sẽ nhảy thẳng tới đích ngay lúc chạm.
            bool firstStep = true;
            while (moveElapsed < moveDuration)
            {
                if (!firstStep) moveElapsed += Time.unscaledDeltaTime;
                firstStep = false;
                float t = moveElapsed / moveDuration;
                float tx, ty;
                if (moveStyle == MoveStyle.Fly)
                {
                    tx = Ease.OutCubic(t); // lệch ngang nhanh rồi chậm dần
                    ty = Ease.InCubic(t);  // rơi nhanh dần
                }
                else tx = ty = Ease.OutQuad(t);
                Rect.anchoredPosition = new Vector2(Mathf.LerpUnclamped(start.x, moveTarget.x, tx),
                                                    Mathf.LerpUnclamped(start.y, moveTarget.y, ty));
                float span = moveDuration - scaleStartElapsed;
                float s = span > 0f ? Mathf.Lerp(scaleFrom, baseScale, Mathf.Clamp01((moveElapsed - scaleStartElapsed) / span)) : baseScale;
                transform.localScale = new Vector3(s, s, 1f);
                if (moveElapsed < moveDuration) yield return null;
            }
            Rect.anchoredPosition = moveTarget;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            moveRoutine = null;
        }

        /// <summary>Tile bị ẩn (sau hiệu ứng ghép) thì coroutine dừng: đặt thẳng tới đích để không kẹt trạng thái "đang di chuyển".</summary>
        private void OnDisable()
        {
            StopReveal();
            if (moveRoutine == null) return;
            moveRoutine = null;
            Rect.anchoredPosition = moveTarget;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
        }

        /// <summary>Hiệu ứng ghép: phóng to nhẹ rồi thu nhỏ biến mất, sau đó ẩn Tile (giữ nguyên như trước spec).</summary>
        public IEnumerator PlayMatched(float duration)
        {
            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / duration);
                float scale = t < 0.3f ? Mathf.Lerp(1f, 1.15f, t / 0.3f) : Mathf.Lerp(1.15f, 0f, (t - 0.3f) / 0.7f);
                transform.localScale = Vector3.one * (scale * baseScale);
                yield return null;
            }
            gameObject.SetActive(false);
        }

        /// <summary>Gỡ sự kiện click khi bị hủy.</summary>
        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        private void HandleClick() => clicked?.Invoke(TileId);
    }
}
