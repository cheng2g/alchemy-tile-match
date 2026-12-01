using System;
using System.Collections;
using UnityEngine;

namespace AlchemyTileMatch
{
    /// <summary>
    /// Coroutine tween dùng chung (thay cho package tween, docs/ANIMATION_SPEC.md mục 0 và 2).
    /// Chạy theo Time.unscaledDeltaTime nên vẫn chạy khi Time.timeScale = 0.
    /// Coroutine gắn với MonoBehaviour gọi StartCoroutine: object bị hủy hoặc tắt thì tween tự dừng.
    /// </summary>
    public static class Tween
    {
        /// <summary>
        /// Chạy trong duration giây: mỗi frame gọi onUpdate(t) với t từ 0 → 1 (chưa ease, tự áp Ease trong onUpdate),
        /// frame cuối luôn gọi onUpdate(1) rồi onComplete. duration ≤ 0 thì nhảy thẳng tới cuối.
        /// </summary>
        public static IEnumerator Run(float duration, Action<float> onUpdate, Action onComplete = null)
        {
            if (duration > 0f)
            {
                float time = 0f;
                while (time < duration)
                {
                    onUpdate?.Invoke(time / duration);
                    yield return null;
                    time += Time.unscaledDeltaTime;
                }
            }
            onUpdate?.Invoke(1f);
            onComplete?.Invoke();
        }

        /// <summary>Chờ seconds giây theo thời gian thật (không bị Time.timeScale ảnh hưởng), không cấp phát object chờ.</summary>
        public static IEnumerator Wait(float seconds)
        {
            float time = 0f;
            while (time < seconds)
            {
                yield return null;
                time += Time.unscaledDeltaTime;
            }
        }
    }
}
