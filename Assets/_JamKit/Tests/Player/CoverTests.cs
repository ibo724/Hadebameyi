using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class CoverTests
{
    private static readonly Vector2 Low = new Vector2(0.7f, 1.45f);

    [Test]
    public void Classify_ByHeight_MatchesLdMetrics()
    {
        // AssetPack: low cover 0.90-1.20 m, high cover from 1.90 m.
        Assert.AreEqual(CoverKind.Low, PlayerCover.Classify(1.05f, Low, 1.7f));
        Assert.AreEqual(CoverKind.Low, PlayerCover.Classify(0.9f, Low, 1.7f));
        Assert.AreEqual(CoverKind.High, PlayerCover.Classify(2.15f, Low, 1.7f));
        Assert.AreEqual(CoverKind.None, PlayerCover.Classify(0.4f, Low, 1.7f), "a kerb is not cover");
        Assert.AreEqual(CoverKind.None, PlayerCover.Classify(1.55f, Low, 1.7f), "chest-high: too tall to shoot over, too low to hide standing");
    }

    [Test]
    public void LdRole_WinsOverGeometry()
    {
        var player = new GameObject("Player");
        player.AddComponent<CharacterController>();
        var cover = player.AddComponent<PlayerCover>();
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            box.transform.position = new Vector3(0f, 0.25f, 2f);
            box.transform.localScale = new Vector3(2f, 0.5f, 0.5f); // 0.5 m tall: not cover by height
            box.AddComponent<LDRole>().role = LDRoleType.AlcakSiper;
            Physics.SyncTransforms();
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 0.25f, 0f), Vector3.forward, out RaycastHit hit, 5f));
            Assert.AreEqual(CoverKind.Low, cover.Classify(hit, 0f, out float top));
            Assert.AreEqual(0.5f, top, 0.05f);
        }
        finally
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(box);
        }
    }

    [Test]
    public void Keys_LeanOnQE_InteractF_GrenadeG_FlashlightT()
    {
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(JamKitInputSetup.ActionsPath);
        Assert.IsNotNull(actions);
        string Key(string action) => actions.FindAction("Player/" + action).bindings
            .First(b => b.path.StartsWith("<Keyboard>")).path;
        Assert.AreEqual("<Keyboard>/q", Key("LeanLeft"));
        Assert.AreEqual("<Keyboard>/e", Key("LeanRight"));
        Assert.AreEqual("<Keyboard>/f", Key("Interact"));
        Assert.AreEqual("<Keyboard>/g", Key("Use"));
        Assert.AreEqual("<Keyboard>/t", Key("Flashlight"));
    }
}
