using NUnit.Framework;
using UnityEngine;

public sealed class LightTests
{
    [Test]
    public void FlickerPattern_LettersMapToBrightness()
    {
        // Ten letters a second: t = 0 reads the first letter, t = 0.1 the second.
        Assert.AreEqual(0f, LightFlicker.Level(FlickerStyle.Pattern, 0f, 0f, 0f, "am"), 1e-5f);
        Assert.AreEqual(1f, LightFlicker.Level(FlickerStyle.Pattern, 0.1f, 0f, 0f, "am"), 1e-5f);
        Assert.AreEqual(25f / 12f, LightFlicker.Level(FlickerStyle.Pattern, 0f, 0f, 0f, "z"), 1e-5f);
        // Wraps around and treats unknown characters and an empty pattern as full brightness.
        Assert.AreEqual(0f, LightFlicker.Level(FlickerStyle.Pattern, 0.2f, 0f, 0f, "am"), 1e-5f);
        Assert.AreEqual(1f, LightFlicker.Level(FlickerStyle.Pattern, 0f, 0f, 0f, "-"), 1e-5f);
        Assert.AreEqual(1f, LightFlicker.Level(FlickerStyle.Pattern, 0f, 0f, 0f, ""), 1e-5f);
    }

    [Test]
    public void FlickerStyles_StayWithinRange()
    {
        foreach (FlickerStyle style in System.Enum.GetValues(typeof(FlickerStyle)))
            for (float t = 0f; t < 20f; t += 0.37f)
            {
                float level = LightFlicker.Level(style, t, 3f, 0.1f, "mmamz");
                Assert.GreaterOrEqual(level, 0f, style.ToString());
                Assert.LessOrEqual(level, 2.1f, style.ToString());
            }
        Assert.AreEqual(1f, LightFlicker.Level(FlickerStyle.Blink, 0.2f, 0f, 0.1f, ""), 1e-5f);
        Assert.AreEqual(0.1f, LightFlicker.Level(FlickerStyle.Blink, 0.7f, 0f, 0.1f, ""), 1e-5f);
    }

    [Test]
    public void Flashlight_BatteryChargeAndOwnership()
    {
        var player = new GameObject("Player");
        player.AddComponent<CharacterController>();
        var torch = player.AddComponent<Flashlight>();
        try
        {
            torch.owned = false;
            torch.SetOn(true);
            Assert.IsFalse(torch.On, "no flashlight, no light");
            torch.Give();
            torch.SetOn(true);
            Assert.IsTrue(torch.On);
            Assert.IsFalse(torch.AddCharge(0.5f), "a full battery refuses more");

            typeof(Flashlight).GetProperty("Charge").SetValue(torch, 0f);
            torch.SetOn(false);
            torch.SetOn(true);
            Assert.IsFalse(torch.On, "a flat battery does not light");
            Assert.IsTrue(torch.AddCharge(0.3f));
            Assert.AreEqual(0.3f, torch.Charge, 1e-5f);
            Assert.IsTrue(torch.AddCharge(5f));
            Assert.AreEqual(1f, torch.Charge, 1e-5f);

            torch.usesBattery = false;
            Assert.IsFalse(torch.AddCharge(0.1f), "no battery to fill");
        }
        finally
        {
            Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void PickupKind_SavedNumbersNeverChange()
    {
        // Scenes store the number: renumbering silently turns old pickups into other kinds.
        Assert.AreEqual(0, (int)PickupKind.Item);
        Assert.AreEqual(1, (int)PickupKind.Health);
        Assert.AreEqual(2, (int)PickupKind.Weapon);
        Assert.AreEqual(3, (int)PickupKind.Ammo);
        Assert.AreEqual(4, (int)PickupKind.EventOnly);
        Assert.AreEqual(5, (int)PickupKind.Grenade);
        Assert.AreEqual(6, (int)PickupKind.Flashlight);
        Assert.AreEqual(7, (int)PickupKind.Battery);
    }

    [Test]
    public void LightGroup_TurnOffAndOnSwitchLightsAndGlow()
    {
        var root = new GameObject("Group");
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(root.transform);
        var glow = new GameObject("Glow");
        var group = root.AddComponent<LightGroup>();
        group.lights = new[] { lamp };
        group.litOnly = new[] { glow };
        int offs = 0, ons = 0;
        group.onTurnedOff.AddListener(() => offs++);
        group.onTurnedOn.AddListener(() => ons++);
        try
        {
            group.TurnOff();
            Assert.IsFalse(group.IsOn);
            Assert.IsFalse(lamp.enabled);
            Assert.IsFalse(glow.activeSelf);
            group.Toggle();
            Assert.IsTrue(group.IsOn);
            Assert.IsTrue(lamp.enabled);
            Assert.IsTrue(glow.activeSelf);
            Assert.AreEqual(1, offs);
            Assert.AreEqual(1, ons);
        }
        finally
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(glow);
        }
    }
}
