using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Full-screen colour flash (damage, pickup, win). Creates its own overlay canvas on first use.</summary>
public static class ScreenFlash
{
    private static Image image;
    private static Coroutine routine;

    public static void Flash(Color color, float duration = 0.25f)
    {
        Image target = Overlay;
        if (target == null) return;
        FeelHost.Cancel(routine);
        routine = FeelHost.Run(Fade(target, color, duration));
    }

    private static IEnumerator Fade(Image target, Color color, float duration)
    {
        float start = color.a;
        yield return Ease.Tween(duration, t =>
        {
            color.a = Mathf.Lerp(start, 0f, t);
            target.color = color;
        });
        routine = null;
    }

    private static Image Overlay
    {
        get
        {
            if (image != null || !Application.isPlaying) return image;
            var go = new GameObject("[ScreenFlash]");
            Object.DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var child = new GameObject("Renk", typeof(RectTransform));
            child.transform.SetParent(go.transform, false);
            image = child.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = Color.clear;
            var rect = (RectTransform)child.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return image;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        image = null;
        routine = null;
    }
}
