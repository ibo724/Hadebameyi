using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class JamStudioWave2Tests
{
    [Test]
    public void PropRecipes_AllTwelveKinds_BuildWithVisualsColliderAndSurface()
    {
        foreach (JamPropRecipes.Kind kind in (JamPropRecipes.Kind[])Enum.GetValues(typeof(JamPropRecipes.Kind)))
        {
            GameObject prop = JamPropRecipes.Build(JamPropRecipes.Spec.DefaultFor(kind));
            try
            {
                Assert.IsNotNull(prop, kind.ToString());
                StringAssert.StartsWith("Prop_", prop.name);
                Assert.Greater(prop.GetComponentsInChildren<Renderer>().Length, 0, kind + " has no renderer");
                Assert.IsNotNull(prop.GetComponentInChildren<Collider>(), kind + " has no collider");
                Assert.IsNotNull(prop.GetComponent<Surface>(), kind + " has no Surface tag");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(prop);
            }
        }
    }

    [Test]
    public void Academy_AllTracksStepsQuizzesAndGlossary_AreValidAndRunnable()
    {
        JamAcademyLessons.Track[] tracks = JamAcademyLessons.AllTracks;
        Assert.AreEqual(5, tracks.Length);
        Assert.GreaterOrEqual(JamAcademyLessons.Glossary.Length, 15);

        foreach (JamAcademyLessons.Track track in tracks)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(track.Id));
            Assert.IsFalse(string.IsNullOrWhiteSpace(track.RoleTitle));
            Assert.GreaterOrEqual(track.Steps.Length, 3);
            foreach (JamAcademyLessons.Step step in track.Steps)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(step.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(step.What));
                Assert.IsFalse(string.IsNullOrWhiteSpace(step.Why));
                if (step.AutoCheck != null)
                {
                    JamAcademyLessons.CheckResult result = step.AutoCheck();
                    Assert.IsNotNull(result);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(result.Note));
                }
            }
            foreach (JamAcademyLessons.QuizQuestion q in track.Quiz)
            {
                Assert.GreaterOrEqual(q.Options.Length, 2);
                Assert.GreaterOrEqual(q.Correct, 0);
                Assert.Less(q.Correct, q.Options.Length);
            }
        }
    }

    [Test]
    public void CopyScanner_BarkPresetsApplyCleanly_AndMarkdownEscapesPipes()
    {
        var enemy = ScriptableObject.CreateInstance<EnemyData>();
        try
        {
            Assert.GreaterOrEqual(JamCopyScanner.BarkPresets.Length, 4);
            JamCopyScanner.BarkPreset preset = JamCopyScanner.BarkPresets[2];
            JamCopyScanner.ApplyBarkPreset(enemy, preset);
            Assert.AreEqual(preset.Spotted, enemy.barkSpotted);
            Assert.AreEqual(preset.Flank, enemy.barkFlank);
            Assert.AreEqual(preset.Search, enemy.barkSearch);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(enemy);
        }

        string md = JamCopyScanner.BuildMarkdownExport("TestSahne", new[]
        {
            new JamCopyScanner.CopyEntry
            {
                SourceType = "Görev",
                ObjectName = "Akis",
                FieldLabel = "Adım 1",
                Getter = () => "Kapı | Anahtar",
            },
        });
        StringAssert.Contains("# Sahne Metin Listesi: TestSahne", md);
        StringAssert.Contains("Kapı / Anahtar", md);
    }

    [Test]
    public void SceneValidator_DetectsGameplayComponentsForEditorOnlyTrap()
    {
        var plain = new GameObject("Plain");
        var door = new GameObject("DoorObj");
        door.AddComponent<Door>();
        var trigger = new GameObject("TrigObj");
        trigger.AddComponent<TriggerVolume>();
        try
        {
            Assert.IsFalse(JamSceneValidator.HasGameplayComponent(plain));
            Assert.IsTrue(JamSceneValidator.HasGameplayComponent(door));
            Assert.IsTrue(JamSceneValidator.HasGameplayComponent(trigger));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(plain);
            UnityEngine.Object.DestroyImmediate(door);
            UnityEngine.Object.DestroyImmediate(trigger);
        }

        JamSceneValidator.Report report = JamSceneValidator.ValidateActiveScene(false, false);
        Assert.IsNotNull(report);
        Assert.IsFalse(string.IsNullOrWhiteSpace(report.ToMarkdown()));
    }

    [Test]
    public void StudioWindows_AllTenWindows_InstantiateAndCloseWithoutExceptions()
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
