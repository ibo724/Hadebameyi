using System.Collections;
using UnityEngine;

/// <summary>Hidden persistent object that runs coroutines for static feel helpers.</summary>
public sealed class FeelHost : MonoBehaviour
{
    private static FeelHost instance;

    public static FeelHost Instance
    {
        get
        {
            if (instance == null && Application.isPlaying)
            {
                var go = new GameObject("[FeelHost]");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<FeelHost>();
            }
            return instance;
        }
    }

    public static Coroutine Run(IEnumerator routine) => Instance != null ? Instance.StartCoroutine(routine) : null;

    public static void Cancel(Coroutine routine)
    {
        if (routine != null && instance != null) instance.StopCoroutine(routine);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
