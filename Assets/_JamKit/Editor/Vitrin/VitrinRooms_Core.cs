using UnityEngine;

/// <summary>Showcase rooms for the core modules (player and movement).</summary>
public static class VitrinRooms_Core
{
    [VitrinRoom(0, "HAREKET\nWASD yürü · Shift koş · Space zıpla · C çömel")]
    public static void Room_Hareket(VitrinContext ctx)
    {
        ctx.Library("04_Merdiven_Rampa/MRD_Duz_G2_Y1", new Vector3(-5f, 0f, -2f));
        ctx.Label("Merdiven 1 m", new Vector3(-5f, 2.2f, -2.5f));

        ctx.Library("05_Platform_Korkuluk/BLK_Ziplama_2x2_Y1", new Vector3(-0.5f, 0f, 0f));
        ctx.Library("05_Platform_Korkuluk/BLK_Ziplama_2x2_Y1.25", new Vector3(2.5f, 0f, 0f));
        ctx.Label("Zıplama 1 m / 1,25 m", new Vector3(1f, 2.4f, -1.2f));

        ctx.Library("04_Merdiven_Rampa/RMP_30derece_G2_Y1", new Vector3(5.5f, 0f, -2f));
        ctx.Label("Rampa 30°", new Vector3(5.5f, 2.2f, -2.5f));

        // Crouch tunnel: 1.2 m wide, 1.1 m clearance, 4 m long.
        var tunnel = new GameObject("Comelme_Tuneli").transform;
        tunnel.SetParent(ctx.Root, false);
        tunnel.localPosition = new Vector3(-4f, 0f, 4.5f);
        ctx.Box("Sol", new Vector3(-0.725f, 0.8f, 0f), new Vector3(0.25f, 1.6f, 4f), "M_LVL_SiperYuksek", tunnel);
        ctx.Box("Sag", new Vector3(0.725f, 0.8f, 0f), new Vector3(0.25f, 1.6f, 4f), "M_LVL_SiperYuksek", tunnel);
        ctx.Box("Tavan", new Vector3(0f, 1.2f, 0f), new Vector3(1.7f, 0.2f, 4f), "M_LVL_SiperYuksek", tunnel);
        ctx.Label("Çömelme tüneli (1,1 m)", new Vector3(-4f, 2.2f, 2.2f));
    }

    [VitrinRoom(20, "OYUN HİSSİ\nSarsıntı · hit-stop · flaş · ölçek vuruşu · görüş vuruşu")]
    public static void Room_His(VitrinContext ctx)
    {
        float[] x = { -5f, 0f, 5f };
        string[] names = { "Hafif", "Orta", "Büyük" };
        float[] shake = { 0.25f, 0.5f, 0.9f };
        float[] stop = { 0f, 0.05f, 0.09f };
        for (int i = 0; i < 3; i++)
        {
            ctx.Box("Kaide_" + names[i], new Vector3(x[i], 0.5f, 3f), new Vector3(1f, 1f, 1f), "M_LVL_Metal");
            GameObject button = ctx.Box("Dugme_" + names[i], new Vector3(x[i], 1.1f, 3f), new Vector3(0.35f, 0.2f, 0.35f), "M_LVL_Tehlike");
            var feedback = button.AddComponent<Feedback>();
            feedback.shake = shake[i];
            feedback.hitStop = stop[i];
            feedback.punchScale = 0.35f;
            feedback.fovKick = i == 2 ? 8f : 0f;
            feedback.flashColor = i == 2 ? new Color(1f, 0.85f, 0.6f, 0.35f) : new Color(1f, 1f, 1f, 0f);
            feedback.sound = JamKitAudioSetup.Cue(i == 2 ? "Silah_Ates" : "Isabet");
            var interactable = button.AddComponent<Interactable>();
            interactable.prompt = names[i] + " geri bildirim";
            interactable.cooldown = 0.3f;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(interactable.onInteract, feedback.Play);
            ctx.Label(names[i], new Vector3(x[i], 2f, 2.6f));
        }
    }
}
