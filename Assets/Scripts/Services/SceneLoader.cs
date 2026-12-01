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

        /// <summary>Scene mà màn Loading (scene Boot) sẽ nạp tiếp; null = MainMenu như lúc mở game.</summary>
        private string pendingAfterLoading;

        /// <summary>
        /// Chuyển sang scene đích qua màn Loading (scene Boot hiện thanh tiến trình rồi nạp scene đích).
        /// Dùng khi bấm Play vào Level (người dùng yêu cầu 01/12/2026).
        /// </summary>
        public bool LoadWithLoadingScreen(string sceneName)
        {
            if (IsLoading || !Application.CanStreamedLevelBeLoaded(sceneName)) return Load(sceneName); // để Load báo lỗi
            pendingAfterLoading = sceneName;
            if (Load(SceneNames.Boot)) return true;
            pendingAfterLoading = null;
            return false;
        }

        /// <summary>Màn Loading lấy scene cần nạp tiếp (một lần); null nếu không có (mở game).</summary>
        public string TakeSceneAfterLoading()
        {
            string scene = pendingAfterLoading;
            pendingAfterLoading = null;
            return scene;
        }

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
