using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase room for the flashlight, a lighting zone and the light kit.</summary>
public static class VitrinRooms_Light
{
    [VitrinRoom(45, "IŞIK VE KARANLIK\nT: fener · içerisi karanlık · lambalar, alarm, karartma")]
    public static void Room_Isik(VitrinContext ctx)
    {
        // A roofed back part with a doorway: the dark "inside".
        ctx.Box("Tavan", new Vector3(0f, 3.6f, 3f), new Vector3(16f, 0.2f, 10f));
        ctx.Box("Ara_Duvar_Sol", new Vector3(-4.75f, 1.75f, -2f), new Vector3(6.5f, 3.5f, 0.25f));
        ctx.Box("Ara_Duvar_Sag", new Vector3(4.75f, 1.75f, -2f), new Vector3(6.5f, 3.5f, 0.25f));
        var dark = new GameObject("Karanlik_Bolge");
        dark.transform.SetParent(ctx.Root, false);
        dark.transform.localPosition = new Vector3(0f, 1.75f, 3f);
        dark.AddComponent<BoxCollider>().size = new Vector3(15.5f, 3.5f, 9.7f);
        dark.AddComponent<LightingZone>();
        ctx.Label("İçerisi karanlık: T ile feneri aç", new Vector3(0f, 2.9f, -2.2f), 0f, 0.05f);

        // A row of lamps that dies one by one when the player reaches the end.
        var row = new GameObject("Lamba_Dizisi").AddComponent<LightGroup>();
        row.transform.SetParent(ctx.Root, false);
        row.offSound = JamKitAudioSetup.Cue("Elektrik");
        var glows = new GameObject[4];
        for (int i = 0; i < 4; i++) glows[i] = Lamp(ctx, "Lamba_" + (i + 1), new Vector3(-4.5f, 3.2f, -0.5f + i * 2.2f), row.transform);
        row.litOnly = glows;
        var end = new GameObject("Tetik_Karartma");
        end.transform.SetParent(ctx.Root, false);
        end.transform.localPosition = new Vector3(-4.5f, 1.5f, 6.8f);
        end.AddComponent<BoxCollider>().size = new Vector3(3f, 3f, 1.6f);
        var trigger = end.AddComponent<TriggerVolume>();
        trigger.once = false;
        UnityEventTools.AddPersistentListener(trigger.onEnter, row.Blackout);
        ctx.Label("Sona yürü: ışıklar söner", new Vector3(-4.5f, 2.7f, 7.7f), 0f, 0.045f);
        Button(ctx, "Dugme_Isik", new Vector3(-7f, 0f, -0.8f), "Işıkları yak", out Interactable on);
        UnityEventTools.AddPersistentListener(on.onInteract, row.TurnOn);

        // A faulty lamp and a pattern lamp.
        GameObject faulty = Lamp(ctx, "Lamba_Arizali", new Vector3(3.5f, 3.2f, 0.5f), ctx.Root);
        var cut = faulty.transform.parent.GetComponentInChildren<Light>().gameObject.AddComponent<LightFlicker>();
        cut.style = FlickerStyle.Faulty;
        cut.litOnly = new[] { faulty };
        cut.cutSound = JamKitAudioSetup.Cue("Elektrik");
        ctx.Label("Arızalı", new Vector3(3.5f, 2.5f, 0.5f), 0f, 0.04f);
        GameObject soft = Lamp(ctx, "Lamba_Desen", new Vector3(3.5f, 3.2f, 3.5f), ctx.Root);
        var pattern = soft.transform.parent.GetComponentInChildren<Light>().gameObject.AddComponent<LightFlicker>();
        pattern.style = FlickerStyle.Pattern;
        pattern.litOnly = new[] { soft };
        ctx.Label("Desen: mmnmmommommnonmmonqnmmo", new Vector3(3.5f, 2.5f, 3.5f), 0f, 0.035f);

        // Rotating alarm beacon with a siren, switched by a button.
        ctx.Box("Alarm_Kaidesi", new Vector3(7.5f, 2.9f, 6f), new Vector3(0.3f, 0.3f, 0.3f), "M_LVL_Tehlike");
        var alarm = new GameObject("Alarm").AddComponent<AlarmLight>();
        alarm.transform.SetParent(ctx.Root, false);
        alarm.transform.localPosition = new Vector3(7.2f, 2.9f, 6f);
        alarm.siren = JamKitAudioSetup.Cue("Siren");
        Button(ctx, "Dugme_Alarm", new Vector3(6f, 0f, 2f), "Alarm", out Interactable alarmButton);
        UnityEventTools.AddPersistentListener(alarmButton.onInteract, alarm.Toggle);

        // A battery on a stand (taken only when the flashlight is not full).
        ctx.Box("Kaide_Pil", new Vector3(0f, 0.5f, 1f), new Vector3(0.6f, 1f, 0.6f), "M_LVL_Metal");
        var battery = new GameObject("Al_FenerPili");
        battery.transform.SetParent(ctx.Root, false);
        battery.transform.localPosition = new Vector3(0f, 1.2f, 1f);
        GameObject visual = ctx.Box("Gorsel", Vector3.zero, new Vector3(0.12f, 0.25f, 0.12f), "M_LVL_Tirmanma", battery.transform);
        Object.DestroyImmediate(visual.GetComponent<Collider>());
        battery.AddComponent<SphereCollider>().radius = 0.5f;
        var pickup = battery.AddComponent<Pickup>();
        pickup.kind = PickupKind.Battery;
        pickup.charge = 0.5f;
        pickup.respawnSeconds = 10f;
        pickup.sound = JamKitAudioSetup.Cue("Toplama");
        ctx.Label("Fener pili (pil azalınca alınır)", new Vector3(0f, 2.2f, 1.35f), 0f, 0.03f);
    }

    /// <summary>A ceiling lamp: a point light and a small glowing plate. Returns the plate.</summary>
    private static GameObject Lamp(VitrinContext ctx, string name, Vector3 position, Transform parent)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.position = ctx.Root.TransformPoint(position);
        var light = new GameObject("Isik").AddComponent<Light>();
        light.transform.SetParent(root, false);
        light.transform.localPosition = new Vector3(0f, -0.2f, 0f);
        light.type = LightType.Point;
        light.range = 6f;
        light.intensity = 2.5f;
        light.color = new Color(1f, 0.85f, 0.65f);
        light.shadows = LightShadows.None;
        GameObject glow = ctx.Box("Parilti", new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.06f, 0.5f), "M_LVL_Tirmanma", root);
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        return glow;
    }

    private static void Button(VitrinContext ctx, string name, Vector3 position, string prompt, out Interactable interactable)
    {
        ctx.Box("Kaide_" + name, position + new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.6f), "M_LVL_Metal");
        GameObject button = ctx.Box(name, position + new Vector3(0f, 1.1f, 0f), new Vector3(0.25f, 0.2f, 0.25f), "M_LVL_Tehlike");
        interactable = button.AddComponent<Interactable>();
        interactable.prompt = prompt;
        interactable.cooldown = 0.4f;
        ctx.Label(prompt, position + new Vector3(0f, 1.6f, -0.3f), 0f, 0.04f);
    }
}
