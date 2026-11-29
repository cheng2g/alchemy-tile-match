using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AlchemyTileMatch
{
    /// <summary>Chuyển scene. Chặn yêu cầu chuyển mới khi đang chuyển, báo lỗi nếu scene chưa có trong Build Settings.</summary>
    public sealed class SceneLoader
    {
        /// <summary>Đang có một lần chuyển scene chưa xong.</summary>
        public bool IsLoading { get; private set; }

        /// <summary>Phát ra khi bắt đầu chuyển scene, kèm tên scene đích.</summary>
        public event Action<string> LoadStarted;

        /// <summary>Chuyển sang scene theo tên. Trả về false nếu không thể chuyển.</summary>
        public bool Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneLoader] Tên scene rỗng.");
                return false;
            }
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneLoader] Đang chuyển scene, bỏ qua yêu cầu mở '{sceneName}'.");
                return false;
            }
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' chưa có trong Build Settings. " +
                               "Chạy menu Tools > Alchemy Tile Match > Build Scenes.");
                return false;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (operation == null)
            {
                Debug.LogError($"[SceneLoader] Không mở được scene '{sceneName}'.");
                return false;
            }

            IsLoading = true;
            operation.completed += _ => IsLoading = false;
            LoadStarted?.Invoke(sceneName);
            return true;
        }
    }
}
