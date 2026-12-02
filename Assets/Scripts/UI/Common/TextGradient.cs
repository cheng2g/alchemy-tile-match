using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Tô chữ (Text) chuyển màu từ trên xuống dưới theo từng ký tự, như chữ gradient trong Figma
    /// (ví dụ "BOOSTER UNLOCKED!" vàng → cam). Đặt TRƯỚC component Shadow để bóng chữ giữ màu riêng.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class TextGradient : BaseMeshEffect
    {
        [SerializeField] private Color top = Color.white;
        [SerializeField] private Color bottom = Color.gray;

        private static readonly List<UIVertex> Vertices = new List<UIVertex>();

        public void SetColors(Color topColor, Color bottomColor)
        {
            top = topColor;
            bottom = bottomColor;
            graphic?.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            Vertices.Clear();
            vh.GetUIVertexStream(Vertices);
            // Mỗi ký tự là 2 tam giác (6 đỉnh): tô theo vị trí dọc trong chính ký tự đó.
            for (int start = 0; start + 6 <= Vertices.Count; start += 6)
            {
                float min = float.MaxValue, max = float.MinValue;
                for (int i = start; i < start + 6; i++)
                {
                    float y = Vertices[i].position.y;
                    if (y < min) min = y;
                    if (y > max) max = y;
                }
                float height = Mathf.Max(max - min, 0.0001f);
                for (int i = start; i < start + 6; i++)
                {
                    UIVertex vertex = Vertices[i];
                    Color tint = Color.Lerp(bottom, top, (vertex.position.y - min) / height);
                    vertex.color = (Color)vertex.color * tint;
                    Vertices[i] = vertex;
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(Vertices);
        }
    }
}
