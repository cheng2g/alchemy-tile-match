using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Scene Boot = màn Loading (Figma "02 / Loading"): khởi tạo dịch vụ, nạp MainMenu ở nền và hiện thanh tiến trình.
    /// Hiện tối thiểu minDuration giây để người chơi thấy màn Loading.
    /// </summary>
    public sealed class BootController : MonoBehaviour
    {
        [SerializeField] private string nextScene = SceneNames.MainMenu;
        /// <summary>Phần chạy của thanh Loading (ảnh 9-slice), kéo dài theo tiến trình.</summary>
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private Text progressText;
        [SerializeField, Min(0f)] private float minDuration = 1.2f;

        /// <summary>
        /// Chiều rộng phần chạy (px Figma, gồm quầng sáng 10 px mỗi bên, đặt tại x = 18 trong khung 741): 0% chỉ còn hai đầu bo.
        /// 100% lấp kín rãnh trong của khung (x 28 → 713) = 705. Số 465 trong Figma là lúc 65%, không phải lúc đầy (sửa 01/12/2026).
        /// </summary>
        private const float EmptyWidth = 61f;
        private const float FullWidth = 705f;

        private IEnumerator Start()
        {
            GameServices.EnsureInitialized();
            // Màn Loading cũng dùng khi bấm Play vào Level: khi đó nạp scene được yêu cầu thay vì MainMenu.
            string requested = GameServices.Scenes?.TakeSceneAfterLoading();
            if (!string.IsNullOrEmpty(requested)) nextScene = requested;
            if (!Application.CanStreamedLevelBeLoaded(nextScene))
            {
                Debug.LogError($"[Boot] Scene '{nextScene}' chưa có trong Build Settings.");
                yield break;
            }

            AsyncOperation operation = SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Single);
            if (operation == null) yield break;
            operation.allowSceneActivation = false;

            float start = Time.realtimeSinceStartup;
            float shown = 0f;
            while (true)
            {
                float loaded = Mathf.Clamp01(operation.progress / 0.9f);
                float timed = minDuration > 0f ? Mathf.Clamp01((Time.realtimeSinceStartup - start) / minDuration) : 1f;
                shown = Mathf.MoveTowards(shown, Mathf.Min(loaded, timed), Time.unscaledDeltaTime * 2f);
                SetProgress(shown);
                if (loaded >= 1f && timed >= 1f && shown >= 0.999f) break;
                yield return null;
            }
            SetProgress(1f);
            operation.allowSceneActivation = true;
        }

        private void SetProgress(float value)
        {
            if (progressFill != null)
            {
                progressFill.gameObject.SetActive(value > 0.001f);
                float width = Mathf.Lerp(EmptyWidth, FullWidth, value) * NavigationBarView.FigmaScale;
                progressFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            }
            if (progressText != null) progressText.text = $"Đang tải... {Mathf.RoundToInt(value * 100f)}%";
        }
    }
}
