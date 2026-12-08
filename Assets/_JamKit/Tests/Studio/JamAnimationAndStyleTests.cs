using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Automated EditMode tests verifying the Maket-Cizgi Style Upgrade, 4 Rigged Stylized Characters,
/// 52 AnimationClips, 11 AnimatorControllers, 8 Animated Hero Props, 16 Pack 9 LD-compliant Landmarks/Clutter,
/// and JamAnimationStudioWindow.
/// </summary>
public sealed class JamAnimationAndStyleTests
{
    [Test]
    public void AllSeventyFiveStylizedAnimationClipsExistWithValidCurvesAndDurations()
    {
        int charClips = AssertClipFolder(JamAnimationPackBuilder.CharAnimFolder, 22);
        int wpnClips = AssertClipFolder(JamAnimationPackBuilder.WeaponAnimFolder, 15);
        int worldClips = AssertClipFolder(JamAnimationPackBuilder.WorldAnimFolder, 30);
        int uiClips = AssertClipFolder(JamAnimationPackBuilder.UiAnimFolder, 8);
        Assert.GreaterOrEqual(charClips + wpnClips + worldClips + uiClips, 75, "Toplam en az 75 stilize animasyon klibi olmalı.");

        var charCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.CharControllerPath);
        Assert.IsNotNull(charCtrl, "AC_AP_Karakter.controller eksik.");
        Assert.GreaterOrEqual(charCtrl.layers[0].stateMachine.states.Length, 21, "Karakter AnimatorController tüm durumları içermeli.");

        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.WeaponControllerPath), "AC_AP_Silah.controller eksik.");
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.FpsArmsControllerPath), "AC_AP_FPS_Kollar.controller eksik.");
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.UiControllerPath), "AC_AP_UI.controller eksik.");
    }

    [Test]
    public void AllSixRiggedCharactersHaveCompleteSkeletonBakedVertexColorsAndAnimator()
    {
        string[] expectedChars =
        {
            "CHR_AP_TaktikAsker", "CHR_AP_AgirZirhli", "CHR_AP_KorkuGolge",
            "CHR_AP_GuvenlikBotu", "CHR_AP_KeskinNisanci", "CHR_AP_PatlayiciMinyon"
        };
        string[] requiredBones = { "Hips", "Spine", "Chest", "Head", "UpperArm_L", "LowerArm_L", "UpperArm_R", "LowerArm_R", "Thigh_L", "Shin_L", "Thigh_R", "Shin_R", "Weapon_R" };

        foreach (string name in expectedChars)
        {
            string path = $"{JamAnimationPackBuilder.CharPrefabsFolder}/{name}.prefab";
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(pf, $"Karakter prefab eksik: {path}");

            var anim = pf.GetComponent<Animator>();
            Assert.IsNotNull(anim, $"Animator eksik: {name}");
            Assert.IsNotNull(anim.runtimeAnimatorController, $"AnimatorController atanmamış: {name}");
            Assert.IsNotNull(pf.GetComponent<Collider>(), $"Collider eksik: {name}");
            Assert.IsNotNull(pf.GetComponent<Surface>(), $"Surface eksik: {name}");

            var names = pf.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToHashSet();
            foreach (string bone in requiredBones)
                Assert.IsTrue(names.Contains(bone), $"{name} içinde '{bone}' kemiği eksik!");

            MeshFilter[] filters = pf.GetComponentsInChildren<MeshFilter>(true);
            Assert.GreaterOrEqual(filters.Length, 12, $"{name} en az 12 eklemli görsel parça içermeli.");
            foreach (MeshFilter mf in filters)
            {
                Assert.IsNotNull(mf.sharedMesh);
                Assert.Greater(mf.sharedMesh.colors.Length, 0, $"Maket-Çizgi Vertex Color AO pişirilmemiş: {name}/{mf.name}");
            }
        }
    }

    [Test]
    public void AllAnimatedHeroPropsPack9Pack10AndPack11PassIntegrityAndLdCompliance()
    {
        string[] animGuids = AssetDatabase.FindAssets("t:Prefab", new[] { JamAnimationPackBuilder.AnimPropPrefabsFolder });
        Assert.GreaterOrEqual(animGuids.Length, 13, "En az 13 hareketli hero prop prefab'ı olmalı.");
        foreach (string guid in animGuids)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(pf);
            var anim = pf.GetComponent<Animator>();
            Assert.IsNotNull(anim, $"Animator eksik: {pf.name}");
            Assert.IsNotNull(anim.runtimeAnimatorController, $"AnimatorController eksik: {pf.name}");
            Assert.Greater(pf.GetComponentsInChildren<Collider>(true).Length, 0, $"Collider eksik: {pf.name}");
        }

        // Verify ALL 31 UI Sprites (22 icons + 8 crosshairs/hitmarkers + damage arc) & 15 Framed Wayfinding/Range Signs!
        string[] uiSpriteGuids = AssetDatabase.FindAssets("t:Sprite", new[] { JamAnimationPackBuilder.UiSpritesFolder });
        Assert.GreaterOrEqual(uiSpriteGuids.Length, 31, "UI klasöründe en az 31 Sprite (silah ikonları + nişangah/öldürme + bomba uyarı) olmalı.");

        string[] signGuids = AssetDatabase.FindAssets("t:Prefab", new[] { JamAnimationPackBuilder.SignPrefabsFolder });
        Assert.GreaterOrEqual(signGuids.Length, 15, "En az 15 çerçeveli tabela (12 yönlendirme + 3 poligon mesafe) olmalı.");
        foreach (string dist in new[] { "AP_SGN_Mesafe_10m", "AP_SGN_Mesafe_25m", "AP_SGN_Mesafe_50m" })
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAnimationPackBuilder.SignPrefabsFolder}/{dist}.prefab"), $"Mesafe tabelası eksik: {dist}");
        foreach (string guid in signGuids)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(pf);
            Assert.IsNotNull(pf.GetComponent<Collider>(), $"Tabela collider eksik: {pf.name}");
            Assert.GreaterOrEqual(pf.GetComponentsInChildren<MeshRenderer>(true).Length, 2, $"Tabela çerçeve+yüz eksik: {pf.name}");
        }

        // Verify Pack 9 (16), Pack 11 (12) & Pack 13 P0 Library Twins (11) integrity, Vertex Color AO & LD compliance!
        AssertStaticPackFolder(JamAnimationPackBuilder.LandmarkPrefabsFolder, 16);
        AssertStaticPackFolder(JamAnimationPackBuilder.Pack11PrefabsFolder, 12);
        AssertStaticPackFolder(JamAnimationPackBuilder.Pack13PrefabsFolder, 11);

        // Verify Claude's P0-P3 exact named requests!
        var btnCol = AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAnimationPackBuilder.Pack14PrefabsFolder}/AP_ETK_DugmeKolonu.prefab");
        Assert.IsNotNull(btnCol, "AP_ETK_DugmeKolonu eksik.");
        Assert.IsNotNull(btnCol.transform.Find("Dugme"), "AP_ETK_DugmeKolonu içinde ayrı Dugme parçası eksik.");
        Assert.IsNotNull(btnCol.GetComponent<Animator>()?.runtimeAnimatorController, "AP_ETK_DugmeKolonu AnimatorController eksik.");

        var dummy = AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAnimationPackBuilder.Pack14PrefabsFolder}/AP_PRP_HedefManken.prefab");
        Assert.IsNotNull(dummy, "AP_PRP_HedefManken eksik.");
        Transform hinge = dummy.transform.Find("Mentese");
        Assert.IsNotNull(hinge, "AP_PRP_HedefManken içinde Mentese kemiği eksik.");
        Assert.IsNotNull(hinge.Find("Govde"), "HedefManken Govde parçası eksik.");
        Assert.IsNotNull(hinge.Find("Kafa"), "HedefManken Kafa parçası eksik.");

        foreach (string p2 in new[] { "AP_EQP_ZirhGogus", "AP_EQP_ZirhKask", "AP_EQP_BombaKemeri", "AP_FPS_Kollar" })
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAnimationPackBuilder.CharPrefabsFolder}/{p2}.prefab"), $"P2/FPS ekipman eksik: {p2}");

        foreach (string wpn in new[] { "AP_WPN_Magnum", "AP_WPN_Sniper", "AP_WPN_Bicak" })
        {
            var wpf = AssetDatabase.LoadAssetAtPath<GameObject>($"{JamAssetPackBuilder.PrefabsFolder}/04_DisMekan_Silah/{wpn}.prefab");
            Assert.IsNotNull(wpf, $"Silah prefab eksik: {wpn}");
            var mf = wpf.GetComponentInChildren<MeshFilter>();
            Assert.IsNotNull(mf?.sharedMesh);
            Assert.Greater(mf.sharedMesh.colors.Length, 0, $"Maket-Çizgi Vertex AO eksik: {wpn}");
        }

        var artMap = AssetDatabase.LoadAssetAtPath<JamGreyboxArtMap>(JamAssetPackBuilder.ArtMapPath);
        Assert.IsNotNull(artMap);
        Assert.GreaterOrEqual(artMap.prefabRules.Length, 66, "MAP_KutuphaneToAssetPack tüm P0 ikizleriyle birlikte en az 66 eşleme içermeli.");
    }

    private static void AssertStaticPackFolder(string folder, int minCount)
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folder });
        Assert.GreaterOrEqual(guids.Length, minCount, $"{folder} içinde en az {minCount} prefab olmalı.");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(pf);
            Assert.Greater(pf.GetComponentsInChildren<Collider>(true).Length, 0, $"Collider eksik: {path}");
            var mf = pf.GetComponent<MeshFilter>();
            Assert.IsNotNull(mf);
            Assert.Greater(mf.sharedMesh.colors.Length, 0, $"Vertex Color AO eksik: {path}");

            var ld = pf.GetComponent<LDRole>();
            if (ld != null)
            {
                Bounds b = mf.sharedMesh.bounds;
                if (ld.role == LDRoleType.AlcakSiper)
                {
                    Assert.GreaterOrEqual(b.max.y, 0.895f, $"AlcakSiper çok alçak ({b.max.y:F2}): {path}");
                    Assert.LessOrEqual(b.max.y, 1.205f, $"AlcakSiper çok yüksek ({b.max.y:F2}): {path}");
                }
                else if (ld.role == LDRoleType.YuksekSiper)
                {
                    Assert.GreaterOrEqual(b.max.y, 1.895f, $"YuksekSiper çok alçak ({b.max.y:F2}): {path}");
                }
                else if (ld.role == LDRoleType.Merdiven)
                {
                    float slope = Mathf.Atan2(b.size.y, Mathf.Max(b.size.x, b.size.z)) * Mathf.Rad2Deg;
                    Assert.LessOrEqual(slope, 35.1f, $"Rampa/Merdiven eğimi > 35° ({slope:F1}°): {path}");
                }
            }
        }
    }

    [Test]
    public void StylePresetsAndAnimationStudioWindowWorkWithoutExceptions()
    {
        JamAnimationPackBuilder.ApplyStylePreset(JamAnimationPackBuilder.StylePreset.KeskinCizgiRoman);
        JamAnimationPackBuilder.ApplyStylePreset(JamAnimationPackBuilder.StylePreset.KaranlikEndustriyel);
        JamAnimationPackBuilder.ApplyStylePreset(JamAnimationPackBuilder.StylePreset.PastelMinyatur);
        JamAnimationPackBuilder.ApplyStylePreset(JamAnimationPackBuilder.StylePreset.MaketCizgiKlasik);

        var mat = AssetDatabase.LoadAssetAtPath<Material>($"{JamAssetPackBuilder.MaterialsFolder}/M_AP_Karakter.mat");
        Assert.IsNotNull(mat);
        Assert.Greater(mat.GetFloat("_VertexColorStrength"), 0.35f, "Maket-Çizgi VertexColorStrength etkin olmalı.");
        Assert.Less(mat.GetFloat("_ShadeSoftness"), 0.05f, "Maket-Çizgi keskin gölge geçişi etkin olmalı.");

        var win = EditorWindow.GetWindow<JamAnimationStudioWindow>();
        Assert.IsNotNull(win);
        win.Close();

        string sceneFull = Path.Combine(JamStudioStyle.ProjectRoot, JamAnimationPackBuilder.AnimShowcaseScenePath);
        Assert.IsTrue(File.Exists(sceneFull), "AssetPack_Animasyon_Vitrini.unity sahnesi bulunamadı.");
    }

    private static int AssertClipFolder(string folder, int minCount)
    {
        string[] guids = AssetDatabase.FindAssets("t:AnimationClip", new[] { folder });
        Assert.GreaterOrEqual(guids.Length, minCount, $"{folder} içinde en az {minCount} klip olmalı.");
        foreach (string g in guids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
            Assert.IsNotNull(clip, p);
            Assert.Greater(clip.length, 0.05f, $"Klip süresi sıfır: {p}");
            Assert.Greater(AnimationUtility.GetCurveBindings(clip).Length, 0, $"Klip eğrisi boş: {p}");
        }
        return guids.Length;
    }
}
