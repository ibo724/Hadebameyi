using NUnit.Framework;
using UnityEngine;

public sealed class WorldLogicTests
{
    [Test]
    public void Gate_Modes()
    {
        Assert.IsTrue(LogicGate.Evaluate(LogicMode.And, new[] { true, true }));
        Assert.IsFalse(LogicGate.Evaluate(LogicMode.And, new[] { true, false }));
        Assert.IsTrue(LogicGate.Evaluate(LogicMode.Or, new[] { false, true }));
        Assert.IsFalse(LogicGate.Evaluate(LogicMode.Or, new[] { false, false }));
        Assert.IsTrue(LogicGate.Evaluate(LogicMode.Xor, new[] { false, true, false }));
        Assert.IsFalse(LogicGate.Evaluate(LogicMode.Xor, new[] { true, true, false }));
    }

    [Test]
    public void Gate_FiresOnChangeOnly()
    {
        var go = new GameObject("G");
        var gate = go.AddComponent<LogicGate>();
        gate.inputCount = 2;
        int trues = 0, falses = 0;
        gate.onTrue.AddListener(() => trues++);
        gate.onFalse.AddListener(() => falses++);
        gate.InputOn(0);
        gate.InputOn(1);
        gate.InputOn(1);
        gate.InputOff(0);
        Assert.AreEqual(1, trues);
        Assert.AreEqual(1, falses);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void Counter_ReachesOnce()
    {
        var go = new GameObject("C");
        var counter = go.AddComponent<Counter>();
        counter.target = 3;
        int reached = 0;
        counter.onReached.AddListener(() => reached++);
        for (int i = 0; i < 5; i++) counter.Add();
        Assert.AreEqual(1, reached);
        Assert.AreEqual(3, counter.Value);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void CodeLock_MatchesTrimmedCode()
    {
        Assert.IsTrue(CodeLock.Matches("472", " 472 "));
        Assert.IsFalse(CodeLock.Matches("471", "472"));
        Assert.IsFalse(CodeLock.Matches("", ""));
    }

    [Test]
    public void Objective_AllDown()
    {
        Assert.IsFalse(ObjectiveSequence.AllDown(new Health[0]));
        var go = new GameObject("E");
        var h = go.AddComponent<Health>();
        Assert.IsFalse(ObjectiveSequence.AllDown(new[] { h }));
        h.Kill();
        Assert.IsTrue(ObjectiveSequence.AllDown(new[] { h }));
        Object.DestroyImmediate(go);
    }

    [Test]
    public void Inventory_AddRemove()
    {
        var go = new GameObject("P");
        var inv = go.AddComponent<PlayerInventory>();
        var item = ScriptableObject.CreateInstance<ItemDefinition>();
        inv.Add(item, 2);
        Assert.IsTrue(inv.Has(item, 2));
        Assert.IsTrue(inv.Remove(item));
        Assert.IsFalse(inv.Remove(item, 5));
        Assert.AreEqual(1, inv.Count(item));
        Object.DestroyImmediate(item);
        Object.DestroyImmediate(go);
    }
}
