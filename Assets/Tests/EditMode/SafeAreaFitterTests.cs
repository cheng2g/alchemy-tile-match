using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch.Tests
{
    public sealed class SafeAreaFitterTests
    {
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null) Object.DestroyImmediate(root);
        }

        private RectTransform Child(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(root.transform, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        [Test]
        public void ApplyInsets_MovesEdgeAnchored_ShrinksContent_KeepsFullScreenLayers()
        {
            root = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            RectTransform header = Child("Header", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(49f, -51f), new Vector2(980f, 158f));
            RectTransform nav = Child("Navigation", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(1080f, 227f));
            RectTransform board = Child("BoardArea", Vector2.zero, Vector2.one, new Vector2(0f, 155f), new Vector2(-80f, -890f));
            RectTransform background = Child("Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform popup = Child("SettingsPopup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform middle = Child("Centered", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(100f, 100f));
            Vector2 boardMin = board.offsetMin, boardMax = board.offsetMax;

            var fitter = root.AddComponent<SafeAreaFitter>();
            fitter.ApplyInsets(100f, 40f);

            Assert.AreEqual(-151f, header.anchoredPosition.y, 0.01f, "thanh trên dời xuống dưới tai thỏ");
            Assert.AreEqual(40f, nav.anchoredPosition.y, 0.01f, "thanh điều hướng dời lên khỏi mép dưới");
            Assert.AreEqual(boardMax.y - 100f, board.offsetMax.y, 0.01f, "bàn chơi co mép trên");
            Assert.AreEqual(boardMin.y + 40f, board.offsetMin.y, 0.01f, "bàn chơi co mép dưới");
            Assert.AreEqual(Vector2.zero, background.offsetMax, "ảnh nền vẫn phủ kín");
            Assert.AreEqual(Vector2.zero, popup.offsetMax, "popup vẫn phủ kín");
            Assert.AreEqual(10f, middle.anchoredPosition.y, 0.01f, "phần neo giữa giữ nguyên");

            // Gọi lại: luôn tính từ vị trí gốc, không cộng dồn; về 0 thì trả lại như cũ.
            fitter.ApplyInsets(100f, 40f);
            Assert.AreEqual(-151f, header.anchoredPosition.y, 0.01f, "không cộng dồn");
            fitter.ApplyInsets(0f, 0f);
            Assert.AreEqual(-51f, header.anchoredPosition.y, 0.01f);
            Assert.AreEqual(boardMax.y, board.offsetMax.y, 0.01f);
        }

        [Test]
        public void FullScreenLayers_AreRecognisedByName()
        {
            Assert.IsTrue(SafeAreaFitter.IsFullScreenLayer("Background"));
            Assert.IsTrue(SafeAreaFitter.IsFullScreenLayer("DarkTealOverlay"));
            Assert.IsTrue(SafeAreaFitter.IsFullScreenLayer("NewPotionPopup"));
            Assert.IsTrue(SafeAreaFitter.IsFullScreenLayer("TileLayer"));
            Assert.IsFalse(SafeAreaFitter.IsFullScreenLayer("BrewPanel"));
            Assert.IsFalse(SafeAreaFitter.IsFullScreenLayer("Header"));
        }
    }
}
