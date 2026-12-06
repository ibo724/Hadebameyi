using NUnit.Framework;
using UnityEngine;

public sealed class MusicAndSurfaceTests
{
    [Test]
    public void SurfaceMatch_UsesWholeWordsForShortKeywords()
    {
        Assert.IsTrue(SurfaceAudio.Match("M_LVL_Metal", out SurfaceType a));
        Assert.AreEqual(SurfaceType.Metal, a);
        Assert.IsTrue(SurfaceAudio.Match("GrassTexture", out SurfaceType b));
        Assert.AreEqual(SurfaceType.Grass, b);
        Assert.IsTrue(SurfaceAudio.Match("M_Su", out SurfaceType c));
        Assert.AreEqual(SurfaceType.Water, c);
        Assert.IsFalse(SurfaceAudio.Match("Misc_Surface", out _));
        Assert.IsTrue(SurfaceAudio.Match("Ahşap_Parke", out SurfaceType d));
        Assert.AreEqual(SurfaceType.Wood, d);
    }

    [Test]
    public void SurfaceDetect_ComponentWinsOverMaterial()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = "M_Metal" };
        try
        {
            go.GetComponent<Renderer>().sharedMaterial = material;
            Collider c = go.GetComponent<Collider>();
            SurfaceAudio.ClearCache();
            Assert.AreEqual(SurfaceType.Metal, SurfaceAudio.Detect(c));
            go.AddComponent<Surface>().type = SurfaceType.Water;
            SurfaceAudio.ClearCache();
            Assert.AreEqual(SurfaceType.Water, SurfaceAudio.Detect(c));
            Assert.AreEqual(SurfaceType.Concrete, SurfaceAudio.Detect(null));
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(material);
            SurfaceAudio.ClearCache();
        }
    }

    [Test]
    public void SurfaceDetect_PhysicsMaterialName()
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var physics = new PhysicsMaterial("Tahta_Fizik");
        try
        {
            Collider c = go.GetComponent<Collider>();
            c.sharedMaterial = physics;
            SurfaceAudio.ClearCache();
            Assert.AreEqual(SurfaceType.Wood, SurfaceAudio.Detect(c));
        }
        finally
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(physics);
            SurfaceAudio.ClearCache();
        }
    }

    [Test]
    public void EnemyStates_MapToMusicLevels()
    {
        Assert.AreEqual(0, MusicDirector.LevelOf(EnemyState.Patrol));
        Assert.AreEqual(1, MusicDirector.LevelOf(EnemyState.Investigate));
        Assert.AreEqual(1, MusicDirector.LevelOf(EnemyState.Search));
        Assert.AreEqual(2, MusicDirector.LevelOf(EnemyState.Alert));
        Assert.AreEqual(2, MusicDirector.LevelOf(EnemyState.Combat));
        Assert.AreEqual(0, MusicDirector.LevelOf(EnemyState.Dead));
    }

    [Test]
    public void Layer_ActiveBetweenMinAndMax()
    {
        var calmOnly = new MusicSet.Layer { minLevel = 0, maxLevel = 1 };
        Assert.IsTrue(calmOnly.ActiveAt(0));
        Assert.IsTrue(calmOnly.ActiveAt(1));
        Assert.IsFalse(calmOnly.ActiveAt(2));
        var combat = new MusicSet.Layer { minLevel = 2 };
        Assert.IsFalse(combat.ActiveAt(1));
        Assert.IsTrue(combat.ActiveAt(2));
    }

    [Test]
    public void MusicStems_SameTempoSameLength_MutateKeepsTiming()
    {
        int pad = SfxSynth.Render(SfxPresets.Stem("A", 0, 100f, 110f, 1)).Length;
        Assert.AreEqual(pad, SfxSynth.Render(SfxPresets.Stem("B", 1, 100f, 110f, 2)).Length);
        Assert.AreEqual(pad, SfxSynth.Render(SfxPresets.Stem("C", 2, 100f, 110f, 3)).Length);

        SfxPatch drums = SfxPresets.Stem("D", 2, 100f, 110f, 4);
        SfxPatch changed = SfxPresets.Mutate(drums, 5, 0.15f);
        float ratio = changed.layers[0].pitch / drums.layers[0].pitch;
        for (int i = 0; i < drums.layers.Count; i++)
        {
            Assert.AreEqual(drums.layers[i].delay, changed.layers[i].delay, 1e-6f);
            Assert.AreEqual(drums.layers[i].gap, changed.layers[i].gap, 1e-6f);
            if (drums.layers[i].pitch > 0f) Assert.AreEqual(ratio, changed.layers[i].pitch / drums.layers[i].pitch, 1e-4f);
        }
        Assert.AreEqual("MUS_Catisma", SfxPresets.FileName(new SfxPatch { name = "Çatışma", category = SfxCategory.Music }));
    }
}
