using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Animation mở/đóng popup (docs/ANIMATION_SPEC.md mục 1.3), gắn trên GameObject gốc của popup
    /// (gốc có Image nền tối phủ màn hình, con "Panel" là bảng). Mở: nền tối hiện dần, bảng hiện nhanh và phóng
    /// 0.85 → 1.05 → 1.00. Đóng: bảng thu 1.0 → 0.92 và mờ đi, nền tối mờ dần, xong thì tắt GameObject.
    /// Nội dung trong bảng đứng yên theo bảng (không stagger, không glow, không sao).
    /// Popup gọi qua UIAnim.ShowPopup / HidePopup; bật GameObject trực tiếp (SetActive) cũng tự chạy animation mở.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PopupAnimator : MonoBehaviour
    {
        [Tooltip("Nền tối phủ màn hình (thường là Image trên chính GameObject này).")]
        [SerializeField] private Image overlay;
        [Tooltip("Bảng popup (con \"Panel\"; popup toàn màn hình dùng con \"Content\").")]
        [SerializeField] private RectTransform panel;

        // Cache delegate để không cấp phát mỗi frame khi truyền hàm ease.
        private static readonly Func<float, float> OutCubic = Ease.OutCubic;
        private static readonly Func<float, float> InCubic = Ease.InCubic;
        private static readonly Func<float, float> InOutCubic = Ease.InOutCubic;

        private CanvasGroup panelGroup;
        private float overlayAlpha;
        private bool initialized;
        private Coroutine routine;

        /// <summary>Đang chạy animation đóng (vẫn còn hiện trên màn hình nhưng coi như đã đóng).</summary>
        public bool IsHiding { get; private set; }

        /// <summary>Gán overlay/panel từ code (builder hoặc tự gắn lúc chạy).</summary>
        public void Configure(Image overlayImage, RectTransform panelRect)
        {
            overlay = overlayImage;
            panel = panelRect;
            initialized = false;
        }

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (overlay == null) overlay = GetComponent<Image>();
            if (panel == null) panel = (transform.Find("Panel") ?? transform.Find("Content")) as RectTransform;
            if (overlay != null) overlayAlpha = overlay.color.a;
            if (panel != null)
            {
                CenterPivot(panel);
                panelGroup = panel.GetComponent<CanvasGroup>();
                if (panelGroup == null) panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            }
        }

        /// <summary>
        /// Đưa tâm xoay của khung popup về giữa khung mà không dời khung, để mọi popup nảy ra từ chính giữa
        /// (khung đặt theo toạ độ Figma có tâm ở góc trên-trái nên trước đây bung ra từ góc).
        /// </summary>
        private static void CenterPivot(RectTransform rect)
        {
            if (rect.pivot == new Vector2(0.5f, 0.5f)) return;
            Vector3 before = rect.TransformPoint(rect.rect.center);
            rect.pivot = new Vector2(0.5f, 0.5f);
            Vector3 after = rect.TransformPoint(rect.rect.center);
            rect.position += before - after;
        }

        private void OnEnable()
        {
            Initialize();
            PlayShow();
        }

        private void OnDisable()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            IsHiding = false;
            ApplyShown(); // lần mở sau bắt đầu từ trạng thái chuẩn
        }

        /// <summary>Mở popup: đang tắt thì bật (OnEnable chạy animation); đang đóng dở thì mở lại từ trạng thái hiện tại.</summary>
        public void Show()
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
                return;
            }
            if (IsHiding) PlayShow();
        }

        /// <summary>
        /// Popup đang mở được thay nội dung (chuyển sang popup khác, ví dụ Hết chỗ → Bạn chắc chứ?): nền tối giữ nguyên,
        /// bảng về scale 1 và nội dung mới hiện dần trong popupSwapDuration (ANIMATION_SPEC 1.3, crossfade P3).
        /// Popup đang tắt hoặc đang đóng dở thì mở như bình thường.
        /// </summary>
        public void Swap()
        {
            if (!gameObject.activeSelf || IsHiding)
            {
                Show();
                return;
            }
            Initialize();
            if (routine != null) StopCoroutine(routine);
            routine = isActiveAndEnabled ? StartCoroutine(SwapRoutine()) : null;
        }

        private IEnumerator SwapRoutine()
        {
            GameFeelConfig feel = GameFeelConfig.Current;
            float startOverlay = overlay != null ? overlay.color.a : 0f;
            if (panel != null) panel.localScale = Vector3.one;
            float time = 0f;
            while (true)
            {
                float t = Progress(time, feel.popupSwapDuration, OutCubic);
                SetOverlay(Mathf.Lerp(startOverlay, overlayAlpha, t));
                if (panelGroup != null) panelGroup.alpha = t; // chạy ngay trong frame gọi: nội dung mới không lóe lên
                if (time >= feel.popupSwapDuration) break;
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            ApplyShown();
            routine = null;
        }

        /// <summary>Đóng popup có animation, xong thì tắt GameObject rồi gọi onHidden.</summary>
        public void Hide(Action onHidden = null)
        {
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                onHidden?.Invoke();
                return;
            }
            if (IsHiding) return;
            Initialize();
            if (routine != null) StopCoroutine(routine);
            IsHiding = true;
            routine = StartCoroutine(HideRoutine(onHidden));
        }

        private void PlayShow()
        {
            if (routine != null) StopCoroutine(routine);
            IsHiding = false;
            if (!isActiveAndEnabled) return;
            routine = StartCoroutine(ShowRoutine());
        }

        private IEnumerator ShowRoutine()
        {
            GameFeelConfig feel = GameFeelConfig.Current;
            if (panelGroup != null) panelGroup.interactable = true;
            float startOverlay = 0f;
            float total = Mathf.Max(feel.popupOverlayInDuration, feel.popupPanelFadeInDuration,
                feel.popupScaleUpDuration + feel.popupSettleDuration);
            float time = 0f;
            while (true)
            {
                SetOverlay(Mathf.Lerp(startOverlay, overlayAlpha, Progress(time, feel.popupOverlayInDuration, OutCubic)));
                if (panel != null)
                {
                    float scale = time < feel.popupScaleUpDuration
                        ? Mathf.LerpUnclamped(feel.popupScaleFrom, feel.popupScaleOvershoot, Progress(time, feel.popupScaleUpDuration, OutCubic))
                        : Mathf.LerpUnclamped(feel.popupScaleOvershoot, 1f,
                            Progress(time - feel.popupScaleUpDuration, feel.popupSettleDuration, InOutCubic));
                    panel.localScale = new Vector3(scale, scale, 1f);
                    panelGroup.alpha = Progress(time, feel.popupPanelFadeInDuration, null);
                }
                if (time >= total) break;
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            ApplyShown();
            routine = null;
        }

        private IEnumerator HideRoutine(Action onHidden)
        {
            GameFeelConfig feel = GameFeelConfig.Current;
            if (panelGroup != null) panelGroup.interactable = false; // không bấm được nút khi đang đóng
            float startOverlay = overlay != null ? overlay.color.a : 0f;
            float startScale = panel != null ? panel.localScale.x : 1f;
            float startAlpha = panelGroup != null ? panelGroup.alpha : 1f;
            float total = Mathf.Max(feel.popupOverlayOutDuration, feel.popupPanelOutDuration);
            float time = 0f;
            while (true)
            {
                SetOverlay(Mathf.Lerp(startOverlay, 0f, Progress(time, feel.popupOverlayOutDuration, OutCubic)));
                if (panel != null)
                {
                    float t = Progress(time, feel.popupPanelOutDuration, InCubic);
                    float scale = Mathf.Lerp(startScale, feel.popupScaleClose, t);
                    panel.localScale = new Vector3(scale, scale, 1f);
                    panelGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
                }
                if (time >= total) break;
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            routine = null;
            gameObject.SetActive(false); // OnDisable đặt lại trạng thái chuẩn
            onHidden?.Invoke();
        }

        /// <summary>Tiến độ 0 → 1 của một pha dài duration giây sau time giây, qua hàm ease (null = tuyến tính).</summary>
        private static float Progress(float time, float duration, Func<float, float> ease)
        {
            float t = duration <= 0f ? 1f : Mathf.Clamp01(time / duration);
            return ease != null ? ease(t) : t;
        }

        private void SetOverlay(float alpha)
        {
            if (overlay == null) return;
            Color color = overlay.color;
            color.a = alpha;
            overlay.color = color;
        }

        private void ApplyShown()
        {
            if (!initialized) return;
            SetOverlay(overlayAlpha);
            if (panel != null) panel.localScale = Vector3.one;
            if (panelGroup != null)
            {
                panelGroup.alpha = 1f;
                panelGroup.interactable = true;
            }
        }
    }
}
