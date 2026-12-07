using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class JamStudioWave3Tests
{
    [Test]
    public void FeelRecipes_AllSixPresets_ConfigureFeedbackCleanly()
    {
        var go = new GameObject("TestFeedback");
        var fb = go.AddComponent<Feedback>();
        try
        {
            foreach (JamFeelRecipes.PresetKind kind in (JamFeelRecipes.PresetKind[])Enum.GetValues(typeof(JamFeelRecipes.PresetKind)))
            {
                JamFeelRecipes.ApplyPreset(fb, kind);
                Assert.IsFalse(string.IsNullOrWhiteSpace(JamFeelRecipes.DescriptionOf(kind)));
                bool hasAnyEffect = fb.shake > 0f || fb.hitStop > 0f || fb.flashColor.a > 0f || fb.punchScale > 0f || fb.vfx != VfxKind.None;
                Assert.IsTrue(hasAnyEffect, kind + " produced an empty Feedback preset");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    [Test]
    public void FeelRecipes_AllEaseCurves_SampleValidEndpoints()
    {
        Assert.AreEqual(5, JamFeelRecipes.Curves.Length);
        foreach (JamFeelRecipes.EaseCurveInfo info in JamFeelRecipes.Curves)
        {
            float[] samples = JamFeelRecipes.SampleCurve(info.Evaluate, 16);
            Assert.AreEqual(16, samples.Length);
            Assert.AreEqual(0f, samples[0], 0.01f, info.Name + " start");
            Assert.AreEqual(1f, samples[samples.Length - 1], 0.01f, info.Name + " end");
        }
    }

    [Test]
    public void PerformanceAnalyzer_StaticCandidateFilter_ExcludesMovingObjects()
    {
        var staticWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var movingDoor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        movingDoor.AddComponent<Door>();
        var carryBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
        carryBox.AddComponent<Rigidbody>();
        carryBox.AddComponent<Carryable>();
        var pickupObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pickupObj.AddComponent<Pickup>();

        try
        {
            Assert.IsTrue(JamPerformanceAnalyzer.IsSafeStaticCandidate(staticWall));
            Assert.IsFalse(JamPerformanceAnalyzer.IsSafeStaticCandidate(movingDoor));
            Assert.IsFalse(JamPerformanceAnalyzer.IsSafeStaticCandidate(carryBox));
            Assert.IsFalse(JamPerformanceAnalyzer.IsSafeStaticCandidate(pickupObj));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(staticWall);
            UnityEngine.Object.DestroyImmediate(movingDoor);
            UnityEngine.Object.DestroyImmediate(carryBox);
            UnityEngine.Object.DestroyImmediate(pickupObj);
        }
    }

    [Test]
    public void PerformanceAnalyzer_CategorizesExtensionsAndFormatsBytes()
    {
        Assert.AreEqual("Ses", JamPerformanceAnalyzer.CategorizeExtension(".wav"));
        Assert.AreEqual("Doku", JamPerformanceAnalyzer.CategorizeExtension(".PNG"));
        Assert.AreEqual("Model", JamPerformanceAnalyzer.CategorizeExtension(".fbx"));
        Assert.AreEqual("Sahne/Prefab", JamPerformanceAnalyzer.CategorizeExtension(".prefab"));
        Assert.AreEqual("Diğer", JamPerformanceAnalyzer.CategorizeExtension(".cs"));

        StringAssert.EndsWith("B", JamPerformanceAnalyzer.FormatBytes(512));
        StringAssert.EndsWith("KB", JamPerformanceAnalyzer.FormatBytes(4096));
        StringAssert.EndsWith("MB", JamPerformanceAnalyzer.FormatBytes(2L * 1024L * 1024L));
    }

    [Test]
    public void PerformanceAnalyzer_AnalyzesActiveSceneAndDiskBudget()
    {
        JamPerformanceAnalyzer.SceneStats stats = JamPerformanceAnalyzer.AnalyzeActiveScene();
        Assert.IsNotNull(stats);
        Assert.GreaterOrEqual(stats.TotalTriangles, 0);

        JamPerformanceAnalyzer.BudgetReport budget = JamPerformanceAnalyzer.AnalyzeDiskBudget("Assets/_JamKit");
        Assert.IsNotNull(budget);
        Assert.Greater(budget.FileCount, 0);
        Assert.Greater(budget.TotalBytes, 0L);
    }

    [Test]
    public void StudioWindows_AllThirteenWindows_InstantiateAndCloseWithoutExceptions()
    {
        Type[] windowTypes =
        {
            typeof(JamHubWindow),
            typeof(JamAudioStudioWindow),
            typeof(JamArtStudioWindow),
            typeof(JamUiStudioWindow),
            typeof(JamDesignStudioWindow),
            typeof(JamAssetPaletteWindow),
            typeof(JamAcademyWindow),
            typeof(JamNarrativeStudioWindow),
            typeof(JamPropWorkshopWindow),
            typeof(JamLightingStudioWindow),
            typeof(JamFeelVfxStudioWindow),
            typeof(JamPerformanceDoctorWindow),
            typeof(JamPlaytestBenchWindow),
        };

        foreach (Type t in windowTypes)
        {
            EditorWindow w = (EditorWindow)ScriptableObject.CreateInstance(t);
            try
            {
                Assert.IsNotNull(w, t.Name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(w);
            }
        }
    }
}
