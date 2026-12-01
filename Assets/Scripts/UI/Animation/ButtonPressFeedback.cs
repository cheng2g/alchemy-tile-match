using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Phản hồi nhấn nút (docs/ANIMATION_SPEC.md mục 1.4), gắn cạnh Button.
    /// Nhấn: scale 1.00 → 0.94 (ease-out) và giữ khi còn nhấn. Nhả: → 1.04 (ease-out) → 1.00 (ease-in-out).
    /// Kéo ngón tay ra khỏi nút: về 1.00, không nảy. Chỉ đổi scale, KHÔNG đụng onClick (Button tự gọi onClick, không bị trễ).
    /// Nút không bấm được (interactable = false hoặc CanvasGroup chặn) thì không phản hồi.
    /// Tile trên Board không gắn (Tile có animation riêng).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ButtonPressFeedback : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerEnterHandler
    {
        private enum Phase { Idle, Pressing, ReleaseUp, ReleaseSettle, Returning }

        private static readonly Func<float, float> OutCubic = Ease.OutCubic;
        private static readonly Func<float, float> InOutCubic = Ease.InOutCubic;

        private Selectable selectable;
        private Vector3 baseScale = Vector3.one;
        private Phase phase;
        private float from;
        private float current = 1f;
        private float time;
        private int pointerId = int.MinValue; // ngón đang giữ nút; MinValue = không có
        private bool pointerInside;

        /// <summary>Scale tương đối hiện tại (1 = bình thường), dùng cho test.</summary>
        public float CurrentScale => current;

        /// <summary>Gắn vào mọi Button trong cây root (bỏ qua Tile). Dùng cho nút tạo lúc chạy.</summary>
        public static void AttachAll(GameObject root)
        {
            if (root == null) return;
            foreach (Button button in root.GetComponentsInChildren<Button>(true)) Attach(button);
        }

        /// <summary>Gắn cho một Button nếu chưa có; trả về false nếu nút được bỏ qua (Tile).</summary>
        public static bool Attach(Button button)
        {
            if (!ShouldAttach(button)) return false;
            if (button.GetComponent<ButtonPressFeedback>() == null) button.gameObject.AddComponent<ButtonPressFeedback>();
            return true;
        }

        /// <summary>Tile trên Board đã có animation chọn/bay riêng nên không gắn.</summary>
        public static bool ShouldAttach(Button button) =>
            button != null && button.GetComponentInParent<TileView>(true) == null;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            baseScale = transform.localScale;
        }

        private void OnDisable()
        {
            phase = Phase.Idle;
            pointerId = int.MinValue;
            pointerInside = false;
            Apply(1f);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !CanReact()) return;
            pointerId = eventData.pointerId;
            pointerInside = true;
            Begin(Phase.Pressing);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId) return;
            pointerId = int.MinValue;
            // Nhả trong nút (onClick sẽ chạy) thì nảy; nhả ngoài nút hoặc nút vừa bị khóa thì chỉ về 1.00.
            Begin(pointerInside && CanReact() ? Phase.ReleaseUp : Phase.Returning);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId) return;
            pointerInside = false;
            Begin(Phase.Returning);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId || !CanReact()) return;
            pointerInside = true; // kéo ngón tay quay lại nút khi vẫn giữ
            Begin(Phase.Pressing);
        }

        private bool CanReact() => selectable == null || selectable.IsInteractable();

        private void Begin(Phase next)
        {
            phase = next;
            from = current;
            time = 0f;
            Step(0f);
        }

        private void Update()
        {
            if (phase == Phase.Idle) return;
            // Nút bị khóa khi đang giữ (ví dụ popup bắt đầu đóng) thì thả về bình thường.
            if (phase == Phase.Pressing && !CanReact())
            {
                pointerId = int.MinValue;
                Begin(Phase.Returning);
            }
            Step(Time.unscaledDeltaTime);
        }

        private void Step(float deltaTime)
        {
            GameFeelConfig feel = GameFeelConfig.Current;
            time += deltaTime;
            switch (phase)
            {
                case Phase.Pressing: // giữ ở scale nhấn đến khi nhả
                    Apply(Mathf.LerpUnclamped(from, feel.buttonPressScale, Progress(feel.buttonPressDuration, OutCubic)));
                    break;
                case Phase.ReleaseUp:
                    Apply(Mathf.LerpUnclamped(from, feel.buttonReleaseScale, Progress(feel.buttonReleaseDuration, OutCubic)));
                    if (time >= feel.buttonReleaseDuration)
                    {
                        phase = Phase.ReleaseSettle;
                        from = feel.buttonReleaseScale;
                        time = 0f;
                    }
                    break;
                case Phase.ReleaseSettle:
                    Apply(Mathf.LerpUnclamped(from, 1f, Progress(feel.buttonSettleDuration, InOutCubic)));
                    if (time >= feel.buttonSettleDuration) Finish();
                    break;
                case Phase.Returning:
                    Apply(Mathf.LerpUnclamped(from, 1f, Progress(feel.buttonReleaseDuration, OutCubic)));
                    if (time >= feel.buttonReleaseDuration) Finish();
                    break;
            }
        }

        private void Finish()
        {
            phase = Phase.Idle;
            Apply(1f);
        }

        private float Progress(float duration, Func<float, float> ease) =>
            ease(duration <= 0f ? 1f : Mathf.Clamp01(time / duration));

        private void Apply(float scale)
        {
            current = scale;
            transform.localScale = baseScale * scale;
        }
    }
}
