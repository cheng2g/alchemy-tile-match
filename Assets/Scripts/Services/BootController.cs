using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>Đặt trong scene Boot: đảm bảo dịch vụ đã khởi tạo rồi chuyển sang MainMenu.</summary>
    public sealed class BootController : MonoBehaviour
    {
        [SerializeField] private string nextScene = SceneNames.MainMenu;

        /// <summary>Chạy ở frame đầu tiên của scene Boot.</summary>
        private void Start()
        {
            GameServices.EnsureInitialized();
            GameServices.Scenes.Load(nextScene);
        }
    }
}
