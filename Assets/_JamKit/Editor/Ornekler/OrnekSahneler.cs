using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One example scene per team discipline: game dev, level design, sound and music, art, UI and
/// playtesting. Each is a small playable area that shows how that role uses the kit, with boards
/// that say how it was built and which tool or menu to use. The scenes are generated: rebuild them
/// instead of editing; to experiment, copy one into Assets/_Game/Scenes/Sandbox.
/// </summary>
public static class OrnekSahneler
{
    public const string Folder = "Assets/_JamKit/Ornekler";
    private const string SignalFolder = Folder + "/Sinyaller";
    private const string Menu = "Tools/Hadebameyi/Örnek Sahneler/";

    public sealed class Definition
    {
        public string File, Title, Role, Summary, Atmosphere = "ATM_Gunduz";
        public Vector3 Spawn;
        public float Yaw;
        public string[] Weapons = { "WPN_Tabanca" };
        public Action<VitrinContext> Build;
    }

    public static readonly Definition[] All =
    {
        new Definition
        {
            File = "Ornek_Oynanis", Title = "OYNANIŞ", Role = "Game dev",
            Summary = "Kodsuz görev döngüsü: kartı al, kapıyı aç, arenayı temizle, çıkışa ulaş. Bağlantıları panolar anlatır.",
            Spawn = new Vector3(0f, 0f, -4f), Weapons = new[] { "WPN_Tabanca", "WPN_Taramali" }, Build = OrnekSahne_Oynanis.Build,
        },
        new Definition
        {
            File = "Ornek_LevelTasarim", Title = "LEVEL TASARIMI", Role = "Level designer",
            Summary = "Ölçü bahçesi, darboğaz koridor, siperli arena, yan yol, yüksek nokta ve düşman girişleri; Prefab Kütüphanesi ve AssetPack ile.",
            Spawn = new Vector3(0f, 0f, -6f), Weapons = new[] { "WPN_Tabanca", "WPN_Taramali", "WPN_Sniper" }, Build = OrnekSahne_LevelTasarim.Build,
        },
        new Definition
        {
            File = "Ornek_SesMuzik", Title = "SES VE MÜZİK", Role = "Ses ve müzik",
            Summary = "Zemin sesleri, ortam bölgeleri, ses tezgâhı (her sesi dünyada dinle), uzaklık testi, çatışmayla yükselen müzik.",
            Spawn = new Vector3(0f, 0f, -6f), Build = OrnekSahne_SesMuzik.Build,
        },
        new Definition
        {
            File = "Ornek_Sanat", Title = "GÖRSEL VE SANAT", Role = "Sanat",
            Summary = "Hazır modüller, AssetPack prop galerisi, greybox ile sanatın yan yana karşılaştırması, ışık ve karanlık, lekeler.",
            Spawn = new Vector3(0f, 0f, -8f), Atmosphere = "ATM_Alacakaranlik", Build = OrnekSahne_Sanat.Build,
        },
        new Definition
        {
            File = "Ornek_Arayuz", Title = "ARAYÜZ", Role = "UI",
            Summary = "HUD'un her parçası iş başında: etkileşim istemi, hedef ve işaret, bildirim ve altyazı, can ve hasar, silah arayüzü.",
            Spawn = new Vector3(0f, 0f, -4f), Build = OrnekSahne_Arayuz.Build,
        },
        new Definition
        {
            File = "Ornek_OyunTesti", Title = "OYUN TESTİ", Role = "Çaylak / QA",
            Summary = "Test parkuru: her istasyonda ne yapılacağı ve ne beklendiği yazar. Hata bulunca F8.",
            Spawn = new Vector3(0f, 0f, -4f), Weapons = new[] { "WPN_Tabanca", "WPN_Pompali" }, Build = OrnekSahne_OyunTesti.Build,
        },
        new Definition
        {
            File = "Ornek_Dusmanlar", Title = "DÜŞMANLAR", Role = "Yapay zeka",
            Summary = "On seçkin düşman türü: galeride yeteneği ve çaresi, düğmeyle arenaya gönder, karışık tim tarifleri.",
            Spawn = new Vector3(0f, 0f, -4f),
            Weapons = new[] { "WPN_Tabanca", "WPN_Taramali", "WPN_Pompali", "WPN_Magnum", "WPN_Sniper", "WPN_Roketatar" },
            Build = OrnekSahne_Dusmanlar.Build,
        },
        new Definition
        {
            File = "Ornek_Operasyon", Title = "OPERASYON", Role = "Level ornegi",
            Summary = "Seçkin timlere karşı baştan sona bir görev: her oda bir düşman türünü öğretir, sonunda karışık timlerle komuta merkezi.",
            Spawn = new Vector3(0f, 0f, -7f), Atmosphere = "ATM_Alacakaranlik",
            Weapons = new[] { "WPN_Tabanca", "WPN_Taramali", "WPN_Pompali" },
            Build = OrnekSahne_Operasyon.Build,
        },
    };

    public static string PathOf(Definition d) => $"{Folder}/{d.File}.unity";

    public static Definition Find(string file) => Array.Find(All, d => d.File == file);

    [MenuItem(Menu + "Oynanış (Game dev)", priority = 1)] private static void OpenOynanis() => Open("Ornek_Oynanis");
    [MenuItem(Menu + "Level tasarımı", priority = 2)] private static void OpenLevel() => Open("Ornek_LevelTasarim");
    [MenuItem(Menu + "Ses ve müzik", priority = 3)] private static void OpenSes() => Open("Ornek_SesMuzik");
    [MenuItem(Menu + "Görsel ve sanat", priority = 4)] private static void OpenSanat() => Open("Ornek_Sanat");
    [MenuItem(Menu + "Arayüz (UI)", priority = 5)] private static void OpenArayuz() => Open("Ornek_Arayuz");
    [MenuItem(Menu + "Oyun testi (çaylak, QA)", priority = 6)] private static void OpenTest() => Open("Ornek_OyunTesti");
    [MenuItem(Menu + "Düşmanlar (yapay zekâ)", priority = 7)] private static void OpenDusmanlar() => Open("Ornek_Dusmanlar");
    [MenuItem(Menu + "Operasyon (örnek level)", priority = 8)] private static void OpenOperasyon() => Open("Ornek_Operasyon");

    [MenuItem(Menu + "Hepsini yeniden kur", priority = 30)]
    public static void BuildAllMenu()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BuildAll();
    }

    public static void BuildAll()
    {
        foreach (Definition d in All) Build(d);
    }

    /// <summary>Opens the scene, building it first if it does not exist yet.</summary>
    public static void Open(string file)
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Definition d = Find(file);
        if (!System.IO.File.Exists(PathOf(d))) Build(d);
        else EditorSceneManager.OpenScene(PathOf(d));
    }

    public static Scene Build(Definition d)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        VitrinBuilder.SetupLighting();
        AtmospherePreset atmosphere = AtmosphereTools.Preset(d.Atmosphere);
        if (atmosphere != null) AtmosphereTools.Apply(atmosphere);

        new GameObject("Akis").AddComponent<GameLoop>();
        var spawn = new GameObject("OyuncuGirisi");
        spawn.transform.SetPositionAndRotation(d.Spawn, Quaternion.Euler(0f, d.Yaw, 0f));
        var playerSpawn = spawn.AddComponent<PlayerSpawn>();
        playerSpawn.playerPrefab = JamKitPlayerAssets.Prefab;
        playerSpawn.respawnAtCheckpoints = true;
        playerSpawn.startingWeapons = Array.ConvertAll(d.Weapons, JamKitWeaponAssets.Get);
        if (JamKitHudBuilder.Prefab != null) PrefabUtility.InstantiatePrefab(JamKitHudBuilder.Prefab);
        if (JamKitMenuBuilder.Prefab != null) PrefabUtility.InstantiatePrefab(JamKitMenuBuilder.Prefab);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(JamKitInputSetup.EventSystemPath) is GameObject es && es != null)
            PrefabUtility.InstantiatePrefab(es);

        var root = new GameObject("Ornek_" + d.Role.Replace(" ", "")).transform;
        var ctx = new VitrinContext(root, d.Title, true, true);
        d.Build(ctx);
        KitArt.Dress(root);

        JamKitEditorUtil.EnsureFolder(Folder);
        EditorSceneManager.SaveScene(scene, PathOf(d));
        try
        {
            LDNavTools.BakeActiveScene(true);
            LevelQuickTools.AutoAssignRoles();
            LevelQuickTools.GenerateCoverPoints();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"{d.File}: NavMesh / siper hazırlığı yapılamadı: {e.Message}");
        }
        EditorSceneManager.SaveScene(scene, PathOf(d));
        Debug.Log($"ORNEK_READY: {d.File}");
        return scene;
    }

    // ---- Building blocks ----

    /// <summary>A floor slab whose top is at y = 0 (or at the given height).</summary>
    public static GameObject Floor(VitrinContext ctx, string name, Vector3 center, Vector2 size, string material = "M_LVL_Zemin")
        => ctx.Box(name, center + new Vector3(0f, -0.1f, 0f), new Vector3(size.x, 0.2f, size.y), material);

    /// <summary>A straight wall from a to b (on the floor).</summary>
    public static GameObject Wall(VitrinContext ctx, string name, Vector3 a, Vector3 b, float height = 3.5f, string material = "M_LVL_Duvar", float thickness = 0.25f)
    {
        Vector3 along = b - a;
        GameObject wall = ctx.Box(name, (a + b) * 0.5f + Vector3.up * height * 0.5f, new Vector3(thickness, height, along.magnitude), material);
        wall.transform.localRotation = Quaternion.LookRotation(along.normalized);
        return wall;
    }

    /// <summary>A wall from a to b with a doorway (width, 2.4 m high) centred at share t (0..1) along it.</summary>
    public static void WallWithDoorway(VitrinContext ctx, string name, Vector3 a, Vector3 b, float t, float width, float height = 3.5f)
    {
        Vector3 along = (b - a).normalized;
        Vector3 center = Vector3.Lerp(a, b, t);
        Vector3 left = center - along * width * 0.5f, right = center + along * width * 0.5f;
        if ((left - a).magnitude > 0.05f) Wall(ctx, name + "_1", a, left, height);
        if ((b - right).magnitude > 0.05f) Wall(ctx, name + "_2", right, b, height);
        GameObject lintel = ctx.Box(name + "_Lento", center + Vector3.up * (2.4f + height) * 0.5f, new Vector3(0.25f, height - 2.4f, width));
        lintel.transform.localRotation = Quaternion.LookRotation(along);
    }

    /// <summary>A sliding door filling a doorway centred at position, facing yaw.</summary>
    public static Door SlidingDoor(VitrinContext ctx, string name, Vector3 position, float yaw, float width = 2f)
    {
        var root = new GameObject(name);
        root.transform.SetParent(ctx.Root, false);
        root.transform.localPosition = position;
        root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        GameObject panel = ctx.Box("Kanat", new Vector3(0f, 1.2f, 0f), new Vector3(width, 2.4f, 0.12f), "M_LVL_Pervaz", root.transform);
        var door = root.AddComponent<Door>();
        door.motion = DoorMotion.Sliding;
        door.slideOffset = new Vector3(width + 0.05f, 0f, 0f);
        door.panel = panel.transform;
        door.openSound = door.closeSound = JamKitAudioSetup.Cue("Kapi");
        door.lockedSound = JamKitAudioSetup.Cue("Silah_Bos");
        return door;
    }

    /// <summary>A button on a stand: press F.</summary>
    public static Interactable Button(VitrinContext ctx, string name, Vector3 position, string prompt, float holdSeconds = 0f)
    {
        ctx.Box("Kaide_" + name, position + new Vector3(0f, 0.5f, 0f), new Vector3(0.6f, 1f, 0.6f), "M_LVL_Metal");
        GameObject button = ctx.Box(name, position + new Vector3(0f, 1.1f, 0f), new Vector3(0.28f, 0.2f, 0.28f), "M_LVL_Tehlike");
        var interactable = button.AddComponent<Interactable>();
        interactable.prompt = prompt;
        interactable.holdSeconds = holdSeconds;
        interactable.cooldown = 0.4f;
        return interactable;
    }

    /// <summary>A floating pickup (taken on touch unless it is an item to take with F).</summary>
    public static Pickup Item(VitrinContext ctx, string name, Vector3 position, PickupKind kind, string material, Vector3 visualSize)
    {
        var root = new GameObject("Al_" + name);
        root.transform.SetParent(ctx.Root, false);
        root.transform.localPosition = position;
        GameObject visual = ctx.Box("Gorsel", Vector3.zero, visualSize, material, root.transform);
        UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
        root.AddComponent<SphereCollider>().radius = 0.6f;
        var pickup = root.AddComponent<Pickup>();
        pickup.kind = kind;
        pickup.collectOnTouch = kind != PickupKind.Item;
        pickup.sound = JamKitAudioSetup.Cue("Toplama");
        return pickup;
    }

    public static Pickup WeaponPickup(VitrinContext ctx, string file, Vector3 position)
    {
        Pickup p = Item(ctx, file, position, PickupKind.Weapon, "M_LVL_Pervaz", new Vector3(0.12f, 0.12f, 0.7f));
        p.weapon = JamKitWeaponAssets.Get(file);
        p.ammo = 60;
        return p;
    }

    public static T Volume<T>(VitrinContext ctx, string name, Vector3 center, Vector3 size) where T : TriggerVolume
    {
        var go = new GameObject(name);
        go.transform.SetParent(ctx.Root, false);
        go.transform.localPosition = center;
        go.AddComponent<BoxCollider>().size = size;
        return go.AddComponent<T>();
    }

    public static GameSignal Signal(string file)
    {
        JamKitEditorUtil.EnsureFolder(SignalFolder);
        string path = $"{SignalFolder}/{file}.asset";
        var signal = AssetDatabase.LoadAssetAtPath<GameSignal>(path);
        if (signal != null) return signal;
        signal = ScriptableObject.CreateInstance<GameSignal>();
        AssetDatabase.CreateAsset(signal, path);
        return signal;
    }

    /// <summary>An encounter with its own spawn points (local to it) and waves of kit enemy prefabs.</summary>
    public static Encounter Fight(VitrinContext ctx, string name, Vector3 position, TriggerVolume trigger, Vector3[] points,
        params (string prefab, int count, float delay, bool waitForClear)[] waves)
    {
        var encounter = new GameObject(name).AddComponent<Encounter>();
        encounter.transform.SetParent(ctx.Root, false);
        encounter.transform.localPosition = position;
        encounter.start = trigger != null ? EncounterStart.OnTrigger : EncounterStart.OnStart;
        encounter.trigger = trigger;
        encounter.spawnInterval = 0.3f;
        foreach (Vector3 p in points)
        {
            var point = new GameObject("Dogma");
            point.transform.SetParent(encounter.transform, false);
            point.transform.localPosition = p;
            point.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        encounter.waves = Array.ConvertAll(waves, w => new Encounter.Wave
        {
            prefab = JamKitEnemyAssets.Prefab(w.prefab), count = w.count, delay = w.delay, waitForClear = w.waitForClear,
        });
        return encounter;
    }

    public static void OnCleared(Encounter encounter, UnityEngine.Events.UnityAction action) =>
        UnityEventTools.AddPersistentListener(encounter.onCleared, action);

    /// <summary>Renderer bounds of a prefab relative to its pivot (measured on a temporary copy).</summary>
    public static Bounds MeasurePrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return new Bounds(Vector3.zero, Vector3.one);
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            Renderer[] renderers = copy.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(copy);
        }
    }

    // ---- Boards ----

    private const float TitleSize = 0.034f, BodySize = 0.021f;

    /// <summary>
    /// An information board standing at position (on the floor), readable from the side yaw faces away
    /// from: a title and lines of text on a light panel.
    /// </summary>
    public static GameObject Board(VitrinContext ctx, Vector3 position, float yaw, string title, params string[] lines)
    {
        int longest = 0;
        foreach (string line in lines) longest = Mathf.Max(longest, line.Length);
        float width = Mathf.Max(title.Length * 3.1f * TitleSize, longest * 3.1f * BodySize) + 0.5f;
        float titleHeight = 6.6f * TitleSize, lineHeight = 6.6f * BodySize;
        float height = titleHeight + lines.Length * lineHeight + 0.55f;
        float bottom = height > 2.2f ? 0.4f : 0.9f;

        var board = new GameObject("Pano_" + JamStudioStyle.SanitizeAscii(title, "Pano"));
        board.transform.SetParent(ctx.Root, false);
        board.transform.localPosition = position;
        board.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        string body = string.Join("\n", lines);

        // AssetPack board: the text is scaled to its face (a little up when there is room, down when there is not).
        float textWidth = width - 0.5f, textHeight = height - 0.45f;
        const float margin = 0.18f;
        if (KitArt.Board(board.transform, textWidth + margin * 2f, textHeight + margin * 2f, out Rect face) != null)
        {
            float k = Mathf.Min(1.25f, (face.width - margin * 2f) / textWidth, (face.height - margin * 2f) / textHeight);
            float z = -KitArt.BoardFaceFront - 0.005f;
            float faceTop = face.yMax - margin - (face.height - margin * 2f - textHeight * k) * 0.5f;
            Text(board.transform, title, new Vector3(0f, faceTop - titleHeight * k * 0.5f, z), TitleSize * k, TextAnchor.MiddleCenter, new Color(0.5f, 0.1f, 0.08f));
            Text(board.transform, body, new Vector3(-textWidth * k * 0.5f, faceTop - (titleHeight + 0.08f) * k, z), BodySize * k, TextAnchor.UpperLeft, new Color(0.1f, 0.12f, 0.15f));
            return board;
        }

        ctx.Box("Ayak", new Vector3(0f, bottom * 0.5f, 0.05f), new Vector3(0.12f, bottom, 0.12f), "M_LVL_Metal", board.transform);
        ctx.Box("Levha", new Vector3(0f, bottom + height * 0.5f, 0.05f), new Vector3(width, height, 0.06f), "M_LVL_Duvar", board.transform);
        ctx.Box("Cerceve", new Vector3(0f, bottom + height * 0.5f, 0.09f), new Vector3(width + 0.12f, height + 0.12f, 0.04f), "M_LVL_Pervaz", board.transform);
        float top = bottom + height - 0.25f;
        Text(board.transform, title, new Vector3(0f, top - titleHeight * 0.5f, 0f), TitleSize, TextAnchor.MiddleCenter, new Color(0.5f, 0.1f, 0.08f));
        Text(board.transform, body, new Vector3(-width * 0.5f + 0.25f, top - titleHeight - 0.08f, 0f), BodySize, TextAnchor.UpperLeft, new Color(0.1f, 0.12f, 0.15f));
        return board;
    }

    private static void Text(Transform parent, string text, Vector3 local, float size, TextAnchor anchor, Color color)
    {
        var go = new GameObject("Yazi");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        var mesh = go.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        mesh.fontSize = 64;
        mesh.characterSize = size;
        mesh.anchor = anchor;
        mesh.alignment = anchor == TextAnchor.UpperLeft ? TextAlignment.Left : TextAlignment.Center;
        mesh.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = mesh.font.material;
        go.AddComponent<WorldText>();
    }
}
