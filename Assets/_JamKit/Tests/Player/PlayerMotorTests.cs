using NUnit.Framework;
using UnityEngine;

public sealed class PlayerMotorTests
{
    [Test]
    public void Accelerate_IsCappedPerFrame()
    {
        Vector3 v = PlayerMotor.Accelerate(Vector3.zero, new Vector3(6f, 0f, 0f), 45f, 0.02f);
        Assert.AreEqual(0.9f, v.x, 1e-4f);
    }

    [Test]
    public void Accelerate_IgnoresVertical()
    {
        Vector3 v = PlayerMotor.Accelerate(new Vector3(0f, 5f, 0f), new Vector3(0f, 9f, 1f), 1000f, 1f);
        Assert.AreEqual(Vector3.forward, v);
    }

    [Test]
    public void Jump_CoyoteTimeAllowsLateJump()
    {
        Assert.IsTrue(PlayerMotor.CanJump(10.1f, 10f, 10.1f, 0.12f, 0.12f, -2f));
        Assert.IsFalse(PlayerMotor.CanJump(10.2f, 10f, 10.2f, 0.12f, 0.12f, -2f));
    }

    [Test]
    public void Jump_BufferedPressFiresOnLanding()
    {
        Assert.IsTrue(PlayerMotor.CanJump(5f, 5f, 4.9f, 0.12f, 0.12f, -2f));
        Assert.IsFalse(PlayerMotor.CanJump(5f, 5f, 4.8f, 0.12f, 0.12f, -2f));
    }

    [Test]
    public void Jump_NotWhileRising()
    {
        Assert.IsFalse(PlayerMotor.CanJump(5f, 5f, 5f, 0.12f, 0.12f, 3f));
    }
}
