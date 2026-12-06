using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase room for the effect and decal library.</summary>
public static class VitrinRooms_Vfx
{
    [VitrinRoom(25, "EFEKTLER\nE ile dene: patlama · kıvılcım · sıvı · parıltı · toz · konfeti")]
    public static void Room_Efektler(VitrinContext ctx)
    {
        VfxKind[] kinds = { VfxKind.Explosion, VfxKind.Sparks, VfxKind.Splash, VfxKind.PickupBurst, VfxKind.Dust, VfxKind.Confetti };
        string[] names = { "Patlama", "Kıvılcım", "Sıvı", "Parıltı", "Toz", "Konfeti" };
        for (int i = 0; i < kinds.Length; i++)
        {
            float x = -6.25f + i * 2.5f;
            ctx.Box("Kaide_" + i, new Vector3(x, 0.5f, 2f), new Vector3(0.8f, 1f, 0.8f), "M_LVL_Metal");
            GameObject button = ctx.Box("Dugme_" + i, new Vector3(x, 1.1f, 2f), new Vector3(0.3f, 0.2f, 0.3f), "M_LVL_Tehlike");
            var spot = new GameObject("Nokta_" + i);
            spot.transform.SetParent(ctx.Root, false);
            spot.transform.localPosition = new Vector3(x, 1.6f, 3.5f);
            var feedback = spot.AddComponent<Feedback>();
            feedback.vfx = kinds[i];
            feedback.shake = kinds[i] == VfxKind.Explosion ? 0.5f : 0f;
            feedback.sound = kinds[i] == VfxKind.Explosion ? JamKitAudioSetup.Cue("Silah_Ates") : JamKitAudioSetup.Cue("Toplama");
            var interactable = button.AddComponent<Interactable>();
            interactable.prompt = names[i];
            interactable.cooldown = 0.25f;
            UnityEventTools.AddPersistentListener(interactable.onInteract, feedback.Play);
            ctx.Label(names[i], new Vector3(x, 2.1f, 1.6f), 0f, 0.045f);
        }

        // Decal samples on the back wall, placed at play time so they use the pooled projectors.
        var decals = new GameObject("Decal_Ornekleri").AddComponent<VitrinDecalSamples>();
        decals.transform.SetParent(ctx.Root, false);
        decals.transform.localPosition = new Vector3(0f, 1.6f, ctx.Half - 0.15f);
        ctx.Label("Decal: mermi izi · yanık · leke", new Vector3(0f, 2.9f, ctx.Half - 0.3f));

        var motes = new GameObject("Ortam_Tozu").AddComponent<AmbientMotes>();
        motes.transform.SetParent(ctx.Root, false);
        motes.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        motes.size = new Vector3(14f, 3f, 14f);
    }
}
