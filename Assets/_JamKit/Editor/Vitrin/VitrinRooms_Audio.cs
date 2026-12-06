using UnityEditor;
using UnityEditor.Events;
using UnityEngine;

/// <summary>Showcase room for surface footsteps and the layered music director.</summary>
public static class VitrinRooms_Audio
{
    [VitrinRoom(55, "MÜZİK VE YÜZEYLER\nŞeritlerde yürü: her zeminin adım sesi ayrı · arka yarıda müzik gerilime çıkar")]
    public static void Room_Muzik(VitrinContext ctx)
    {
        (SurfaceType type, string id, string label, string material)[] strips =
        {
            (SurfaceType.Concrete, "Beton", "Beton", "M_LVL_Duvar"),
            (SurfaceType.Metal, "Metal", "Metal", "M_LVL_Metal"),
            (SurfaceType.Wood, "Ahsap", "Ahşap", "M_LVL_Esya"),
            (SurfaceType.Grass, "Cim", "Çim", "M_LVL_Tirmanma"),
            (SurfaceType.Water, "Su", "Su", "M_LVL_Pervaz"),
            (SurfaceType.Soft, "Hali", "Halı", "M_LVL_SiperAlcak"),
        };
        for (int i = 0; i < strips.Length; i++)
        {
            float x = -6f + i * 2.4f;
            GameObject strip = ctx.Box("Serit_" + strips[i].id, new Vector3(x, 0.02f, -3.5f), new Vector3(2.2f, 0.04f, 6f), strips[i].material);
            strip.AddComponent<Surface>().type = strips[i].type;
            ctx.Label(strips[i].label, new Vector3(x, 1.4f, -0.4f), 0f, 0.05f);
        }

        // One director per scene; in a real level it sits next to the Game Loop.
        var director = new GameObject("Muzik_Yonetmeni").AddComponent<MusicDirector>();
        director.transform.SetParent(ctx.Root, false);
        director.set = AssetDatabase.LoadAssetAtPath<MusicSet>(JamKitAudioSetup.MusicSetPath);

        var zone = new GameObject("Muzik_Bolgesi");
        zone.transform.SetParent(ctx.Root, false);
        zone.transform.localPosition = new Vector3(0f, 1.5f, 4.5f);
        zone.AddComponent<BoxCollider>().size = new Vector3(15f, 3f, 6.5f);
        zone.AddComponent<MusicZone>().level = 1;
        ctx.Label("Müzik bölgesi: içerideyken\ngerilim katmanı açılır", new Vector3(-4.5f, 2.3f, 7.7f));

        ctx.Box("Kaide_Catisma", new Vector3(5.5f, 0.5f, 4.5f), new Vector3(0.8f, 1f, 0.8f), "M_LVL_Metal");
        GameObject button = ctx.Box("Dugme_Catisma", new Vector3(5.5f, 1.1f, 4.5f), new Vector3(0.3f, 0.2f, 0.3f), "M_LVL_Tehlike");
        var interactable = button.AddComponent<Interactable>();
        interactable.prompt = "Çatışma müziği (6 sn)";
        interactable.cooldown = 0.5f;
        UnityEventTools.AddIntPersistentListener(interactable.onInteract, director.HoldLevel, 2);
        ctx.Label("Çatışma katmanı", new Vector3(5.5f, 2.1f, 4.1f), 0f, 0.045f);
    }
}
