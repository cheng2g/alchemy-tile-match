using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Thanh trên cùng: hiển thị Gold và tự cập nhật khi tiến trình thay đổi.</summary>
    public sealed class TopBarView : MonoBehaviour
    {
        [SerializeField] private Text goldText;

        private PlayerProgress subscribed;

        private void OnEnable()
        {
            GameServices.EnsureInitialized();
            subscribed = GameServices.Progress;
            if (subscribed != null) subscribed.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (subscribed != null) subscribed.Changed -= Refresh;
            subscribed = null;
        }

        /// <summary>Cập nhật số Gold.</summary>
        public void Refresh()
        {
            if (goldText != null) goldText.text = "Gold: " + (GameServices.Progress?.Gold ?? 0);
        }
    }
}
