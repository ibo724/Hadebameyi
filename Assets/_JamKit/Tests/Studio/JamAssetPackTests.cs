using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Automated EditMode test suite verifying the entire JamKit AssetPack:
/// - All 60+ Blender FBX models, 8 seamless textures, 14 Jam/Matte materials, 73+ prefabs
/// - Strict Level Design rule compliance (LDRules: AlcakSiper 0.90-1.20m, YuksekSiper >= 1.90m,
///   Merdiven <= 35 deg, Kapi >= 1.5m wide & >= 2.2m clearance)
/// - Interactive JamKit component wiring (Door, Switch, Socket/Carryable key match, Pickup, etc.)
/// - MAP_KutuphaneToAssetPack.asset integrity
/// </summary>
public sealed class JamAssetPackTests
{
    [Test]
    public void AllFbxModelsExistAndHaveCleanTransformsAndMeshes()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { JamAssetPackBuilder.ModelsFolder });
        Assert.GreaterOrEqual(guids.Length, 76, "En az 76 AssetPack FBX modeli bulunmalı (Pack 1-5).");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(go, $"Model yüklenemedi: {path}");
            Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault();
            Assert.IsNotNull(mesh, $"Mesh alt varlığı yok: {path}");
            Assert.Greater(mesh.vertexCount, 8, $"Mesh çok küçük: {path}");
            Assert.Greater(mesh.triangles.Length, 12, $"Mesh üçgeni yok: {path}");

            Transform t = go.transform;
            Assert.Less(Quaternion.Angle(t.localRotation, Quaternion.identity), 0.1f, $"FBX kök rotasyonu sıfır olmalı: {path}");
            Assert.Less(Vector3.Distance(t.localScale, Vector3.one), 0.001f, $"FBX kök ölçeği (1,1,1) olmalı: {path}");
        }
    }

    [Test]
    public void AllSeamlessTexturesAndMatteMaterialsAreConfigured()
    {
        string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { JamAssetPackBuilder.TexturesFolder });
        Assert.GreaterOrEqual(texGuids.Length, 8, "En az 8 kusursuz tekrar eden (seamless) doku bulunmalı.");
        foreach (string guid in texGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(imp, path);
            Assert.AreEqual(TextureWrapMode.Repeat, imp.wrapMode, $"Doku Repeat olmalı: {path}");
        }

        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { JamAssetPackBuilder.MaterialsFolder });
        Assert.GreaterOrEqual(matGuids.Length, 14, "En az 14 M_AP_* Jam/Matte malzemesi bulunmalı.");
        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Assert.IsNotNull(mat, path);
            Assert.AreEqual("Jam/Matte", mat.shader.name, $"AssetPack malzemesi Jam/Matte olmalı: {path}");
        }

        string[] iconGuids = AssetDatabase.FindAssets("t:Sprite", new[] { JamAssetPackBuilder.UiIconsFolder });
        Assert.GreaterOrEqual(iconGuids.Length, 16, "En az 16 UI Sprite ikonu bulunmalı.");

        string[] wavGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { JamAssetPackBuilder.AudioFolder });
        Assert.GreaterOrEqual(wavGuids.Length, 16, "En az 16 Mono SFX WAV klibi bulunmalı.");

        string[] cueGuids = AssetDatabase.FindAssets("t:SoundCue", new[] { JamAssetPackBuilder.AudioCuesFolder });
        Assert.GreaterOrEqual(cueGuids.Length, 16, "En az 16 hazır SoundCue varlığı bulunmalı.");
        foreach (string guid in cueGuids)
        {
            var cue = AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(cue);
            Assert.IsTrue(cue.HasClips, $"SoundCue klibi boş: {cue.name}");
        }
    }

    [Test]
    public void AllAssetPackPrefabsHaveValidMeshesMaterialsCollidersAndNoMissingScripts()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { JamAssetPackBuilder.PrefabsFolder });
        Assert.GreaterOrEqual(guids.Length, 93, "En az 93 AssetPack prefab'ı (76 modüler + 13 etkileşimli + 4 hazır oda modülü) bulunmalı.");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);

            foreach (Transform child in prefab.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),
                    $"Eksik script bulundu: {path} -> {child.name}");
            }

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Assert.Greater(renderers.Length, 0, $"Renderer yok: {path}");
            foreach (Renderer r in renderers)
            {
                Assert.Greater(r.sharedMaterials.Length, 0, $"Malzeme slotu boş: {path}");
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, $"Null malzeme: {path}");
                    Assert.AreEqual("Jam/Matte", m.shader.name, $"Prefab malzemesi Jam/Matte değil ({m.name}): {path}");
                }
            }

            if (!prefab.name.StartsWith("AP_FPS_", System.StringComparison.OrdinalIgnoreCase))
            {
                Collider[] cols = prefab.GetComponentsInChildren<Collider>(true);
                Assert.Greater(cols.Length, 0, $"Collider eksik: {path}");
            }
        }
    }

    private const float Epsilon = 0.005f;
    private const float LowCoverMin = 0.90f;
    private const float LowCoverMax = 1.20f;
    private const float TallMin = 1.90f;
    private const float DoorWidthWarn = 1.50f;
    private const float DoorHeightMin = 2.20f;
    private const float StairComfortSlope = 35f;

    [Test]
    public void AllRoleTaggedPrefabsStrictlyComplyWithLevelDesignRules()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { JamAssetPackBuilder.PrefabsFolder });
        int lowCoverCount = 0;
        int highCoverCount = 0;
        int stairCount = 0;
        int doorLintelCount = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            LDRole[] roles = prefab.GetComponentsInChildren<LDRole>(true);
            foreach (LDRole role in roles)
            {
                Bounds b = MeasurePrefabRoleBounds(role);
                switch (role.role)
                {
                    case LDRoleType.AlcakSiper:
                        lowCoverCount++;
                        Assert.GreaterOrEqual(b.max.y, LowCoverMin - Epsilon,
                            $"AlcakSiper çok alçak ({b.max.y:F3} m < 0.90 m): {path}");
                        Assert.LessOrEqual(b.max.y, LowCoverMax + Epsilon,
                            $"AlcakSiper çok yüksek ({b.max.y:F3} m > 1.20 m): {path}");
                        break;

                    case LDRoleType.YuksekSiper:
                    case LDRoleType.Blok:
                        highCoverCount++;
                        Assert.GreaterOrEqual(b.max.y, TallMin - Epsilon,
                            $"YuksekSiper/Blok çok alçak ({b.max.y:F3} m < 1.90 m): {path}");
                        break;

                    case LDRoleType.Merdiven:
                        stairCount++;
                        float slope = Mathf.Atan2(b.size.y, Mathf.Max(b.size.x, b.size.z)) * Mathf.Rad2Deg;
                        Assert.LessOrEqual(slope, StairComfortSlope + 0.1f,
                            $"Merdiven eğimi 35° üstünde ({slope:F1}°): {path}");
                        break;

                    case LDRoleType.Kapi:
                        doorLintelCount++;
                        float w = Mathf.Max(b.size.x, b.size.z);
                        Assert.GreaterOrEqual(w, DoorWidthWarn - Epsilon,
                            $"Kapı genişliği < 1.5 m ({w:F2} m): {path}");
                        Assert.GreaterOrEqual(b.min.y, DoorHeightMin - Epsilon,
                            $"Kapı yüksekliği < 2.2 m ({b.min.y:F2} m): {path}");
                        break;
                }
            }
        }

        Assert.GreaterOrEqual(lowCoverCount, 10, "En az 10 adet LD uyumlu Alçak Siper prefab'ı olmalı.");
        Assert.GreaterOrEqual(highCoverCount, 10, "En az 10 adet LD uyumlu Yüksek Siper / Blok prefab'ı olmalı.");
        Assert.GreaterOrEqual(stairCount, 2, "En az 2 adet LD uyumlu Merdiven prefab'ı olmalı.");
        Assert.GreaterOrEqual(doorLintelCount, 1, "En az 1 adet LD uyumlu Kapı Lento işaretli duvar olmalı.");
    }

    [Test]
    public void InteractivePrefabsHaveWiredJamKitComponents()
    {
        GameObject Load(string name)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAssetPackBuilder.InteractiveFolder}/{name}.prefab");
            Assert.IsNotNull(pf, $"Etkileşimli prefab eksik: {name}");
            return pf;
        }

        var hingedDoor = Load("Pref_AP_Kapi_Menteseli").GetComponent<Door>();
        Assert.IsNotNull(hingedDoor);
        Assert.IsNotNull(hingedDoor.panel);
        Assert.AreEqual(DoorMotion.Hinged, hingedDoor.motion);
        Assert.IsNotNull(hingedDoor.openSound);
        Assert.IsNotNull(hingedDoor.closeSound);
        Assert.IsNotNull(hingedDoor.lockedSound);

        var slidingDoor = Load("Pref_AP_Kapi_Surgulu").GetComponent<Door>();
        Assert.IsNotNull(slidingDoor);
        Assert.IsNotNull(slidingDoor.panel);
        Assert.AreEqual(DoorMotion.Sliding, slidingDoor.motion);
        Assert.IsNotNull(slidingDoor.openSound);

        var barrel = Load("Pref_AP_Varil_Patlayici");
        Assert.IsNotNull(barrel.GetComponent<Health>());
        Assert.IsNotNull(barrel.GetComponent<ExplosiveProp>());
        Assert.IsNotNull(barrel.GetComponent<ExplosiveProp>().sound);

        var cell = Load("Pref_AP_Pil_Tasinabilir").GetComponent<Carryable>();
        var socket = Load("Pref_AP_Yuva_Enerji").GetComponent<Socket>();
        Assert.IsNotNull(cell);
        Assert.IsNotNull(socket);
        Assert.IsNotNull(socket.attach);
        Assert.IsNotNull(socket.insertSound);
        Assert.IsNotNull(socket.removeSound);
        Assert.AreEqual(socket.acceptKey, cell.key, "Enerji pili ve enerji yuvası anahtarı eşleşmeli.");

        Assert.IsNotNull(Load("Pref_AP_Terminal_Etkilesim").GetComponent<Interactable>());
        var sw = Load("Pref_AP_Salter_Duvar").GetComponent<Switch>();
        Assert.IsNotNull(sw);
        Assert.IsNotNull(sw.sound);

        var flick = Load("Pref_AP_TavanLambasi_Arizali").GetComponentInChildren<LightFlicker>();
        Assert.IsNotNull(flick);
        Assert.IsNotNull(flick.cutSound);

        var alarm = Load("Pref_AP_Alarm_Duvar").GetComponentInChildren<AlarmLight>();
        Assert.IsNotNull(alarm);
        Assert.IsNotNull(alarm.siren);
        Assert.IsTrue(alarm.siren.loop, "Alarm siren SoundCue döngülü (loop) olmalı.");

        var medkit = Load("Pref_AP_Ilkyardim_Cantasi").GetComponent<Pickup>();
        Assert.IsNotNull(medkit);
        Assert.AreEqual(PickupKind.Health, medkit.kind);
        Assert.IsNotNull(medkit.visual);
        Assert.IsNotNull(medkit.sound);

        var ammo = Load("Pref_AP_Cephane_Sandigi").GetComponent<Pickup>();
        Assert.IsNotNull(ammo);
        Assert.AreEqual(PickupKind.Ammo, ammo.kind);
        Assert.IsNotNull(ammo.visual);
        Assert.IsNotNull(ammo.sound);
    }

    [Test]
    public void GreyboxToArtMapAndCatalogSceneExistAndAreValid()
    {
        var map = AssetDatabase.LoadAssetAtPath<JamGreyboxArtMap>(JamAssetPackBuilder.ArtMapPath);
        Assert.IsNotNull(map, "MAP_KutuphaneToAssetPack.asset bulunamadı.");
        Assert.GreaterOrEqual(map.prefabRules.Length, 40, "En az 40 Greybox→Art prefab eşlemesi olmalı.");
        foreach (JamGreyboxArtMap.PrefabRule rule in map.prefabRules)
        {
            Assert.IsNotNull(rule.greyboxPrefab, "Null greyboxPrefab kuralı!");
            Assert.IsNotNull(rule.artPrefab, "Null artPrefab kuralı!");
        }

        string sceneFull = Path.Combine(JamStudioStyle.ProjectRoot, JamAssetPackBuilder.CatalogScenePath);
        Assert.IsTrue(File.Exists(sceneFull), "AssetPack_Katalog.unity sahnesi bulunamadı.");
    }

    private static Bounds MeasurePrefabRoleBounds(LDRole marker)
    {
        bool found = false;
        Bounds total = default;
        foreach (MeshFilter mf in marker.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null || mf.GetComponentInParent<LDRole>(true) != marker) continue;
            Bounds mb = TransformBounds(mf.transform, marker.transform, mf.sharedMesh.bounds);
            if (found) total.Encapsulate(mb); else total = mb;
            found = true;
        }
        if (found) return total;

        foreach (BoxCollider bc in marker.GetComponentsInChildren<BoxCollider>(true))
        {
            if (bc.GetComponentInParent<LDRole>(true) != marker) continue;
            Bounds cb = TransformBounds(bc.transform, marker.transform, new Bounds(bc.center, bc.size));
            if (found) total.Encapsulate(cb); else total = cb;
            found = true;
        }
        return total;
    }

    private static Bounds TransformBounds(Transform from, Transform root, Bounds local)
    {
        Matrix4x4 m = root.worldToLocalMatrix * from.localToWorldMatrix;
        Vector3 c = m.MultiplyPoint3x4(local.center);
        Vector3 e = local.extents;
        Vector3 worldExt = new Vector3(
            Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
            Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
            Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
        return new Bounds(c, worldExt * 2f);
    }
}
