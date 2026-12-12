using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds and maintains the entire Blender-authored JamKit AssetPack inside Unity:
/// - Standardizes FBX and seamless texture import settings
/// - Syncs palette-driven Jam/Matte AssetPack materials (M_AP_*) with subtle tiled textures
/// - Generates LD-compliant, collider-equipped, Surface-tagged modular Prefabs
/// - Generates ready-to-drop interactive JamKit Prefab variants (Door, Switch, Socket, Pickup, etc.)
/// - Generates MAP_KutuphaneToAssetPack.asset for 1-click Greybox -> Art level upgrades
/// - Generates AssetPack_Katalog.unity visual showcase scene
/// </summary>
public static class JamAssetPackBuilder
{
    public const string RootFolder = "Assets/_JamKit/AssetPack";
    public const string ModelsFolder = RootFolder + "/Models";
    public const string TexturesFolder = RootFolder + "/Textures";
    public const string UiIconsFolder = RootFolder + "/UI";
    public const string AudioFolder = RootFolder + "/Audio";
    public const string AudioCuesFolder = AudioFolder + "/Cues";
    public const string MaterialsFolder = RootFolder + "/Materials";
    public const string PrefabsFolder = RootFolder + "/Prefabs";
    public const string InteractiveFolder = PrefabsFolder + "/05_Etkilesimli_Hazir";
    public const string ModulesFolder = PrefabsFolder + "/07_Hazir_Moduller";
    public const string ArtMapPath = RootFolder + "/MAP_KutuphaneToAssetPack.asset";
    public const string CatalogScenePath = RootFolder + "/AssetPack_Katalog.unity";

    private enum ColliderMode
    {
        MeshBoundsBox,
        MeshBoundsCapsuleY,
        Floor4x4,
        WallSolid4m,
        WallSolid2m,
        WallDoorSingle4m,
        WallWindow4m,
        WallVentOpening4m,
        VentDuctHollow3m,
        StairRamp2m,
        StairRamp4m,
        CoverL2x2,
        GuardBooth,
        Van,
        MeshExact,
        None
    }

    private sealed class AssetSpec
    {
        public string Folder;
        public string ModelName;
        public string PrefabName;
        public LDRoleType? Role;
        public SurfaceType Surface;
        public ColliderMode Collider;
        public bool OverrideTintAsHazard;
    }

    private static readonly AssetSpec[] Specs = BuildSpecs();

    private static AssetSpec[] BuildSpecs()
    {
        return new[]
        {
            // 01_Mimari (16)
            Spec("01_Mimari", "SM_ZMN_4x4_Karo", "AP_ZMN_4x4_Karo", LDRoleType.Zemin, SurfaceType.Concrete, ColliderMode.Floor4x4),
            Spec("01_Mimari", "SM_DVR_Ic_Duz_4m", "AP_DVR_Ic_Duz_4m", LDRoleType.Duvar, SurfaceType.Concrete, ColliderMode.WallSolid4m),
            Spec("01_Mimari", "SM_DVR_Ic_Duz_2m", "AP_DVR_Ic_Duz_2m", LDRoleType.Duvar, SurfaceType.Concrete, ColliderMode.WallSolid2m),
            Spec("01_Mimari", "SM_DVR_Ic_KapiTek_4m", "AP_DVR_Ic_KapiTek_4m", LDRoleType.Duvar, SurfaceType.Concrete, ColliderMode.WallDoorSingle4m),
            Spec("01_Mimari", "SM_DVR_Ic_Pencere_4m", "AP_DVR_Ic_Pencere_4m", LDRoleType.Duvar, SurfaceType.Concrete, ColliderMode.WallWindow4m),
            Spec("01_Mimari", "SM_DVR_Ic_KanalAgzi_4m", "AP_DVR_Ic_KanalAgzi_4m", LDRoleType.Duvar, SurfaceType.Concrete, ColliderMode.WallVentOpening4m),
            Spec("01_Mimari", "SM_DVR_KoseKolonu_Y3.5", "AP_DVR_KoseKolonu_Y3.5", LDRoleType.Blok, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("01_Mimari", "SM_SUT_Kare_0.5_Y3.5", "AP_SUT_Kare_0.5_Y3.5", LDRoleType.Blok, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("01_Mimari", "SM_SUT_Yuvarlak_D0.5_Y3.5", "AP_SUT_Yuvarlak_D0.5_Y3.5", LDRoleType.Blok, SurfaceType.Concrete, ColliderMode.MeshBoundsCapsuleY),
            Spec("01_Mimari", "SM_KPI_Kanat_Tek_1.5x2.5", "AP_KPI_Kanat_Tek_1.5x2.5", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("01_Mimari", "SM_KPI_Surgulu_1.5x2.5", "AP_KPI_Surgulu_1.5x2.5", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("01_Mimari", "SM_MRD_Duz_G2_Y2", "AP_MRD_Duz_G2_Y2", LDRoleType.Merdiven, SurfaceType.Concrete, ColliderMode.StairRamp2m),
            Spec("01_Mimari", "SM_MRD_Duz_G2_Y4", "AP_MRD_Duz_G2_Y4", LDRoleType.Merdiven, SurfaceType.Concrete, ColliderMode.StairRamp4m),
            Spec("01_Mimari", "SM_KRK_Korkuluk_2m", "AP_KRK_Korkuluk_2m", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("01_Mimari", "SM_HVL_Kanal_Duz_3m", "AP_HVL_Kanal_Duz_3m", null, SurfaceType.Metal, ColliderMode.VentDuctHollow3m),
            Spec("01_Mimari", "SM_TVN_Kiris_4m", "AP_TVN_Kiris_4m", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),

            // 02_Siper_Endustriyel (16)
            Spec("02_Siper_Endustriyel", "SM_SPR_BetonBariyer_3m", "AP_SPR_BetonBariyer_3m", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_SPR_KumTorbasi_2m", "AP_SPR_KumTorbasi_2m", LDRoleType.AlcakSiper, SurfaceType.Soft, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_SPR_TaktikSiper_2m", "AP_SPR_TaktikSiper_2m", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_SPR_YuksekBariyer_2m", "AP_SPR_YuksekBariyer_2m", LDRoleType.YuksekSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_SPR_Alcak_L_2x2", "AP_SPR_Alcak_L_2x2", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.CoverL2x2),
            Spec("02_Siper_Endustriyel", "SM_KSA_Kasa_1m", "AP_KSA_Kasa_1m", LDRoleType.AlcakSiper, SurfaceType.Wood, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_KSA_Uzun_2x1x1", "AP_KSA_Uzun_2x1x1", LDRoleType.AlcakSiper, SurfaceType.Wood, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_VRL_Varil", "AP_VRL_Varil", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("02_Siper_Endustriyel", "SM_PLT_Palet_Yuklu", "AP_PLT_Palet_Yuklu", LDRoleType.AlcakSiper, SurfaceType.Wood, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_KNT_Konteyner_6m", "AP_KNT_Konteyner_6m", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_RAF_Depo_3m_Y3.5", "AP_RAF_Depo_3m_Y3.5", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshExact),
            Spec("02_Siper_Endustriyel", "SM_MKN_Jenerator", "AP_MKN_Jenerator", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_TNK_Yatay_Tank", "AP_TNK_Yatay_Tank", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_FRK_Forklift", "AP_FRK_Forklift", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("02_Siper_Endustriyel", "SM_ARC_Kamyonet", "AP_ARC_Kamyonet", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.Van),
            Spec("02_Siper_Endustriyel", "SM_BRU_Boru_4m", "AP_BRU_Boru_4m", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),

            // 03_Ofis_Etkilesim (16)
            Spec("03_Ofis_Etkilesim", "SM_OFIS_Masa", "AP_OFIS_Masa", null, SurfaceType.Wood, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_OFIS_Sandalye", "AP_OFIS_Sandalye", null, SurfaceType.Soft, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_OFIS_Bilgisayar", "AP_OFIS_Bilgisayar", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_OFIS_DosyaDolabi", "AP_OFIS_DosyaDolabi", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_OFIS_SunucuRafi", "AP_OFIS_SunucuRafi", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_ETK_KontrolTerminali", "AP_ETK_KontrolTerminali", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_ETK_DuvarSalteri", "AP_ETK_DuvarSalteri", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_ETK_EnerjiPili", "AP_ETK_EnerjiPili", null, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("03_Ofis_Etkilesim", "SM_ETK_EnerjiYuvasi", "AP_ETK_EnerjiYuvasi", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_ISK_TavanFloresan", "AP_ISK_TavanFloresan", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_ISK_DuvarAlarmi", "AP_ISK_DuvarAlarmi", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_ISK_SokakLambasi", "AP_ISK_SokakLambasi", LDRoleType.YerIsareti, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("03_Ofis_Etkilesim", "SM_EQP_IlkyardimCantasi", "AP_EQP_IlkyardimCantasi", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_EQP_CephaneSandigi", "AP_EQP_CephaneSandigi", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_EQP_AnahtarKarti", "AP_EQP_AnahtarKarti", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("03_Ofis_Etkilesim", "SM_EQP_GuvenlikKamerasi", "AP_EQP_GuvenlikKamerasi", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),

            // 04_DisMekan_Silah (12)
            Spec("04_DisMekan_Silah", "SM_DIS_Agac_Cam", "AP_DIS_Agac_Cam", LDRoleType.YerIsareti, SurfaceType.Wood, ColliderMode.MeshBoundsCapsuleY),
            Spec("04_DisMekan_Silah", "SM_DIS_Agac_Genis", "AP_DIS_Agac_Genis", LDRoleType.YerIsareti, SurfaceType.Wood, ColliderMode.MeshBoundsCapsuleY),
            Spec("04_DisMekan_Silah", "SM_DIS_Kaya_Buyuk", "AP_DIS_Kaya_Buyuk", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_DIS_Kaya_Kucuk", "AP_DIS_Kaya_Kucuk", null, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_DIS_Bank", "AP_DIS_Bank", null, SurfaceType.Wood, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_DIS_CopKonteyneri", "AP_DIS_CopKonteyneri", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_DIS_TelCit_4m", "AP_DIS_TelCit_4m", LDRoleType.Duvar, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_DIS_Kulube", "AP_DIS_Kulube", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.GuardBooth),
            Spec("04_DisMekan_Silah", "SM_WPN_Tabanca", "AP_WPN_Tabanca", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_WPN_Tufek", "AP_WPN_Tufek", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_WPN_Pompali", "AP_WPN_Pompali", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("04_DisMekan_Silah", "SM_WPN_Roketatar", "AP_WPN_Roketatar", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),

            // 05_Tema_Korku_BilimKurgu (16 — saved under Prefabs/06_Tema_Korku_BilimKurgu)
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_TasKemer_4m", "AP_KRK_TasKemer_4m", LDRoleType.Duvar, SurfaceType.Concrete, ColliderMode.WallDoorSingle4m),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_DemirParmaklik_2m", "AP_KRK_DemirParmaklik_2m", LDRoleType.Duvar, SurfaceType.Metal, ColliderMode.WallSolid2m),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_MezarTasi", "AP_KRK_MezarTasi", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_Sandik_Ahsap", "AP_KRK_Sandik_Ahsap", null, SurfaceType.Wood, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_Sutun_Kirik", "AP_KRK_Sutun_Kirik", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_Masa_Rituel", "AP_KRK_Masa_Rituel", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_FenerDiregi", "AP_KRK_FenerDiregi", LDRoleType.YerIsareti, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("05_Tema_Korku_BilimKurgu", "SM_KRK_Tabut_Tas", "AP_KRK_Tabut_Tas", LDRoleType.AlcakSiper, SurfaceType.Concrete, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_Kapsul_Stasis", "AP_BLG_Kapsul_Stasis", LDRoleType.YuksekSiper, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_KapiCerceve_Altigen", "AP_BLG_KapiCerceve_Altigen", LDRoleType.Duvar, SurfaceType.Metal, ColliderMode.WallDoorSingle4m),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_Konsol_Kavisli", "AP_BLG_Konsol_Kavisli", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_Reaktor_Cekirdek", "AP_BLG_Reaktor_Cekirdek", LDRoleType.YerIsareti, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_HologramMasasi", "AP_BLG_HologramMasasi", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsCapsuleY),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_KabloKopru_2m", "AP_BLG_KabloKopru_2m", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_Siper_Enerji_2m", "AP_BLG_Siper_Enerji_2m", LDRoleType.AlcakSiper, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
            Spec("05_Tema_Korku_BilimKurgu", "SM_BLG_Drone_Gorsel", "AP_BLG_Drone_Gorsel", null, SurfaceType.Metal, ColliderMode.MeshBoundsBox),
        };
    }

    private static AssetSpec Spec(string folder, string model, string prefab, LDRoleType? role, SurfaceType surface, ColliderMode collider)
    {
        return new AssetSpec
        {
            Folder = folder,
            ModelName = model,
            PrefabName = prefab,
            Role = role,
            Surface = surface,
            Collider = collider,
        };
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Asset Paketi/1 - Tüm AssetPack Prefab'larını Kur", priority = 10)]
    public static void BuildAll()
    {
        ConfigureTextures();
        ConfigureUiIcons();
        Dictionary<string, SoundCue> cues = ConfigureAudioAndBuildCues();
        ConfigureModels();
        Palette palette = ResolvePalette();
        Dictionary<string, Material> roleMaterials = SyncPaletteMaterials(palette);
        int builtBase = BuildBasePrefabs(roleMaterials);
        int builtInteractive = BuildInteractivePrefabs(roleMaterials, cues);
        int builtModules = BuildRoomModules();
        int mappedPairs = BuildGreyboxArtMap();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[AssetPack] Tamamlandı: {builtBase} modüler + {builtInteractive} etkileşimli + {builtModules} hazır oda modülü = {builtBase + builtInteractive + builtModules} prefab, {cues.Count} SoundCue, {mappedPairs} Greybox→Art eşlemesi ({palette.name}).");
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Asset Paketi/2 - Etkin Paleti Tüm AssetPack'e Uygula", priority = 11)]
    public static void ApplyActivePalette()
    {
        Palette palette = ResolvePalette();
        SyncPaletteMaterials(palette);
        AssetDatabase.SaveAssets();
        Debug.Log($"[AssetPack] Tüm M_AP_* malzemeleri etkin palet ile güncellendi: {palette.name}");
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Asset Paketi/3 - AssetPack Katalog Sahnesini Kur ve Aç", priority = 12)]
    public static void BuildCatalogScene()
    {
        Palette palette = ResolvePalette();
        if (!Directory.Exists(Path.Combine(JamStudioStyle.ProjectRoot, PrefabsFolder)))
            BuildAll();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Skybox & Fog from active Palette
        PaletteTools.Generate(palette);
        Material sky = PaletteTools.SkyFor(palette);
        if (sky != null) RenderSettings.skybox = sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = palette.fog;
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 160f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = palette.skyTop;
        RenderSettings.ambientEquatorColor = palette.skyHorizon;
        RenderSettings.ambientGroundColor = palette.skyBottom;

        // Warm crisp key sunlight
        var sunGo = new GameObject("Gunes_Isigi");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.96f, 0.88f);
        sun.intensity = 1.65f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

        // Main overview camera
        var camGo = new GameObject("Katalog_Kamerasi");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 45f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 250f;
        camGo.transform.position = new Vector3(18f, 15f, -18f);
        camGo.transform.LookAt(new Vector3(18f, 1.5f, 14f));

        // Showcase floor slab resized dynamically after placing rows so nothing ever floats!
        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsFolder}/M_AP_Zemin.mat");
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Katalog_Zemini";
        if (floorMat != null) ground.GetComponent<Renderer>().sharedMaterial = floorMat;

        RenderSettings.fogStartDistance = 95f;
        RenderSettings.fogEndDistance = 260f;

        // Place each category in its own clean row along +Z
        string[] folders =
        {
            "01_Mimari",
            "02_Siper_Endustriyel",
            "03_Ofis_Etkilesim",
            "04_DisMekan_Silah",
            "05_Etkilesimli_Hazir",
            "06_Tema_Korku_BilimKurgu",
            "07_Hazir_Moduller",
        };
        float rowZ = 0f;
        foreach (string folder in folders)
        {
            string fullFolder = $"{PrefabsFolder}/{folder}";
            if (!AssetDatabase.IsValidFolder(fullFolder)) continue;

            var rowRoot = new GameObject("Kat_" + folder);
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { fullFolder });
            var prefabs = guids
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null)
                .OrderBy(p => p.name, StringComparer.OrdinalIgnoreCase)
                .ToList();

            float cursorX = 0f;
            float maxDepth = 4f;
            int col = 0;
            foreach (GameObject prefab in prefabs)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.transform.SetParent(rowRoot.transform, false);

                Bounds b = MeasureWorldBounds(inst);
                float w = Mathf.Max(1.6f, b.size.x);
                float d = Mathf.Max(1.6f, b.size.z);
                float centerOffsetX = b.center.x;
                float minY = b.min.y;
                float spawnY = minY < -0.02f ? -minY : 0f;
                // Lift ceiling lamps & wall mounts so they are clearly visible in the gallery
                if (prefab.name.Contains("TavanFloresan") || prefab.name.Contains("TavanLambasi"))
                    spawnY = 2.6f;
                else if (prefab.name.Contains("DuvarSalteri") || prefab.name.Contains("Salter_Duvar") || prefab.name.Contains("DuvarAlarmi") || prefab.name.Contains("Alarm_Duvar") || prefab.name.Contains("GuvenlikKamerasi"))
                    spawnY = 1.4f;
                else if (prefab.name.Contains("WPN_") || prefab.name.Contains("Anahtar"))
                    spawnY = 0.85f;

                inst.transform.position = new Vector3(cursorX + w * 0.5f - centerOffsetX, spawnY, rowZ);
                cursorX += w + 1.8f;
                maxDepth = Mathf.Max(maxDepth, d);
                col++;
                if (col == 8)
                {
                    col = 0;
                    cursorX = 0f;
                    rowZ += maxDepth + 3.2f;
                    maxDepth = 4f;
                }
            }
            rowZ += maxDepth + 4.5f;
        }

        // Dynamically size showcase ground to cover all rows + diorama cleanly
        float maxZ = rowZ + 8f;
        ground.transform.position = new Vector3(14f, -0.25f, (maxZ - 12f) * 0.5f);
        ground.transform.localScale = new Vector3(92f, 0.5f, maxZ + 18f);

        // Build a compact assembled Mini-Diorama corner resting cleanly ON TOP (Y=+0.25 so slab [-0.25..0] sits flush on Y=0 with zero Z-fighting!)
        BuildDioramaCorner(new Vector3(-14f, 0.25f, 0f));

        EditorSceneManager.SaveScene(scene, CatalogScenePath);
        Debug.Log($"[AssetPack] Katalog sahnesi kaydedildi: {CatalogScenePath}");
    }

    private static void BuildDioramaCorner(Vector3 origin)
    {
        var root = new GameObject("Diorama_Ornek_Oda");
        root.transform.position = origin;

        void Place(string relPath, Vector3 localPos, float rotY = 0f)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{relPath}.prefab");
            if (pf == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        }

        // 8x8 tiled floor (2x2 of 4x4 slabs)
        Place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(0, 0, 0));
        Place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(4, 0, 0));
        Place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(0, 0, 4));
        Place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(4, 0, 4));

        // Back wall: Doorway + Window
        Place("01_Mimari/AP_DVR_Ic_KapiTek_4m", new Vector3(0, 0, 8));
        Place("01_Mimari/AP_DVR_Ic_Pencere_4m", new Vector3(4, 0, 8));
        Place("05_Etkilesimli_Hazir/Pref_AP_Kapi_Menteseli", new Vector3(1.25f, 0, 8));

        // Left wall (rotY=-90 maps +X -> +Z, so Z=0..4 and Z=4..8)
        Place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 0), -90f);
        Place("01_Mimari/AP_DVR_Ic_KanalAgzi_4m", new Vector3(0, 0, 4), -90f);
        Place("01_Mimari/AP_DVR_KoseKolonu_Y3.5", new Vector3(0, 0, 8));
        Place("01_Mimari/AP_SUT_Kare_0.5_Y3.5", new Vector3(4, 0, 4));

        // Interior dressing & tactical cover (cleanly spaced with zero clipping)
        Place("02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m", new Vector3(2.4f, 0, 2.0f), 15f);
        Place("05_Etkilesimli_Hazir/Pref_AP_Varil_Patlayici", new Vector3(6.8f, 0, 6.8f));
        Place("05_Etkilesimli_Hazir/Pref_AP_Kasa_Tasinabilir", new Vector3(4.5f, 0, 6.2f), 20f);
        Place("05_Etkilesimli_Hazir/Pref_AP_Terminal_Etkilesim", new Vector3(1.1f, 0, 6.6f), 180f);
        Place("05_Etkilesimli_Hazir/Pref_AP_Pil_Tasinabilir", new Vector3(2.6f, 0, 6.3f));
        Place("05_Etkilesimli_Hazir/Pref_AP_Yuva_Enerji", new Vector3(3.3f, 0, 6.6f));
        Place("05_Etkilesimli_Hazir/Pref_AP_Ilkyardim_Cantasi", new Vector3(4.4f, 0.0f, 2.2f));
        Place("05_Etkilesimli_Hazir/Pref_AP_Cephane_Sandigi", new Vector3(5.3f, 0.0f, 2.2f));
        Place("01_Mimari/AP_MRD_Duz_G2_Y2", new Vector3(7.0f, 0, 0.4f), 0f);
    }

    public static Palette ResolvePalette()
    {
        Palette active = Palette.Active;
        if (active != null) return active;
        if (!PaletteTools.StarterExists) PaletteTools.CreateStarterPalettes();
        Palette villa = AssetDatabase.LoadAssetAtPath<Palette>($"{PaletteTools.PaletteFolder}/PAL_Villa_Gunduz.asset");
        if (villa != null)
        {
            PaletteTools.SetActive(villa);
            return villa;
        }
        string[] guids = AssetDatabase.FindAssets("t:Palette");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<Palette>(AssetDatabase.GUIDToAssetPath(guids[0]));
        return ScriptableObject.CreateInstance<Palette>();
    }

    private static void ConfigureTextures()
    {
        if (!AssetDatabase.IsValidFolder(TexturesFolder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TexturesFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool dirty = false;
            if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; dirty = true; }
            if (importer.maxTextureSize != 512) { importer.maxTextureSize = 512; dirty = true; }
            if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            if (importer.anisoLevel < 4) { importer.anisoLevel = 4; dirty = true; }
            if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }
    }

    private static void ConfigureUiIcons()
    {
        if (!AssetDatabase.IsValidFolder(UiIconsFolder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { UiIconsFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.maxTextureSize != 256) { importer.maxTextureSize = 256; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }
    }

    private static Dictionary<string, SoundCue> ConfigureAudioAndBuildCues()
    {
        var cues = new Dictionary<string, SoundCue>(StringComparer.OrdinalIgnoreCase);
        if (!AssetDatabase.IsValidFolder(AudioFolder)) return cues;
        JamKitEditorUtil.EnsureFolder(AudioCuesFolder);

        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) continue;
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null)
            {
                bool dirty = false;
                if (!importer.forceToMono) { importer.forceToMono = true; dirty = true; }
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.7f;
                    importer.defaultSampleSettings = settings;
                    dirty = true;
                }
                if (dirty) importer.SaveAndReimport();
            }

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) continue;

            string stem = Path.GetFileNameWithoutExtension(path); // SFX_AP_Kapi_Acil
            string cueName = stem.StartsWith("SFX_", StringComparison.OrdinalIgnoreCase)
                ? "SC_" + stem.Substring(4)
                : "SC_" + stem;
            string cuePath = $"{AudioCuesFolder}/{cueName}.asset";
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(cuePath);
            if (cue == null)
            {
                cue = ScriptableObject.CreateInstance<SoundCue>();
                AssetDatabase.CreateAsset(cue, cuePath);
            }

            bool isUi = stem.IndexOf("_UI_", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isSiren = stem.IndexOf("Siren", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isExplosion = stem.IndexOf("Patlama", StringComparison.OrdinalIgnoreCase) >= 0;

            cue.clips = new[] { clip };
            cue.bus = isUi ? AudioBus.Ui : AudioBus.Sfx;
            cue.volume = isExplosion ? 0.95f : (isSiren ? 0.65f : 0.8f);
            cue.volumeVariance = isUi ? 0.0f : 0.08f;
            cue.pitch = 1f;
            cue.pitchVariance = isUi || isSiren ? 0.0f : 0.06f;
            cue.loop = isSiren;
            cue.spatialBlend = isUi ? 0f : 1f;
            cue.minDistance = isExplosion ? 4f : 1.5f;
            cue.maxDistance = isExplosion ? 48f : (isSiren ? 32f : 22f);
            EditorUtility.SetDirty(cue);
            cues[cueName] = cue;
        }
        return cues;
    }

    private static void ConfigureModels()
    {
        if (!AssetDatabase.IsValidFolder(ModelsFolder)) return;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            bool dirty = false;
            if (importer.importCameras) { importer.importCameras = false; dirty = true; }
            if (importer.importLights) { importer.importLights = false; dirty = true; }
            if (importer.importAnimation) { importer.importAnimation = false; dirty = true; }
            // ImportViaMaterialDescription + InPrefab preserves exact Blender Mat_* slot names
            // in submesh order with ZERO external loose material files on disk!
            if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                dirty = true;
            }
            if (importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
            {
                importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                dirty = true;
            }
            if (importer.meshCompression != ModelImporterMeshCompression.Low)
            {
                importer.meshCompression = ModelImporterMeshCompression.Low;
                dirty = true;
            }
            if (!importer.isReadable)
            {
                importer.isReadable = true;
                dirty = true;
            }
            if (dirty) importer.SaveAndReimport();
        }
    }

    public static Dictionary<string, Material> SyncPaletteMaterials(Palette palette)
    {
        JamKitEditorUtil.EnsureFolder(MaterialsFolder);
        Shader matte = Shader.Find("Jam/Matte");
        if (matte == null)
        {
            Debug.LogError("[AssetPack] Jam/Matte shader bulunamadı!");
            return new Dictionary<string, Material>();
        }

        // Role -> (texture filename, texture strength, rim strength, accent emission)
        var roleConfig = new Dictionary<string, (string tex, float texStr, float rim, float accent)>
        {
            ["Zemin"] = ("T_AP_ZeminKaro", 0.30f, 0.0f, 0.0f),
            ["Duvar"] = ("T_AP_BetonPanel", 0.28f, 0.0f, 0.0f),
            ["Ikincil_Duvar"] = ("T_AP_BetonPanel", 0.22f, 0.0f, 0.0f),
            ["Siper"] = ("T_AP_AhsapTahta", 0.26f, 0.08f, 0.0f),
            ["Metal"] = ("T_AP_MetalPlaka", 0.30f, 0.18f, 0.0f),
            ["Esya"] = ("T_AP_OlukluSac", 0.22f, 0.08f, 0.0f),
            ["Karakter"] = (null, 0.0f, 0.20f, 0.0f),
            ["Karakter_Ikincil"] = (null, 0.0f, 0.16f, 0.0f),
            ["Koyu"] = ("T_AP_IzgaraZemin", 0.18f, 0.10f, 0.0f),
            ["Vurgu"] = (null, 0.0f, 0.22f, 0.38f),
            ["Tehlike"] = (null, 0.0f, 0.18f, 0.30f),
        };

        var map = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);

        foreach (var kv in roleConfig)
        {
            string role = kv.Key;
            Palette.Entry entry = FindEntry(palette, role);
            Material m = GetOrCreateMaterial($"{MaterialsFolder}/M_AP_{role}.mat", matte);
            m.SetColor("_BaseColor", entry.color);
            m.SetColor("_ShadeColor", Palette.ShadeOf(entry));
            m.SetFloat("_RimStrength", kv.Value.rim);
            m.SetColor("_RimColor", Color.Lerp(entry.color, Color.white, 0.65f));
            m.SetColor("_AccentColor", entry.color);
            m.SetFloat("_AccentStrength", kv.Value.accent);

            if (!string.IsNullOrEmpty(kv.Value.tex))
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{kv.Value.tex}.png");
                m.SetTexture("_BaseMap", tex);
                m.SetFloat("_TextureStrength", tex != null ? kv.Value.texStr : 0f);
            }
            else
            {
                m.SetTexture("_BaseMap", null);
                m.SetFloat("_TextureStrength", 0f);
            }

            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            map["Mat_" + role] = m;
            map[role] = m;
        }

        // Bonus extra textured materials for artists to paint walls/trim/floors
        SyncExtraSurfaceMaterial(matte, palette, "M_AP_TuglaDuvar", "Duvar", "T_AP_TuglaDuvar", 0.38f);
        SyncExtraSurfaceMaterial(matte, palette, "M_AP_TehlikeSeridi", "Vurgu", "T_AP_TehlikeSeridi", 0.65f);
        SyncExtraSurfaceMaterial(matte, palette, "M_AP_IzgaraZemin", "Metal", "T_AP_IzgaraZemin", 0.42f);

        return map;
    }

    private static void SyncExtraSurfaceMaterial(Shader matte, Palette palette, string matName, string role, string texName, float texStrength)
    {
        Palette.Entry entry = FindEntry(palette, role);
        Material m = GetOrCreateMaterial($"{MaterialsFolder}/{matName}.mat", matte);
        m.SetColor("_BaseColor", entry.color);
        m.SetColor("_ShadeColor", Palette.ShadeOf(entry));
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesFolder}/{texName}.png");
        m.SetTexture("_BaseMap", tex);
        m.SetFloat("_TextureStrength", tex != null ? texStrength : 0f);
        m.SetFloat("_AccentStrength", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
    }

    private static Palette.Entry FindEntry(Palette palette, string role)
    {
        if (palette != null && palette.entries != null)
        {
            foreach (Palette.Entry e in palette.entries)
                if (string.Equals(e.role, role, StringComparison.OrdinalIgnoreCase))
                    return e;
        }
        return new Palette.Entry { role = role, color = new Color(0.72f, 0.72f, 0.68f, 1f) };
    }

    private static Material GetOrCreateMaterial(string path, Shader shader)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader != shader)
        {
            m.shader = shader;
        }
        return m;
    }

    private static int BuildBasePrefabs(Dictionary<string, Material> roleMaterials)
    {
        int count = 0;
        foreach (AssetSpec spec in Specs)
        {
            string fbxPath = $"{ModelsFolder}/{spec.Folder}/{spec.ModelName}.fbx";
            Mesh mesh = LoadPrimaryMesh(fbxPath, out string[] slotNames);
            if (mesh == null)
            {
                Debug.LogWarning($"[AssetPack] Mesh bulunamadı: {fbxPath}");
                continue;
            }

            string prefabSubFolder = spec.Folder == "05_Tema_Korku_BilimKurgu"
                ? "06_Tema_Korku_BilimKurgu"
                : spec.Folder;
            string outFolder = $"{PrefabsFolder}/{prefabSubFolder}";
            JamKitEditorUtil.EnsureFolder(outFolder);
            string prefabPath = $"{outFolder}/{spec.PrefabName}.prefab";

            var root = new GameObject(spec.PrefabName);
            try
            {
                var mf = root.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = root.AddComponent<MeshRenderer>();
                mr.sharedMaterials = MapSlotMaterials(mesh.subMeshCount, slotNames, roleMaterials);

                if (spec.Role.HasValue)
                {
                    var ld = root.AddComponent<LDRole>();
                    ld.role = spec.Role.Value;
                }

                var surf = root.AddComponent<Surface>();
                surf.type = spec.Surface;

                AddColliders(root, mesh.bounds, spec.Collider);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                count++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        return count;
    }

    private static int BuildInteractivePrefabs(Dictionary<string, Material> roleMaterials, Dictionary<string, SoundCue> cues)
    {
        JamKitEditorUtil.EnsureFolder(InteractiveFolder);
        int count = 0;

        SoundCue Cue(string key) => cues != null && cues.TryGetValue(key, out SoundCue c) ? c : null;

        // 1. Hinged Door (Kanat child swings around hinge (0,0,0))
        count += BuildInteractivePrefab("Pref_AP_Kapi_Menteseli", root =>
        {
            GameObject leaf = AttachModelChild(root, "Kanat", "01_Mimari/SM_KPI_Kanat_Tek_1.5x2.5", roleMaterials, out Bounds b);
            AddBoxCollider(leaf, b.center, b.size);
            leaf.AddComponent<Surface>().type = SurfaceType.Metal;
            var door = root.AddComponent<Door>();
            door.panel = leaf.transform;
            door.motion = DoorMotion.Hinged;
            door.openAngle = 95f;
            door.openSeconds = 0.55f;
            door.interactable = true;
            door.openSound = Cue("SC_AP_Kapi_Acil");
            door.closeSound = Cue("SC_AP_Kapi_Kapan");
            door.lockedSound = Cue("SC_AP_Kapi_Kilitli");
        });

        // 2. Sliding Door (slides +1.45m along local X)
        count += BuildInteractivePrefab("Pref_AP_Kapi_Surgulu", root =>
        {
            GameObject leaf = AttachModelChild(root, "Kanat", "01_Mimari/SM_KPI_Surgulu_1.5x2.5", roleMaterials, out Bounds b);
            AddBoxCollider(leaf, b.center, b.size);
            leaf.AddComponent<Surface>().type = SurfaceType.Metal;
            var door = root.AddComponent<Door>();
            door.panel = leaf.transform;
            door.motion = DoorMotion.Sliding;
            door.slideOffset = new Vector3(1.45f, 0f, 0f);
            door.openSeconds = 0.5f;
            door.interactable = true;
            door.openSound = Cue("SC_AP_Kapi_Acil");
            door.closeSound = Cue("SC_AP_Kapi_Kapan");
            door.lockedSound = Cue("SC_AP_Kapi_Kilitli");
        });

        // 3. Explosive Barrel (Health + ExplosiveProp + red Tehlike highlight)
        count += BuildInteractivePrefab("Pref_AP_Varil_Patlayici", root =>
        {
            AttachModelOnRoot(root, "02_Siper_Endustriyel/SM_VRL_Varil", roleMaterials, out Bounds b, forceDangerBarrel: true);
            AddCapsuleColliderY(root, b);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var ld = root.AddComponent<LDRole>();
            ld.role = LDRoleType.AlcakSiper;
            var health = root.AddComponent<Health>();
            health.maximum = 35f;
            var exp = root.AddComponent<ExplosiveProp>();
            exp.radius = 5.5f;
            exp.damage = 90f;
            exp.force = 12f;
            exp.fuse = 0.14f;
            exp.sound = Cue("SC_AP_Patlama_Varil");
        });

        // 4. Carryable Crate
        count += BuildInteractivePrefab("Pref_AP_Kasa_Tasinabilir", root =>
        {
            AttachModelOnRoot(root, "02_Siper_Endustriyel/SM_KSA_Kasa_1m", roleMaterials, out Bounds b);
            AddBoxCollider(root, b.center, b.size);
            root.AddComponent<Surface>().type = SurfaceType.Wood;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 7f;
            var carry = root.AddComponent<Carryable>();
            carry.key = "Kasa";
            carry.prompt = "Kasayı al";
            carry.throwable = true;
            carry.throwDamage = 18f;
            carry.impactSound = Cue("SC_AP_Kasa_Carpa");
        });

        // 5. Carryable Energy Cell (key = "Pil", fits Pref_AP_Yuva_Enerji!)
        count += BuildInteractivePrefab("Pref_AP_Pil_Tasinabilir", root =>
        {
            AttachModelOnRoot(root, "03_Ofis_Etkilesim/SM_ETK_EnerjiPili", roleMaterials, out Bounds b);
            AddCapsuleColliderY(root, b);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 3.5f;
            var carry = root.AddComponent<Carryable>();
            carry.key = "Pil";
            carry.prompt = "Enerji pilini al";
            carry.throwable = true;
            carry.throwDamage = 12f;
            carry.impactSound = Cue("SC_AP_Kasa_Carpa");
        });

        // 6. Energy Socket (accepts key = "Pil" at cradle attach point Y=0.61)
        count += BuildInteractivePrefab("Pref_AP_Yuva_Enerji", root =>
        {
            AttachModelOnRoot(root, "03_Ofis_Etkilesim/SM_ETK_EnerjiYuvasi", roleMaterials, out Bounds b);
            AddBoxCollider(root, b.center, b.size);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var attach = new GameObject("Pil_Noktasi");
            attach.transform.SetParent(root.transform, false);
            attach.transform.localPosition = new Vector3(0f, 0.61f, 0f);
            var socket = root.AddComponent<Socket>();
            socket.acceptKey = "Pil";
            socket.attach = attach.transform;
            socket.radius = 0.65f;
            socket.alignRotation = true;
            socket.insertSound = Cue("SC_AP_Pil_Yerles");
            socket.removeSound = Cue("SC_AP_Pil_Cikar");
        });

        // 7. Interactive Control Terminal
        count += BuildInteractivePrefab("Pref_AP_Terminal_Etkilesim", root =>
        {
            AttachModelOnRoot(root, "03_Ofis_Etkilesim/SM_ETK_KontrolTerminali", roleMaterials, out Bounds b);
            AddBoxCollider(root, b.center, b.size);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var inter = root.AddComponent<Interactable>();
            inter.prompt = "Terminali kullan";
            inter.lockedPrompt = "Erişim reddedildi";
            inter.cooldown = 0.4f;
        });

        // 8. Wall Lever Switch
        count += BuildInteractivePrefab("Pref_AP_Salter_Duvar", root =>
        {
            AttachModelOnRoot(root, "03_Ofis_Etkilesim/SM_ETK_DuvarSalteri", roleMaterials, out Bounds b);
            AddBoxCollider(root, b.center, b.size);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var sw = root.AddComponent<Switch>();
            sw.onPrompt = "Şalteri aç";
            sw.offPrompt = "Şalteri kapat";
            sw.sound = Cue("SC_AP_Salter_Tik");
        });

        // 9. Faulty Flickering Ceiling Fluorescent Lamp (G1 LightFlicker!)
        count += BuildInteractivePrefab("Pref_AP_TavanLambasi_Arizali", root =>
        {
            AttachModelOnRoot(root, "03_Ofis_Etkilesim/SM_ISK_TavanFloresan", roleMaterials, out Bounds b);
            AddBoxCollider(root, b.center, b.size);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var lampGo = new GameObject("Floresan_Isigi");
            lampGo.transform.SetParent(root.transform, false);
            lampGo.transform.localPosition = new Vector3(0f, -0.24f, 0f);
            var light = lampGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.92f, 0.96f, 1.0f);
            light.intensity = 14f;
            light.range = 9f;
            light.shadows = LightShadows.None;
            var flicker = lampGo.AddComponent<LightFlicker>();
            flicker.style = FlickerStyle.Faulty;
            flicker.speed = 1.1f;
            flicker.minimum = 0.08f;
            flicker.cutSound = Cue("SC_AP_Floresan_Cizirti");
        });

        // 10. Rotating Wall Alarm Beacon (G1 AlarmLight!)
        count += BuildInteractivePrefab("Pref_AP_Alarm_Duvar", root =>
        {
            AttachModelOnRoot(root, "03_Ofis_Etkilesim/SM_ISK_DuvarAlarmi", roleMaterials, out Bounds b);
            AddBoxCollider(root, b.center, b.size);
            root.AddComponent<Surface>().type = SurfaceType.Metal;
            var beaconGo = new GameObject("Alarm_Kaynagi");
            beaconGo.transform.SetParent(root.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 0f, 0.22f);
            var alarm = beaconGo.AddComponent<AlarmLight>();
            alarm.motion = AlarmMotion.Rotate;
            alarm.activeOnStart = true;
            alarm.intensity = 22f;
            alarm.range = 10f;
            alarm.speed = 1.25f;
            alarm.siren = Cue("SC_AP_Alarm_Siren");
        });

        // 11. Health Medkit Pickup (bobs & spins, collect on touch)
        count += BuildInteractivePrefab("Pref_AP_Ilkyardim_Cantasi", root =>
        {
            GameObject vis = AttachModelChild(root, "Gorsel", "03_Ofis_Etkilesim/SM_EQP_IlkyardimCantasi", roleMaterials, out _);
            var trig = root.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.22f, 0f);
            trig.radius = 0.55f;
            var pickup = root.AddComponent<Pickup>();
            pickup.kind = PickupKind.Health;
            pickup.healAmount = 35f;
            pickup.collectOnTouch = true;
            pickup.visual = vis.transform;
            pickup.sound = Cue("SC_AP_Topla_Can");
        });

        // 12. Ammo Box Pickup
        count += BuildInteractivePrefab("Pref_AP_Cephane_Sandigi", root =>
        {
            GameObject vis = AttachModelChild(root, "Gorsel", "03_Ofis_Etkilesim/SM_EQP_CephaneSandigi", roleMaterials, out _);
            var trig = root.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.22f, 0f);
            trig.radius = 0.55f;
            var pickup = root.AddComponent<Pickup>();
            pickup.kind = PickupKind.Ammo;
            pickup.ammo = 30;
            pickup.collectOnTouch = true;
            pickup.visual = vis.transform;
            pickup.sound = Cue("SC_AP_Topla_Cephane");
        });

        // 13. Keycard Item Pickup (press E to pick up; designer drops ItemDefinition into item slot)
        count += BuildInteractivePrefab("Pref_AP_Anahtar_Karti", root =>
        {
            GameObject vis = AttachModelChild(root, "Gorsel", "03_Ofis_Etkilesim/SM_EQP_AnahtarKarti", roleMaterials, out _);
            vis.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            vis.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.16f, 0f);
            col.size = new Vector3(0.45f, 0.35f, 0.45f);
            var pickup = root.AddComponent<Pickup>();
            pickup.kind = PickupKind.Item;
            pickup.collectOnTouch = false;
            pickup.visual = vis.transform;
            pickup.sound = Cue("SC_AP_Topla_Anahtar");
        });

        return count;
    }

    /// <summary>
    /// Builds 4 pre-assembled, LD-compliant dressed modular room prefabs (07_Hazir_Moduller)
    /// using nested AssetPack prefabs so designers can drop entire rooms on the 4m grid.
    /// </summary>
    private static int BuildRoomModules()
    {
        JamKitEditorUtil.EnsureFolder(ModulesFolder);
        int count = 0;

        int MakeModule(string name, Action<Action<string, Vector3, float>> build)
        {
            var root = new GameObject(name);
            try
            {
                void Place(string relPath, Vector3 localPos, float rotY)
                {
                    var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{relPath}.prefab");
                    if (pf == null) return;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                    inst.transform.SetParent(root.transform, false);
                    inst.transform.localPosition = localPos;
                    inst.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
                }

                build(Place);
                PrefabUtility.SaveAsPrefabAsset(root, $"{ModulesFolder}/{name}.prefab");
                return 1;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // 1. 4x8 Tactical Hallway (rotY=-90 maps +X->+Z; rotY=+90 maps +X->-Z)
        count += MakeModule("Mod_AP_Koridor_4x8", place =>
        {
            place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(0, 0, 0), 0);
            place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(0, 0, 4), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 0), -90);
            place("01_Mimari/AP_DVR_Ic_Pencere_4m", new Vector3(0, 0, 4), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(4, 0, 4), 90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(4, 0, 8), 90);
            place("01_Mimari/AP_DVR_Ic_KapiTek_4m", new Vector3(0, 0, 8), 0);
            place("01_Mimari/AP_DVR_KoseKolonu_Y3.5", new Vector3(0, 0, 8), 0);
            place("01_Mimari/AP_DVR_KoseKolonu_Y3.5", new Vector3(4, 0, 8), 0);
            place("05_Etkilesimli_Hazir/Pref_AP_Kapi_Menteseli", new Vector3(1.25f, 0, 8), 0);
            place("01_Mimari/AP_TVN_Kiris_4m", new Vector3(0, 3.5f, 4), 0);
            place("05_Etkilesimli_Hazir/Pref_AP_TavanLambasi_Arizali", new Vector3(2.0f, 3.45f, 4.0f), 90);
            place("05_Etkilesimli_Hazir/Pref_AP_Alarm_Duvar", new Vector3(3.85f, 2.7f, 6.8f), -90);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_KabloKopru_2m", new Vector3(2.0f, 0, 3.0f), 0);
        });

        // 2. 8x8 Security Control Room (with Battery+Socket puzzle, Terminal, Cover & Pickups)
        count += MakeModule("Mod_AP_GuvenlikOdasi_8x8", place =>
        {
            for (int gx = 0; gx < 2; gx++)
                for (int gz = 0; gz < 2; gz++)
                    place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(gx * 4, 0, gz * 4), 0);

            place("01_Mimari/AP_DVR_Ic_KapiTek_4m", new Vector3(0, 0, 0), 0);
            place("01_Mimari/AP_DVR_Ic_Pencere_4m", new Vector3(4, 0, 0), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 8), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(4, 0, 8), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 0), -90);
            place("01_Mimari/AP_DVR_Ic_KanalAgzi_4m", new Vector3(0, 0, 4), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(8, 0, 4), 90);
            place("01_Mimari/AP_DVR_Ic_Pencere_4m", new Vector3(8, 0, 8), 90);
            foreach (var c in new[] { new Vector3(0, 0, 0), new Vector3(8, 0, 0), new Vector3(0, 0, 8), new Vector3(8, 0, 8) })
                place("01_Mimari/AP_DVR_KoseKolonu_Y3.5", c, 0);
            place("05_Etkilesimli_Hazir/Pref_AP_Kapi_Surgulu", new Vector3(1.25f, 0, 0), 0);

            place("03_Ofis_Etkilesim/AP_OFIS_Masa", new Vector3(5.6f, 0, 6.2f), 180);
            place("03_Ofis_Etkilesim/AP_OFIS_Bilgisayar", new Vector3(5.6f, 0.78f, 6.2f), 180);
            place("03_Ofis_Etkilesim/AP_OFIS_Sandalye", new Vector3(5.6f, 0, 5.2f), 165);
            place("03_Ofis_Etkilesim/AP_OFIS_SunucuRafi", new Vector3(7.1f, 0, 7.1f), 180);
            place("03_Ofis_Etkilesim/AP_OFIS_DosyaDolabi", new Vector3(3.6f, 0, 7.2f), 180);
            place("05_Etkilesimli_Hazir/Pref_AP_Terminal_Etkilesim", new Vector3(1.6f, 0, 7.1f), 180);
            place("05_Etkilesimli_Hazir/Pref_AP_Yuva_Enerji", new Vector3(0.9f, 0, 2.2f), 90);
            place("05_Etkilesimli_Hazir/Pref_AP_Pil_Tasinabilir", new Vector3(6.8f, 0, 2.0f), 0);
            place("05_Etkilesimli_Hazir/Pref_AP_Salter_Duvar", new Vector3(0.15f, 1.4f, 4.0f), 90);
            place("05_Etkilesimli_Hazir/Pref_AP_Ilkyardim_Cantasi", new Vector3(6.8f, 0, 4.2f), 0);
            place("05_Etkilesimli_Hazir/Pref_AP_Cephane_Sandigi", new Vector3(2.4f, 0, 4.4f), 0);
        });

        // 3. 8x12 Industrial Warehouse Combat Bay
        count += MakeModule("Mod_AP_DepoOdasi_8x12", place =>
        {
            for (int gx = 0; gx < 2; gx++)
                for (int gz = 0; gz < 3; gz++)
                    place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(gx * 4, 0, gz * 4), 0);

            place("01_Mimari/AP_DVR_Ic_KapiTek_4m", new Vector3(0, 0, 0), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(4, 0, 0), 0);
            place("01_Mimari/AP_DVR_Ic_KapiTek_4m", new Vector3(4, 0, 12), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 12), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 0), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 4), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 8), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(8, 0, 4), 90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(8, 0, 8), 90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(8, 0, 12), 90);
            foreach (var c in new[] { new Vector3(0, 0, 0), new Vector3(8, 0, 0), new Vector3(0, 0, 12), new Vector3(8, 0, 12) })
                place("01_Mimari/AP_DVR_KoseKolonu_Y3.5", c, 0);

            // Cover chain (3.5-5.0m spacing for LD Rule 5!)
            place("02_Siper_Endustriyel/AP_RAF_Depo_3m_Y3.5", new Vector3(1.1f, 0, 6.0f), 90);
            place("02_Siper_Endustriyel/AP_FRK_Forklift", new Vector3(6.0f, 0, 4.2f), -110);
            place("02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m", new Vector3(4.2f, 0, 8.2f), 10);
            place("02_Siper_Endustriyel/AP_PLT_Palet_Yuklu", new Vector3(2.2f, 0, 2.6f), 12);
            place("05_Etkilesimli_Hazir/Pref_AP_Varil_Patlayici", new Vector3(6.4f, 0, 9.5f), 0);
            place("05_Etkilesimli_Hazir/Pref_AP_Kasa_Tasinabilir", new Vector3(5.6f, 0, 1.8f), 25);
        });

        // 4. 8x8 Sci-Fi Research Lab (Pack 5 showcase module!)
        count += MakeModule("Mod_AP_BilimLab_8x8", place =>
        {
            for (int gx = 0; gx < 2; gx++)
                for (int gz = 0; gz < 2; gz++)
                    place("01_Mimari/AP_ZMN_4x4_Karo", new Vector3(gx * 4, 0, gz * 4), 0);

            place("06_Tema_Korku_BilimKurgu/AP_BLG_KapiCerceve_Altigen", new Vector3(0, 0, 0), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(4, 0, 0), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 8), 0);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_KapiCerceve_Altigen", new Vector3(4, 0, 8), 0);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 0), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(0, 0, 4), -90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(8, 0, 4), 90);
            place("01_Mimari/AP_DVR_Ic_Duz_4m", new Vector3(8, 0, 8), 90);
            foreach (var c in new[] { new Vector3(0, 0, 0), new Vector3(8, 0, 0), new Vector3(0, 0, 8), new Vector3(8, 0, 8) })
                place("01_Mimari/AP_DVR_KoseKolonu_Y3.5", c, 0);

            place("06_Tema_Korku_BilimKurgu/AP_BLG_Reaktor_Cekirdek", new Vector3(4.0f, 0, 4.0f), 0);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_Kapsul_Stasis", new Vector3(1.2f, 0, 6.6f), 0);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_Kapsul_Stasis", new Vector3(6.8f, 0, 1.4f), 180);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_Konsol_Kavisli", new Vector3(6.0f, 0, 5.8f), -135);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_Siper_Enerji_2m", new Vector3(2.2f, 0, 2.4f), -35);
            place("06_Tema_Korku_BilimKurgu/AP_BLG_HologramMasasi", new Vector3(1.8f, 0, 4.6f), 0);
        });

        return count;
    }

    private static int BuildInteractivePrefab(string prefabName, Action<GameObject> configure)
    {
        var root = new GameObject(prefabName);
        try
        {
            configure(root);
            PrefabUtility.SaveAsPrefabAsset(root, $"{InteractiveFolder}/{prefabName}.prefab");
            return 1;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[AssetPack] Etkileşimli prefab hatası ({prefabName}): {ex.Message}");
            return 0;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static int BuildGreyboxArtMap()
    {
        var map = AssetDatabase.LoadAssetAtPath<JamGreyboxArtMap>(ArtMapPath);
        if (map == null)
        {
            map = ScriptableObject.CreateInstance<JamGreyboxArtMap>();
            AssetDatabase.CreateAsset(map, ArtMapPath);
        }

        const string lib = "Assets/_LevelProject/PrefabKutuphanesi/Prefablar";
        var pairs = new (string src, string dst)[]
        {
            // Architecture
            ($"{lib}/01_Zemin/ZMN_4x4.prefab", $"{PrefabsFolder}/01_Mimari/AP_ZMN_4x4_Karo.prefab"),
            ($"{lib}/01_Zemin/ZMN_8x8.prefab", $"{PrefabsFolder}/12_Mimari_Boss_Avlu/AP_ZMN_8x8_Karo.prefab"),
            ($"{lib}/10_Dis_Mekan/ZMN_Dis_8x8.prefab", $"{PrefabsFolder}/12_Mimari_Boss_Avlu/AP_ZMN_8x8_Karo.prefab"),
            ($"{lib}/02_Duvar/DVR_Ic_Duz_4m.prefab", $"{PrefabsFolder}/01_Mimari/AP_DVR_Ic_Duz_4m.prefab"),
            ($"{lib}/02_Duvar/DVR_Ic_Duz_2m.prefab", $"{PrefabsFolder}/01_Mimari/AP_DVR_Ic_Duz_2m.prefab"),
            ($"{lib}/02_Duvar/DVR_Ic_KapiTek_4m.prefab", $"{PrefabsFolder}/01_Mimari/AP_DVR_Ic_KapiTek_4m.prefab"),
            ($"{lib}/02_Duvar/DVR_Ic_KapiCift_4m.prefab", $"{PrefabsFolder}/12_Mimari_Boss_Avlu/AP_DVR_Ic_KapiCift_4m.prefab"),
            ($"{lib}/02_Duvar/DVR_Yarim_4m_Y1.prefab", $"{PrefabsFolder}/12_Mimari_Boss_Avlu/AP_DVR_Yarim_4m_Y1.05.prefab"),
            ($"{lib}/02_Duvar/DVR_Ic_PencereAlcak_4m.prefab", $"{PrefabsFolder}/01_Mimari/AP_DVR_Ic_Pencere_4m.prefab"),
            ($"{lib}/02_Duvar/DVR_Ic_KanalAgzi_4m.prefab", $"{PrefabsFolder}/01_Mimari/AP_DVR_Ic_KanalAgzi_4m.prefab"),
            ($"{lib}/02_Duvar/DVR_KoseKolonu_0.25_Y3.5.prefab", $"{PrefabsFolder}/01_Mimari/AP_DVR_KoseKolonu_Y3.5.prefab"),
            ($"{lib}/03_Tavan_Cati/TVN_4x4.prefab", $"{PrefabsFolder}/10_YerIsareti_Detay/AP_ARC_TavanIzgara_4x4.prefab"),
            ($"{lib}/03_Tavan_Cati/CTI_Parapet_4m_Y1.prefab", $"{PrefabsFolder}/12_Mimari_Boss_Avlu/AP_DVR_Yarim_4m_Y1.05.prefab"),
            ($"{lib}/03_Tavan_Cati/KRS_Kiris_4m.prefab", $"{PrefabsFolder}/01_Mimari/AP_TVN_Kiris_4m.prefab"),
            ($"{lib}/04_Merdiven_Rampa/MRD_Duz_G2_Y1.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_MRD_Duz_G2_Y1.prefab"),
            ($"{lib}/04_Merdiven_Rampa/MRD_Duz_G2_Y2.prefab", $"{PrefabsFolder}/01_Mimari/AP_MRD_Duz_G2_Y2.prefab"),
            ($"{lib}/04_Merdiven_Rampa/MRD_Duz_G2_Y4.prefab", $"{PrefabsFolder}/01_Mimari/AP_MRD_Duz_G2_Y4.prefab"),
            ($"{lib}/04_Merdiven_Rampa/RMP_20derece_G2_Y2.prefab", $"{PrefabsFolder}/10_YerIsareti_Detay/AP_ARC_Rampa_20deg_G2_Y2.prefab"),
            ($"{lib}/04_Merdiven_Rampa/RMP_30derece_G2_Y1.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_RMP_30deg_G2_Y1.prefab"),
            ($"{lib}/05_Platform_Korkuluk/BLK_Ziplama_2x2_Y1.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_BLK_Ziplama_2x2_Y1.prefab"),
            ($"{lib}/05_Platform_Korkuluk/BLK_Ziplama_2x2_Y1.25.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_BLK_Ziplama_2x2_Y1.25.prefab"),
            ($"{lib}/05_Platform_Korkuluk/KRK_Korkuluk_2m_Y1.prefab", $"{PrefabsFolder}/01_Mimari/AP_KRK_Korkuluk_2m.prefab"),
            ($"{lib}/05_Platform_Korkuluk/KTW_YurumeYolu_4m.prefab", $"{PrefabsFolder}/10_YerIsareti_Detay/AP_ARC_Kopru_4m.prefab"),
            ($"{lib}/06_Kapi_Pencere_Kanal/KPI_Kanat_Tek_1.5x2.5.prefab", $"{InteractiveFolder}/Pref_AP_Kapi_Menteseli.prefab"),
            ($"{lib}/06_Kapi_Pencere_Kanal/HVL_Kanal_Duz_3m.prefab", $"{PrefabsFolder}/01_Mimari/AP_HVL_Kanal_Duz_3m.prefab"),

            // Cover & Industrial
            ($"{lib}/07_Siper/SPR_BetonBariyer_3m.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_SPR_BetonBariyer_3m.prefab"),
            ($"{lib}/07_Siper/SPR_KumTorbasi_2m.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_SPR_KumTorbasi_2m.prefab"),
            ($"{lib}/07_Siper/SPR_AlcakInce_2m.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_SPR_AlcakInce_2m.prefab"),
            ($"{lib}/07_Siper/SPR_AlcakInce_4m.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_SPR_AlcakInce_4m.prefab"),
            ($"{lib}/07_Siper/SPR_Alcak_1m.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_SPR_Alcak_1m.prefab"),
            ($"{lib}/07_Siper/SPR_Alcak_2m.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_SPR_TaktikSiper_2m.prefab"),
            ($"{lib}/07_Siper/SPR_Yuksek_2m.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_SPR_YuksekBariyer_2m.prefab"),
            ($"{lib}/07_Siper/SPR_Alcak_L_2x2.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_SPR_Alcak_L_2x2.prefab"),
            ($"{lib}/07_Siper/KSA_Kasa_1.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_KSA_Kasa_1m.prefab"),
            ($"{lib}/07_Siper/KSA_Kasa_1.5.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_KSA_Kasa_1.5.prefab"),
            ($"{lib}/07_Siper/KSA_Kasa_2.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_KSA_Kasa_2.prefab"),
            ($"{lib}/07_Siper/KSA_Yigin_2Kat.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_KSA_Yigin_2Kat.prefab"),
            ($"{lib}/07_Siper/KSA_Uzun_2x1x1.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_KSA_Uzun_2x1x1.prefab"),
            ($"{lib}/07_Siper/VRL_Varil.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_VRL_Varil.prefab"),
            ($"{lib}/07_Siper/VRL_Grup_3.prefab", $"{PrefabsFolder}/13_Istek_Kutuphane/AP_VRL_Grup_3.prefab"),
            ($"{lib}/07_Siper/VRL_Varil_Patlayici.prefab", $"{InteractiveFolder}/Pref_AP_Varil_Patlayici.prefab"),
            ($"{lib}/07_Siper/SUT_Kare_0.5_Y3.5.prefab", $"{PrefabsFolder}/01_Mimari/AP_SUT_Kare_0.5_Y3.5.prefab"),
            ($"{lib}/07_Siper/SUT_Yuvarlak_D0.5_Y3.5.prefab", $"{PrefabsFolder}/01_Mimari/AP_SUT_Yuvarlak_D0.5_Y3.5.prefab"),
            ($"{lib}/08_Endustriyel/PLT_Palet_Yuklu.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_PLT_Palet_Yuklu.prefab"),
            ($"{lib}/08_Endustriyel/KNT_Konteyner_6m.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_KNT_Konteyner_6m.prefab"),
            ($"{lib}/08_Endustriyel/RAF_Depo_3m_Y4.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_RAF_Depo_3m_Y3.5.prefab"),
            ($"{lib}/08_Endustriyel/MKN_Jenerator.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_MKN_Jenerator.prefab"),
            ($"{lib}/08_Endustriyel/MKN_KabloMakarasi.prefab", $"{PrefabsFolder}/10_YerIsareti_Detay/AP_DTL_KabloMakarasi.prefab"),
            ($"{lib}/08_Endustriyel/MKN_KontrolPaneli.prefab", $"{InteractiveFolder}/Pref_AP_Terminal_Etkilesim.prefab"),
            ($"{lib}/08_Endustriyel/TNK_Yatay_D2_L5.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_TNK_Yatay_Tank.prefab"),
            ($"{lib}/08_Endustriyel/FRK_Forklift.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_FRK_Forklift.prefab"),
            ($"{lib}/08_Endustriyel/BRU_Boru_D0.3_4m.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_BRU_Boru_4m.prefab"),

            // Vehicles, Exterior & Office
            ($"{lib}/09_Arac/ARC_Kamyonet.prefab", $"{PrefabsFolder}/02_Siper_Endustriyel/AP_ARC_Kamyonet.prefab"),
            ($"{lib}/10_Dis_Mekan/AGC_Agac_Basit.prefab", $"{PrefabsFolder}/04_DisMekan_Silah/AP_DIS_Agac_Genis.prefab"),
            ($"{lib}/10_Dis_Mekan/AGC_Agac_Uzun.prefab", $"{PrefabsFolder}/04_DisMekan_Silah/AP_DIS_Agac_Cam.prefab"),
            ($"{lib}/10_Dis_Mekan/SOK_Bank.prefab", $"{PrefabsFolder}/04_DisMekan_Silah/AP_DIS_Bank.prefab"),
            ($"{lib}/10_Dis_Mekan/SOK_Bariyer_Kollu.prefab", $"{PrefabsFolder}/12_Mimari_Boss_Avlu/AP_DIS_Bariyer_Kollu.prefab"),
            ($"{lib}/10_Dis_Mekan/SOK_Duba.prefab", $"{PrefabsFolder}/10_YerIsareti_Detay/AP_DTL_TrafikKonisi.prefab"),
            ($"{lib}/10_Dis_Mekan/SOK_CopKonteyneri.prefab", $"{PrefabsFolder}/04_DisMekan_Silah/AP_DIS_CopKonteyneri.prefab"),
            ($"{lib}/10_Dis_Mekan/SOK_Lamba.prefab", $"{PrefabsFolder}/03_Ofis_Etkilesim/AP_ISK_SokakLambasi.prefab"),
            ($"{lib}/10_Dis_Mekan/CIT_Tel_4m_Y2.prefab", $"{PrefabsFolder}/04_DisMekan_Silah/AP_DIS_TelCit_4m.prefab"),
            ($"{lib}/11_Ofis/BTK_Saksi.prefab", $"{PrefabsFolder}/10_YerIsareti_Detay/AP_DTL_SaksiBitki.prefab"),
            ($"{lib}/11_Ofis/MSA_Masa_Ofis_1.6.prefab", $"{PrefabsFolder}/03_Ofis_Etkilesim/AP_OFIS_Masa.prefab"),
            ($"{lib}/11_Ofis/SND_Sandalye.prefab", $"{PrefabsFolder}/03_Ofis_Etkilesim/AP_OFIS_Sandalye.prefab"),
            ($"{lib}/11_Ofis/DLP_DosyaDolabi.prefab", $"{PrefabsFolder}/03_Ofis_Etkilesim/AP_OFIS_DosyaDolabi.prefab"),
            ($"{lib}/11_Ofis/DLP_SunucuKabini.prefab", $"{PrefabsFolder}/03_Ofis_Etkilesim/AP_OFIS_SunucuRafi.prefab"),
        };

        var rules = new List<JamGreyboxArtMap.PrefabRule>();
        foreach (var (src, dst) in pairs)
        {
            var g = AssetDatabase.LoadAssetAtPath<GameObject>(src);
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(dst);
            if (g != null && a != null)
            {
                rules.Add(new JamGreyboxArtMap.PrefabRule { greyboxPrefab = g, artPrefab = a });
            }
        }
        map.prefabRules = rules.ToArray();
        EditorUtility.SetDirty(map);
        return rules.Count;
    }

    private static Mesh LoadPrimaryMesh(string fbxPath, out string[] slotNames)
    {
        slotNames = Array.Empty<string>();
        UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
        Mesh mesh = all.OfType<Mesh>().FirstOrDefault();
        if (mesh == null) return null;

        // Read material slot order from the imported FBX's MeshRenderer (Unity stores slot names even with materialImportMode=None)
        var fbxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbxPrefab != null)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            // Fallback: inspect FBX ASCII/binary or renderer material names
            var mr = fbxPrefab.GetComponentInChildren<MeshRenderer>();
            if (mr != null && mr.sharedMaterials != null && mr.sharedMaterials.Length > 0)
            {
                slotNames = mr.sharedMaterials.Select(m => m != null ? m.name : "").ToArray();
            }
            // If materialImportMode=None strips material names from sharedMaterials, extract Mat_* slot names directly from FBX file order
            if (slotNames.Length != mesh.subMeshCount || slotNames.Any(string.IsNullOrEmpty))
            {
                slotNames = ParseFbxMaterialSlots(fbxPath, mesh.subMeshCount);
            }
        }
        return mesh;
    }

    /// <summary>
    /// Reads the Mat_* material slot names embedded in our Blender binary FBX in exact creation order,
    /// allowing materialImportMode=None (zero junk Unity material assets) while preserving 100% exact multi-material mapping!
    /// </summary>
    private static string[] ParseFbxMaterialSlots(string assetPath, int expectedCount)
    {
        string fullPath = Path.Combine(JamStudioStyle.ProjectRoot, assetPath);
        var found = new List<string>();
        if (File.Exists(fullPath))
        {
            byte[] bytes = File.ReadAllBytes(fullPath);
            string ascii = System.Text.Encoding.ASCII.GetString(bytes);
            const string marker = "Mat_";
            int pos = 0;
            while ((pos = ascii.IndexOf(marker, pos, StringComparison.Ordinal)) >= 0)
            {
                int end = pos + marker.Length;
                while (end < ascii.Length && (char.IsLetterOrDigit(ascii[end]) || ascii[end] == '_'))
                    end++;
                string token = ascii.Substring(pos, end - pos);
                if (token.Length > marker.Length && !found.Contains(token))
                    found.Add(token);
                pos = end;
            }
        }
        while (found.Count < expectedCount) found.Add("Mat_Duvar");
        if (found.Count > expectedCount) found = found.Take(expectedCount).ToList();
        return found.ToArray();
    }

    private static Material[] MapSlotMaterials(int subMeshCount, string[] slotNames, Dictionary<string, Material> roleMaterials, bool forceDangerBarrel = false)
    {
        var result = new Material[Mathf.Max(1, subMeshCount)];
        Material fallback = roleMaterials.TryGetValue("Mat_Duvar", out Material def) ? def : null;
        Material danger = roleMaterials.TryGetValue("Mat_Tehlike", out Material d) ? d : fallback;

        for (int i = 0; i < result.Length; i++)
        {
            string slot = i < slotNames.Length ? slotNames[i] : "";
            if (forceDangerBarrel && (slot == "Mat_Esya" || slot == "Mat_Siper" || slot == "Mat_Metal"))
            {
                result[i] = danger;
                continue;
            }
            if (!string.IsNullOrEmpty(slot) && roleMaterials.TryGetValue(slot, out Material mat))
                result[i] = mat;
            else
                result[i] = fallback;
        }
        return result;
    }

    private static void AttachModelOnRoot(GameObject root, string relModel, Dictionary<string, Material> roleMaterials, out Bounds bounds, bool forceDangerBarrel = false)
    {
        string fbxPath = $"{ModelsFolder}/{relModel}.fbx";
        Mesh mesh = LoadPrimaryMesh(fbxPath, out string[] slotNames);
        if (mesh == null) throw new InvalidOperationException("Mesh bulunamadı: " + fbxPath);
        root.AddComponent<MeshFilter>().sharedMesh = mesh;
        root.AddComponent<MeshRenderer>().sharedMaterials = MapSlotMaterials(mesh.subMeshCount, slotNames, roleMaterials, forceDangerBarrel);
        bounds = mesh.bounds;
    }

    private static GameObject AttachModelChild(GameObject parent, string childName, string relModel, Dictionary<string, Material> roleMaterials, out Bounds bounds)
    {
        var child = new GameObject(childName);
        child.transform.SetParent(parent.transform, false);
        AttachModelOnRoot(child, relModel, roleMaterials, out bounds);
        return child;
    }

    private static void AddColliders(GameObject root, Bounds b, ColliderMode mode)
    {
        switch (mode)
        {
            case ColliderMode.None:
                return;
            case ColliderMode.MeshBoundsBox:
                AddBoxCollider(root, b.center, b.size);
                return;
            case ColliderMode.MeshBoundsCapsuleY:
                AddCapsuleColliderY(root, b);
                return;
            case ColliderMode.Floor4x4:
                AddBoxCollider(root, new Vector3(2.0f, -0.125f, 2.0f), new Vector3(4.0f, 0.25f, 4.0f));
                return;
            case ColliderMode.WallSolid4m:
                AddBoxCollider(root, new Vector3(2.0f, 1.75f, 0.0f), new Vector3(4.0f, 3.5f, 0.25f));
                return;
            case ColliderMode.WallSolid2m:
                AddBoxCollider(root, new Vector3(1.0f, 1.75f, 0.0f), new Vector3(2.0f, 3.5f, 0.25f));
                return;
            case ColliderMode.WallDoorSingle4m:
                // Exact open 1.5m x 2.5m doorway (X: 1.25..2.75, Y: 0..2.5)
                AddChildCollider(root, "Kol_Sol", new Vector3(0.625f, 1.75f, 0f), new Vector3(1.25f, 3.5f, 0.25f));
                AddChildCollider(root, "Kol_Sag", new Vector3(3.375f, 1.75f, 0f), new Vector3(1.25f, 3.5f, 0.25f));
                GameObject lintel = AddChildCollider(root, "Kapi_Lento", new Vector3(2.0f, 3.0f, 0f), new Vector3(1.5f, 1.0f, 0.25f));
                lintel.AddComponent<LDRole>().role = LDRoleType.Kapi;
                return;
            case ColliderMode.WallWindow4m:
                // Exact open 2.0m x 1.2m window (X: 1.0..3.0, Y: 1.0..2.2)
                AddChildCollider(root, "Kol_Sol", new Vector3(0.5f, 1.75f, 0f), new Vector3(1.0f, 3.5f, 0.25f));
                AddChildCollider(root, "Kol_Sag", new Vector3(3.5f, 1.75f, 0f), new Vector3(1.0f, 3.5f, 0.25f));
                AddChildCollider(root, "Pencere_Alt", new Vector3(2.0f, 0.5f, 0f), new Vector3(2.0f, 1.0f, 0.25f));
                AddChildCollider(root, "Pencere_Ust", new Vector3(2.0f, 2.85f, 0f), new Vector3(2.0f, 1.3f, 0.25f));
                return;
            case ColliderMode.WallVentOpening4m:
                // Exact open 1.5m x 1.5m crouch vent opening (X: 1.25..2.75, Y: 0..1.5)
                AddChildCollider(root, "Kol_Sol", new Vector3(0.625f, 1.75f, 0f), new Vector3(1.25f, 3.5f, 0.25f));
                AddChildCollider(root, "Kol_Sag", new Vector3(3.375f, 1.75f, 0f), new Vector3(1.25f, 3.5f, 0.25f));
                AddChildCollider(root, "Kanal_Ust", new Vector3(2.0f, 2.5f, 0f), new Vector3(1.5f, 2.0f, 0.25f));
                return;
            case ColliderMode.VentDuctHollow3m:
                // Hollow 1.25m x 1.25m crouch duct along +Z (0..3m)
                AddChildCollider(root, "Kanal_Zemin", new Vector3(0f, 0.0625f, 1.5f), new Vector3(1.5f, 0.125f, 3.0f));
                AddChildCollider(root, "Kanal_Tavan", new Vector3(0f, 1.4375f, 1.5f), new Vector3(1.5f, 0.125f, 3.0f));
                AddChildCollider(root, "Kanal_Sol", new Vector3(-0.6875f, 0.75f, 1.5f), new Vector3(0.125f, 1.25f, 3.0f));
                AddChildCollider(root, "Kanal_Sag", new Vector3(0.6875f, 0.75f, 1.5f), new Vector3(0.125f, 1.25f, 3.0f));
                return;
            case ColliderMode.StairRamp2m:
                AddStairRampCollider(root, 2.0f, 2.0f, 3.2f);
                return;
            case ColliderMode.StairRamp4m:
                AddStairRampCollider(root, 2.0f, 4.0f, 6.4f);
                return;
            case ColliderMode.CoverL2x2:
                // Two separate wings matching SM_SPR_Alcak_L_2x2 so player can shelter inside the L-pocket!
                AddChildCollider(root, "Siper_Kanat_X", new Vector3(0f, 0.525f, 0f), new Vector3(2.0f, 1.05f, 0.5f));
                AddChildCollider(root, "Siper_Kanat_Z", new Vector3(-0.75f, 0.525f, 1.0f), new Vector3(0.5f, 1.05f, 1.5f));
                return;
            case ColliderMode.GuardBooth:
                AddChildCollider(root, "Kulube_Zemin", new Vector3(0f, 0.08f, 0f), new Vector3(2.4f, 0.16f, 2.4f));
                AddChildCollider(root, "Kulube_Govde", new Vector3(0f, 1.45f, 0f), new Vector3(2.24f, 2.58f, 2.24f));
                AddChildCollider(root, "Kulube_Cati", new Vector3(0f, 2.71f, 0f), new Vector3(2.84f, 0.22f, 2.84f));
                return;
            case ColliderMode.Van:
                AddVanColliders(root, b);
                return;
            case ColliderMode.MeshExact:
                // Open shelves: bullets and sight pass through the gaps between the boards.
                root.AddComponent<MeshCollider>().sharedMesh = root.GetComponent<MeshFilter>().sharedMesh;
                return;
        }
    }

    /// <summary>
    /// SM_ARC_Kamyonet (cab at +X): the cargo box and cab roof up to the windscreen, and the bonnet low in front,
    /// so the bonnet can be climbed onto (one box over the whole van made it a 2.1 m wall).
    /// </summary>
    public static void AddVanColliders(GameObject root, Bounds b)
    {
        const float bonnetLength = 1.1f, bonnetHeight = 1.28f;
        float split = b.max.x - bonnetLength;
        AddChildCollider(root, "Kasa", new Vector3((b.min.x + split) * 0.5f, b.center.y, b.center.z), new Vector3(split - b.min.x, b.size.y, b.size.z));
        AddChildCollider(root, "Kaput", new Vector3(split + bonnetLength * 0.5f, b.min.y + bonnetHeight * 0.5f, b.center.z), new Vector3(bonnetLength, bonnetHeight, b.size.z));
    }

    private static void AddStairRampCollider(GameObject root, float width, float height, float run)
    {
        float length = Mathf.Sqrt(height * height + run * run);
        float angleDeg = -Mathf.Atan2(height, run) * Mathf.Rad2Deg;
        var ramp = new GameObject("Merdiven_Rampa");
        ramp.transform.SetParent(root.transform, false);
        ramp.transform.localPosition = new Vector3(0f, height * 0.5f, run * 0.5f);
        ramp.transform.localRotation = Quaternion.Euler(angleDeg, 0f, 0f);
        var box = ramp.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -0.10f, 0f);
        box.size = new Vector3(width, 0.20f, length);
    }

    private static void AddBoxCollider(GameObject go, Vector3 center, Vector3 size)
    {
        var box = go.AddComponent<BoxCollider>();
        box.center = center;
        box.size = new Vector3(Mathf.Max(0.05f, size.x), Mathf.Max(0.05f, size.y), Mathf.Max(0.05f, size.z));
    }

    private static void AddCapsuleColliderY(GameObject go, Bounds b)
    {
        var cap = go.AddComponent<CapsuleCollider>();
        cap.direction = 1;
        cap.center = b.center;
        cap.height = Mathf.Max(0.1f, b.size.y);
        cap.radius = Mathf.Max(0.05f, Mathf.Min(b.size.x, b.size.z) * 0.5f);
    }

    private static GameObject AddChildCollider(GameObject root, string name, Vector3 center, Vector3 size)
    {
        var child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        AddBoxCollider(child, center, size);
        return child;
    }

    private static Bounds MeasureWorldBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return b;
    }
}
