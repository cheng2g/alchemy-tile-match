using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Popup thông báo dùng chung (Gameplay, Workshop...): tiêu đề, icon tùy chọn, nội dung, tối đa 3 nút, có lớp phủ tối phía sau.
    /// Tối đa 3 nút. Sẽ thay bằng popup theo Figma ở Giai đoạn 6.
    /// </summary>
    public sealed class MessagePopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Button[] buttons = new Button[3];
        [SerializeField] private Text[] buttonLabels = new Text[3];

        public bool IsOpen => root != null && root.activeSelf;

        /// <summary>Hiện popup với tiêu đề, nội dung và danh sách nút (nhãn, hành động).</summary>
        public void Show(string title, string body, params (string label, Action action)[] actions) =>
            ShowWithIcon(title, body, null, actions);

        /// <summary>Hiện popup kèm icon (ví dụ Potion mới, Herb bị thiếu). icon = null thì ẩn ô icon.</summary>
        public void ShowWithIcon(string title, string body, Sprite icon, params (string label, Action action)[] actions)
        {
            if (root == null) return;
            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = icon != null;
                iconImage.preserveAspect = true;
            }
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;

            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;
                button.onClick.RemoveAllListeners();
                bool used = actions != null && i < actions.Length;
                button.gameObject.SetActive(used);
                if (!used) continue;

                Action action = actions[i].action;
                if (i < buttonLabels.Length && buttonLabels[i] != null) buttonLabels[i].text = actions[i].label;
                button.onClick.AddListener(() => action?.Invoke());
            }
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        /// <summary>Ẩn popup.</summary>
        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        /// <summary>Gỡ sự kiện khi bị hủy.</summary>
        private void OnDestroy()
        {
            foreach (Button button in buttons)
                if (button != null) button.onClick.RemoveAllListeners();
        }
    }
}
