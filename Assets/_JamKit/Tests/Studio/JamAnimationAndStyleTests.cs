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
    public void AllFiftyTwoStylizedAnimationClipsExistWithValidCurvesAndDurations()
    {
        int charClips = AssertClipFolder(JamAnimationPackBuilder.CharAnimFolder, 16);
        int wpnClips = AssertClipFolder(JamAnimationPackBuilder.WeaponAnimFolder, 12);
        int worldClips = AssertClipFolder(JamAnimationPackBuilder.WorldAnimFolder, 16);
        int uiClips = AssertClipFolder(JamAnimationPackBuilder.UiAnimFolder, 8);
        Assert.GreaterOrEqual(charClips + wpnClips + worldClips + uiClips, 52, "Toplam en az 52 stilize animasyon klibi olmalı.");

        var charCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.CharControllerPath);
        Assert.IsNotNull(charCtrl, "AC_AP_Karakter.controller eksik.");
        Assert.GreaterOrEqual(charCtrl.layers[0].stateMachine.states.Length, 15, "Karakter AnimatorController tüm durumları içermeli.");

        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.WeaponControllerPath), "AC_AP_Silah.controller eksik.");
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimatorController>(JamAnimationPackBuilder.UiControllerPath), "AC_AP_UI.controller eksik.");
    }

    [Test]
    public void AllFourRiggedCharactersHaveCompleteSkeletonBakedVertexColorsAndAnimator()
    {
        string[] expectedChars = { "CHR_AP_TaktikAsker", "CHR_AP_AgirZirhli", "CHR_AP_KorkuGolge", "CHR_AP_GuvenlikBotu" };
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
    public void AllAnimatedHeroPropsAndPack9PrefabsPassIntegrityAndLdCompliance()
    {
        string[] animGuids = AssetDatabase.FindAssets("t:Prefab", new[] { JamAnimationPackBuilder.AnimPropPrefabsFolder });
        Assert.GreaterOrEqual(animGuids.Length, 8, "En az 8 hareketli hero prop prefab'ı olmalı.");
        foreach (string guid in animGuids)
        {
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsNotNull(pf);
            var anim = pf.GetComponent<Animator>();
            Assert.IsNotNull(anim, $"Animator eksik: {pf.name}");
            Assert.IsNotNull(anim.runtimeAnimatorController, $"AnimatorController eksik: {pf.name}");
            Assert.Greater(pf.GetComponentsInChildren<Collider>(true).Length, 0, $"Collider eksik: {pf.name}");
        }

        string[] p9Guids = AssetDatabase.FindAssets("t:Prefab", new[] { JamAnimationPackBuilder.LandmarkPrefabsFolder });
        Assert.GreaterOrEqual(p9Guids.Length, 16, "En az 16 Pack 9 yer işareti/detay prefab'ı olmalı.");
        foreach (string guid in p9Guids)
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
