using UnityEngine;

/// <summary>
/// The player's flashlight on F: a soft-shadowed spot light that lags slightly behind the view.
/// Optional battery that drains while on, flickers and dims when low, and refills from battery
/// pickups. Can start missing (found as a pickup). Flicker(seconds) for scripted scares.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMotor))]
[AddComponentMenu("Hadebameyi/Oyuncu/Fener")]
public sealed class Flashlight : MonoBehaviour
{
    [Tooltip("Başta oyuncuda fener var. Kapalıysa 'Fener' toplanabiliriyle bulunur.")] public bool owned = true;
    [Tooltip("Oyun açıldığında yanık mı?")] public bool startOn;
    [Min(0.1f)] public float intensity = 40f;
    [Min(1f)] public float range = 25f;
    [Range(10f, 120f)] public float angle = 60f;
    public Color color = new Color(1f, 0.94f, 0.82f);
    public bool shadows = true;

    [Header("Pil")]
    [Tooltip("Kapalıysa pil hiç bitmez.")] public bool usesBattery = true;
    [Min(1f), Tooltip("Dolu pille kaç saniye yanar.")] public float batterySeconds = 150f;
    [Range(0f, 1f), Tooltip("Bu oranın altında fener titrer ve kısılır.")] public float lowBattery = 0.2f;
    public SoundCue toggleSound;

    public static Flashlight Current { get; private set; }
    public bool On { get; private set; }
    /// <summary>0..1 battery charge.</summary>
    public float Charge { get; private set; } = 1f;

    private Light spot;
    private Transform follow;
    private PlayerMotor motor;
    private float flickerUntil;
    private float noiseSeed;

    private void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        noiseSeed = Random.value * 100f;
    }

    private void OnEnable() => Current = this;
    private void OnDisable() { if (Current == this) Current = null; }

    private void Start()
    {
        follow = motor.ViewCamera != null ? motor.ViewCamera.transform : transform;
        var go = new GameObject("Fener_Isigi");
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(follow.position, follow.rotation);
        spot = go.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.range = range;
        spot.spotAngle = angle;
        spot.innerSpotAngle = angle * 0.45f;
        spot.color = color;
        spot.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        spot.shadowBias = 0.02f;
        spot.cullingMask = ~GameLayers.Bit(GameLayers.Viewmodel); // light the world, not the gun in hand
        spot.enabled = false;
        if (startOn && owned) SetOn(true); // never switch off what a pickup turned on before Start

    }

    /// <summary>Turns the flashlight on or off (refuses to turn on without one or with a flat battery).</summary>
    public void SetOn(bool on)
    {
        if (on && (!owned || (usesBattery && Charge <= 0f))) on = false;
        if (on == On) return;
        On = on;
        AudioService.Play2D(toggleSound);
    }

    public void Toggle()
    {
        if (!owned) return;
        if (!On && usesBattery && Charge <= 0f)
        {
            HudController.Toast("Fenerin pili bitti", 1.5f);
            AudioService.Play2D(toggleSound);
            return;
        }
        SetOn(!On);
    }

    /// <summary>Gives the player the flashlight (pickup).</summary>
    public void Give()
    {
        owned = true;
        Charge = Mathf.Max(Charge, 1f);
    }

    /// <summary>Adds battery (0..1 of a full battery). Returns false when already full.</summary>
    public bool AddCharge(float amount)
    {
        if (!usesBattery || Charge >= 0.999f) return false;
        Charge = Mathf.Clamp01(Charge + amount);
        return true;
    }

    /// <summary>Flickers hard for a while (scripted scare); the light stays on afterwards.</summary>
    public void Flicker(float seconds) => flickerUntil = Mathf.Max(flickerUntil, Time.time + seconds);

    private void Update()
    {
        if (spot == null) return;
        if (GameInput.FlashlightPressed && !motor.ExternalControl) Toggle();
        if (On && usesBattery)
        {
            Charge = Mathf.Max(0f, Charge - Time.deltaTime / batterySeconds);
            if (Charge <= 0f)
            {
                SetOn(false);
                HudController.Toast("Fenerin pili bitti", 1.5f);
            }
        }

        // The beam trails the view a little, which reads as a hand-held light.
        Transform t = spot.transform;
        t.position = follow.position + follow.right * 0.18f - follow.up * 0.12f;
        t.rotation = Quaternion.Slerp(t.rotation, follow.rotation, 1f - Mathf.Exp(-18f * Time.deltaTime));

        float level = Level(Time.time);
        spot.enabled = On && level > 0.02f;
        spot.intensity = intensity * level;
    }

    /// <summary>Brightness 0..1 from battery and flicker.</summary>
    private float Level(float time)
    {
        if (!On) return 0f;
        float level = 1f;
        if (usesBattery && Charge < lowBattery)
        {
            float low = Charge / Mathf.Max(0.01f, lowBattery);
            level = Mathf.Lerp(0.35f, 1f, low);
            // Short drop-outs that get more frequent as the battery empties.
            if (Mathf.PerlinNoise(noiseSeed, time * 6f) > 0.45f + 0.5f * low) level *= 0.15f;
        }
        if (time < flickerUntil && Mathf.PerlinNoise(noiseSeed + 7f, time * 18f) > 0.5f) level *= 0.05f;
        return level;
    }
}
