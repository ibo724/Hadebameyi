using UnityEngine;

/// <summary>Persistent parent for pooled effects and decals; ticks their fades.</summary>
public sealed class VfxHost : MonoBehaviour
{
    private static VfxHost instance;

    public static Transform Root
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("[Vfx]");
                if (Application.isPlaying) DontDestroyOnLoad(go);
                instance = go.AddComponent<VfxHost>();
            }
            return instance.transform;
        }
    }

    private void Update()
    {
        Vfx.Tick();
        Decals.Tick();
        Gore.Tick();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
