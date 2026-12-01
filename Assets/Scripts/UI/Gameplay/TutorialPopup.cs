using System;
using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Hướng dẫn chơi 2 bước theo Figma "Tutorial / 1 — Select and drop" và "Tutorial / 2 — Match and collect".
    /// Nội dung mỗi trang do builder dựng sẵn; component này chỉ chuyển trang và gọi lại khi xong.
    /// </summary>
    public sealed class TutorialPopup : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private Text titleText;
        [SerializeField] private string[] pageTitles = { "Một chút phép màu", "Ghép ba" };
        [SerializeField] private Text pageCounterText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Text nextLabel;

        private int page;
        private Action finished;

        public bool IsOpen => UIAnim.IsOpen(root);

        private void Awake()
        {
            nextButton?.onClick.AddListener(Next);
            if (root != null) root.SetActive(false);
        }

        private void OnDestroy() => nextButton?.onClick.RemoveListener(Next);

        /// <summary>Mở hướng dẫn từ trang đầu; onFinished gọi khi bấm "Đã hiểu" ở trang cuối.</summary>
        public void Show(Action onFinished)
        {
            if (root == null || pages == null || pages.Length == 0)
            {
                onFinished?.Invoke();
                return;
            }
            finished = onFinished;
            page = 0;
            ShowPage();
            root.transform.SetAsLastSibling();
            UIAnim.ShowPopup(root); // animation mở (ANIMATION_SPEC 1.3)
        }

        private void Next()
        {
            Sfx.Play(SoundId.ButtonClick);
            page++;
            if (page < pages.Length)
            {
                ShowPage();
                return;
            }
            UIAnim.HidePopup(root);
            Action callback = finished;
            finished = null;
            callback?.Invoke();
        }

        private void ShowPage()
        {
            for (int i = 0; i < pages.Length; i++)
                if (pages[i] != null) pages[i].SetActive(i == page);
            if (titleText != null && pageTitles != null && page < pageTitles.Length) titleText.text = pageTitles[page];
            if (pageCounterText != null) pageCounterText.text = $"{page + 1} / {pages.Length}";
            if (nextLabel != null) nextLabel.text = page == pages.Length - 1 ? "Đã hiểu" : "Tiếp";
        }
    }
}
