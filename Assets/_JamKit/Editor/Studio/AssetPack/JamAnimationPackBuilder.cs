using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the signature 'Hadebameyi Maket-Cizgi' Animation & Stylized Character/Prop Pack:
/// - 4 Style Presets applied across all M_AP_* Jam/Matte materials (Maket-Cizgi, Cizgi Roman, Karanlik, Pastel)
/// - 4 Rigged 12-bone Stylized Characters (CHR_AP_*) + Stylized Riot Shield
/// - 16 Snappy Graphic-Punch Skeletal Character AnimationClips + AC_AP_Karakter.controller
/// - 12 FPS Viewmodel Weapon AnimationClips + AC_AP_Silah.controller
/// - 8 Articulated Animated Hero Props + 16 World/Prop AnimationClips + Auto-playing Controllers
/// - 8 UI / HUD Micro-AnimationClips + AC_AP_UI.controller
/// - 16 Pack 9 Storytelling Landmarks, Verticality & Clutter LD-compliant Prefabs
/// - Live AssetPack_Animasyon_Vitrini.unity showcase scene
/// </summary>
public static class JamAnimationPackBuilder
{
    public enum StylePreset
    {
        MaketCizgiKlasik = 0,
        KeskinCizgiRoman = 1,
        KaranlikEndustriyel = 2,
        PastelMinyatur = 3
    }

    public const string AnimRoot = JamAssetPackBuilder.RootFolder + "/Animations";
    public const string CharAnimFolder = AnimRoot + "/Karakter";
    public const string WeaponAnimFolder = AnimRoot + "/Silah";
    public const string WorldAnimFolder = AnimRoot + "/Dunya";
    public const string UiAnimFolder = AnimRoot + "/UI";

    public const string CharModelsFolder = JamAssetPackBuilder.ModelsFolder + "/07_Karakterler";
    public const string AnimPropModelsFolder = JamAssetPackBuilder.ModelsFolder + "/08_Hareketli_Nesneler";
    public const string LandmarkModelsFolder = JamAssetPackBuilder.ModelsFolder + "/09_YerIsareti_Detay";

    public const string CharPrefabsFolder = JamAssetPackBuilder.PrefabsFolder + "/08_Karakterler";
    public const string AnimPropPrefabsFolder = JamAssetPackBuilder.PrefabsFolder + "/09_Hareketli_Hazir";
    public const string LandmarkPrefabsFolder = JamAssetPackBuilder.PrefabsFolder + "/10_YerIsareti_Detay";

    public const string CharControllerPath = CharAnimFolder + "/AC_AP_Karakter.controller";
    public const string WeaponControllerPath = WeaponAnimFolder + "/AC_AP_Silah.controller";
    public const string UiControllerPath = UiAnimFolder + "/AC_AP_UI.controller";
    public const string AnimShowcaseScenePath = JamAssetPackBuilder.RootFolder + "/AssetPack_Animasyon_Vitrini.unity";

    // Canonical 12-part joint layout matching Pack 7 Blender characters & JamKit EnemyBody proportions
    private struct JointDef
    {
        public string Name;
        public string Parent;
        public Vector3 LocalPos;
        public JointDef(string name, string parent, Vector3 pos) { Name = name; Parent = parent; LocalPos = pos; }
    }

    private static readonly JointDef[] CharacterSkeleton =
    {
        new JointDef("Hips", null, new Vector3(0f, 0.96f, 0f)),
        new JointDef("Spine", "Hips", new Vector3(0f, 0.14f, 0f)),
        new JointDef("Chest", "Spine", new Vector3(0f, 0.24f, 0f)),
        new JointDef("Head", "Chest", new Vector3(0f, 0.26f, 0f)),
        new JointDef("UpperArm_L", "Chest", new Vector3(-0.27f, 0.16f, 0f)),
        new JointDef("LowerArm_L", "UpperArm_L", new Vector3(0f, -0.30f, 0f)),
        new JointDef("UpperArm_R", "Chest", new Vector3(0.27f, 0.16f, 0f)),
        new JointDef("LowerArm_R", "UpperArm_R", new Vector3(0f, -0.30f, 0f)),
        new JointDef("Thigh_L", "Hips", new Vector3(-0.12f, -0.06f, 0f)),
        new JointDef("Shin_L", "Thigh_L", new Vector3(0f, -0.44f, 0f)),
        new JointDef("Thigh_R", "Hips", new Vector3(0.12f, -0.06f, 0f)),
        new JointDef("Shin_R", "Thigh_R", new Vector3(0f, -0.44f, 0f)),
    };

    // Bone relative paths used by all 16 character animation clips
    private const string P_Hips = "Hips";
    private const string P_Spine = "Hips/Spine";
    private const string P_Chest = "Hips/Spine/Chest";
    private const string P_Head = "Hips/Spine/Chest/Head";
    private const string P_UA_L = "Hips/Spine/Chest/UpperArm_L";
    private const string P_LA_L = "Hips/Spine/Chest/UpperArm_L/LowerArm_L";
    private const string P_UA_R = "Hips/Spine/Chest/UpperArm_R";
    private const string P_LA_R = "Hips/Spine/Chest/UpperArm_R/LowerArm_R";
    private const string P_TH_L = "Hips/Thigh_L";
    private const string P_SH_L = "Hips/Thigh_L/Shin_L";
    private const string P_TH_R = "Hips/Thigh_R";
    private const string P_SH_R = "Hips/Thigh_R/Shin_R";

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Asset Paketi/4 - Maket-Çizgi Animasyon ve Karakter Paketini Kur", priority = 13)]
    public static void BuildAllAnimationsAndNewPacks()
    {
        ConfigureNewModels();
        Palette palette = JamAssetPackBuilder.ResolvePalette();
        Dictionary<string, Material> roleMats = ApplyStylePreset(StylePreset.MaketCizgiKlasik, palette);

        int charClips = BuildCharacterAnimations();
        AnimatorController charCtrl = BuildCharacterController();
        int weaponClips = BuildWeaponAnimations();
        BuildWeaponController();
        int worldClips = BuildWorldAnimations();
        int uiClips = BuildUiAnimations();
        BuildUiController();

        int charsBuilt = BuildCharacterPrefabs(roleMats, charCtrl);
        int animPropsBuilt = BuildAnimatedPropPrefabs(roleMats);
        int landmarksBuilt = BuildPack9Prefabs(roleMats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[AnimPack] Tamamlandı: {charClips + weaponClips + worldClips + uiClips} animasyon klibi, {charsBuilt} rig'li karakter, {animPropsBuilt} hareketli hero prop, {landmarksBuilt} Pack 9 yer işareti/detay prefab'ı (Stil: Maket-Çizgi).");
    }

    [MenuItem("Tools/Hadebameyi/Stüdyolar/Asset Paketi/5 - Animasyon ve Stil Vitrini Sahnesini Kur ve Aç", priority = 14)]
    public static void BuildAnimationShowcaseScene()
    {
        if (!File.Exists(Path.Combine(JamStudioStyle.ProjectRoot, CharControllerPath)))
            BuildAllAnimationsAndNewPacks();

        Palette palette = JamAssetPackBuilder.ResolvePalette();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        PaletteTools.Generate(palette);
        Material sky = PaletteTools.SkyFor(palette);
        if (sky != null) RenderSettings.skybox = sky;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = palette.fog;
        RenderSettings.fogStartDistance = 85f;
        RenderSettings.fogEndDistance = 220f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = palette.skyTop;
        RenderSettings.ambientEquatorColor = palette.skyHorizon;
        RenderSettings.ambientGroundColor = palette.skyBottom;

        var sunGo = new GameObject("Gunes_Isigi");
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1.0f, 0.96f, 0.88f);
        sun.intensity = 1.65f;
        sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(38f, -32f, 0f);

        var camGo = new GameObject("Vitrin_Kamerasi");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 42f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 240f;
        camGo.transform.position = new Vector3(0f, 3.2f, -9.5f);
        camGo.transform.LookAt(new Vector3(0f, 1.3f, 0f));

        // Showcase floor slab
        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>($"{JamAssetPackBuilder.MaterialsFolder}/M_AP_Zemin.mat");
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Vitrin_Zemini";
        ground.transform.position = new Vector3(0f, -0.25f, 10f);
        ground.transform.localScale = new Vector3(54f, 0.5f, 44f);
        if (floorMat != null) ground.GetComponent<Renderer>().sharedMaterial = floorMat;

        // Row 1 (Z=0): 4 Rigged Stylized Characters + Riot Shield facing camera (-Z) on plinths!
        var charRoot = new GameObject("01_Karakter_Kadrosu");
        string[] charNames = { "CHR_AP_TaktikAsker", "CHR_AP_AgirZirhli", "CHR_AP_KorkuGolge", "CHR_AP_GuvenlikBotu" };
        string[] showcaseClips = { "ANM_CHR_Idle_Catisma", "ANM_CHR_Zafer_Haykiris", "ANM_CHR_Uyari_FarkEt", "ANM_CHR_Kos_Hucum" };
        float[] sampleTimes = { 0.35f, 0.48f, 0.24f, 0.15f };

        for (int i = 0; i < charNames.Length; i++)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharPrefabsFolder}/{charNames[i]}.prefab");
            if (pf == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(charRoot.transform, false);
            go.transform.position = new Vector3(-4.5f + i * 3.0f, 0f, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Sample expressive dynamic key-pose in Edit mode so even static screenshots show signature action poses!
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharAnimFolder}/{showcaseClips[i]}.anim");
            if (clip != null) clip.SampleAnimation(go, sampleTimes[i]);
        }

        // Stylized Riot Shield next to Heavy
        var shieldPf = AssetDatabase.LoadAssetAtPath<GameObject>($"{CharPrefabsFolder}/AP_EQP_TaktikKalkan.prefab");
        if (shieldPf != null)
        {
            var sh = (GameObject)PrefabUtility.InstantiatePrefab(shieldPf);
            sh.transform.SetParent(charRoot.transform, false);
            sh.transform.position = new Vector3(7.2f, 0.65f, 0f);
            sh.transform.rotation = Quaternion.Euler(0f, 165f, 0f);
        }

        // Row 2 (Z=6.5): 8 Articulated Animated Hero Props!
        var propRoot = new GameObject("02_Hareketli_Hero_Proplar");
        string[] propNames =
        {
            "ANM_AP_TavanFani", "ANM_AP_RadarAnteni", "ANM_AP_HazineSandigi", "ANM_AP_LazerKapi",
            "ANM_AP_PistonPres", "ANM_AP_SallananFener", "ANM_AP_GuvenlikTaret", "ANM_AP_Asansor_Platform"
        };
        float px = -14.0f;
        foreach (string pn in propNames)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{AnimPropPrefabsFolder}/{pn}.prefab");
            if (pf == null) continue;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(propRoot.transform, false);
            float y = pn.Contains("TavanFani") || pn.Contains("SallananFener") ? 3.2f : 0f;
            float step = pn.Contains("Asansor") ? 5.2f : 3.6f;
            go.transform.position = new Vector3(px, y, 7.2f);
            if (pn.Contains("Taret") || pn.Contains("Sandigi")) go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            px += step;
        }

        // Row 3 (Z=15 & Z=21): 16 Pack 9 Landmarks, Verticality & Storytelling Clutter!
        var pack9Root = new GameObject("03_YerIsareti_ve_Hikaye_Paketi");
        string[] p9Guids = AssetDatabase.FindAssets("t:Prefab", new[] { LandmarkPrefabsFolder });
        var p9Prefabs = p9Guids
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(x => x != null)
            .OrderBy(x => x.name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        float lx = -16f;
        float lz = 15.5f;
        int col = 0;
        foreach (GameObject pf in p9Prefabs)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(pack9Root.transform, false);
            float y = pf.name.Contains("TavanIzgara") ? 3.2f : (pf.name.Contains("Kopru") ? 1.8f : 0f);
            go.transform.position = new Vector3(lx, y, lz);
            lx += 4.6f;
            col++;
            if (col == 8) { col = 0; lx = -16f; lz += 6.5f; }
        }

        EditorSceneManager.SaveScene(scene, AnimShowcaseScenePath);
        Debug.Log($"[AnimPack] Animasyon ve Stil Vitrini kaydedildi: {AnimShowcaseScenePath}");
    }

    // ------------------------------------------------------------------ STYLE PRESETS (MAKET-CIZGI)

    public static Dictionary<string, Material> ApplyStylePreset(StylePreset preset, Palette palette = null)
    {
        if (palette == null) palette = JamAssetPackBuilder.ResolvePalette();
        Dictionary<string, Material> mats = JamAssetPackBuilder.SyncPaletteMaterials(palette);

        float shadeSoftness, shadeThreshold, vertexAo, texScale, rimScale, rimPower, accentBoost;
        switch (preset)
        {
            case StylePreset.KeskinCizgiRoman:
                shadeSoftness = 0.012f; shadeThreshold = 0.46f; vertexAo = 0.56f;
                texScale = 1.25f; rimScale = 1.65f; rimPower = 2.2f; accentBoost = 1.15f;
                break;
            case StylePreset.KaranlikEndustriyel:
                shadeSoftness = 0.036f; shadeThreshold = 0.48f; vertexAo = 0.54f;
                texScale = 1.15f; rimScale = 1.10f; rimPower = 2.8f; accentBoost = 1.45f;
                break;
            case StylePreset.PastelMinyatur:
                shadeSoftness = 0.075f; shadeThreshold = 0.42f; vertexAo = 0.30f;
                texScale = 0.35f; rimScale = 0.70f; rimPower = 3.2f; accentBoost = 0.80f;
                break;
            default: // MaketCizgiKlasik (signature Hadebameyi look!)
                shadeSoftness = 0.032f; shadeThreshold = 0.44f; vertexAo = 0.46f;
                texScale = 1.00f; rimScale = 1.35f; rimPower = 2.6f; accentBoost = 1.05f;
                break;
        }

        // Apply calibrated Maket-Cizgi parameters across ALL M_AP_*.mat assets
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { JamAssetPackBuilder.MaterialsFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null || m.shader.name != "Jam/Matte") continue;

            m.SetFloat("_ShadeSoftness", shadeSoftness);
            m.SetFloat("_ShadeThreshold", shadeThreshold);
            m.SetFloat("_VertexColorStrength", vertexAo);
            m.SetFloat("_RimPower", rimPower);

            float curTex = m.GetFloat("_TextureStrength");
            if (curTex > 0.001f) m.SetFloat("_TextureStrength", Mathf.Clamp01(curTex * texScale));

            float baseRim = m.name.Contains("Karakter") || m.name.Contains("Vurgu") || m.name.Contains("Metal") ? 0.24f : 0.12f;
            m.SetFloat("_RimStrength", Mathf.Clamp01(baseRim * rimScale));

            float curAcc = m.GetFloat("_AccentStrength");
            if (curAcc > 0.001f) m.SetFloat("_AccentStrength", Mathf.Clamp(curAcc * accentBoost, 0f, 1.4f));

            EditorUtility.SetDirty(m);
        }

        AssetDatabase.SaveAssets();
        return mats;
    }

    private static void ConfigureNewModels()
    {
        foreach (string folder in new[] { CharModelsFolder, AnimPropModelsFolder, LandmarkModelsFolder })
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                bool dirty = false;
                if (imp.importCameras) { imp.importCameras = false; dirty = true; }
                if (imp.importLights) { imp.importLights = false; dirty = true; }
                if (imp.importAnimation) { imp.importAnimation = false; dirty = true; }
                if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription) { imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; dirty = true; }
                if (imp.materialLocation != ModelImporterMaterialLocation.InPrefab) { imp.materialLocation = ModelImporterMaterialLocation.InPrefab; dirty = true; }
                if (imp.meshCompression != ModelImporterMeshCompression.Low) { imp.meshCompression = ModelImporterMeshCompression.Low; dirty = true; }
                if (!imp.isReadable) { imp.isReadable = true; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
        }
    }

    // ------------------------------------------------------------------ 16 CHARACTER ANIMATIONS

    private static int BuildCharacterAnimations()
    {
        JamKitEditorUtil.EnsureFolder(CharAnimFolder);
        int count = 0;

        // 1. Idle_Rahat (2.2s calm breathing & lookout scan)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Idle_Rahat", true, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.96f), (1.1f, 0.945f), (2.2f, 0.96f));
            SetRot(c, P_Spine, (0f, 2, 0, 0), (1.1f, 4, 2, 1), (2.2f, 2, 0, 0));
            SetRot(c, P_Chest, (0f, 0, -2, 0), (1.1f, -2, 2, 0), (2.2f, 0, -2, 0));
            SetRot(c, P_Head, (0f, 0, -14, 0), (0.75f, 2, 16, 2), (1.55f, -2, 12, -2), (2.2f, 0, -14, 0));
            SetRot(c, P_UA_L, (0f, 4, 0, -7), (1.1f, 7, 0, -10), (2.2f, 4, 0, -7));
            SetRot(c, P_LA_L, (0f, -18, 0, 0), (1.1f, -24, 0, 0), (2.2f, -18, 0, 0));
            SetRot(c, P_UA_R, (0f, 4, 0, 7), (1.1f, 7, 0, 10), (2.2f, 4, 0, 7));
            SetRot(c, P_LA_R, (0f, -22, 0, 0), (1.1f, -28, 0, 0), (2.2f, -22, 0, 0));
        });

        // 2. Idle_Catisma (1.4s combat ready rifle-up tension)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Idle_Catisma", true, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.90f), (0.7f, 0.875f), (1.4f, 0.90f));
            SetRot(c, P_Hips, (0f, 0, -12, 0), (0.7f, 0, -10, 0), (1.4f, 0, -12, 0));
            SetRot(c, P_Spine, (0f, 10, 8, 0), (0.7f, 13, 8, 0), (1.4f, 10, 8, 0));
            SetRot(c, P_Chest, (0f, 4, 6, 0), (0.7f, 7, 6, 0), (1.4f, 4, 6, 0));
            SetRot(c, P_Head, (0f, -10, -4, 0), (0.7f, -12, 2, 0), (1.4f, -10, -4, 0));
            SetRot(c, P_UA_R, (0f, -58, -14, 10), (0.7f, -54, -14, 10), (1.4f, -58, -14, 10));
            SetRot(c, P_LA_R, (0f, -52, 0, 0), (0.7f, -56, 0, 0), (1.4f, -52, 0, 0));
            SetRot(c, P_UA_L, (0f, -66, 26, -10), (0.7f, -62, 26, -10), (1.4f, -66, 26, -10));
            SetRot(c, P_LA_L, (0f, -68, 0, 0), (0.7f, -72, 0, 0), (1.4f, -68, 0, 0));
            SetRot(c, P_TH_L, (0f, -22, 0, -4), (1.4f, -22, 0, -4));
            SetRot(c, P_SH_L, (0f, 34, 0, 0), (1.4f, 34, 0, 0));
            SetRot(c, P_TH_R, (0f, 12, 0, 4), (1.4f, 12, 0, 4));
            SetRot(c, P_SH_R, (0f, 16, 0, 0), (1.4f, 16, 0, 0));
        });

        // 3. Yuru_Devriye (0.96s grounded crisp heel-strike walk cycle)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Yuru_Devriye", true, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.94f), (0.24f, 0.985f), (0.48f, 0.94f), (0.72f, 0.985f), (0.96f, 0.94f));
            SetRot(c, P_Hips, (0f, 0, 7, -3), (0.48f, 0, -7, 3), (0.96f, 0, 7, -3));
            SetRot(c, P_Spine, (0f, 7, -6, 2), (0.48f, 7, 6, -2), (0.96f, 7, -6, 2));
            SetRot(c, P_Chest, (0f, 2, -5, 0), (0.48f, 2, 5, 0), (0.96f, 2, -5, 0));
            SetRot(c, P_Head, (0f, -6, 4, 0), (0.48f, -6, -4, 0), (0.96f, -6, 4, 0));
            SetRot(c, P_TH_L, (0f, -32, 0, 0), (0.24f, 4, 0, 0), (0.48f, 26, 0, 0), (0.72f, -14, 0, 0), (0.96f, -32, 0, 0));
            SetRot(c, P_SH_L, (0f, 8, 0, 0), (0.24f, 10, 0, 0), (0.48f, 24, 0, 0), (0.72f, 52, 0, 0), (0.96f, 8, 0, 0));
            SetRot(c, P_TH_R, (0f, 26, 0, 0), (0.24f, -14, 0, 0), (0.48f, -32, 0, 0), (0.72f, 4, 0, 0), (0.96f, 26, 0, 0));
            SetRot(c, P_SH_R, (0f, 24, 0, 0), (0.24f, 52, 0, 0), (0.48f, 8, 0, 0), (0.72f, 10, 0, 0), (0.96f, 24, 0, 0));
            SetRot(c, P_UA_L, (0f, 22, 0, -8), (0.48f, -26, 0, -8), (0.96f, 22, 0, -8));
            SetRot(c, P_LA_L, (0f, -26, 0, 0), (0.48f, -44, 0, 0), (0.96f, -26, 0, 0));
            SetRot(c, P_UA_R, (0f, -26, 0, 8), (0.48f, 22, 0, 8), (0.96f, -26, 0, 8));
            SetRot(c, P_LA_R, (0f, -44, 0, 0), (0.48f, -26, 0, 0), (0.96f, -44, 0, 0));
        });

        // 4. Kos_Hucum (0.60s snappy forward-lean aggressive sprint)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Kos_Hucum", true, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.88f), (0.15f, 0.99f), (0.30f, 0.88f), (0.45f, 0.99f), (0.60f, 0.88f));
            SetRot(c, P_Hips, (0f, 6, 12, -5), (0.30f, 6, -12, 5), (0.60f, 6, 12, -5));
            SetRot(c, P_Spine, (0f, 16, -10, 3), (0.30f, 16, 10, -3), (0.60f, 16, -10, 3));
            SetRot(c, P_Chest, (0f, 8, -10, 0), (0.30f, 8, 10, 0), (0.60f, 8, -10, 0));
            SetRot(c, P_Head, (0f, -18, 6, 0), (0.30f, -18, -6, 0), (0.60f, -18, 6, 0));
            SetRot(c, P_TH_L, (0f, -54, 0, 0), (0.15f, 8, 0, 0), (0.30f, 44, 0, 0), (0.45f, -28, 0, 0), (0.60f, -54, 0, 0));
            SetRot(c, P_SH_L, (0f, 16, 0, 0), (0.15f, 22, 0, 0), (0.30f, 52, 0, 0), (0.45f, 92, 0, 0), (0.60f, 16, 0, 0));
            SetRot(c, P_TH_R, (0f, 44, 0, 0), (0.15f, -28, 0, 0), (0.30f, -54, 0, 0), (0.45f, 8, 0, 0), (0.60f, 44, 0, 0));
            SetRot(c, P_SH_R, (0f, 52, 0, 0), (0.15f, 92, 0, 0), (0.30f, 16, 0, 0), (0.45f, 22, 0, 0), (0.60f, 52, 0, 0));
            SetRot(c, P_UA_L, (0f, 46, 0, -12), (0.30f, -52, 0, -12), (0.60f, 46, 0, -12));
            SetRot(c, P_LA_L, (0f, -72, 0, 0), (0.30f, -95, 0, 0), (0.60f, -72, 0, 0));
            SetRot(c, P_UA_R, (0f, -52, 0, 12), (0.30f, 46, 0, 12), (0.60f, -52, 0, 12));
            SetRot(c, P_LA_R, (0f, -95, 0, 0), (0.30f, -72, 0, 0), (0.60f, -95, 0, 0));
        });

        // 5. Siper_Comel (1.6s low cover crouch hiding under 1.05m cover)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Siper_Comel", true, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.56f), (0.8f, 0.54f), (1.6f, 0.56f));
            SetRot(c, P_Spine, (0f, 24, 0, 0), (0.8f, 27, 0, 0), (1.6f, 24, 0, 0));
            SetRot(c, P_Chest, (0f, 14, 0, 0), (0.8f, 16, 0, 0), (1.6f, 14, 0, 0));
            SetRot(c, P_Head, (0f, -24, 0, 0), (0.8f, -20, 6, 0), (1.6f, -24, 0, 0));
            SetRot(c, P_TH_L, (0f, -76, -8, 0), (1.6f, -76, -8, 0));
            SetRot(c, P_SH_L, (0f, 118, 0, 0), (1.6f, 118, 0, 0));
            SetRot(c, P_TH_R, (0f, -68, 8, 0), (1.6f, -68, 8, 0));
            SetRot(c, P_SH_R, (0f, 108, 0, 0), (1.6f, 108, 0, 0));
            SetRot(c, P_UA_R, (0f, -45, -18, 12), (1.6f, -45, -18, 12));
            SetRot(c, P_LA_R, (0f, -75, 0, 0), (1.6f, -75, 0, 0));
            SetRot(c, P_UA_L, (0f, -52, 24, -12), (1.6f, -52, 24, -12));
            SetRot(c, P_LA_L, (0f, -82, 0, 0), (1.6f, -82, 0, 0));
        });

        // 6. Siper_Bakis (0.75s snappy pop-up from cover -> aim overshoot -> drop back)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Siper_Bakis", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.56f), (0.08f, 0.52f), (0.24f, 0.96f), (0.30f, 0.92f), (0.55f, 0.92f), (0.75f, 0.56f));
            SetRot(c, P_Spine, (0f, 26, 0, 0), (0.24f, 6, 6, 0), (0.55f, 8, 6, 0), (0.75f, 26, 0, 0));
            SetRot(c, P_Head, (0f, -24, 0, 0), (0.24f, -6, 0, 0), (0.55f, -6, 0, 0), (0.75f, -24, 0, 0));
            SetRot(c, P_UA_R, (0f, -45, -18, 12), (0.22f, -86, -12, 8), (0.30f, -80, -12, 8), (0.55f, -80, -12, 8), (0.75f, -45, -18, 12));
            SetRot(c, P_LA_R, (0f, -75, 0, 0), (0.24f, -35, 0, 0), (0.55f, -35, 0, 0), (0.75f, -75, 0, 0));
            SetRot(c, P_TH_L, (0f, -76, 0, 0), (0.24f, -18, 0, 0), (0.55f, -18, 0, 0), (0.75f, -76, 0, 0));
            SetRot(c, P_SH_L, (0f, 118, 0, 0), (0.24f, 26, 0, 0), (0.55f, 26, 0, 0), (0.75f, 118, 0, 0));
            SetRot(c, P_TH_R, (0f, -68, 0, 0), (0.24f, -12, 0, 0), (0.55f, -12, 0, 0), (0.75f, -68, 0, 0));
            SetRot(c, P_SH_R, (0f, 108, 0, 0), (0.24f, 18, 0, 0), (0.55f, 18, 0, 0), (0.75f, 108, 0, 0));
        });

        // 7. Ates_Tepki (0.24s razor-sharp firearm recoil kick & settle)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Ates_Tepki", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.90f), (0.04f, 0.88f), (0.24f, 0.90f));
            SetRot(c, P_Spine, (0f, 10, 8, 0), (0.04f, 2, 12, -2), (0.14f, 12, 7, 0), (0.24f, 10, 8, 0));
            SetRot(c, P_Chest, (0f, 4, 6, 0), (0.04f, -8, 12, 0), (0.14f, 6, 5, 0), (0.24f, 4, 6, 0));
            SetRot(c, P_Head, (0f, -10, -4, 0), (0.05f, -2, -6, 0), (0.24f, -10, -4, 0));
            SetRot(c, P_UA_R, (0f, -74, -12, 10), (0.04f, -92, -16, 14), (0.15f, -71, -12, 10), (0.24f, -74, -12, 10));
            SetRot(c, P_LA_R, (0f, -40, 0, 0), (0.04f, -52, 0, 0), (0.24f, -40, 0, 0));
            SetRot(c, P_UA_L, (0f, -74, 24, -10), (0.04f, -90, 22, -12), (0.24f, -74, 24, -10));
            SetRot(c, P_LA_L, (0f, -56, 0, 0), (0.04f, -66, 0, 0), (0.24f, -56, 0, 0));
        });

        // 8. Sarjor_Degistir (1.45s crisp stylized tactical reload sequence!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Sarjor_Degistir", false, c =>
        {
            SetRot(c, P_Spine, (0f, 10, 8, 0), (0.35f, 14, -8, -4), (0.85f, 12, 4, 3), (1.15f, 8, 12, 0), (1.45f, 10, 8, 0));
            SetRot(c, P_Head, (0f, -8, 0, 0), (0.35f, 16, -12, 0), (0.95f, 14, 0, 0), (1.45f, -8, 0, 0));
            SetRot(c, P_UA_R, (0f, -62, -12, 10), (0.25f, -52, -24, 22), (0.90f, -56, -20, 18), (1.15f, -72, -14, 10), (1.45f, -62, -12, 10));
            SetRot(c, P_LA_R, (0f, -50, 0, 0), (0.25f, -68, 0, 0), (1.15f, -48, 0, 0), (1.45f, -50, 0, 0));
            // Left hand: drop to hip pouch (0.45s) -> snap upward slap (0.82s) -> rack bolt (1.12s)
            SetRot(c, P_UA_L, (0f, -66, 26, -10), (0.25f, -20, 10, -18), (0.48f, 18, 6, -14), (0.78f, -72, 28, -8), (0.86f, -62, 26, -10), (1.12f, -82, 22, -6), (1.45f, -66, 26, -10));
            SetRot(c, P_LA_L, (0f, -68, 0, 0), (0.48f, -42, 0, 0), (0.78f, -84, 0, 0), (1.12f, -62, 0, 0), (1.45f, -68, 0, 0));
        });

        // 9. Yakin_Vurus (0.64s anticipation coil -> explosive graphic slash -> overshoot & settle!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Yakin_Vurus", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.94f), (0.16f, 0.88f), (0.28f, 0.96f), (0.42f, 0.90f), (0.64f, 0.94f));
            SetRot(c, P_Hips, (0f, 0, 0, 0), (0.16f, 0, 32, 0), (0.30f, 0, -34, 0), (0.42f, 0, -26, 0), (0.64f, 0, 0, 0));
            SetRot(c, P_Spine, (0f, 4, 0, 0), (0.16f, -6, 24, 6), (0.30f, 22, -28, -8), (0.44f, 16, -20, -4), (0.64f, 4, 0, 0));
            SetRot(c, P_Chest, (0f, 0, 0, 0), (0.16f, -8, 22, 6), (0.30f, 14, -26, -6), (0.64f, 0, 0, 0));
            SetRot(c, P_UA_R, (0f, -20, 0, 10), (0.16f, -135, -35, 38), (0.29f, -12, 42, -18), (0.42f, -22, 28, -8), (0.64f, -20, 0, 10));
            SetRot(c, P_LA_R, (0f, -35, 0, 0), (0.16f, -88, 0, 0), (0.29f, -14, 0, 0), (0.64f, -35, 0, 0));
            SetRot(c, P_UA_L, (0f, -20, 0, -10), (0.16f, -55, 22, -18), (0.30f, 38, -14, -24), (0.64f, -20, 0, -10));
            SetRot(c, P_LA_L, (0f, -45, 0, 0), (0.30f, -65, 0, 0), (0.64f, -45, 0, 0));
        });

        // 10. Bomba_At (0.90s unmistakable silhouette wind-up telegraph -> overhand snap throw!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Bomba_At", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.94f), (0.32f, 0.88f), (0.50f, 0.96f), (0.90f, 0.94f));
            SetRot(c, P_Spine, (0f, 4, 0, 0), (0.32f, -18, 38, 6), (0.48f, 26, -32, -8), (0.64f, 18, -22, -4), (0.90f, 4, 0, 0));
            SetRot(c, P_Head, (0f, 0, 0, 0), (0.32f, -8, -28, 0), (0.48f, -12, 18, 0), (0.90f, 0, 0, 0));
            SetRot(c, P_UA_R, (0f, -20, 0, 10), (0.32f, -162, -18, 22), (0.48f, -24, 18, 4), (0.62f, -14, 12, 6), (0.90f, -20, 0, 10));
            SetRot(c, P_LA_R, (0f, -30, 0, 0), (0.32f, -92, 0, 0), (0.48f, -12, 0, 0), (0.90f, -30, 0, 0));
            // Left arm points straight at target during telegraph!
            SetRot(c, P_UA_L, (0f, -20, 0, -10), (0.32f, -86, 16, -8), (0.50f, 28, -10, -20), (0.90f, -20, 0, -10));
            SetRot(c, P_LA_L, (0f, -35, 0, 0), (0.32f, -8, 0, 0), (0.50f, -55, 0, 0), (0.90f, -35, 0, 0));
        });

        // 11. Uyari_FarkEt (0.55s startled upward pop + aggressive point at player!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Uyari_FarkEt", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.96f), (0.08f, 1.02f), (0.20f, 0.90f), (0.55f, 0.92f));
            SetRot(c, P_Spine, (0f, 2, 0, 0), (0.09f, -12, 0, 0), (0.22f, 12, -10, 0), (0.55f, 8, -4, 0));
            SetRot(c, P_Head, (0f, 0, 16, 0), (0.09f, -10, 0, 0), (0.22f, -4, 4, 0), (0.55f, -4, 0, 0));
            SetRot(c, P_UA_L, (0f, 4, 0, -8), (0.09f, -45, 0, -28), (0.22f, -94, 8, -4), (0.42f, -90, 8, -4), (0.55f, -55, 18, -10));
            SetRot(c, P_LA_L, (0f, -20, 0, 0), (0.22f, -6, 0, 0), (0.55f, -48, 0, 0));
            SetRot(c, P_UA_R, (0f, 4, 0, 8), (0.22f, -68, -12, 12), (0.55f, -60, -12, 10));
            SetRot(c, P_LA_R, (0f, -22, 0, 0), (0.22f, -52, 0, 0), (0.55f, -52, 0, 0));
        });

        // 12. Hasar_Tepki (0.36s sharp kinetic hit flinch!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Hasar_Tepki", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.92f), (0.07f, 0.87f), (0.36f, 0.92f));
            SetRot(c, P_Spine, (0f, 6, 0, 0), (0.06f, -26, 18, -8), (0.20f, 10, -4, 2), (0.36f, 6, 0, 0));
            SetRot(c, P_Head, (0f, 0, 0, 0), (0.08f, -32, 22, -10), (0.22f, 6, -4, 0), (0.36f, 0, 0, 0));
            SetRot(c, P_UA_L, (0f, -40, 15, -10), (0.07f, -20, -22, -46), (0.36f, -40, 15, -10));
            SetRot(c, P_UA_R, (0f, -40, -15, 10), (0.07f, -15, 22, 46), (0.36f, -40, -15, 10));
        });

        // 13. Sendeleme (1.10s heavy stagger stumble back with arms flung wide open!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Sendeleme", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.94f), (0.18f, 0.82f), (0.55f, 0.84f), (0.85f, 0.90f), (1.10f, 0.94f));
            SetRot(c, P_Spine, (0f, 4, 0, 0), (0.18f, -34, -18, 12), (0.55f, -28, 16, -10), (0.85f, 12, 0, 0), (1.10f, 4, 0, 0));
            SetRot(c, P_Head, (0f, 0, 0, 0), (0.22f, -30, -24, 14), (0.58f, -18, 20, -12), (1.10f, 0, 0, 0));
            SetRot(c, P_UA_L, (0f, -20, 0, -10), (0.18f, -48, -32, -72), (0.60f, -36, -24, -58), (1.10f, -20, 0, -10));
            SetRot(c, P_UA_R, (0f, -20, 0, 10), (0.18f, -48, 32, 72), (0.60f, -36, 24, 58), (1.10f, -20, 0, 10));
            SetRot(c, P_TH_L, (0f, 0, 0, 0), (0.22f, -42, 0, -10), (0.65f, -24, 0, -6), (1.10f, 0, 0, 0));
            SetRot(c, P_SH_L, (0f, 0, 0, 0), (0.22f, 64, 0, 0), (0.65f, 38, 0, 0), (1.10f, 0, 0, 0));
        });

        // 14. Olum_Geri (0.95s dramatic knockback collapse + limp ground bounce!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Olum_Geri", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.96f), (0.14f, 0.92f), (0.58f, 0.16f), (0.72f, 0.23f), (0.95f, 0.15f));
            SetPosZ(c, P_Hips, (0f, 0f), (0.58f, -0.52f), (0.95f, -0.62f));
            SetRot(c, P_Hips, (0f, 0, 0, 0), (0.14f, -24, 8, 6), (0.58f, -88, 12, 8), (0.72f, -82, 12, 8), (0.95f, -88, 12, 8));
            SetRot(c, P_Spine, (0f, 0, 0, 0), (0.18f, -22, 0, 0), (0.60f, 8, 0, 0), (0.95f, 4, 0, 0));
            SetRot(c, P_Head, (0f, 0, 0, 0), (0.22f, -28, 18, 0), (0.64f, 16, 26, 12), (0.95f, 12, 26, 12));
            SetRot(c, P_UA_L, (0f, 0, 0, -8), (0.20f, -72, 0, -55), (0.62f, -24, 0, -68), (0.95f, -16, 0, -64));
            SetRot(c, P_UA_R, (0f, 0, 0, 8), (0.20f, -64, 0, 60), (0.62f, -18, 0, 74), (0.95f, -12, 0, 70));
            SetRot(c, P_TH_L, (0f, 0, 0, 0), (0.30f, -34, 0, -14), (0.62f, -10, 0, -16), (0.95f, -6, 0, -14));
            SetRot(c, P_SH_L, (0f, 0, 0, 0), (0.30f, 52, 0, 0), (0.62f, 22, 0, 0), (0.95f, 18, 0, 0));
            SetRot(c, P_TH_R, (0f, 0, 0, 0), (0.30f, -18, 0, 12), (0.62f, -4, 0, 14), (0.95f, -2, 0, 12));
            SetRot(c, P_SH_R, (0f, 0, 0, 0), (0.30f, 30, 0, 0), (0.95f, 12, 0, 0));
        });

        // 15. Etkilesim_Kullan (0.80s reach out to press terminal / flip switch)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Etkilesim_Kullan", false, c =>
        {
            SetRot(c, P_Spine, (0f, 2, 0, 0), (0.28f, 14, -12, 0), (0.42f, 16, -14, 0), (0.80f, 2, 0, 0));
            SetRot(c, P_Head, (0f, 0, 0, 0), (0.28f, 8, -4, 0), (0.80f, 0, 0, 0));
            SetRot(c, P_UA_R, (0f, 4, 0, 8), (0.25f, -88, 12, 4), (0.36f, -98, 14, 4), (0.50f, -82, 10, 4), (0.80f, 4, 0, 8));
            SetRot(c, P_LA_R, (0f, -22, 0, 0), (0.25f, -14, 0, 0), (0.36f, -6, 0, 0), (0.80f, -22, 0, 0));
        });

        // 16. Zafer_Haykiris (1.15s squad rally / boss taunt fist punch skyward!)
        count += MakeClip(CharAnimFolder, "ANM_CHR_Zafer_Haykiris", false, c =>
        {
            SetPosY(c, P_Hips, (0f, 0.94f), (0.18f, 0.86f), (0.38f, 1.02f), (0.52f, 0.96f), (0.88f, 0.96f), (1.15f, 0.94f));
            SetRot(c, P_Spine, (0f, 4, 0, 0), (0.18f, 16, 0, 0), (0.38f, -16, -12, 0), (0.85f, -12, -10, 0), (1.15f, 4, 0, 0));
            SetRot(c, P_Head, (0f, 0, 0, 0), (0.18f, 10, 0, 0), (0.38f, -24, 0, 0), (0.85f, -20, 0, 0), (1.15f, 0, 0, 0));
            SetRot(c, P_UA_R, (0f, 4, 0, 8), (0.18f, -40, 0, 22), (0.38f, -168, -10, 24), (0.52f, -156, -10, 20), (0.85f, -158, -10, 20), (1.15f, 4, 0, 8));
            SetRot(c, P_LA_R, (0f, -24, 0, 0), (0.18f, -88, 0, 0), (0.38f, -14, 0, 0), (0.85f, -18, 0, 0), (1.15f, -24, 0, 0));
            SetRot(c, P_UA_L, (0f, 4, 0, -8), (0.38f, -35, 0, -34), (0.85f, -30, 0, -30), (1.15f, 4, 0, -8));
            SetRot(c, P_LA_L, (0f, -24, 0, 0), (0.38f, -72, 0, 0), (1.15f, -24, 0, 0));
        });

        return count;
    }

    private static AnimatorController BuildCharacterController()
    {
        var ctrl = CreateOrResetController(CharControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Crouch", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Alert", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Reload", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Melee", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Stagger", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Taunt", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState ClipState(string name, string clipName, Vector3 pos)
        {
            var st = sm.AddState(name, pos);
            st.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CharAnimFolder}/{clipName}.anim");
            return st;
        }

        var stIdle = ClipState("Idle_Rahat", "ANM_CHR_Idle_Rahat", new Vector3(240, 20, 0));
        var stCombat = ClipState("Idle_Catisma", "ANM_CHR_Idle_Catisma", new Vector3(240, 100, 0));
        var stWalk = ClipState("Yuru_Devriye", "ANM_CHR_Yuru_Devriye", new Vector3(500, 20, 0));
        var stRun = ClipState("Kos_Hucum", "ANM_CHR_Kos_Hucum", new Vector3(740, 20, 0));
        var stCover = ClipState("Siper_Comel", "ANM_CHR_Siper_Comel", new Vector3(240, 200, 0));
        var stPeek = ClipState("Siper_Bakis", "ANM_CHR_Siper_Bakis", new Vector3(500, 200, 0));

        sm.defaultState = stIdle;

        // Locomotion transitions
        AddCond(stIdle.AddTransition(stCombat), "Aiming", AnimatorConditionMode.If, 0f, 0.12f);
        AddCond(stCombat.AddTransition(stIdle), "Aiming", AnimatorConditionMode.IfNot, 0f, 0.18f);
        AddCond(stIdle.AddTransition(stWalk), "Speed", AnimatorConditionMode.Greater, 0.25f, 0.14f);
        AddCond(stCombat.AddTransition(stWalk), "Speed", AnimatorConditionMode.Greater, 0.25f, 0.12f);
        AddCond(stWalk.AddTransition(stIdle), "Speed", AnimatorConditionMode.Less, 0.20f, 0.16f);
        AddCond(stWalk.AddTransition(stRun), "Speed", AnimatorConditionMode.Greater, 3.6f, 0.12f);
        AddCond(stRun.AddTransition(stWalk), "Speed", AnimatorConditionMode.Less, 3.2f, 0.14f);
        AddCond(stIdle.AddTransition(stCover), "Crouch", AnimatorConditionMode.If, 0f, 0.14f);
        AddCond(stCombat.AddTransition(stCover), "Crouch", AnimatorConditionMode.If, 0f, 0.12f);
        AddCond(stCover.AddTransition(stCombat), "Crouch", AnimatorConditionMode.IfNot, 0f, 0.14f);
        AddCond(stCover.AddTransition(stPeek), "Aiming", AnimatorConditionMode.If, 0f, 0.08f);
        stPeek.AddTransition(stCover).hasExitTime = true;

        // One-shot AnyState action triggers with crisp snappy transitions
        void WireTrigger(string stateName, string clipName, string trigger, Vector3 pos, float blend = 0.06f)
        {
            var st = ClipState(stateName, clipName, pos);
            var t = sm.AddAnyStateTransition(st);
            t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            t.duration = blend;
            t.canTransitionToSelf = false;
            var back = st.AddTransition(stCombat);
            back.hasExitTime = true;
            back.exitTime = 0.92f;
            back.duration = 0.12f;
        }

        WireTrigger("Ates_Tepki", "ANM_CHR_Ates_Tepki", "Fire", new Vector3(240, -100, 0), 0.03f);
        WireTrigger("Sarjor_Degistir", "ANM_CHR_Sarjor_Degistir", "Reload", new Vector3(460, -100, 0), 0.08f);
        WireTrigger("Yakin_Vurus", "ANM_CHR_Yakin_Vurus", "Melee", new Vector3(680, -100, 0), 0.04f);
        WireTrigger("Bomba_At", "ANM_CHR_Bomba_At", "Throw", new Vector3(240, -180, 0), 0.06f);
        WireTrigger("Uyari_FarkEt", "ANM_CHR_Uyari_FarkEt", "Alert", new Vector3(460, -180, 0), 0.05f);
        WireTrigger("Hasar_Tepki", "ANM_CHR_Hasar_Tepki", "Hit", new Vector3(680, -180, 0), 0.03f);
        WireTrigger("Sendeleme", "ANM_CHR_Sendeleme", "Stagger", new Vector3(240, -260, 0), 0.05f);
        WireTrigger("Etkilesim_Kullan", "ANM_CHR_Etkilesim_Kullan", "Interact", new Vector3(460, -260, 0), 0.08f);
        WireTrigger("Zafer_Haykiris", "ANM_CHR_Zafer_Haykiris", "Taunt", new Vector3(680, -260, 0), 0.08f);

        var stDead = ClipState("Olum_Geri", "ANM_CHR_Olum_Geri", new Vector3(240, -340, 0));
        var tDead = sm.AddAnyStateTransition(stDead);
        tDead.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
        tDead.duration = 0.05f;
        tDead.canTransitionToSelf = false;

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    // ------------------------------------------------------------------ 12 FPS WEAPON ANIMATIONS

    private static int BuildWeaponAnimations()
    {
        JamKitEditorUtil.EnsureFolder(WeaponAnimFolder);
        int count = 0;

        // 1. Idle_Nefes (2.4s figure-8 subtle breath sway)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Idle_Nefes", true, c =>
        {
            SetPosX(c, "", (0f, 0f), (0.6f, 0.004f), (1.2f, 0f), (1.8f, -0.004f), (2.4f, 0f));
            SetPosY(c, "", (0f, 0f), (1.2f, -0.006f), (2.4f, 0f));
            SetRot(c, "", (0f, 0, 0, 0), (1.2f, 0.8f, -0.5f, 0.5f), (2.4f, 0, 0, 0));
        });

        // 2. Yuru_Salinim (0.72s stepped-arc tactical walk bob)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Yuru_Salinim", true, c =>
        {
            SetPosX(c, "", (0f, -0.014f), (0.36f, 0.014f), (0.72f, -0.014f));
            SetPosY(c, "", (0f, -0.012f), (0.18f, 0.006f), (0.36f, -0.012f), (0.54f, 0.006f), (0.72f, -0.012f));
            SetRot(c, "", (0f, 0.8f, 0f, 1.8f), (0.36f, 0.8f, 0f, -1.8f), (0.72f, 0.8f, 0f, 1.8f));
        });

        // 3. Kos_Egilme (0.52s energetic sprint cant)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Kos_Egilme", true, c =>
        {
            SetPosX(c, "", (0f, -0.04f), (0.26f, -0.08f), (0.52f, -0.04f));
            SetPosY(c, "", (0f, -0.05f), (0.13f, -0.02f), (0.26f, -0.06f), (0.39f, -0.02f), (0.52f, -0.05f));
            SetRot(c, "", (0f, 10f, -32f, 14f), (0.26f, 14f, -38f, 18f), (0.52f, 10f, -32f, 14f));
        });

        // 4. Ates_Tabanca (0.18s crisp snappy wrist flip)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Ates_Tabanca", false, c =>
        {
            SetPosZ(c, "", (0f, 0f), (0.03f, -0.055f), (0.10f, 0.008f), (0.18f, 0f));
            SetPosY(c, "", (0f, 0f), (0.03f, 0.018f), (0.18f, 0f));
            SetRot(c, "", (0f, 0, 0, 0), (0.03f, -14f, 0, 3f), (0.11f, 2f, 0, -1f), (0.18f, 0, 0, 0));
        });

        // 5. Ates_Tufek (0.14s tight controlled carbine kick)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Ates_Tufek", false, c =>
        {
            SetPosZ(c, "", (0f, 0f), (0.025f, -0.042f), (0.09f, 0.005f), (0.14f, 0f));
            SetRot(c, "", (0f, 0, 0, 0), (0.025f, -5.5f, 0.8f, -2.0f), (0.14f, 0, 0, 0));
        });

        // 6. Ates_Pompali (0.68s heavy cannon kick + tactile pump-rack jerk!)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Ates_Pompali", false, c =>
        {
            SetPosZ(c, "", (0f, 0f), (0.04f, -0.11f), (0.22f, -0.02f), (0.36f, -0.07f), (0.52f, 0.015f), (0.68f, 0f));
            SetPosY(c, "", (0f, 0f), (0.04f, 0.035f), (0.36f, -0.025f), (0.68f, 0f));
            SetRot(c, "", (0f, 0, 0, 0), (0.04f, -19f, 0, 5f), (0.22f, -4f, 0, 2f), (0.38f, -12f, 4f, 14f), (0.54f, 2f, 0, -2f), (0.68f, 0, 0, 0));
        });

        // 7. Ates_Roket (0.85s massive shoulder boom recoil & settle)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Ates_Roket", false, c =>
        {
            SetPosZ(c, "", (0f, 0f), (0.06f, -0.16f), (0.38f, -0.04f), (0.66f, 0.015f), (0.85f, 0f));
            SetPosY(c, "", (0f, 0f), (0.06f, 0.04f), (0.28f, -0.04f), (0.85f, 0f));
            SetRot(c, "", (0f, 0, 0, 0), (0.06f, -16f, 0, 4f), (0.32f, 6f, 0, -2f), (0.85f, 0, 0, 0));
        });

        // 8. Sarjor_Degistir (1.40s cant -> mag drop dip -> snappy slap jolt -> chamber rack!)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Sarjor_Degistir", false, c =>
        {
            SetPosX(c, "", (0f, 0f), (0.25f, -0.04f), (0.82f, -0.03f), (1.10f, -0.01f), (1.40f, 0f));
            SetPosY(c, "", (0f, 0f), (0.25f, -0.09f), (0.65f, -0.11f), (0.80f, -0.04f), (0.90f, -0.08f), (1.12f, -0.02f), (1.40f, 0f));
            SetPosZ(c, "", (0f, 0f), (0.80f, -0.02f), (1.12f, -0.05f), (1.26f, 0.01f), (1.40f, 0f));
            SetRot(c, "", (0f, 0, 0, 0), (0.25f, 18f, -12f, 34f), (0.65f, 22f, -14f, 38f), (0.80f, 10f, -8f, 24f), (1.12f, -6f, 4f, 16f), (1.28f, 2f, 0, -2f), (1.40f, 0, 0, 0));
        });

        // 9. Silah_Cek (0.32s fast snappy equip whip-up with crisp overshoot!)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Silah_Cek", false, c =>
        {
            SetPosY(c, "", (0f, -0.28f), (0.18f, 0.025f), (0.26f, -0.006f), (0.32f, 0f));
            SetPosZ(c, "", (0f, -0.10f), (0.18f, 0.02f), (0.32f, 0f));
            SetRot(c, "", (0f, 38f, -18f, -20f), (0.18f, -4f, 3f, 4f), (0.32f, 0, 0, 0));
        });

        // 10. Silah_Indir (0.22s clean holster drop)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Silah_Indir", false, c =>
        {
            SetPosY(c, "", (0f, 0f), (0.05f, 0.018f), (0.22f, -0.30f));
            SetRot(c, "", (0f, 0, 0, 0), (0.22f, 42f, -16f, -18f));
        });

        // 11. Bicak_Savur (0.36s anticipation pull -> lightning diagonal slash -> rebound)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Bicak_Savur", false, c =>
        {
            SetPosX(c, "", (0f, 0.14f), (0.08f, 0.24f), (0.18f, -0.26f), (0.36f, 0.14f));
            SetPosY(c, "", (0f, -0.12f), (0.08f, -0.04f), (0.18f, -0.18f), (0.36f, -0.12f));
            SetPosZ(c, "", (0f, 0.34f), (0.08f, 0.26f), (0.18f, 0.44f), (0.36f, 0.34f));
            SetRot(c, "", (0f, 10f, 20f, -25f), (0.08f, -8f, 58f, -55f), (0.18f, 16f, -64f, 65f), (0.36f, 10f, 20f, -25f));
        });

        // 12. Bicak_Sapla (0.42s coil back -> brutal forward thrust -> twist retract)
        count += MakeClip(WeaponAnimFolder, "ANM_WPN_Bicak_Sapla", false, c =>
        {
            SetPosX(c, "", (0f, 0.12f), (0.12f, 0.14f), (0.22f, 0.02f), (0.42f, 0.12f));
            SetPosY(c, "", (0f, -0.14f), (0.12f, -0.18f), (0.22f, -0.08f), (0.42f, -0.14f));
            SetPosZ(c, "", (0f, 0.28f), (0.12f, 0.12f), (0.20f, 0.56f), (0.27f, 0.52f), (0.42f, 0.28f));
            SetRot(c, "", (0f, 8f, -4f, -15f), (0.12f, 14f, 0f, -24f), (0.20f, -4f, -8f, 8f), (0.42f, 8f, -4f, -15f));
        });

        return count;
    }

    private static void BuildWeaponController()
    {
        var ctrl = CreateOrResetController(WeaponControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Sprinting", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Reload", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Equip", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Melee", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        AnimatorState St(string n, string clip, Vector3 p)
        {
            var s = sm.AddState(n, p);
            s.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{WeaponAnimFolder}/{clip}.anim");
            return s;
        }
        var idle = St("Idle", "ANM_WPN_Idle_Nefes", new Vector3(240, 20, 0));
        var walk = St("Yuru", "ANM_WPN_Yuru_Salinim", new Vector3(480, 20, 0));
        var sprint = St("Kos", "ANM_WPN_Kos_Egilme", new Vector3(720, 20, 0));
        sm.defaultState = idle;
        AddCond(idle.AddTransition(walk), "Speed", AnimatorConditionMode.Greater, 0.3f, 0.12f);
        AddCond(walk.AddTransition(idle), "Speed", AnimatorConditionMode.Less, 0.2f, 0.14f);
        AddCond(walk.AddTransition(sprint), "Sprinting", AnimatorConditionMode.If, 0f, 0.10f);
        AddCond(sprint.AddTransition(walk), "Sprinting", AnimatorConditionMode.IfNot, 0f, 0.12f);

        foreach (var (n, cl, tr, x) in new[]
        {
            ("Ates", "ANM_WPN_Ates_Tufek", "Fire", 240f),
            ("Sarjor", "ANM_WPN_Sarjor_Degistir", "Reload", 460f),
            ("Cek", "ANM_WPN_Silah_Cek", "Equip", 680f),
            ("Bicak", "ANM_WPN_Bicak_Savur", "Melee", 900f),
        })
        {
            var st = St(n, cl, new Vector3(x, -120, 0));
            var t = sm.AddAnyStateTransition(st);
            t.AddCondition(AnimatorConditionMode.If, 0f, tr);
            t.duration = 0.03f;
            var back = st.AddTransition(idle);
            back.hasExitTime = true;
            back.exitTime = 0.92f;
            back.duration = 0.08f;
        }
        EditorUtility.SetDirty(ctrl);
    }

    // ------------------------------------------------------------------ 16 WORLD & PROP ANIMATIONS

    private static int BuildWorldAnimations()
    {
        JamKitEditorUtil.EnsureFolder(WorldAnimFolder);
        int count = 0;

        // 1. Ceiling Fan Spin (1.6s linear continuous rotation)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_TavanFani_Don", true, c =>
        {
            SetLinearRotY(c, "Rotor", 0f, 0f, 1.6f, 360f);
        });

        // 2. Radar Dish Sweep (4.2s steady rooftop 360 rotation)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Radar_Tara", true, c =>
        {
            SetLinearRotY(c, "Dish", 0f, 0f, 4.2f, 360f);
        });

        // 3 & 4. Chest Open / Close (snappy lid pop with bounce overshoot!)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Sandik_Ac", false, c =>
        {
            SetRot(c, "Lid", (0f, 0, 0, 0), (0.06f, 4, 0, 0), (0.28f, -112, 0, 0), (0.38f, -98, 0, 0), (0.48f, -104, 0, 0));
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Sandik_Kapa", false, c =>
        {
            SetRot(c, "Lid", (0f, -104, 0, 0), (0.22f, 0, 0, 0), (0.28f, -5, 0, 0), (0.36f, 0, 0, 0));
        });

        // 5 & 6. Laser Gate Disable / Enable (retracting beam bars)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_LazerKapi_Ac", false, c =>
        {
            SetScale(c, "Beams", (0f, 1f, 1f, 1f), (0.05f, 1.04f, 1.25f, 1.25f), (0.22f, 0.001f, 0.1f, 0.1f));
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_LazerKapi_Kapa", false, c =>
        {
            SetScale(c, "Beams", (0f, 0.001f, 0.1f, 0.1f), (0.14f, 1.04f, 1.35f, 1.35f), (0.24f, 1f, 1f, 1f));
        });

        // 7. Industrial Piston Crusher Slam (2.4s loop: tension rise -> violent slam -> impact shudder -> rise!)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Piston_Vur", true, c =>
        {
            SetPosY(c, "Hammer", (0f, 2.45f), (0.75f, 2.58f), (0.90f, 0.44f), (0.96f, 0.50f), (1.04f, 0.44f), (1.50f, 0.44f), (2.40f, 2.45f));
        });

        // 8. Hanging Lantern Pendulum Sway (2.8s moody atmospheric swing)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Fener_Sallan", true, c =>
        {
            SetRot(c, "Lantern", (0f, 0, 0, 14f), (1.4f, 0, 0, -14f), (2.8f, 0, 0, 14f));
        });

        // 9 & 10. Stylized Turret Sector Scan & Twin-Barrel Recoil
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Taret_Tara", true, c =>
        {
            SetRot(c, "Head", (0f, 0, -52, 0), (0.45f, 0, -52, 0), (1.55f, 0, 52, 0), (2.05f, 0, 52, 0), (3.15f, 0, -52, 0));
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Taret_Ates", true, c =>
        {
            SetPosZ(c, "Head/Barrels", (0f, 0.28f), (0.04f, 0.14f), (0.14f, 0.28f));
            SetRot(c, "Head", (0f, 0, 0, 0), (0.04f, -4.5f, 0, 0), (0.14f, 0, 0, 0));
        });

        // 11 & 12. Cargo Elevator Lift Up (4m floor height!) & Down
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Asansor_Yukari", false, c =>
        {
            SetPosY(c, "Platform", (0f, 0.10f), (0.12f, 0.08f), (2.60f, 4.14f), (2.85f, 4.10f));
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Asansor_Asagi", false, c =>
        {
            SetPosY(c, "Platform", (0f, 4.10f), (0.12f, 4.13f), (2.60f, 0.07f), (2.85f, 0.10f));
        });

        // 13-16. Reusable World Animations for existing AssetPack Prefabs (Doors, Pickups, Drone)
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Kapi_Menteseli_Ac", false, c =>
        {
            SetRot(c, "Kanat", (0f, 0, 0, 0), (0.42f, 0, 99, 0), (0.55f, 0, 95, 0));
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Kapi_Surgulu_Ac", false, c =>
        {
            SetPosX(c, "Kanat", (0f, 0f), (0.38f, 1.49f), (0.50f, 1.45f));
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Toplanabilir_Suzul", true, c =>
        {
            SetPosY(c, "Gorsel", (0f, 0.0f), (0.9f, 0.14f), (1.8f, 0.0f));
            SetLinearRotY(c, "Gorsel", 0f, 0f, 1.8f, 360f);
        });
        count += MakeClip(WorldAnimFolder, "ANM_PRP_Drone_Ucus", true, c =>
        {
            SetPosY(c, "", (0f, 0.0f), (0.8f, 0.22f), (1.6f, 0.0f));
            SetRot(c, "", (0f, 4, 0, 6), (0.8f, -4, 0, -6), (1.6f, 4, 0, 6));
        });

        return count;
    }

    // ------------------------------------------------------------------ 8 UI / HUD MICRO-ANIMATIONS

    private static int BuildUiAnimations()
    {
        JamKitEditorUtil.EnsureFolder(UiAnimFolder);
        int count = 0;

        // 1. Panel Open Pop-In (snappy graphic overshoot)
        count += MakeClip(UiAnimFolder, "ANM_UI_Panel_Ac", false, c =>
        {
            SetScale(c, "", (0f, 0.84f, 0.84f, 1f), (0.14f, 1.04f, 1.04f, 1f), (0.22f, 1f, 1f, 1f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 0f), (0.12f, 1f));
        });

        // 2. Panel Close Pull-Out
        count += MakeClip(UiAnimFolder, "ANM_UI_Panel_Kapa", false, c =>
        {
            SetScale(c, "", (0f, 1f, 1f, 1f), (0.14f, 0.88f, 0.88f, 1f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 1f), (0.14f, 0f));
        });

        // 3. Button Hover Punch
        count += MakeClip(UiAnimFolder, "ANM_UI_Buton_Vurgu", false, c =>
        {
            SetScale(c, "", (0f, 1f, 1f, 1f), (0.07f, 1.09f, 1.09f, 1f), (0.14f, 1.05f, 1.05f, 1f));
        });

        // 4. Hitmarker Pop
        count += MakeClip(UiAnimFolder, "ANM_UI_Isabet_Vurus", false, c =>
        {
            SetScale(c, "", (0f, 1.48f, 1.48f, 1f), (0.06f, 0.92f, 0.92f, 1f), (0.16f, 1f, 1f, 1f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 1f), (0.12f, 1f), (0.20f, 0f));
        });

        // 5. Critical Low-Health Double-Beat Heartbeat Pulse
        count += MakeClip(UiAnimFolder, "ANM_UI_Can_Kritik_Nabiz", true, c =>
        {
            SetScale(c, "", (0f, 1f, 1f, 1f), (0.10f, 1.14f, 1.14f, 1f), (0.20f, 1.0f, 1.0f, 1f), (0.30f, 1.10f, 1.10f, 1f), (0.44f, 1f, 1f, 1f), (0.95f, 1f, 1f, 1f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 0.65f), (0.10f, 1f), (0.20f, 0.72f), (0.30f, 0.96f), (0.50f, 0.65f), (0.95f, 0.65f));
        });

        // 6. Toast Slide-In
        count += MakeClip(UiAnimFolder, "ANM_UI_Bildirim_Kay", false, c =>
        {
            SetFloatCurve(c, "", typeof(RectTransform), "m_AnchoredPosition.y", (0f, -38f), (0.16f, 6f), (0.24f, 0f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 0f), (0.12f, 1f));
        });

        // 7. New Objective Banner Stamp-In
        count += MakeClip(UiAnimFolder, "ANM_UI_Hedef_Yeni", false, c =>
        {
            SetScale(c, "", (0f, 1.32f, 0.85f, 1f), (0.12f, 0.96f, 1.04f, 1f), (0.22f, 1f, 1f, 1f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 0f), (0.10f, 1f));
        });

        // 8. Danger / Grenade Alert Urgent Blink
        count += MakeClip(UiAnimFolder, "ANM_UI_Uyari_YanipSon", true, c =>
        {
            SetScale(c, "", (0f, 1.0f, 1.0f, 1f), (0.14f, 1.16f, 1.16f, 1f), (0.28f, 1.0f, 1.0f, 1f));
            SetFloatCurve(c, "", typeof(CanvasGroup), "m_Alpha", (0f, 1f), (0.14f, 0.25f), (0.28f, 1f));
        });

        return count;
    }

    private static void BuildUiController()
    {
        var ctrl = CreateOrResetController(UiControllerPath);
        ctrl.AddParameter("Open", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Punch", AnimatorControllerParameterType.Trigger);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        var stOpen = sm.AddState("Acik", new Vector3(260, 20, 0));
        stOpen.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{UiAnimFolder}/ANM_UI_Panel_Ac.anim");
        var stClose = sm.AddState("Kapali", new Vector3(260, 120, 0));
        stClose.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{UiAnimFolder}/ANM_UI_Panel_Kapa.anim");
        var stPunch = sm.AddState("Vurgu", new Vector3(520, 20, 0));
        stPunch.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{UiAnimFolder}/ANM_UI_Buton_Vurgu.anim");
        sm.defaultState = stOpen;
        AddCond(stOpen.AddTransition(stClose), "Open", AnimatorConditionMode.IfNot, 0f, 0.05f);
        AddCond(stClose.AddTransition(stOpen), "Open", AnimatorConditionMode.If, 0f, 0.05f);
        var tp = sm.AddAnyStateTransition(stPunch);
        tp.AddCondition(AnimatorConditionMode.If, 0f, "Punch");
        tp.duration = 0.02f;
        EditorUtility.SetDirty(ctrl);
    }

    // ------------------------------------------------------------------ PREFAB ASSEMBLERS (PACK 7, 8, 9)

    private static int BuildCharacterPrefabs(Dictionary<string, Material> roleMats, AnimatorController charCtrl)
    {
        JamKitEditorUtil.EnsureFolder(CharPrefabsFolder);
        int count = 0;

        string[] characters = { "CHR_AP_TaktikAsker", "CHR_AP_AgirZirhli", "CHR_AP_KorkuGolge", "CHR_AP_GuvenlikBotu" };
        foreach (string charName in characters)
        {
            string fbxPath = $"{CharModelsFolder}/{charName}.fbx";
            Dictionary<string, (Mesh mesh, string[] slots)> parts = LoadMultiPartMeshes(fbxPath);
            if (parts.Count == 0)
            {
                Debug.LogWarning($"[AnimPack] Karakter parçaları bulunamadı: {fbxPath}");
                continue;
            }

            var root = new GameObject(charName);
            try
            {
                var created = new Dictionary<string, Transform>();
                foreach (JointDef jd in CharacterSkeleton)
                {
                    var node = new GameObject(jd.Name);
                    Transform parent = jd.Parent != null && created.TryGetValue(jd.Parent, out Transform pt) ? pt : root.transform;
                    node.transform.SetParent(parent, false);
                    Vector3 lpos = jd.LocalPos;
                    // Give Hulking Heavy Juggernaut wider shoulder clearance so huge pauldrons sit cleanly proud of chest!
                    if (charName.Contains("Agir") && jd.Name == "UpperArm_L") lpos.x -= 0.06f;
                    else if (charName.Contains("Agir") && jd.Name == "UpperArm_R") lpos.x += 0.06f;
                    node.transform.localPosition = lpos;
                    created[jd.Name] = node.transform;

                    if (parts.TryGetValue(jd.Name, out var partData))
                    {
                        node.AddComponent<MeshFilter>().sharedMesh = partData.mesh;
                        node.AddComponent<MeshRenderer>().sharedMaterials = MapSlotMaterials(partData.mesh.subMeshCount, partData.slots, roleMats);
                    }
                }

                // Add standard Weapon_R mount point on Right Hand
                if (created.TryGetValue("LowerArm_R", out Transform handR))
                {
                    var wpnSocket = new GameObject("Weapon_R");
                    wpnSocket.transform.SetParent(handR, false);
                    wpnSocket.transform.localPosition = new Vector3(0f, -0.30f, 0.06f);
                    wpnSocket.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }

                // Grounded CapsuleCollider (1.82m tall, radius 0.34m) + Surface + Pre-wired Animator!
                var cap = root.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, 0.91f, 0f);
                cap.height = 1.82f;
                cap.radius = charName.Contains("Agir") ? 0.42f : 0.34f;
                root.AddComponent<Surface>().type = charName.Contains("Bot") || charName.Contains("Agir") ? SurfaceType.Metal : SurfaceType.Soft;

                var anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = charCtrl;

                PrefabUtility.SaveAsPrefabAsset(root, $"{CharPrefabsFolder}/{charName}.prefab");
                count++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Also build Stylized Riot Shield prefab
        string shieldFbx = $"{CharModelsFolder}/SM_EQP_TaktikKalkan.fbx";
        Dictionary<string, (Mesh mesh, string[] slots)> shieldParts = LoadMultiPartMeshes(shieldFbx);
        if (shieldParts.Count > 0)
        {
            var kv = shieldParts.First().Value;
            var root = new GameObject("AP_EQP_TaktikKalkan");
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = kv.mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = MapSlotMaterials(kv.mesh.subMeshCount, kv.slots, roleMats);
                var box = root.AddComponent<BoxCollider>();
                box.center = kv.mesh.bounds.center;
                box.size = kv.mesh.bounds.size;
                root.AddComponent<Surface>().type = SurfaceType.Metal;
                PrefabUtility.SaveAsPrefabAsset(root, $"{CharPrefabsFolder}/AP_EQP_TaktikKalkan.prefab");
                count++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        return count;
    }

    private static int BuildAnimatedPropPrefabs(Dictionary<string, Material> roleMats)
    {
        JamKitEditorUtil.EnsureFolder(AnimPropPrefabsFolder);
        int count = 0;

        AnimatorController MakePropCtrl(string ctrlName, string defaultClip, string altClip = null, string boolParam = null)
        {
            string path = $"{WorldAnimFolder}/{ctrlName}.controller";
            var ctrl = CreateOrResetController(path);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var stDef = sm.AddState("Varsayilan", new Vector3(240, 20, 0));
            stDef.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{WorldAnimFolder}/{defaultClip}.anim");
            sm.defaultState = stDef;
            if (!string.IsNullOrEmpty(altClip) && !string.IsNullOrEmpty(boolParam))
            {
                ctrl.AddParameter(boolParam, AnimatorControllerParameterType.Bool);
                var stAlt = sm.AddState("Alternatif", new Vector3(240, 120, 0));
                stAlt.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{WorldAnimFolder}/{altClip}.anim");
                AddCond(stDef.AddTransition(stAlt), boolParam, AnimatorConditionMode.If, 0f, 0.06f);
                AddCond(stAlt.AddTransition(stDef), boolParam, AnimatorConditionMode.IfNot, 0f, 0.06f);
            }
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        int BuildProp(string fbxName, string prefabName, Action<GameObject, Dictionary<string, (Mesh mesh, string[] slots)>> assemble)
        {
            var parts = LoadMultiPartMeshes($"{AnimPropModelsFolder}/{fbxName}.fbx");
            if (parts.Count == 0) return 0;
            var root = new GameObject(prefabName);
            try
            {
                assemble(root, parts);
                PrefabUtility.SaveAsPrefabAsset(root, $"{AnimPropPrefabsFolder}/{prefabName}.prefab");
                return 1;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        GameObject AttachPart(Transform parent, string name, Dictionary<string, (Mesh mesh, string[] slots)> parts, Vector3 localPos, bool addCollider = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (parts.TryGetValue(name, out var d))
            {
                go.AddComponent<MeshFilter>().sharedMesh = d.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = MapSlotMaterials(d.mesh.subMeshCount, d.slots, roleMats);
                if (addCollider)
                {
                    var b = go.AddComponent<BoxCollider>();
                    b.center = d.mesh.bounds.center;
                    b.size = d.mesh.bounds.size;
                }
            }
            return go;
        }

        // 1. Ceiling Fan
        count += BuildProp("SM_ANM_TavanFani", "ANM_AP_TavanFani", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero);
            AttachPart(r.transform, "Rotor", p, new Vector3(0f, -0.42f, 0f), false);
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_TavanFani", "ANM_PRP_TavanFani_Don");
        });

        // 2. Rotating Radar Landmark
        count += BuildProp("SM_ANM_RadarAnteni", "ANM_AP_RadarAnteni", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero);
            AttachPart(r.transform, "Dish", p, new Vector3(0f, 2.12f, 0f));
            r.AddComponent<LDRole>().role = LDRoleType.YerIsareti;
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_Radar", "ANM_PRP_Radar_Tara");
        });

        // 3. Articulated Chest (Open/Close via bool "Acik")
        count += BuildProp("SM_ANM_HazineSandigi_Hareketli", "ANM_AP_HazineSandigi", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero);
            AttachPart(r.transform, "Lid", p, new Vector3(0f, 0.48f, 0.32f));
            r.AddComponent<Surface>().type = SurfaceType.Wood;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_Sandik", "ANM_PRP_Sandik_Kapa", "ANM_PRP_Sandik_Ac", "Acik");
        });

        // 4. Sci-Fi Laser Gate (Disable/Enable via bool "Acik")
        count += BuildProp("SM_ANM_LazerKapi_Bariyer", "ANM_AP_LazerKapi", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero, false);
            // Side pylon colliders leaving center open when laser disables!
            var cL = new GameObject("Pilon_Sol"); cL.transform.SetParent(r.transform, false);
            var bL = cL.AddComponent<BoxCollider>(); bL.center = new Vector3(-1.15f, 1.35f, 0f); bL.size = new Vector3(0.42f, 2.7f, 0.42f);
            var cR = new GameObject("Pilon_Sag"); cR.transform.SetParent(r.transform, false);
            var bR = cR.AddComponent<BoxCollider>(); bR.center = new Vector3(1.15f, 1.35f, 0f); bR.size = new Vector3(0.42f, 2.7f, 0.42f);
            AttachPart(r.transform, "Beams", p, Vector3.zero, true);
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_LazerKapi", "ANM_PRP_LazerKapi_Kapa", "ANM_PRP_LazerKapi_Ac", "Acik");
        });

        // 5. Industrial Piston Crusher Hazard
        count += BuildProp("SM_ANM_PistonPres", "ANM_AP_PistonPres", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero, false);
            var cL = new GameObject("Kule_Sol"); cL.transform.SetParent(r.transform, false);
            var bL = cL.AddComponent<BoxCollider>(); bL.center = new Vector3(-0.98f, 1.75f, 0f); bL.size = new Vector3(0.34f, 3.5f, 0.52f);
            var cR = new GameObject("Kule_Sag"); cR.transform.SetParent(r.transform, false);
            var bR = cR.AddComponent<BoxCollider>(); bR.center = new Vector3(0.98f, 1.75f, 0f); bR.size = new Vector3(0.34f, 3.5f, 0.52f);
            AttachPart(r.transform, "Hammer", p, new Vector3(0f, 2.45f, 0f), true);
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_PistonPres", "ANM_PRP_Piston_Vur");
        });

        // 6. Swinging Gothic Chain Lantern + warm Point Light!
        count += BuildProp("SM_ANM_SallananFener", "ANM_AP_SallananFener", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero);
            GameObject lantern = AttachPart(r.transform, "Lantern", p, Vector3.zero, false);
            var lightGo = new GameObject("Fener_Isigi");
            lightGo.transform.SetParent(lantern.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.98f, 0f);
            var lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1.0f, 0.78f, 0.45f);
            lt.intensity = 10f;
            lt.range = 8f;
            lt.shadows = LightShadows.None;
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_SallananFener", "ANM_PRP_Fener_Sallan");
        });

        // 7. Articulated Twin-Barrel Security Turret
        count += BuildProp("SM_ANM_GuvenlikTaret_Stilize", "ANM_AP_GuvenlikTaret", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero);
            GameObject head = AttachPart(r.transform, "Head", p, new Vector3(0f, 0.96f, 0f));
            AttachPart(head.transform, "Barrels", p, new Vector3(0f, 0.06f, 0.28f), false);
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_Taret", "ANM_PRP_Taret_Tara", "ANM_PRP_Taret_Ates", "Ates");
        });

        // 8. 4x4m Hydraulic Cargo Elevator Lift
        count += BuildProp("SM_ANM_Asansor_Platform", "ANM_AP_Asansor_Platform", (r, p) =>
        {
            AttachPart(r.transform, "Base", p, Vector3.zero, true);
            GameObject plat = AttachPart(r.transform, "Platform", p, new Vector3(0f, 0.10f, 0f), false);
            var deckCol = plat.AddComponent<BoxCollider>();
            deckCol.center = new Vector3(0f, 0.125f, 0f);
            deckCol.size = new Vector3(4.0f, 0.25f, 4.0f);
            r.AddComponent<Surface>().type = SurfaceType.Metal;
            r.AddComponent<Animator>().runtimeAnimatorController = MakePropCtrl("AC_PRP_Asansor", "ANM_PRP_Asansor_Asagi", "ANM_PRP_Asansor_Yukari", "Yukari");
        });

        return count;
    }

    private static int BuildPack9Prefabs(Dictionary<string, Material> roleMats)
    {
        JamKitEditorUtil.EnsureFolder(LandmarkPrefabsFolder);
        var specs = new (string model, string prefab, LDRoleType? role, SurfaceType surf, string colMode)[]
        {
            ("SM_YIS_SuKulesi", "AP_YIS_SuKulesi", LDRoleType.YerIsareti, SurfaceType.Metal, "box"),
            ("SM_YIS_AntenKulesi", "AP_YIS_AntenKulesi", LDRoleType.YerIsareti, SurfaceType.Metal, "box"),
            ("SM_YIS_HeykelKaide", "AP_YIS_HeykelKaide", LDRoleType.YerIsareti, SurfaceType.Concrete, "box"),
            ("SM_YIS_TabelaKemeri_4m", "AP_YIS_TabelaKemeri_4m", LDRoleType.YerIsareti, SurfaceType.Metal, "arch4m"),
            ("SM_ARC_TirmanmaMerdiveni_4m", "AP_ARC_TirmanmaMerdiveni_4m", null, SurfaceType.Metal, "box"),
            ("SM_ARC_Kopru_4m", "AP_ARC_Kopru_4m", LDRoleType.Zemin, SurfaceType.Metal, "catwalk4m"),
            ("SM_ARC_Rampa_20deg_G2_Y2", "AP_ARC_Rampa_20deg_G2_Y2", LDRoleType.Merdiven, SurfaceType.Concrete, "ramp20"),
            ("SM_ARC_TavanIzgara_4x4", "AP_ARC_TavanIzgara_4x4", null, SurfaceType.Concrete, "box"),
            ("SM_DTL_KabloMakarasi", "AP_DTL_KabloMakarasi", LDRoleType.AlcakSiper, SurfaceType.Wood, "box"),
            ("SM_DTL_ElArabasi", "AP_DTL_ElArabasi", null, SurfaceType.Metal, "box"),
            ("SM_DTL_YanginTupu", "AP_DTL_YanginTupu", null, SurfaceType.Metal, "capsule"),
            ("SM_DTL_TrafikKonisi", "AP_DTL_TrafikKonisi", null, SurfaceType.Soft, "box"),
            ("SM_DTL_SaksiBitki", "AP_DTL_SaksiBitki", null, SurfaceType.Concrete, "box"),
            ("SM_DTL_BeyazTahta", "AP_DTL_BeyazTahta", null, SurfaceType.Metal, "box"),
            ("SM_DTL_OtomatMakinesi", "AP_DTL_OtomatMakinesi", LDRoleType.YuksekSiper, SurfaceType.Metal, "box"),
            ("SM_DTL_AletArabasi", "AP_DTL_AletArabasi", LDRoleType.AlcakSiper, SurfaceType.Metal, "box"),
        };

        int count = 0;
        foreach (var sp in specs)
        {
            var parts = LoadMultiPartMeshes($"{LandmarkModelsFolder}/{sp.model}.fbx");
            if (parts.Count == 0) continue;
            var d = parts.First().Value;
            var root = new GameObject(sp.prefab);
            try
            {
                root.AddComponent<MeshFilter>().sharedMesh = d.mesh;
                root.AddComponent<MeshRenderer>().sharedMaterials = MapSlotMaterials(d.mesh.subMeshCount, d.slots, roleMats);
                if (sp.role.HasValue) root.AddComponent<LDRole>().role = sp.role.Value;
                root.AddComponent<Surface>().type = sp.surf;

                if (sp.colMode == "arch4m")
                {
                    AddChildBox(root, "Direk_Sol", new Vector3(0.20f, 1.9f, 0f), new Vector3(0.42f, 3.8f, 0.44f));
                    AddChildBox(root, "Direk_Sag", new Vector3(3.80f, 1.9f, 0f), new Vector3(0.42f, 3.8f, 0.44f));
                    AddChildBox(root, "Tabela_Ust", new Vector3(2.0f, 3.38f, 0f), new Vector3(4.16f, 0.85f, 0.52f));
                }
                else if (sp.colMode == "catwalk4m")
                {
                    AddChildBox(root, "Kopru_Zemin", new Vector3(2.0f, -0.10f, 0f), new Vector3(4.0f, 0.20f, 2.0f));
                    AddChildBox(root, "Korkuluk_Sol", new Vector3(2.0f, 0.53f, -0.98f), new Vector3(4.0f, 1.06f, 0.08f));
                    AddChildBox(root, "Korkuluk_Sag", new Vector3(2.0f, 0.53f, 0.98f), new Vector3(4.0f, 1.06f, 0.08f));
                }
                else if (sp.colMode == "ramp20")
                {
                    float h = 2.0f, run = 5.5f;
                    float len = Mathf.Sqrt(h * h + run * run);
                    float ang = -Mathf.Atan2(h, run) * Mathf.Rad2Deg;
                    var ramp = new GameObject("Rampa_Yuzey");
                    ramp.transform.SetParent(root.transform, false);
                    ramp.transform.localPosition = new Vector3(0f, h * 0.5f, run * 0.5f);
                    ramp.transform.localRotation = Quaternion.Euler(ang, 0f, 0f);
                    var bx = ramp.AddComponent<BoxCollider>();
                    bx.center = new Vector3(0f, -0.10f, 0f);
                    bx.size = new Vector3(2.0f, 0.20f, len);
                }
                else if (sp.colMode == "capsule")
                {
                    var cap = root.AddComponent<CapsuleCollider>();
                    cap.center = d.mesh.bounds.center;
                    cap.height = Mathf.Max(0.1f, d.mesh.bounds.size.y);
                    cap.radius = Mathf.Max(0.05f, Mathf.Min(d.mesh.bounds.size.x, d.mesh.bounds.size.z) * 0.5f);
                }
                else
                {
                    var bx = root.AddComponent<BoxCollider>();
                    bx.center = d.mesh.bounds.center;
                    bx.size = d.mesh.bounds.size;
                }

                PrefabUtility.SaveAsPrefabAsset(root, $"{LandmarkPrefabsFolder}/{sp.prefab}.prefab");
                count++;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        return count;
    }

    // ------------------------------------------------------------------ CURVE & FBX UTILITIES

    private static int MakeClip(string folder, string clipName, bool loop, Action<AnimationClip> populate)
    {
        string path = $"{folder}/{clipName}.anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null)
        {
            clip = new AnimationClip { name = clipName };
            AssetDatabase.CreateAsset(clip, path);
        }
        else
        {
            clip.ClearCurves();
        }
        clip.frameRate = 30f;
        populate(clip);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return 1;
    }

    private static void SetPosX(AnimationClip clip, string path, params (float t, float v)[] keys) => SetFloatCurve(clip, path, typeof(Transform), "m_LocalPosition.x", keys);
    private static void SetPosY(AnimationClip clip, string path, params (float t, float v)[] keys) => SetFloatCurve(clip, path, typeof(Transform), "m_LocalPosition.y", keys);
    private static void SetPosZ(AnimationClip clip, string path, params (float t, float v)[] keys) => SetFloatCurve(clip, path, typeof(Transform), "m_LocalPosition.z", keys);

    private static void SetRot(AnimationClip clip, string path, params (float t, float x, float y, float z)[] keys)
    {
        SetFloatCurve(clip, path, typeof(Transform), "localEulerAnglesRaw.x", keys.Select(k => (k.t, k.x)).ToArray());
        SetFloatCurve(clip, path, typeof(Transform), "localEulerAnglesRaw.y", keys.Select(k => (k.t, k.y)).ToArray());
        SetFloatCurve(clip, path, typeof(Transform), "localEulerAnglesRaw.z", keys.Select(k => (k.t, k.z)).ToArray());
    }

    private static void SetLinearRotY(AnimationClip clip, string path, float t0, float y0, float t1, float y1)
    {
        var curve = AnimationCurve.Linear(t0, y0, t1, y1);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.y"), curve);
    }

    private static void SetScale(AnimationClip clip, string path, params (float t, float x, float y, float z)[] keys)
    {
        SetFloatCurve(clip, path, typeof(Transform), "m_LocalScale.x", keys.Select(k => (k.t, k.x)).ToArray());
        SetFloatCurve(clip, path, typeof(Transform), "m_LocalScale.y", keys.Select(k => (k.t, k.y)).ToArray());
        SetFloatCurve(clip, path, typeof(Transform), "m_LocalScale.z", keys.Select(k => (k.t, k.z)).ToArray());
    }

    private static void SetFloatCurve(AnimationClip clip, string path, Type type, string prop, params (float t, float v)[] keys)
    {
        var curve = new AnimationCurve();
        foreach (var (t, v) in keys) curve.AddKey(new Keyframe(t, v));
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
        }
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, prop), curve);
    }

    private static AnimatorController CreateOrResetController(string path)
    {
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            AssetDatabase.DeleteAsset(path);
        return AnimatorController.CreateAnimatorControllerAtPath(path);
    }

    private static void AddCond(AnimatorStateTransition tr, string param, AnimatorConditionMode mode, float threshold, float duration)
    {
        tr.AddCondition(mode, threshold, param);
        tr.hasExitTime = false;
        tr.duration = duration;
    }

    private static Dictionary<string, (Mesh mesh, string[] slots)> LoadMultiPartMeshes(string fbxPath)
    {
        var dict = new Dictionary<string, (Mesh, string[])>(StringComparer.OrdinalIgnoreCase);
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (root == null) return dict;

        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var mr = mf.GetComponent<MeshRenderer>();
            string[] slots = mr != null && mr.sharedMaterials != null
                ? mr.sharedMaterials.Select(m => m != null ? m.name : "Mat_Duvar").ToArray()
                : new[] { "Mat_Duvar" };
            dict[mf.gameObject.name] = (mf.sharedMesh, slots);
        }
        return dict;
    }

    private static Material[] MapSlotMaterials(int subMeshCount, string[] slots, Dictionary<string, Material> roleMats)
    {
        var res = new Material[Mathf.Max(1, subMeshCount)];
        Material fallback = roleMats.TryGetValue("Mat_Duvar", out Material def) ? def : null;
        for (int i = 0; i < res.Length; i++)
        {
            string s = i < slots.Length ? slots[i] : "";
            res[i] = !string.IsNullOrEmpty(s) && roleMats.TryGetValue(s, out Material mat) ? mat : fallback;
        }
        return res;
    }

    private static void AddChildBox(GameObject root, string name, Vector3 center, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root.transform, false);
        var b = go.AddComponent<BoxCollider>();
        b.center = center;
        b.size = size;
    }
}
