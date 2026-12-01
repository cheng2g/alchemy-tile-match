using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Thanh trên cùng: hiển thị Gold và tự cập nhật khi tiến trình thay đổi.</summary>
    public sealed class TopBarView : MonoBehaviour
    {
        [SerializeField] private Text goldText;
        [Tooltip("Nút \"+\" cạnh Gold: mở Store (Figma).")]
        [SerializeField] private Button addGoldButton;

        private PlayerProgress subscribed;

        private void OnEnable()
        {
            GameServices.EnsureInitialized();
            subscribed = GameServices.Progress;
            if (subscribed != null) subscribed.Changed += Refresh;
            addGoldButton?.onClick.AddListener(OpenStore);
            Refresh();
        }

        private static void OpenStore()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != SceneNames.Store)
                GameServices.Scenes?.Load(SceneNames.Store);
        }

        private void OnDisable()
        {
            if (subscribed != null) subscribed.Changed -= Refresh;
            subscribed = null;
            addGoldButton?.onClick.RemoveListener(OpenStore);
        }

        /// <summary>Cập nhật số Gold.</summary>
        public void Refresh()
        {
            if (goldText != null) goldText.text = (GameServices.Progress?.Gold ?? 0).ToString();
        }
    }
}
