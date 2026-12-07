using UnityEngine;

/// <summary>Showcase room for the player's cover: AssetPack low and high cover with practice targets.</summary>
public static class VitrinRooms_Cover
{
    private const string Folder = "Assets/_JamKit/AssetPack/Prefabs/02_Siper_Endustriyel/";

    [VitrinRoom(58, "SİPER\nAlçak siperde C ile çömel, sağ tık: üstten bak · yüksek siperin kenarında sağ tık: yandan bak · Q/E: eğil")]
    public static void Room_Siper(VitrinContext ctx)
    {
        // Low cover row: crouch behind, aim to rise over it.
        ctx.Prefab(Folder + "AP_SPR_BetonBariyer_3m.prefab", new Vector3(-4.5f, 0f, -2f));
        ctx.Prefab(Folder + "AP_SPR_KumTorbasi_2m.prefab", new Vector3(0f, 0f, -2f));
        ctx.Prefab(Folder + "AP_SPR_TaktikSiper_2m.prefab", new Vector3(4.5f, 0f, -2f));
        ctx.Label("Alçak siper: çömel (C), nişan al (sağ tık)", new Vector3(0f, 2.3f, -2.6f), 0f, 0.045f);

        // High cover: stand at an edge and aim to lean out of it.
        ctx.Prefab(Folder + "AP_SPR_YuksekBariyer_2m.prefab", new Vector3(-3f, 0f, 1.5f));
        ctx.Prefab(Folder + "AP_SPR_YuksekBariyer_2m.prefab", new Vector3(3f, 0f, 1.5f));
        ctx.Label("Yüksek siper: kenarında nişan al ya da Q/E ile eğil", new Vector3(0f, 2.6f, 1.2f), 0f, 0.045f);

        for (int i = 0; i < 4; i++) Dummy(ctx, new Vector3(-5.25f + i * 3.5f, 0f, 6.2f));
        ctx.Label("Hedefler", new Vector3(0f, 2.4f, 7.2f), 0f, 0.045f);
    }

    private static void Dummy(VitrinContext ctx, Vector3 position)
    {
        var target = new GameObject("Hedef_Siper");
        target.transform.SetParent(ctx.Root, false);
        target.transform.localPosition = position;
        target.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        target.layer = GameLayers.Enemy;
        Transform pivot = new GameObject("Mentese").transform;
        pivot.SetParent(target.transform, false);
        GameObject body = ctx.Box("Govde", new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 1.3f, 0.2f), "M_LVL_SiperYuksek", pivot);
        GameObject head = ctx.Box("Kafa", new Vector3(0f, 1.75f, 0f), new Vector3(0.35f, 0.35f, 0.2f), "M_LVL_Tehlike", pivot);
        var weak = head.AddComponent<Hitbox>();
        weak.multiplier = 2f;
        weak.weakPoint = true;
        body.layer = head.layer = GameLayers.Enemy;
        target.AddComponent<Health>().maximum = 60f;
        target.AddComponent<TargetDummy>().visual = pivot;
    }
}
