using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase rooms for doors, switches, logic, code locks, objectives and hazard volumes.</summary>
public static class VitrinRooms_Puzzle
{
    private const string ItemFolder = "Assets/_JamKit/Items";

    public static ItemDefinition Item(string file, string displayName)
    {
        JamKitEditorUtil.EnsureFolder(ItemFolder);
        string path = $"{ItemFolder}/{file}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (item != null) return item;
        item = ScriptableObject.CreateInstance<ItemDefinition>();
        item.displayName = displayName;
        AssetDatabase.CreateAsset(item, path);
        return item;
    }

    private static GameSignal Signal(string file)
    {
        string path = $"Assets/_JamKit/Vitrin/{file}.asset";
        var signal = AssetDatabase.LoadAssetAtPath<GameSignal>(path);
        if (signal != null) return signal;
        signal = ScriptableObject.CreateInstance<GameSignal>();
        AssetDatabase.CreateAsset(signal, path);
        return signal;
    }

    [VitrinRoom(30, "BULMACA\nKartlı kapı · şalter + plaka (VE) · şifreli kilit · görev zinciri")]
    public static void Room_Bulmaca(VitrinContext ctx)
    {
        ItemDefinition card = Item("ITM_Kart_Kirmizi", "Kırmızı anahtar kartı");

        // Keycard on a pedestal (press E to take).
        ctx.Box("Kaide_Kart", new Vector3(-3f, 0.5f, -4f), new Vector3(0.8f, 1f, 0.8f), "M_LVL_Metal");
        var cardRoot = new GameObject("Kart_Kirmizi");
        cardRoot.transform.SetParent(ctx.Root, false);
        cardRoot.transform.localPosition = new Vector3(-3f, 1.25f, -4f);
        GameObject cardVisual = ctx.Box("Gorsel", Vector3.zero, new Vector3(0.35f, 0.04f, 0.22f), "M_LVL_Tehlike", cardRoot.transform);
        Object.DestroyImmediate(cardVisual.GetComponent<Collider>());
        var cardCollider = cardRoot.AddComponent<BoxCollider>();
        cardCollider.size = new Vector3(0.5f, 0.3f, 0.4f);
        var pickup = cardRoot.AddComponent<Pickup>();
        pickup.kind = PickupKind.Item;
        pickup.item = card;
        pickup.collectOnTouch = false;
        pickup.sound = JamKitAudioSetup.Cue("Toplama");
        ctx.Label("Kart", new Vector3(-3f, 2f, -4.4f));

        // Closet A (left) behind a hinged door that needs the card.
        Door doorA = Closet(ctx, "Dolap_Sol", -1f, DoorMotion.Hinged, 1.5f, out TriggerVolume insideA);
        doorA.requiredItem = card;
        ctx.Label("Kartlı kapı", new Vector3(-4.9f, 3f, 3f), -90f);

        // Closet B (right) behind a sliding door: switch AND pressure plate.
        Door doorB = Closet(ctx, "Dolap_Sag", 1f, DoorMotion.Sliding, 2f, out _);
        doorB.interactable = false;
        var gateObject = new GameObject("Mantik_VE");
        gateObject.transform.SetParent(ctx.Root, false);
        var gate = gateObject.AddComponent<LogicGate>();
        gate.mode = LogicMode.And;
        gate.inputCount = 2;
        UnityEventTools.AddPersistentListener(gate.onTrue, doorB.Open);
        UnityEventTools.AddPersistentListener(gate.onFalse, doorB.Close);

        ctx.Box("Salter_Kaide", new Vector3(2f, 0.6f, -5f), new Vector3(0.5f, 1.2f, 0.3f), "M_LVL_Metal");
        var lever = new GameObject("Salter");
        lever.transform.SetParent(ctx.Root, false);
        lever.transform.localPosition = new Vector3(2f, 1.25f, -5f);
        var leverCollider = lever.AddComponent<BoxCollider>();
        leverCollider.size = new Vector3(0.4f, 0.6f, 0.5f);
        var handle = ctx.Box("Kol", new Vector3(0f, 0.25f, 0f), new Vector3(0.08f, 0.5f, 0.08f), "M_LVL_Tirmanma", lever.transform).transform;
        Object.DestroyImmediate(handle.GetComponent<Collider>());
        var sw = lever.AddComponent<Switch>();
        sw.handle = handle;
        sw.sound = JamKitAudioSetup.Cue("Kapi");
        UnityEventTools.AddIntPersistentListener(sw.onTurnedOn, gate.InputOn, 0);
        UnityEventTools.AddIntPersistentListener(sw.onTurnedOff, gate.InputOff, 0);
        ctx.Label("Şalter", new Vector3(2f, 2.2f, -5.4f));

        var plateRoot = new GameObject("Plaka");
        plateRoot.transform.SetParent(ctx.Root, false);
        plateRoot.transform.localPosition = new Vector3(4.5f, 0.1f, -2f);
        var plateTrigger = plateRoot.AddComponent<BoxCollider>();
        plateTrigger.size = new Vector3(1.4f, 0.4f, 1.4f);
        GameObject plateVisual = ctx.Box("Gorsel", Vector3.zero, new Vector3(1.2f, 0.1f, 1.2f), "M_LVL_Tirmanma", plateRoot.transform);
        Object.DestroyImmediate(plateVisual.GetComponent<Collider>());
        var plate = plateRoot.AddComponent<PressurePlate>();
        plate.visual = plateVisual.transform;
        UnityEventTools.AddIntPersistentListener(plate.onPressed, gate.InputOn, 1);
        UnityEventTools.AddIntPersistentListener(plate.onReleased, gate.InputOff, 1);
        ctx.Label("Şalteri kaldır, sonra plakada dur", new Vector3(4f, 2.4f, -2.6f));

        // Code lock: three dials, code written on the wall.
        var lockRoot = new GameObject("Sifreli_Kilit");
        lockRoot.transform.SetParent(ctx.Root, false);
        lockRoot.transform.localPosition = new Vector3(0f, 0f, 6f);
        ctx.Box("Kaide", new Vector3(0f, 0.5f, 6f), new Vector3(2.6f, 1f, 0.8f), "M_LVL_Metal");
        var codeLock = lockRoot.AddComponent<CodeLock>();
        codeLock.code = "472";
        for (int i = 0; i < 3; i++)
        {
            GameObject dial = ctx.Box("Kadran_" + (i + 1), new Vector3(-0.8f + i * 0.8f, 1.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f), "M_LVL_Esya", lockRoot.transform);
            var d = dial.AddComponent<CodeDial>();
            d.clickSound = JamKitAudioSetup.Cue("Silah_Hazir");
            GameObject label = ctx.Label("0", new Vector3(-0.8f + i * 0.8f, 1.8f, 5.7f), 0f, 0.05f);
            d.label = label.GetComponent<TextMesh>();
        }
        ctx.Label("Şifre: 4 - 7 - 2", new Vector3(0f, 2.8f, 7.7f));
        GameSignal solved = Signal("SIG_Vitrin_Sifre");
        UnityEventTools.AddPersistentListener(codeLock.onSolved, solved.Raise);
        var feedback = lockRoot.AddComponent<Feedback>();
        feedback.shake = 0.3f;
        feedback.flashColor = new Color(1f, 0.9f, 0.6f, 0.25f);
        feedback.sound = JamKitAudioSetup.Cue("Gorev_Tamam");
        UnityEventTools.AddPersistentListener(codeLock.onSolved, feedback.Play);

        // Objective chain for this room (does not end the run).
        var objectives = new GameObject("Gorevler").AddComponent<ObjectiveSequence>();
        objectives.transform.SetParent(ctx.Root, false);
        objectives.winWhenDone = false;
        objectives.stepSound = JamKitAudioSetup.Cue("Gorev_Tamam");
        objectives.steps = new[]
        {
            new ObjectiveSequence.Step { text = "Bulmaca odasında kırmızı kartı al", kind = ObjectiveKind.Collect, item = card, marker = cardRoot.transform },
            new ObjectiveSequence.Step { text = "Kartla sol dolaba gir", kind = ObjectiveKind.ReachArea, area = insideA },
            new ObjectiveSequence.Step { text = "Şifreli kilidi çöz", kind = ObjectiveKind.Signal, signal = solved, marker = lockRoot.transform },
        };
    }

    /// <summary>A 3x3 m closet against a side wall (side -1 = left, +1 = right) with a door facing the room.</summary>
    private static Door Closet(VitrinContext ctx, string name, float side, DoorMotion motion, float doorWidth, out TriggerVolume inside)
    {
        var root = new GameObject(name).transform;
        root.SetParent(ctx.Root, false);
        float h = ctx.Half, wallX = side * (h - 3f), z0 = 1.5f, z1 = 4.5f, wall = 3.5f, t = 0.2f;
        ctx.Box("Kuzey", new Vector3(side * (h - 1.5f), wall * 0.5f, z1), new Vector3(3f, wall, t), "M_LVL_Duvar", root);
        ctx.Box("Guney", new Vector3(side * (h - 1.5f), wall * 0.5f, z0), new Vector3(3f, wall, t), "M_LVL_Duvar", root);
        float doorZ0 = 3f - doorWidth * 0.5f, doorZ1 = 3f + doorWidth * 0.5f;
        ctx.Box("Yan_1", new Vector3(wallX, wall * 0.5f, (z0 + doorZ0) * 0.5f), new Vector3(t, wall, doorZ0 - z0), "M_LVL_Duvar", root);
        ctx.Box("Yan_2", new Vector3(wallX, wall * 0.5f, (doorZ1 + z1) * 0.5f), new Vector3(t, wall, z1 - doorZ1), "M_LVL_Duvar", root);
        ctx.Box("Lento", new Vector3(wallX, (2.4f + wall) * 0.5f, 3f), new Vector3(t, wall - 2.4f, doorWidth), "M_LVL_Duvar", root);
        ctx.Box("Odul", new Vector3(side * (h - 1.2f), 0.4f, 3f), new Vector3(0.8f, 0.8f, 0.8f), "M_LVL_Tirmanma", root);

        var doorRoot = new GameObject("Kapi");
        doorRoot.transform.SetParent(root, false);
        var door = doorRoot.AddComponent<Door>();
        door.motion = motion;
        door.openSound = door.closeSound = JamKitAudioSetup.Cue("Kapi");
        door.lockedSound = JamKitAudioSetup.Cue("Silah_Bos");
        if (motion == DoorMotion.Hinged)
        {
            doorRoot.transform.localPosition = new Vector3(wallX, 0f, doorZ0);
            doorRoot.transform.localRotation = Quaternion.Euler(0f, side < 0f ? 90f : -90f, 0f);
            ctx.Box("Kanat", new Vector3(side < 0f ? -doorWidth * 0.5f : doorWidth * 0.5f, 1.2f, 0f), new Vector3(doorWidth, 2.4f, 0.08f), "M_LVL_Pervaz", doorRoot.transform);
        }
        else
        {
            doorRoot.transform.localPosition = new Vector3(wallX, 0f, 3f);
            doorRoot.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            ctx.Box("Kanat", new Vector3(0f, 1.2f, 0f), new Vector3(doorWidth, 2.4f, 0.08f), "M_LVL_Pervaz", doorRoot.transform);
            door.slideOffset = new Vector3(doorWidth + 0.05f, 0f, 0f);
        }
        door.panel = doorRoot.transform.GetChild(0);

        var area = new GameObject("Ic_Alan");
        area.transform.SetParent(root, false);
        area.transform.localPosition = new Vector3(side * (h - 1.5f), 1f, 3f);
        area.AddComponent<BoxCollider>().size = new Vector3(2.4f, 2f, 2.4f);
        inside = area.AddComponent<TriggerVolume>();
        return door;
    }

    [VitrinRoom(40, "TEHLİKELER\nKontrol noktası · ateş zemini · can paketi · ölüm alanı")]
    public static void Room_Tehlike(VitrinContext ctx)
    {
        Volume<CheckpointVolume>(ctx, "Kontrol_Noktasi", new Vector3(0f, 1.5f, -6f), new Vector3(4f, 3f, 2f));
        ctx.Label("Kontrol noktası", new Vector3(0f, 3f, -6.8f));

        GameObject fireFloor = ctx.Box("Ates_Zemini", new Vector3(-4f, 0.01f, 0f), new Vector3(4f, 0.02f, 4f), "M_LVL_Tehlike");
        Object.DestroyImmediate(fireFloor.GetComponent<Collider>());
        var fire = Volume<DamageZone>(ctx, "Ates", new Vector3(-4f, 0.75f, 0f), new Vector3(4f, 1.5f, 4f));
        fire.damagePerSecond = 25f;
        ctx.Label("Ateş: saniyede 25", new Vector3(-4f, 2.2f, -2.2f));

        var healthPack = new GameObject("Can_Paketi");
        healthPack.transform.SetParent(ctx.Root, false);
        healthPack.transform.localPosition = new Vector3(-4f, 0.6f, 4f);
        GameObject packVisual = ctx.Box("Gorsel", Vector3.zero, new Vector3(0.45f, 0.3f, 0.45f), "M_LVL_Bitki", healthPack.transform);
        Object.DestroyImmediate(packVisual.GetComponent<Collider>());
        healthPack.AddComponent<SphereCollider>().radius = 0.6f;
        var pack = healthPack.AddComponent<Pickup>();
        pack.kind = PickupKind.Health;
        pack.healAmount = 35f;
        pack.respawnSeconds = 10f;
        pack.sound = JamKitAudioSetup.Cue("Toplama");
        ctx.Label("Can +35 (10 sn'de yeniden çıkar)", new Vector3(-4f, 2f, 3.6f));

        GameObject lava = ctx.Box("Olum_Zemini", new Vector3(4.5f, 0.01f, 2f), new Vector3(3f, 0.02f, 3f), "M_LVL_Pervaz");
        Object.DestroyImmediate(lava.GetComponent<Collider>());
        Volume<KillVolume>(ctx, "Olum", new Vector3(4.5f, 0.5f, 2f), new Vector3(3f, 1f, 3f));
        ctx.Label("Ölüm alanı: kontrol noktasında yeniden doğarsın", new Vector3(4.5f, 2.2f, 0.3f));
    }

    private static T Volume<T>(VitrinContext ctx, string name, Vector3 center, Vector3 size) where T : TriggerVolume
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Root, false);
        go.transform.localPosition = center;
        go.AddComponent<BoxCollider>().size = size;
        return go.AddComponent<T>();
    }
}
