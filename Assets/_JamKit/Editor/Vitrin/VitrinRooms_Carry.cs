using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase room for carrying, throwing, pushing and sockets.</summary>
public static class VitrinRooms_Carry
{
    [VitrinRoom(35, "TAŞI · FIRLAT · YERLEŞTİR\nE: al / bırak / yerleştir · sol tık: fırlat · ağır kasayı yürüyerek it")]
    public static void Room_Tasi(VitrinContext ctx)
    {
        // Two batteries into two sockets: a counter raises the gate when both are in.
        ctx.Box("Masa_Pil", new Vector3(-5f, 0.45f, -4f), new Vector3(1.4f, 0.9f, 0.8f), "M_LVL_Metal");
        for (int i = 0; i < 2; i++)
            Prop(ctx, "Pil_" + (i + 1), PrimitiveType.Cylinder, new Vector3(-5.35f + i * 0.7f, 1.06f, -4f), new Vector3(0.16f, 0.15f, 0.16f), 1.5f, "M_LVL_Tirmanma", "Pil", "Pili al");
        ctx.Label("Piller", new Vector3(-5f, 1.9f, -4.4f), 0f, 0.05f);

        ctx.Box("Pano", new Vector3(-5.5f, 1.2f, 3.3f), new Vector3(2.4f, 2.4f, 0.2f), "M_LVL_Pervaz");
        var counter = new GameObject("Pil_Sayaci").AddComponent<Counter>();
        counter.transform.SetParent(ctx.Root, false);
        counter.target = 2;
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = new Vector3(-6.1f + i * 1.2f, 1.25f, 3.05f);
            ctx.Box("Yuva_Cerceve_" + (i + 1), at + new Vector3(0f, -0.2f, 0.05f), new Vector3(0.36f, 0.06f, 0.3f), "M_LVL_Metal");
            var slot = new GameObject("Yuva_" + (i + 1)).AddComponent<Socket>();
            slot.transform.SetParent(ctx.Root, false);
            slot.transform.localPosition = at;
            slot.acceptKey = "Pil";
            slot.radius = 0.35f;
            slot.insertSound = JamKitAudioSetup.Cue("Silah_Doldur");
            slot.removeSound = JamKitAudioSetup.Cue("Silah_Bos");
            UnityEventTools.AddPersistentListener(slot.onFilled, counter.Add);
        }
        Door gate = Gate(ctx, "Kapi_Pil", new Vector3(-5.5f, 0f, 5.2f));
        UnityEventTools.AddPersistentListener(counter.onReached, gate.Open);
        var cheer = counter.gameObject.AddComponent<Feedback>();
        cheer.sound = JamKitAudioSetup.Cue("Gorev_Tamam");
        cheer.vfx = VfxKind.Confetti;
        cheer.transform.localPosition = new Vector3(-5.5f, 1.5f, 4.5f);
        UnityEventTools.AddPersistentListener(counter.onReached, cheer.Play);
        ctx.Label("İki pili yuvalara tak: kapı açılır", new Vector3(-5.5f, 2.9f, 3.15f), 0f, 0.045f);

        // A carryable crate for the pressure plate, which holds the second gate open.
        Prop(ctx, "Kasa_Orta", PrimitiveType.Cube, new Vector3(1.5f, 0.35f, -4f), new Vector3(0.7f, 0.7f, 0.7f), 25f, "M_LVL_Esya", "", "Kasayı al");
        ctx.Label("Kasa (25 kg)", new Vector3(1.5f, 1.3f, -4.4f), 0f, 0.045f);
        var plateRoot = new GameObject("Plaka_Kasa");
        plateRoot.transform.SetParent(ctx.Root, false);
        plateRoot.transform.localPosition = new Vector3(5f, 0.1f, 2.5f);
        plateRoot.AddComponent<BoxCollider>().size = new Vector3(1.4f, 0.4f, 1.4f);
        GameObject plateVisual = ctx.Box("Gorsel", Vector3.zero, new Vector3(1.2f, 0.1f, 1.2f), "M_LVL_Tirmanma", plateRoot.transform);
        Object.DestroyImmediate(plateVisual.GetComponent<Collider>());
        var plate = plateRoot.AddComponent<PressurePlate>();
        plate.player = false;
        plate.minimumMass = 10f;
        plate.visual = plateVisual.transform;
        plate.sound = JamKitAudioSetup.Cue("Kapi");
        Door gate2 = Gate(ctx, "Kapi_Plaka", new Vector3(5f, 0f, 5.2f));
        UnityEventTools.AddPersistentListener(plate.onPressed, gate2.Open);
        UnityEventTools.AddPersistentListener(plate.onReleased, gate2.Close);
        ctx.Label("Plaka yalnız ağır nesneyle basılır", new Vector3(5f, 1.4f, 2f), 0f, 0.045f);

        // Too heavy to lift: walk into it to push it.
        Prop(ctx, "Kasa_Agir", PrimitiveType.Cube, new Vector3(0f, 0.6f, 1.5f), new Vector3(1.2f, 1.2f, 1.2f), 80f, "M_LVL_SiperYuksek", "", "Al");
        ctx.Label("Çok ağır (80 kg): it", new Vector3(0f, 1.6f, 0.8f), 0f, 0.045f);

        // Light boxes to throw at a practice dummy.
        for (int i = 0; i < 3; i++)
            Prop(ctx, "Kutu_" + (i + 1), PrimitiveType.Cube, new Vector3(3.6f + i * 0.5f, 0.15f, -6f), new Vector3(0.3f, 0.3f, 0.3f), 2f, "M_LVL_Esya", "", "Al");
        ctx.Label("Fırlat", new Vector3(4.1f, 1f, -6.4f), 0f, 0.045f);
        Dummy(ctx, new Vector3(6.3f, 0f, -1f));
    }

    private static GameObject Prop(VitrinContext ctx, string name, PrimitiveType shape, Vector3 position, Vector3 scale, float mass,
        string material, string key, string prompt)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = name;
        go.transform.SetParent(ctx.Root, false);
        go.transform.localPosition = position;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = VitrinContext.Mat(material);
        var body = go.AddComponent<Rigidbody>();
        body.mass = mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var carry = go.AddComponent<Carryable>();
        carry.key = key;
        carry.prompt = prompt;
        return go;
    }

    private static Door Gate(VitrinContext ctx, string name, Vector3 position)
    {
        var root = new GameObject(name);
        root.transform.SetParent(ctx.Root, false);
        root.transform.localPosition = position;
        ctx.Box("Kanat", new Vector3(0f, 1.2f, 0f), new Vector3(2.2f, 2.4f, 0.12f), "M_LVL_Tehlike", root.transform);
        var door = root.AddComponent<Door>();
        door.motion = DoorMotion.Sliding;
        door.slideOffset = new Vector3(0f, 2.3f, 0f);
        door.interactable = false;
        door.panel = root.transform.GetChild(0);
        door.openSound = door.closeSound = JamKitAudioSetup.Cue("Kapi");
        ctx.Box("Odul_" + name, position + new Vector3(0f, 0.3f, 1.2f), new Vector3(0.6f, 0.6f, 0.6f), "M_LVL_Tirmanma");
        return door;
    }

    private static void Dummy(VitrinContext ctx, Vector3 position)
    {
        var target = new GameObject("Hedef_Firlatma");
        target.transform.SetParent(ctx.Root, false);
        target.transform.localPosition = position;
        target.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        target.layer = GameLayers.Enemy;
        Transform pivot = new GameObject("Mentese").transform;
        pivot.SetParent(target.transform, false);
        GameObject body = ctx.Box("Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 1.3f, 0.2f), "M_LVL_SiperYuksek", pivot);
        body.layer = GameLayers.Enemy;
        target.AddComponent<Health>().maximum = 30f;
        target.AddComponent<TargetDummy>().visual = pivot;
    }
}
