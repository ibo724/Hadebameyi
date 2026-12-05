using NUnit.Framework;
using UnityEngine;

public sealed class GameInputTests
{
    [TearDown]
    public void Clear()
    {
        GameInput.PopLock("a");
        GameInput.PopLock("b");
    }

    [Test]
    public void Mouse_UsesSensitivityPerPixel()
    {
        Vector2 look = GameInput.ComputeLook(new Vector2(10f, -4f), false, 0.5f, 0.1f, 180f, false);
        Assert.AreEqual(1f, look.x, 1e-5f);
        Assert.AreEqual(-0.4f, look.y, 1e-5f);
    }

    [Test]
    public void Gamepad_ScalesByTime()
    {
        Vector2 look = GameInput.ComputeLook(new Vector2(1f, 0.5f), true, 0.02f, 0.1f, 180f, false);
        Assert.AreEqual(3.6f, look.x, 1e-4f);
        Assert.AreEqual(1.8f, look.y, 1e-4f);
    }

    [Test]
    public void InvertY_FlipsPitchOnly()
    {
        Vector2 look = GameInput.ComputeLook(new Vector2(2f, 3f), false, 0f, 1f, 0f, true);
        Assert.AreEqual(new Vector2(2f, -3f), look);
    }

    [Test]
    public void NaN_ReadsAsZero()
    {
        Assert.AreEqual(Vector2.zero, GameInput.ComputeLook(new Vector2(float.NaN, 1f), false, 0f, 1f, 0f, false));
    }

    [Test]
    public void Locks_StackByOwner()
    {
        Assert.IsTrue(GameInput.GameplayEnabled);
        GameInput.PushLock("a");
        GameInput.PushLock("b");
        GameInput.PushLock("a");
        GameInput.PopLock("a");
        Assert.IsFalse(GameInput.GameplayEnabled);
        GameInput.PopLock("b");
        Assert.IsTrue(GameInput.GameplayEnabled);
    }
}
