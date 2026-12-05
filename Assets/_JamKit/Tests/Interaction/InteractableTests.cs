using NUnit.Framework;
using UnityEngine;

public sealed class InteractableTests
{
    private GameObject go;
    private Interactable target;

    [SetUp]
    public void Make()
    {
        go = new GameObject("I");
        target = go.AddComponent<Interactable>();
        target.cooldown = 0f;
    }

    [TearDown]
    public void Clean() => Object.DestroyImmediate(go);

    [Test]
    public void Locked_ShowsLockedPrompt_AndRefuses()
    {
        int used = 0;
        target.onInteract.AddListener(() => used++);
        target.locked = true;
        Assert.AreEqual(target.lockedPrompt, target.GetPrompt(null));
        Assert.IsFalse(target.CanInteract(null));
        target.Interact(null);
        Assert.AreEqual(0, used);
        target.Unlock();
        target.Interact(null);
        Assert.AreEqual(1, used);
    }

    [Test]
    public void SingleUse_HidesPromptAfterUse()
    {
        target.singleUse = true;
        target.Interact(null);
        Assert.AreEqual("", target.GetPrompt(null));
        Assert.IsFalse(target.CanInteract(null));
        target.ResetUse();
        Assert.IsTrue(target.CanInteract(null));
    }
}
