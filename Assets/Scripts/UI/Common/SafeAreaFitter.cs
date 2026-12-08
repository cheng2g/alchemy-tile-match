using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Né vùng tai thỏ / camera đục lỗ / thanh trạng thái (Screen.safeArea) cho Canvas gốc của mỗi scene (04/12/2026).
    /// Game vẽ cả vào vùng tai thỏ (Player Settings: Render Outside Safe Area), nên với các con trực tiếp của Canvas:
    /// - neo mép trên: dời xuống bằng khoảng lẹm phía trên; neo mép dưới: dời lên bằng khoảng lẹm phía dưới;
    /// - kéo giãn cả màn (vùng nội dung, bàn chơi): co mép trên/dưới vào trong vùng an toàn;
    /// - ảnh nền, lớp phủ, popup, lớp hiệu ứng (tên Background, *Overlay, *Popup, *Layer): giữ phủ kín màn hình.
    /// Chạy sớm (Awake, thứ tự -1000) để GameplayController đọc kích thước BoardArea đã co ở Start.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [RequireComponent(typeof(Canvas))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private struct Original
        {
            public Vector2 Position;
            public Vector2 OffsetMin;
            public Vector2 OffsetMax;
        }

        private readonly Dictionary<RectTransform, Original> originals = new Dictionary<RectTransform, Original>();
        private Rect appliedSafeArea;
        private Vector2Int appliedScreen;

        /// <summary>Khoảng lẹm (đơn vị Canvas) đang áp dụng: x = trên, y = dưới.</summary>
        public Vector2 AppliedInsets { get; private set; }

        private void Awake() => ApplyFromScreen();

        private void Update()
        {
            if (Screen.safeArea != appliedSafeArea || Screen.width != appliedScreen.x || Screen.height != appliedScreen.y)
                ApplyFromScreen();
        }

        private void ApplyFromScreen()
        {
            appliedSafeArea = Screen.safeArea;
            appliedScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            float scale = CanvasScale(Screen.width, Screen.height);
            float top = Mathf.Max(0f, Screen.height - appliedSafeArea.yMax) / scale;
            float bottom = Mathf.Max(0f, appliedSafeArea.yMin) / scale;
            ApplyInsets(top, bottom);
        }

        /// <summary>Tỉ lệ pixel / đơn vị Canvas, tính như CanvasScaler (CanvasScaler có thể chưa cập nhật lúc Awake).</summary>
        private float CanvasScale(float width, float height)
        {
            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                return Mathf.Max(0.0001f, GetComponent<Canvas>().scaleFactor);
            float scaleW = width / scaler.referenceResolution.x;
            float scaleH = height / scaler.referenceResolution.y;
            switch (scaler.screenMatchMode)
            {
                case CanvasScaler.ScreenMatchMode.Expand: return Mathf.Min(scaleW, scaleH);
                case CanvasScaler.ScreenMatchMode.Shrink: return Mathf.Max(scaleW, scaleH);
                default:
                    return Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(scaleW, 2f), Mathf.Log(scaleH, 2f), scaler.matchWidthOrHeight));
            }
        }

        /// <summary>Áp dụng khoảng lẹm (đơn vị Canvas). Gọi lại được nhiều lần; luôn tính từ vị trí gốc. Dùng cả cho ảnh chụp thử.</summary>
        public void ApplyInsets(float top, float bottom)
        {
            AppliedInsets = new Vector2(top, bottom);
            foreach (Transform child in transform)
            {
                if (!(child is RectTransform rect) || IsFullScreenLayer(rect.name)) continue;
                if (!originals.TryGetValue(rect, out Original original))
                {
                    original = new Original { Position = rect.anchoredPosition, OffsetMin = rect.offsetMin, OffsetMax = rect.offsetMax };
                    originals[rect] = original;
                }

                bool anchoredTop = Mathf.Approximately(rect.anchorMin.y, 1f) && Mathf.Approximately(rect.anchorMax.y, 1f);
                bool anchoredBottom = Mathf.Approximately(rect.anchorMin.y, 0f) && Mathf.Approximately(rect.anchorMax.y, 0f);
                bool stretched = Mathf.Approximately(rect.anchorMin.y, 0f) && Mathf.Approximately(rect.anchorMax.y, 1f);
                if (anchoredTop) rect.anchoredPosition = original.Position - new Vector2(0f, top);
                else if (anchoredBottom) rect.anchoredPosition = original.Position + new Vector2(0f, bottom);
                else if (stretched)
                {
                    rect.offsetMin = new Vector2(original.OffsetMin.x, original.OffsetMin.y + bottom);
                    rect.offsetMax = new Vector2(original.OffsetMax.x, original.OffsetMax.y - top);
                }
            }
        }

        /// <summary>Lớp phải phủ kín cả màn (kể cả vùng tai thỏ): ảnh nền, lớp phủ tối, popup, lớp Tile bay / hiệu ứng / hướng dẫn.</summary>
        public static bool IsFullScreenLayer(string name) =>
            name == "Background" || name.EndsWith("Overlay") || name.EndsWith("Popup") || name.EndsWith("Layer");
    }
}
