using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Lightweight UI particles for the placeholder prototype. They never receive input.
public sealed class PrototypeVisualEffects : MonoBehaviour
{
    private RectTransform layer;

    public void SetLayer(RectTransform target)
    {
        Clear();
        layer = target;
    }

    public void Clear()
    {
        StopAllCoroutines();
        if (layer == null) return;
        for (int i = layer.childCount - 1; i >= 0; i--)
            Destroy(layer.GetChild(i).gameObject);
    }

    public void Burst(RectTransform target, Color color, int count = 9)
    {
        if (target == null) return;
        Burst(target.TransformPoint(target.rect.center), color, count);
    }

    public void Burst(Vector3 worldPosition, Color color, int count = 9)
    {
        if (layer == null) return;
        StartCoroutine(AnimateBurst(layer.InverseTransformPoint(worldPosition), color,
            Mathf.Clamp(count, 1, 16)));
    }

    private IEnumerator AnimateBurst(Vector2 origin, Color color, int count)
    {
        var rects = new RectTransform[count];
        var images = new Image[count];
        var directions = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            var particle = new GameObject("Spark " + i,
                typeof(RectTransform), typeof(Image));
            particle.transform.SetParent(layer, false);
            RectTransform rect = particle.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * (12f + (i % 3) * 5f);
            rect.anchoredPosition = origin;
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image image = particle.GetComponent<Image>();
            image.raycastTarget = false;
            image.color = color;
            float angle = 2f * Mathf.PI * i / count;
            directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                (75f + (i % 3) * 22f);
            rects[i] = rect;
            images[i] = image;
        }

        float elapsed = 0f;
        const float duration = 0.38f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float travel = 1f - (1f - t) * (1f - t);
            for (int i = 0; i < count; i++)
            {
                rects[i].anchoredPosition = origin + directions[i] * travel;
                rects[i].localScale = Vector3.one * (1f - 0.7f * t);
                Color faded = color;
                faded.a *= 1f - t;
                images[i].color = faded;
            }
            yield return null;
        }
        for (int i = 0; i < count; i++) Destroy(rects[i].gameObject);
    }
}
