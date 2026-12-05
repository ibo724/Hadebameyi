using NUnit.Framework;

public sealed class GameLoopTests
{
    [TestCase(RunState.Ready, RunState.Running, true)]
    [TestCase(RunState.Ready, RunState.Won, false)]
    [TestCase(RunState.Running, RunState.Paused, true)]
    [TestCase(RunState.Running, RunState.Won, true)]
    [TestCase(RunState.Running, RunState.Lost, true)]
    [TestCase(RunState.Paused, RunState.Running, true)]
    [TestCase(RunState.Paused, RunState.Won, false)]
    [TestCase(RunState.Won, RunState.Lost, false)]
    [TestCase(RunState.Lost, RunState.Running, false)]
    public void Transitions(RunState from, RunState to, bool allowed)
    {
        Assert.AreEqual(allowed, GameLoop.CanTransition(from, to));
    }

    [Test]
    public void GameTime_PauseWins()
    {
        Assert.AreEqual(0f, GameTime.Compute(true, new[] { 1f, 0.5f }));
    }

    [Test]
    public void GameTime_FactorsMultiply()
    {
        Assert.AreEqual(0.25f, GameTime.Compute(false, new[] { 0.5f, 0.5f }), 1e-6f);
        Assert.AreEqual(1f, GameTime.Compute(false, new float[0]));
    }
}
