using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase rooms for interaction modules.</summary>
public static class VitrinRooms_Interaction
{
    [VitrinRoom(10, "ETKİLEŞİM\nF ile kullan · basılı tut · kilitli nesne")]
    public static void Room_Etkilesim(VitrinContext ctx)
    {
        // 1) Tap: a button that switches a lamp on.
        ctx.Box("Kaide_Lamba", new Vector3(-4f, 0.5f, 3f), new Vector3(0.8f, 1f, 0.8f), "M_LVL_Metal");
        GameObject button = ctx.Box("Dugme_Lamba", new Vector3(-4f, 1.1f, 3f), new Vector3(0.3f, 0.2f, 0.3f), "M_LVL_Tehlike");
        var lamp = new GameObject("Lamba");
        lamp.transform.SetParent(ctx.Root, false);
        lamp.transform.localPosition = new Vector3(-4f, 3f, 3f);
        var light = lamp.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 7f;
        light.intensity = 3f;
        light.color = new Color(1f, 0.8f, 0.5f);
        lamp.SetActive(false);
        Interactable tap = button.AddComponent<Interactable>();
        tap.prompt = "Lambayı yak";
        tap.singleUse = true;
        UnityEventTools.AddBoolPersistentListener(tap.onInteract, lamp.SetActive, true);
        ctx.Label("Bas: E", new Vector3(-4f, 2.2f, 2.6f));

        // 2) Hold: a crate that opens after holding E for 1.5 s.
        // The Interactable sits on the parent so both the body and the lid colliders count.
        var crate = new GameObject("Sandik");
        crate.transform.SetParent(ctx.Root, false);
        crate.transform.localPosition = new Vector3(0f, 0f, 3f);
        ctx.Box("Govde", new Vector3(0f, 0.45f, 0f), new Vector3(1.2f, 0.9f, 0.8f), "M_LVL_Esya", crate.transform);
        GameObject lid = ctx.Box("Kapak", new Vector3(0f, 0.95f, 0f), new Vector3(1.25f, 0.1f, 0.85f), "M_LVL_Pervaz", crate.transform);
        Interactable hold = crate.AddComponent<Interactable>();
        hold.prompt = "Sandığı aç";
        hold.holdSeconds = 1.5f;
        hold.singleUse = true;
        UnityEventTools.AddBoolPersistentListener(hold.onInteract, lid.SetActive, false);
        ctx.Label("Basılı tut: E (1,5 sn)", new Vector3(0f, 2.2f, 2.6f));

        // 3) Locked: a panel that opens only after the switch next to it is used.
        GameObject panel = ctx.Box("Kilitli_Panel", new Vector3(4f, 1.25f, 4f), new Vector3(1.5f, 2.5f, 0.2f), "M_LVL_SiperYuksek");
        Interactable lockedPanel = panel.AddComponent<Interactable>();
        lockedPanel.prompt = "Paneli kaldır";
        lockedPanel.locked = true;
        lockedPanel.lockedPrompt = "Kilitli: yandaki şalteri kullan";
        lockedPanel.singleUse = true;
        UnityEventTools.AddBoolPersistentListener(lockedPanel.onInteract, panel.SetActive, false);
        GameObject lever = ctx.Box("Salter", new Vector3(5.5f, 1.2f, 3f), new Vector3(0.2f, 0.5f, 0.2f), "M_LVL_Tirmanma");
        Interactable unlock = lever.AddComponent<Interactable>();
        unlock.prompt = "Şalteri indir";
        unlock.singleUse = true;
        UnityEventTools.AddPersistentListener(unlock.onInteract, lockedPanel.Unlock);
        ctx.Label("Kilit ve şalter", new Vector3(4.5f, 3f, 3.6f));
    }
}
