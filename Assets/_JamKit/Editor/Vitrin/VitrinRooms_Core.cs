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
}
