using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the showcase scene: one room per kit module, connected by a corridor along +Z.
/// The scene is generated; rebuild it instead of editing it by hand.
/// </summary>
public static class VitrinBuilder
{
    public const string ScenePath = "Assets/_JamKit/Vitrin/Vitrin.unity";
    public const float RoomSize = 16f;
    public const float RoomStep = 22f;

    [MenuItem("Tools/Hadebameyi/Vitrin/Vitrin sahnesini kur")]
    public static void BuildMenu()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Play modundayken Vitrin kurulamaz.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    [MenuItem("Tools/Hadebameyi/Vitrin/Vitrin sahnesini aç")]
    public static void Open()
    {
        if (!System.IO.File.Exists(ScenePath)) Build();
        else if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
    }

    public static Scene Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupLighting();
        AtmospherePreset atmosphere = AtmosphereTools.Preset("ATM_Gunduz");
        if (atmosphere != null) AtmosphereTools.Apply(atmosphere);

        var flow = new GameObject("Akis");
        flow.AddComponent<GameLoop>();

        var spawn = new GameObject("OyuncuGirisi");
        spawn.transform.position = new Vector3(0f, 0f, -RoomSize * 0.5f + 1.5f);
        var playerSpawn = spawn.AddComponent<PlayerSpawn>();
        playerSpawn.playerPrefab = JamKitPlayerAssets.Prefab;
        playerSpawn.respawnAtCheckpoints = true;
        WeaponData pistol = JamKitWeaponAssets.Get("WPN_Tabanca");
        if (pistol != null) playerSpawn.startingWeapons = new[] { pistol };

        if (JamKitHudBuilder.Prefab != null) PrefabUtility.InstantiatePrefab(JamKitHudBuilder.Prefab);
        if (JamKitMenuBuilder.Prefab != null) PrefabUtility.InstantiatePrefab(JamKitMenuBuilder.Prefab);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(JamKitInputSetup.EventSystemPath) is GameObject es && es != null)
            PrefabUtility.InstantiatePrefab(es);

        var roomsRoot = new GameObject("Odalar").transform;
        List<(VitrinRoomAttribute info, MethodInfo method)> rooms = FindRooms();
        for (int i = 0; i < rooms.Count; i++)
        {
            var room = new GameObject($"Oda_{i:00}_{rooms[i].method.Name.Replace("Room_", "")}").transform;
            room.SetParent(roomsRoot, false);
            room.localPosition = new Vector3(0f, 0f, i * RoomStep);
            var ctx = new VitrinContext(room, rooms[i].info.Title, i == 0, i == rooms.Count - 1);
            ctx.BuildShell();
            rooms[i].method.Invoke(null, new object[] { ctx });
            if (i < rooms.Count - 1) ctx.BuildCorridor(RoomStep - RoomSize);
        }
        KitArt.Dress(roomsRoot);
        UnflagMovingParts();

        JamKitEditorUtil.EnsureFolder("Assets/_JamKit/Vitrin");
        EditorSceneManager.SaveScene(scene, ScenePath);
        try
        {
            LDNavTools.BakeActiveScene(true);
            LevelQuickTools.AutoAssignRoles();
            LevelQuickTools.GenerateCoverPoints();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Vitrin NavMesh/siper hazırlığı yapılamadı: " + e.Message);
        }
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log($"VITRIN_READY: {rooms.Count} oda");
        return scene;
    }

    /// <summary>
    /// Room boxes are marked for static batching. Parts that move (door leaves, dummies, plates,
    /// dials, physics props) must not be, or in a build they move in physics but not on screen.
    /// </summary>
    private static void UnflagMovingParts()
    {
        var movers = new List<Component>();
        movers.AddRange(UnityEngine.Object.FindObjectsByType<Door>(FindObjectsSortMode.None));
        movers.AddRange(UnityEngine.Object.FindObjectsByType<TargetDummy>(FindObjectsSortMode.None));
        movers.AddRange(UnityEngine.Object.FindObjectsByType<PressurePlate>(FindObjectsSortMode.None));
        movers.AddRange(UnityEngine.Object.FindObjectsByType<Switch>(FindObjectsSortMode.None));
        movers.AddRange(UnityEngine.Object.FindObjectsByType<CodeDial>(FindObjectsSortMode.None));
        movers.AddRange(UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None));
        movers.AddRange(UnityEngine.Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None));
        foreach (Component mover in movers)
            foreach (Transform t in mover.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) & ~StaticEditorFlags.BatchingStatic);
    }

    private static List<(VitrinRoomAttribute, MethodInfo)> FindRooms()
    {
        return TypeCache.GetMethodsWithAttribute<VitrinRoomAttribute>()
            .Where(m => m.IsStatic && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(VitrinContext))
            .Select(m => (m.GetCustomAttribute<VitrinRoomAttribute>(), m))
            .OrderBy(r => r.Item1.Order)
            .ToList();
    }

    public static void SetupLighting()
    {
        var sun = new GameObject("Gunes").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.94f, 0.84f);
        sun.intensity = 1.2f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        RenderSettings.sun = sun;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.76f);
        RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.22f);
        Palette palette = Palette.Active;
        if (palette != null && PaletteTools.SkyFor(palette) is Material sky && sky != null) RenderSettings.skybox = sky;
    }
}
