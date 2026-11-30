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

        /// <summary>Làm tối Tile bị che (LevelSession vẫn là nơi quyết định Tile có chọn được không).</summary>
        public void SetBlocked(bool blocked)
        {
            if (blockedShade != null) blockedShade.enabled = blocked;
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

        /// <summary>Đặt vị trí ngay, không animation.</summary>
        public void SnapTo(Vector2 position)
        {
            Rect.anchoredPosition = position;
        }

        /// <summary>Di chuyển mượt tới vị trí đích trong thời gian duration (giây).</summary>
        public IEnumerator MoveTo(Vector2 target, float duration)
        {
            Vector2 start = Rect.anchoredPosition;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                t = 1f - (1f - t) * (1f - t); // ease-out
                Rect.anchoredPosition = Vector2.LerpUnclamped(start, target, t);
                yield return null;
            }
            Rect.anchoredPosition = target;
        }

        /// <summary>Hiệu ứng ghép: phóng to nhẹ rồi thu nhỏ biến mất, sau đó ẩn Tile.</summary>
        public IEnumerator PlayMatched(float duration)
        {
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                float scale = t < 0.3f ? Mathf.Lerp(1f, 1.15f, t / 0.3f) : Mathf.Lerp(1.15f, 0f, (t - 0.3f) / 0.7f);
                transform.localScale = Vector3.one * scale;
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
