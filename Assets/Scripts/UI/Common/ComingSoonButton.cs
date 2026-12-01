using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Nút cho tính năng chưa có trong bản chạy thử (Ranking): bấm thì hiện popup "Sắp có" bằng MessagePopup có trong scene.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class ComingSoonButton : MonoBehaviour
    {
        [SerializeField] private string featureName = "Ranking";
        [SerializeField] private MessagePopup popup;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(Show);
        }

        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Show);
        }

        private void Show()
        {
            if (popup == null) popup = FindFirstObjectByType<MessagePopup>(FindObjectsInactive.Include);
            if (popup == null) return;
            popup.Show(featureName, "Tính năng này chưa có trong bản chạy thử.\n(Sắp có)", ("Đã hiểu", popup.Hide));
        }
    }
}
