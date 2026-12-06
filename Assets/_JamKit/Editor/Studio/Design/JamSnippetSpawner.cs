using System;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 1-click pre-wired gameplay puzzle & encounter snippet spawner plus zero-code Enemy Type creator.
/// Every snippet uses JamKit components, active Palette materials and Unity Undo.
/// </summary>
public static class JamSnippetSpawner
{
    public enum EnemySilhouette
    {
        [InspectorName("Asker (Silahlı, İnsansı)")] Soldier,
        [InspectorName("Koşucu (Hızlı, Yakın Dövüş)")] Rusher,
        [InspectorName("Taret (Sabit)")] Turret,
        [InspectorName("Patlayan (Küresel)")] Exploder,
    }

    public static GameObject SpawnLockedDoorAndKey()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_KilitliKapiVeAnahtar");
        Undo.RegisterCreatedObjectUndo(root, "Kilitli kapı ve anahtar şablonu");
        root.transform.position = origin;

        // Create key item asset in _Game/Prefabs or _Game/Data
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Data/Items");
        string keyPath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/Data/Items/ITM_Anahtar.asset");
        var keyItem = ScriptableObject.CreateInstance<ItemDefinition>();
        keyItem.displayName = "Güvenlik Anahtarı";
        keyItem.consumeOnUse = true;
        AssetDatabase.CreateAsset(keyItem, keyPath);
        AssetDatabase.SaveAssets();

        Door door = BuildDoor(root.transform, "Kapi_Kilitli", Vector3.zero, true);
        door.requiredItem = keyItem;
        door.startLocked = false;

        GameObject pickupGo = new GameObject("Toplanabilir_Anahtar");
        pickupGo.transform.SetParent(root.transform, false);
        pickupGo.transform.localPosition = new Vector3(-2.5f, 0.7f, -2f);
        pickupGo.layer = GameLayers.Pickup;
        var col = pickupGo.AddComponent<SphereCollider>();
        col.radius = 0.55f;
        col.isTrigger = true;
        var pickup = pickupGo.AddComponent<Pickup>();
        pickup.kind = PickupKind.Item;
        pickup.item = keyItem;
        pickup.collectOnTouch = true;
        pickup.sound = JamKitAudioSetup.Cue("Toplama");
        GameObject vis = MakePrimitive(pickupGo.transform, PrimitiveType.Cube, "Gorsel", Vector3.zero, new Vector3(0.32f, 0.14f, 0.14f), "Vurgu", false);
        pickup.visual = vis.transform;

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + Vector3.up);
        return root;
    }

    public static GameObject SpawnSwitchToDoor()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_SalterKapi");
        Undo.RegisterCreatedObjectUndo(root, "Şalter-Kapı şablonu");
        root.transform.position = origin;

        Door door = BuildDoor(root.transform, "Kapi_Salterli", Vector3.zero, false);
        door.startLocked = true;
        door.interactable = false;

        Switch sw = BuildSwitch(root.transform, "Salter", new Vector3(-2.2f, 1.1f, -1.5f));
        UnityEventTools.AddPersistentListener(sw.onTurnedOn, door.Unlock);
        UnityEventTools.AddPersistentListener(sw.onTurnedOn, door.Open);
        UnityEventTools.AddPersistentListener(sw.onTurnedOff, door.Close);

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + Vector3.up);
        return root;
    }

    public static GameObject SpawnBatterySocketPuzzle()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_PilYuvaBulmacasi");
        Undo.RegisterCreatedObjectUndo(root, "Pil-Yuva bulmacası şablonu");
        root.transform.position = origin;

        Door door = BuildDoor(root.transform, "Kapi_Bulmaca", new Vector3(0f, 0f, 3f), false);
        door.startLocked = true;
        door.interactable = false;

        var counterGo = new GameObject("Sayac_2Pil");
        counterGo.transform.SetParent(root.transform, false);
        var counter = counterGo.AddComponent<Counter>();
        counter.target = 2;
        counter.toast = "Pil takıldı ({0}/{1})";
        UnityEventTools.AddPersistentListener(counter.onReached, door.Unlock);
        UnityEventTools.AddPersistentListener(counter.onReached, door.Open);

        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -1.5f : 1.5f;
            // Socket
            var sockGo = new GameObject($"Yuva_Pil_{i + 1}");
            sockGo.transform.SetParent(root.transform, false);
            sockGo.transform.localPosition = new Vector3(x, 0.5f, 1.2f);
            MakePrimitive(sockGo.transform, PrimitiveType.Cube, "Kaide", new Vector3(0f, -0.25f, 0f), new Vector3(0.7f, 0.5f, 0.7f), "Metal", true);
            var sock = sockGo.AddComponent<Socket>();
            sock.acceptKey = "Pil";
            sock.radius = 0.6f;
            sock.lockContents = true;
            sock.insertSound = JamKitAudioSetup.Cue("Silah_Hazir");
            UnityEventTools.AddPersistentListener(sock.onFilled, counter.Add);

            // Carryable Battery
            var batGo = new GameObject($"Tasinabilir_Pil_{i + 1}");
            batGo.transform.SetParent(root.transform, false);
            batGo.transform.localPosition = new Vector3(x * 1.4f, 0.35f, -1.8f);
            batGo.layer = GameLayers.Interactable;
            MakePrimitive(batGo.transform, PrimitiveType.Cylinder, "Govde", Vector3.zero, new Vector3(0.32f, 0.25f, 0.32f), "Vurgu", false);
            var box = batGo.AddComponent<BoxCollider>();
            box.size = new Vector3(0.34f, 0.5f, 0.34f);
            var rb = batGo.AddComponent<Rigidbody>();
            rb.mass = 4f;
            var carry = batGo.AddComponent<Carryable>();
            carry.key = "Pil";
            carry.prompt = "Pili al";
        }

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + Vector3.up);
        return root;
    }

    public static GameObject SpawnPressurePlatePuzzle()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_BasincPlakasi");
        Undo.RegisterCreatedObjectUndo(root, "Basınç plakası şablonu");
        root.transform.position = origin;

        Door door = BuildDoor(root.transform, "Kapi_Plakali", new Vector3(0f, 0f, 3f), false);
        door.startLocked = false;
        door.interactable = false;

        var plateGo = new GameObject("BasincPlakasi");
        plateGo.transform.SetParent(root.transform, false);
        plateGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        var box = plateGo.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(1.6f, 0.4f, 1.6f);
        box.center = new Vector3(0f, 0.2f, 0f);
        GameObject vis = MakePrimitive(plateGo.transform, PrimitiveType.Cube, "Gorsel", Vector3.zero, new Vector3(1.5f, 0.1f, 1.5f), "Vurgu", false);
        var plate = plateGo.AddComponent<PressurePlate>();
        plate.visual = vis.transform;
        plate.minimumMass = 5f;
        plate.sound = JamKitAudioSetup.Cue("Kapi");
        UnityEventTools.AddPersistentListener(plate.onPressed, door.Open);
        UnityEventTools.AddPersistentListener(plate.onReleased, door.Close);

        // Weighted crate
        var crateGo = new GameObject("Kasa_Agir");
        crateGo.transform.SetParent(root.transform, false);
        crateGo.transform.localPosition = new Vector3(-2.2f, 0.45f, -1.5f);
        crateGo.layer = GameLayers.Interactable;
        MakePrimitive(crateGo.transform, PrimitiveType.Cube, "Govde", Vector3.zero, new Vector3(0.8f, 0.8f, 0.8f), "Esya", false);
        crateGo.AddComponent<BoxCollider>().size = new Vector3(0.8f, 0.8f, 0.8f);
        crateGo.AddComponent<Rigidbody>().mass = 12f;
        crateGo.AddComponent<Carryable>().prompt = "Kasayı al";

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + Vector3.up);
        return root;
    }

    public static GameObject SpawnEncounterArena()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_CatismaDalgasi");
        Undo.RegisterCreatedObjectUndo(root, "Çatışma dalgası şablonu");
        root.transform.position = origin;

        JamKitEditorUtil.EnsureFolder("Assets/_Game/Data/Signals");
        string sigPath = AssetDatabase.GenerateUniqueAssetPath("Assets/_Game/Data/Signals/SIG_ArenaTemiz.asset");
        var sig = ScriptableObject.CreateInstance<GameSignal>();
        AssetDatabase.CreateAsset(sig, sigPath);
        AssetDatabase.SaveAssets();

        var trigGo = new GameObject("Tetik_ArenaGirisi");
        trigGo.transform.SetParent(root.transform, false);
        trigGo.transform.localPosition = new Vector3(0f, 1.5f, -4f);
        var trigBox = trigGo.AddComponent<BoxCollider>();
        trigBox.isTrigger = true;
        trigBox.size = new Vector3(6f, 3f, 2f);
        var trig = trigGo.AddComponent<TriggerVolume>();
        trig.filter = TriggerFilter.Player;
        trig.once = true;

        var encGo = new GameObject("Catisma_Dalgalari");
        encGo.transform.SetParent(root.transform, false);
        var enc = encGo.AddComponent<Encounter>();
        enc.start = EncounterStart.OnTrigger;
        enc.trigger = trig;
        enc.clearedSignal = sig;

        var spawns = new Transform[3];
        Vector3[] offsets = { new Vector3(-4f, 0f, 4f), new Vector3(0f, 0f, 5f), new Vector3(4f, 0f, 4f) };
        for (int i = 0; i < 3; i++)
        {
            var sp = new GameObject($"Dogma_{i + 1}");
            sp.transform.SetParent(encGo.transform, false);
            sp.transform.localPosition = offsets[i];
            spawns[i] = sp.transform;
        }
        enc.spawnPoints = spawns;

        EnemyBrain soldier = JamKitEnemyAssets.Prefab("Enemy_Asker");
        EnemyBrain rusher = JamKitEnemyAssets.Prefab("Enemy_Kosucu");
        enc.waves = new[]
        {
            new Encounter.Wave { prefab = soldier, count = 2, delay = 0.5f, waitForClear = true },
            new Encounter.Wave { prefab = rusher != null ? rusher : soldier, count = 2, delay = 1f, waitForClear = true },
        };

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + Vector3.up, 12f);
        return root;
    }

    public static GameObject SpawnCorridorBlackout()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_KoridorKarartma");
        Undo.RegisterCreatedObjectUndo(root, "Koridor karartma şablonu");
        root.transform.position = origin;

        var darkZoneGo = new GameObject("IsikBolgesi_Karanlik");
        darkZoneGo.transform.SetParent(root.transform, false);
        darkZoneGo.transform.localPosition = new Vector3(0f, 2f, 4f);
        var dzBox = darkZoneGo.AddComponent<BoxCollider>();
        dzBox.isTrigger = true;
        dzBox.size = new Vector3(6f, 4f, 14f);
        var dz = darkZoneGo.AddComponent<LightingZone>();
        dz.ambient = 0.08f;
        dz.sun = 0f;

        var groupGo = new GameObject("IsikGrubu_Koridor");
        groupGo.transform.SetParent(root.transform, false);
        var group = groupGo.AddComponent<LightGroup>();
        group.cascade = 0.35f;
        group.flickerBeforeOff = 0.55f;
        group.towardPlayer = true;
        group.offSound = JamKitAudioSetup.Cue("Elektrik");

        var lights = new Light[4];
        for (int i = 0; i < 4; i++)
        {
            var lg = new GameObject($"TavanLambasi_{i + 1}");
            lg.transform.SetParent(groupGo.transform, false);
            lg.transform.localPosition = new Vector3(0f, 3.1f, i * 3.5f);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 7f;
            l.intensity = 2.5f;
            l.color = new Color(1f, 0.9f, 0.72f);
            lights[i] = l;
        }
        group.lights = lights;

        var trigGo = new GameObject("Tetik_KarartmaBaslat");
        trigGo.transform.SetParent(root.transform, false);
        trigGo.transform.localPosition = new Vector3(0f, 1.5f, 1.5f);
        var tb = trigGo.AddComponent<BoxCollider>();
        tb.isTrigger = true;
        tb.size = new Vector3(4f, 3f, 1.5f);
        var trig = trigGo.AddComponent<TriggerVolume>();
        trig.filter = TriggerFilter.Player;
        trig.once = true;
        UnityEventTools.AddPersistentListener(trig.onEnter, group.Blackout);

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + new Vector3(0f, 1.5f, 4f), 14f);
        return root;
    }

    public static GameObject SpawnObjectiveSkeleton()
    {
        Vector3 origin = JamStudioStyle.SceneSpawnPoint();
        var root = new GameObject("Sablon_GorevZinciri");
        Undo.RegisterCreatedObjectUndo(root, "Görev zinciri şablonu");
        root.transform.position = origin;

        var areaGo = new GameObject("Hedef1_GirisAlani");
        areaGo.transform.SetParent(root.transform, false);
        areaGo.transform.localPosition = new Vector3(0f, 1.2f, 3f);
        var ab = areaGo.AddComponent<BoxCollider>();
        ab.isTrigger = true;
        ab.size = new Vector3(3f, 2.4f, 3f);
        var area = areaGo.AddComponent<TriggerVolume>();

        var termGo = new GameObject("Hedef2_Terminal");
        termGo.transform.SetParent(root.transform, false);
        termGo.transform.localPosition = new Vector3(0f, 0f, 8f);
        termGo.layer = GameLayers.Interactable;
        MakePrimitive(termGo.transform, PrimitiveType.Cube, "Govde", new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.5f), "Metal", true);
        MakePrimitive(termGo.transform, PrimitiveType.Cube, "Ekran", new Vector3(0f, 1.1f, -0.26f), new Vector3(0.55f, 0.35f, 0.04f), "Vurgu", false);
        var interact = termGo.AddComponent<Interactable>();
        interact.prompt = "Veriyi indir";
        interact.holdSeconds = 1.2f;
        interact.singleUse = true;

        var seq = root.AddComponent<ObjectiveSequence>();
        seq.winWhenDone = true;
        seq.winReason = "Görev tamamlandı!";
        seq.stepSound = JamKitAudioSetup.Cue("Gorev_Tamam");
        seq.steps = new[]
        {
            new ObjectiveSequence.Step { text = "Kontrol odasına ulaş", kind = ObjectiveKind.ReachArea, area = area, marker = areaGo.transform },
            new ObjectiveSequence.Step { text = "Terminalden veriyi indir", kind = ObjectiveKind.Interact, interactable = interact, marker = termGo.transform },
        };

        Selection.activeGameObject = root;
        JamStudioStyle.FocusScenePosition(origin + new Vector3(0f, 1f, 4f), 12f);
        return root;
    }

    /// <summary>Creates a brand-new ENM_&lt;Name&gt;.asset + matching Enemy_&lt;Name&gt;.prefab in _Game without code.</summary>
    public static GameObject CreateEnemyType(string rawName, EnemySilhouette silhouette, float maxHealth, float runSpeed, float damage, string bodyRole, string accentRole)
    {
        string safe = JamStudioStyle.SanitizeAscii(rawName, "YeniDusman");
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Data/Enemies");
        JamKitEditorUtil.EnsureFolder("Assets/_Game/Prefabs/Enemies");

        string dataPath = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Game/Data/Enemies/ENM_{safe}.asset");
        var data = ScriptableObject.CreateInstance<EnemyData>();
        data.displayName = string.IsNullOrWhiteSpace(rawName) ? safe : rawName.Trim();
        data.maxHealth = Mathf.Max(10f, maxHealth);
        data.runSpeed = Mathf.Max(0.5f, runSpeed);
        data.walkSpeed = Mathf.Max(0.5f, runSpeed * 0.55f);
        data.damage = Mathf.Max(1f, damage);
        data.alertSound = JamKitAudioSetup.Cue("Dusman_Uyari");
        data.attackSound = JamKitAudioSetup.Cue("Silah_Ates");
        data.hurtSound = JamKitAudioSetup.Cue("Isabet");

        if (silhouette == EnemySilhouette.Rusher)
        {
            data.attack = EnemyAttack.Melee;
            data.useCover = false;
            data.canFlank = false;
            data.reaction = 0.3f;
        }
        else if (silhouette == EnemySilhouette.Turret)
        {
            data.stationary = true;
            data.useCover = false;
            data.canFlank = false;
            data.hearing = 0f;
            data.attackRange = 24f;
        }
        else if (silhouette == EnemySilhouette.Exploder)
        {
            data.attack = EnemyAttack.Explode;
            data.useCover = false;
            data.canFlank = false;
            data.reaction = 0.25f;
        }
        AssetDatabase.CreateAsset(data, dataPath);

        var root = new GameObject($"Enemy_{safe}");
        try
        {
            if (silhouette != EnemySilhouette.Turret)
            {
                var nav = root.AddComponent<NavMeshAgent>();
                nav.radius = 0.35f;
                nav.height = 1.8f;
            }
            root.AddComponent<Health>().maximum = data.maxHealth;
            var brain = root.AddComponent<EnemyBrain>();
            brain.data = data;

            Transform visual = new GameObject("Gorsel").transform;
            visual.SetParent(root.transform, false);
            brain.visual = visual;

            if (silhouette == EnemySilhouette.Exploder)
            {
                var sc = root.AddComponent<SphereCollider>();
                sc.center = new Vector3(0f, 0.6f, 0f);
                sc.radius = 0.45f;
                MakePrimitive(visual, PrimitiveType.Sphere, "Govde", new Vector3(0f, 0.6f, 0f), Vector3.one * 0.9f, bodyRole, false);
                MakePrimitive(visual, PrimitiveType.Sphere, "Cekirdek", new Vector3(0f, 0.65f, 0.32f), Vector3.one * 0.35f, accentRole, false);
                brain.eye = MakeMarker(visual, "Goz", new Vector3(0f, 0.9f, 0.3f));
            }
            else if (silhouette == EnemySilhouette.Turret)
            {
                MakePrimitive(root.transform, PrimitiveType.Cylinder, "Ayak", new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f), "Koyu", true);
                visual.localPosition = new Vector3(0f, 1.1f, 0f);
                MakePrimitive(visual, PrimitiveType.Cube, "Govde", Vector3.zero, new Vector3(0.7f, 0.45f, 0.7f), bodyRole, true);
                GameObject weak = MakePrimitive(visual, PrimitiveType.Cube, "Goz", new Vector3(0f, 0.05f, 0.36f), new Vector3(0.3f, 0.12f, 0.06f), accentRole, true);
                var hb = weak.AddComponent<Hitbox>();
                hb.multiplier = 2.5f;
                hb.weakPoint = true;
                MakePrimitive(visual, PrimitiveType.Cube, "Namlu", new Vector3(0f, -0.05f, 0.6f), new Vector3(0.1f, 0.1f, 0.6f), "Koyu", false);
                brain.eye = MakeMarker(visual, "GozNoktasi", new Vector3(0f, 0.05f, 0.45f));
                brain.muzzle = MakeMarker(visual, "NamluUcu", new Vector3(0f, -0.05f, 0.95f));
            }
            else
            {
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.85f, 0f);
                cap.height = 1.5f;
                cap.radius = 0.32f;
                MakePrimitive(visual, PrimitiveType.Capsule, "Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 0.75f, 0.42f), bodyRole, false);
                MakePrimitive(visual, PrimitiveType.Cube, "Kemer", new Vector3(0f, 0.72f, 0f), new Vector3(0.62f, 0.12f, 0.45f), accentRole, false);
                GameObject head = MakePrimitive(visual, PrimitiveType.Sphere, "Kafa", new Vector3(0f, 1.58f, 0f), Vector3.one * 0.34f, accentRole, true);
                var hb = head.AddComponent<Hitbox>();
                hb.multiplier = 2f;
                hb.weakPoint = true;
                MakePrimitive(visual, PrimitiveType.Cube, "Vizor", new Vector3(0f, 1.6f, 0.15f), new Vector3(0.26f, 0.07f, 0.06f), "Vurgu", false);
                brain.eye = MakeMarker(visual, "Goz", new Vector3(0f, 1.58f, 0.2f));
                if (silhouette == EnemySilhouette.Soldier)
                {
                    MakePrimitive(visual, PrimitiveType.Cube, "Silah", new Vector3(0.22f, 1.12f, 0.35f), new Vector3(0.07f, 0.1f, 0.55f), "Koyu", false);
                    brain.muzzle = MakeMarker(visual, "Namlu", new Vector3(0.22f, 1.14f, 0.66f));
                }
            }

            SetLayerRecursive(root, GameLayers.Enemy);
            string prefabPath = AssetDatabase.GenerateUniqueAssetPath($"Assets/_Game/Prefabs/Enemies/Enemy_{safe}.prefab");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            return prefab;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static Door BuildDoor(Transform parent, string name, Vector3 localPos, bool hinged)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.layer = GameLayers.Interactable;
        GameObject leaf = MakePrimitive(go.transform, PrimitiveType.Cube, "Kanat", new Vector3(0.75f, 1.25f, 0f), new Vector3(1.5f, 2.5f, 0.16f), "Metal", true);
        leaf.layer = GameLayers.Interactable;
        var door = go.AddComponent<Door>();
        door.panel = leaf.transform;
        door.motion = hinged ? DoorMotion.Hinged : DoorMotion.Sliding;
        door.slideOffset = new Vector3(1.55f, 0f, 0f);
        door.openSound = JamKitAudioSetup.Cue("Kapi");
        door.closeSound = JamKitAudioSetup.Cue("Kapi");
        return door;
    }

    private static Switch BuildSwitch(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.layer = GameLayers.Interactable;
        MakePrimitive(go.transform, PrimitiveType.Cube, "Kutu", Vector3.zero, new Vector3(0.24f, 0.36f, 0.12f), "Koyu", true).layer = GameLayers.Interactable;
        GameObject handle = MakePrimitive(go.transform, PrimitiveType.Cube, "Kol", new Vector3(0f, 0.05f, -0.14f), new Vector3(0.06f, 0.24f, 0.06f), "Vurgu", false);
        var sw = go.AddComponent<Switch>();
        sw.handle = handle.transform;
        sw.sound = JamKitAudioSetup.Cue("Silah_Hazir");
        return sw;
    }

    private static GameObject MakePrimitive(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, string role, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = JamStudioStyle.PaletteMaterialOrFallback(role);
        if (!keepCollider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Transform MakeMarker(Transform parent, string name, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
    }
}
