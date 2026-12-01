using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Tia lửa nhỏ tại ô Tile vừa trống (docs/ANIMATION_SPEC.md mục 1.2): hạt tròn cam/vàng rơi xuống và mờ dần.
    /// Tạo sẵn sparkPoolSize hạt khi vào scene, tái sử dụng; không Instantiate/Destroy lúc chơi, không cấp phát mỗi frame.
    /// Đặt trên một RectTransform phủ màn hình, nằm trên lớp Tile và dưới popup (scene Gameplay: "SparkLayer").
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SparkPool : MonoBehaviour
    {
        [Tooltip("Sprite hạt tròn (Knob có sẵn của Unity UI). Trống thì hạt là hình vuông.")]
        [SerializeField] private Sprite sparkSprite;

        private Image[] images;
        private RectTransform[] rects;
        private Vector2[] starts;
        private float[] falls;
        private float[] ages;
        private Color[] colors;
        private int activeCount;
        private RectTransform rect;

        /// <summary>Số hạt đang bay (dùng cho test).</summary>
        public int ActiveCount => activeCount;

        private void Awake()
        {
            rect = (RectTransform)transform;
            int size = Mathf.Max(1, GameFeelConfig.Current.sparkPoolSize);
            images = new Image[size];
            rects = new RectTransform[size];
            starts = new Vector2[size];
            falls = new float[size];
            ages = new float[size];
            colors = new Color[size];
            for (int i = 0; i < size; i++)
            {
                var spark = new GameObject("Spark_" + i, typeof(RectTransform), typeof(Image));
                spark.transform.SetParent(transform, false);
                rects[i] = (RectTransform)spark.transform;
                rects[i].anchorMin = rects[i].anchorMax = new Vector2(0.5f, 0.5f);
                images[i] = spark.GetComponent<Image>();
                images[i].sprite = sparkSprite;
                images[i].raycastTarget = false;
                spark.SetActive(false);
            }
        }

        /// <summary>
        /// Bắn một chùm tia lửa tại điểm (tọa độ thế giới), thường là đáy ô Tile vừa bị lấy.
        /// Hết hạt rảnh thì bỏ bớt hạt (không tạo thêm).
        /// </summary>
        public void Emit(Vector3 worldPoint)
        {
            if (images == null) return;
            GameFeelConfig config = GameFeelConfig.Current;
            const float k = GameFeelConfig.FigmaScale;
            Vector2 origin = rect.InverseTransformPoint(worldPoint);
            int emitted = 0;
            for (int i = 0; i < images.Length && emitted < config.sparkCount; i++)
            {
                if (images[i].gameObject.activeSelf) continue;
                starts[i] = origin + new Vector2(Random.Range(-config.sparkSpread, config.sparkSpread) * k, 0f);
                falls[i] = Random.Range(config.sparkFallMin, config.sparkFallMax) * k;
                ages[i] = 0f;
                colors[i] = emitted % 2 == 0 ? config.sparkColorA : config.sparkColorB; // xen kẽ cam / vàng
                float diameter = Random.Range(config.sparkSizeMin, config.sparkSizeMax) * k;
                rects[i].sizeDelta = new Vector2(diameter, diameter);
                rects[i].anchoredPosition = starts[i];
                images[i].color = colors[i];
                images[i].gameObject.SetActive(true);
                rects[i].SetAsLastSibling();
                emitted++;
                activeCount++;
            }
        }

        private void Update()
        {
            if (activeCount == 0) return;
            float duration = GameFeelConfig.Current.sparkDuration;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < images.Length; i++)
            {
                if (!images[i].gameObject.activeSelf) continue;
                ages[i] += dt;
                float t = ages[i] / duration;
                if (t >= 1f)
                {
                    images[i].gameObject.SetActive(false);
                    activeCount--;
                    continue;
                }
                float eased = Ease.InCubic(t); // rơi nhanh dần và tắt dần (ease-in)
                rects[i].anchoredPosition = new Vector2(starts[i].x, starts[i].y - falls[i] * eased);
                Color color = colors[i];
                color.a = 1f - eased;
                images[i].color = color;
            }
        }

        /// <summary>Tắt mọi hạt đang bay (khi chơi lại Level).</summary>
        public void Clear()
        {
            if (images == null) return;
            for (int i = 0; i < images.Length; i++) images[i].gameObject.SetActive(false);
            activeCount = 0;
        }
    }
}
