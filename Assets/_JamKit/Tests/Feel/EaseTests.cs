using NUnit.Framework;

public sealed class EaseTests
{
    [Test]
    public void Curves_HitEndpoints()
    {
        foreach (System.Func<float, float> f in new System.Func<float, float>[] { Ease.Linear, Ease.OutCubic, Ease.InOutSine, Ease.OutBack, Ease.OutElastic })
        {
            Assert.AreEqual(0f, f(0f), 1e-4f);
            Assert.AreEqual(1f, f(1f), 1e-4f);
        }
    }

    [Test]
    public void OutBack_Overshoots()
    {
        Assert.Greater(Ease.OutBack(0.7f), 1f);
    }

    [Test]
    public void Inputs_AreClamped()
    {
        Assert.AreEqual(1f, Ease.OutCubic(3f), 1e-6f);
        Assert.AreEqual(0f, Ease.OutCubic(-1f), 1e-6f);
    }
}
