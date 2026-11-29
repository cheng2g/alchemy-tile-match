using UnityEngine;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>Gắn vào Button: bấm thì chuyển sang scene chỉ định (dùng tên trong SceneNames).</summary>
    [RequireComponent(typeof(Button))]
    public sealed class SceneNavigationButton : MonoBehaviour
    {
        [SerializeField] private string targetScene;

        private Button button;

        /// <summary>Tên scene đích (Editor script dùng để gán khi dựng scene).</summary>
        public string TargetScene
        {
            get => targetScene;
            set => targetScene = value;
        }

        /// <summary>Đăng ký sự kiện bấm nút.</summary>
        private void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(HandleClick);
        }

        /// <summary>Gỡ sự kiện để không giữ tham chiếu thừa.</summary>
        private void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(HandleClick);
        }

        /// <summary>Chuyển scene khi bấm.</summary>
        private void HandleClick()
        {
            GameServices.EnsureInitialized();
            GameServices.Scenes.Load(targetScene);
        }
    }
}
