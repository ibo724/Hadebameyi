using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class OrnekSahneTests
{
    [Test]
    public void EveryDiscipline_HasAPlayableExampleScene()
    {
        Assert.AreEqual(8, OrnekSahneler.All.Length, "game dev, level design, sound, art, UI, playtest, enemies, example level");
        foreach (OrnekSahneler.Definition d in OrnekSahneler.All)
        {
            string path = OrnekSahneler.PathOf(d);
            Assert.IsTrue(System.IO.File.Exists(path), d.File + ": Tools → Hadebameyi → Örnek Sahneler → Hepsini yeniden kur");
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                int spawns = 0, boards = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    spawns += root.GetComponentsInChildren<PlayerSpawn>(true).Length;
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name.StartsWith("Pano_")) boards++;
                }
                Assert.AreEqual(1, spawns, d.File + " has one player spawn");
                Assert.Greater(boards, 1, d.File + " explains itself on boards");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    [Test]
    public void HudMessage_ShowsWithoutAHud()
    {
        var go = new GameObject("Mesaj");
        try
        {
            var message = go.AddComponent<HudMessage>();
            message.lines = new[] { "Merhaba" };
            Assert.DoesNotThrow(() => message.Show(), "no HUD in edit mode must not break it");
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
