using System;
using System.Collections;
using UnityEngine;

/// <summary>Easing curves (t in 0..1) and a coroutine tween that runs on unscaled time by default.</summary>
public static class Ease
{
    public static float Linear(float t) => Mathf.Clamp01(t);
    public static float OutCubic(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }
    public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(t)) - 1f) * 0.5f;

    public static float OutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    public static float OutElastic(float t)
    {
        t = Mathf.Clamp01(t);
        if (t == 0f || t == 1f) return t;
        const float c4 = 2f * Mathf.PI / 3f;
        return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
    }

    /// <summary>Calls apply(eased 0..1) every frame for 'duration' seconds, then apply(1).</summary>
    public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease = null, bool unscaled = true)
    {
        ease = ease ?? OutCubic;
        if (duration > 0f)
        {
            for (float t = 0f; t < 1f; t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) / duration)
            {
                apply(ease(t));
                yield return null;
            }
        }
        apply(1f);
    }
}
