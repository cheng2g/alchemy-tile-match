using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// GameObject tồn tại suốt game (DontDestroyOnLoad) do GameServices tạo.
    /// Ghi save khi ứng dụng bị đưa xuống nền hoặc thoát.
    /// </summary>
    public sealed class GameServicesHost : MonoBehaviour
    {
        /// <summary>Trên mobile: ghi save khi người chơi rời ứng dụng.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused) GameServices.Save?.Save();
        }

        /// <summary>Ghi save khi thoát game.</summary>
        private void OnApplicationQuit() => GameServices.Save?.Save();
    }
}
