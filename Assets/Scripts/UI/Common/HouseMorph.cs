using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Biến hình khung vàng của tab điều hướng giữa "ô vuông" và "ngôi nhà" (Figma tab đang chọn).
    /// Ảnh nhà vàng có thân (vuông bo góc, đúng cỡ thẻ xanh) và phần mái nhọn phía trên. Progress = 0: phần mái bị ép xuống
    /// phẳng nên chỉ còn thân vuông; Progress = 1: nguyên ngôi nhà; ở giữa mái nâng lên dần.
    /// Đáy ảnh và đường vai giữ nguyên chỗ, chỉ đỉnh mái dịch lên xuống (ảnh được cắt thành 2 dải ngang, dải mái co theo Progress).
    /// </summary>
    public sealed class HouseMorph : BaseMeshEffect
    {
        [SerializeField, Range(0f, 1f)] private float progress = 1f;
        [Tooltip("Vị trí đường vai (nơi mái bắt đầu) tính theo chiều cao ảnh, từ đáy lên: 0 = đáy, 1 = đỉnh. " +
                 "Ảnh TAB_Home_Selected_Backplate: thân từ 0.10 đến 0.65, mái từ 0.65 đến 0.90.")]
        [SerializeField, Range(0.3f, 0.9f)] private float shoulder = 0.65f;

        private static readonly List<UIVertex> Stream = new List<UIVertex>();

        /// <summary>0 = ô vuông, 1 = ngôi nhà.</summary>
        public float Progress => progress;

        public void SetProgress(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, progress)) return;
            progress = value;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount < 4 || progress >= 0.999f) return;
            Stream.Clear();
            vh.GetUIVertexStream(Stream);
            if (Stream.Count < 6) return;

            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (UIVertex vertex in Stream)
            {
                minX = Mathf.Min(minX, vertex.position.x);
                maxX = Mathf.Max(maxX, vertex.position.x);
                minY = Mathf.Min(minY, vertex.position.y);
                maxY = Mathf.Max(maxY, vertex.position.y);
            }
            // UV tại các góc: lấy từ đỉnh sát mỗi cạnh.
            UIVertex bottomLeft = Corner(minX, minY), topRight = Corner(maxX, maxY);
            Vector2 uvMin = bottomLeft.uv0, uvMax = topRight.uv0;

            float shoulderY = Mathf.Lerp(minY, maxY, shoulder);
            float topY = shoulderY + (maxY - shoulderY) * progress; // đỉnh mái hạ xuống khi progress nhỏ
            float shoulderV = Mathf.Lerp(uvMin.y, uvMax.y, shoulder);
            UIVertex template = Stream[0];

            vh.Clear();
            AddRow(vh, template, minX, maxX, minY, uvMin, uvMax, uvMin.y);
            AddRow(vh, template, minX, maxX, shoulderY, uvMin, uvMax, shoulderV);
            AddRow(vh, template, minX, maxX, topY, uvMin, uvMax, uvMax.y);
            // 2 dải ngang: hàng 0-1 và hàng 1-2, mỗi dải 2 tam giác.
            vh.AddTriangle(0, 2, 3);
            vh.AddTriangle(0, 3, 1);
            vh.AddTriangle(2, 4, 5);
            vh.AddTriangle(2, 5, 3);
        }

        private static UIVertex Corner(float x, float y)
        {
            UIVertex best = Stream[0];
            float bestDistance = float.MaxValue;
            foreach (UIVertex vertex in Stream)
            {
                float distance = Mathf.Abs(vertex.position.x - x) + Mathf.Abs(vertex.position.y - y);
                if (distance < bestDistance) { best = vertex; bestDistance = distance; }
            }
            return best;
        }

        /// <summary>Thêm một hàng 2 đỉnh (trái, phải) tại độ cao y với uv.y tương ứng.</summary>
        private static void AddRow(VertexHelper vh, UIVertex template, float left, float right, float y, Vector2 uvMin, Vector2 uvMax, float v)
        {
            UIVertex vertex = template;
            vertex.position = new Vector3(left, y, template.position.z);
            vertex.uv0 = new Vector2(uvMin.x, v);
            vh.AddVert(vertex);
            vertex.position = new Vector3(right, y, template.position.z);
            vertex.uv0 = new Vector2(uvMax.x, v);
            vh.AddVert(vertex);
        }
    }
}
