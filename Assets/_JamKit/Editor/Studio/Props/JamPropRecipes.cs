using UnityEditor;
using UnityEngine;

/// <summary>
/// Procedural palette-matched prop kit (A11): builds 12 multi-part, bottom-pivoted, collider-ready
/// Jam/Matte props directly in Unity with optional JamKit gameplay components (Interactable,
/// Carryable, LightFlicker, AlarmLight, ExplosiveProp, LDRole, WorldText). Zero Blender required.
/// </summary>
public static class JamPropRecipes
{
    public enum Kind
    {
        [InspectorName("Bilgisayar Masası")] ComputerDesk,
        [InspectorName("Kontrol Terminali")] ControlTerminal,
        [InspectorName("Tıbbi / Cephane Dolabı")] SupplyCabinet,
        [InspectorName("Endüstriyel Jeneratör")] Generator,
        [InspectorName("Enerji Pili (Taşınabilir)")] EnergyCell,
        [InspectorName("Tavan Floresan Lambası")] CeilingLamp,
        [InspectorName("Duvar Alarm Çakarı")] WallAlarm,
        [InspectorName("Güvenlik Kamerası")] SecurityCamera,
        [InspectorName("Beton Yol Bariyeri (Alçak Siper)")] ConcreteBarrier,
        [InspectorName("Depo Rafı & Kasalar (Yüksek Siper)")] StorageRack,
        [InspectorName("Uyarı Tabelası (Dünya Yazısı)")] WarningSign,
        [InspectorName("Patlayıcı Yakıt Tankı")] FuelTank,
    }

    public struct Spec
    {
        public Kind Kind;
        public string CustomName;
        public float Scale;
        public string PrimaryRole;
        public string SecondaryRole;
        public string AccentRole;
        public bool AddGameplayComponent;
        public string SignText;

        public static Spec DefaultFor(Kind kind)
        {
            var s = new Spec
            {
                Kind = kind,
                Scale = 1f,
                PrimaryRole = "Metal",
                SecondaryRole = "Koyu",
                AccentRole = "Vurgu",
                AddGameplayComponent = true,
                SignText = "DİKKAT",
            };
            switch (kind)
            {
                case Kind.ComputerDesk: s.CustomName = "BilgisayarMasasi"; s.PrimaryRole = "Esya"; break;
                case Kind.ControlTerminal: s.CustomName = "KontrolTerminali"; break;
                case Kind.SupplyCabinet: s.CustomName = "TedarikDolabi"; s.PrimaryRole = "Duvar"; s.AccentRole = "Tehlike"; break;
                case Kind.Generator: s.CustomName = "Jenerator"; break;
                case Kind.EnergyCell: s.CustomName = "EnerjiPili"; s.PrimaryRole = "Vurgu"; break;
                case Kind.CeilingLamp: s.CustomName = "TavanFloresan"; break;
                case Kind.WallAlarm: s.CustomName = "DuvarAlarmi"; s.AccentRole = "Tehlike"; break;
                case Kind.SecurityCamera: s.CustomName = "GuvenlikKamerasi"; break;
                case Kind.ConcreteBarrier: s.CustomName = "BetonBariyer"; s.PrimaryRole = "Siper"; s.AccentRole = "Vurgu"; break;
                case Kind.StorageRack: s.CustomName = "DepoRafi"; s.PrimaryRole = "Metal"; s.SecondaryRole = "Esya"; break;
                case Kind.WarningSign: s.CustomName = "UyariTabelasi"; s.PrimaryRole = "Vurgu"; s.SecondaryRole = "Koyu"; break;
                case Kind.FuelTank: s.CustomName = "YakitTanki"; s.PrimaryRole = "Tehlike"; break;
            }
            return s;
        }
    }

    public static string DescriptionOf(Kind kind)
    {
        switch (kind)
        {
            case Kind.ComputerDesk: return "1,4m çalışma masası, ayak çerçevesi, monitör ve klavye. Ahşap yüzey etiketli.";
            case Kind.ControlTerminal: return "Eğik konsollu etkileşimli terminal; Etkileşimli Nesne bileşeni hazır.";
            case Kind.SupplyCabinet: return "Duvara yaslanan sağlık / cephane dolabı; yüksek kontrast şeritli.";
            case Kind.Generator: return "Ağır sanayi jeneratörü, bobinler ve parlayan çekirdek.";
            case Kind.EnergyCell: return "Yuvalara oturan (key='Pil') taşınabilir enerji çekirdeği.";
            case Kind.CeilingLamp: return "Tavan kasası, tüp ve LightFlicker + elektrik cızırtısı hazır lamba.";
            case Kind.WallAlarm: return "Dönen çakar (AlarmLight) + siren sesi hazır duvar lambası.";
            case Kind.SecurityCamera: return "Duvar kolu, gövde, lens ve kırmızı kayıt göstergesi.";
            case Kind.ConcreteBarrier: return "1,05 m yüksekliğinde standart alçak siper; LDRole(AlcakSiper) hazır.";
            case Kind.StorageRack: return "2,2 m metal raf ve kasalar; LDRole(YuksekSiper) hazır.";
            case Kind.WarningSign: return "Ayaklı tabela + duvar arkasından görünmeyen WorldText 3B başlık.";
            case Kind.FuelTank: return "Büyük yakıt tankı; Health(50) + zincirleme ExplosiveProp hazır.";
            default: return "";
        }
    }

    /// <summary>Builds a bottom-pivoted, collider-ready GameObject in the active scene.</summary>
    public static GameObject Build(Spec spec)
    {
        string safe = JamStudioStyle.SanitizeAscii(spec.CustomName, spec.Kind.ToString());
        if (!safe.StartsWith("Prop_")) safe = "Prop_" + safe;
        var root = new GameObject(safe);
        float sc = Mathf.Clamp(spec.Scale <= 0f ? 1f : spec.Scale, 0.25f, 3f);

        Material pri = JamStudioStyle.PaletteMaterialOrFallback(spec.PrimaryRole);
        Material sec = JamStudioStyle.PaletteMaterialOrFallback(spec.SecondaryRole);
        Material acc = JamStudioStyle.PaletteMaterialOrFallback(spec.AccentRole);

        SurfaceType surface = SurfaceType.Metal;

        switch (spec.Kind)
        {
            case Kind.ComputerDesk:
                surface = SurfaceType.Wood;
                Part(root, PrimitiveType.Cube, "Tabla", new Vector3(0f, 0.74f, 0f), new Vector3(1.4f, 0.06f, 0.72f), pri);
                Part(root, PrimitiveType.Cube, "AyakSol", new Vector3(-0.62f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.64f), sec);
                Part(root, PrimitiveType.Cube, "AyakSag", new Vector3(0.62f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.64f), sec);
                Part(root, PrimitiveType.Cube, "MonitorStand", new Vector3(0f, 0.84f, 0.14f), new Vector3(0.14f, 0.14f, 0.08f), sec);
                Part(root, PrimitiveType.Cube, "MonitorKasa", new Vector3(0f, 1.06f, 0.16f), new Vector3(0.62f, 0.36f, 0.05f), sec);
                Part(root, PrimitiveType.Cube, "Ekran", new Vector3(0f, 1.06f, 0.13f), new Vector3(0.56f, 0.30f, 0.02f), acc);
                Part(root, PrimitiveType.Cube, "Klavye", new Vector3(0f, 0.78f, -0.14f), new Vector3(0.42f, 0.03f, 0.15f), sec);
                AddBox(root, new Vector3(0f, 0.62f, 0f), new Vector3(1.42f, 1.24f, 0.74f));
                break;

            case Kind.ControlTerminal:
                Part(root, PrimitiveType.Cube, "Kaide", new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.55f), pri);
                GameObject top = Part(root, PrimitiveType.Cube, "Konsol", new Vector3(0f, 1.24f, 0.05f), new Vector3(0.86f, 0.42f, 0.38f), sec);
                top.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                GameObject scr = Part(root, PrimitiveType.Cube, "Ekran", new Vector3(0f, 1.28f, -0.13f), new Vector3(0.68f, 0.3f, 0.04f), acc);
                scr.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
                AddBox(root, new Vector3(0f, 0.75f, 0f), new Vector3(0.92f, 1.5f, 0.6f));
                if (spec.AddGameplayComponent)
                {
                    root.layer = GameLayers.Interactable;
                    var interact = root.AddComponent<Interactable>();
                    interact.prompt = "Terminali kullan";
                    interact.holdSeconds = 0.6f;
                }
                break;

            case Kind.SupplyCabinet:
                Part(root, PrimitiveType.Cube, "Govde", new Vector3(0f, 0.9f, 0f), new Vector3(0.95f, 1.8f, 0.45f), pri);
                Part(root, PrimitiveType.Cube, "SeritYatay", new Vector3(0f, 1.32f, -0.23f), new Vector3(0.32f, 0.09f, 0.02f), acc);
                Part(root, PrimitiveType.Cube, "SeritDikey", new Vector3(0f, 1.32f, -0.23f), new Vector3(0.09f, 0.32f, 0.02f), acc);
                Part(root, PrimitiveType.Cube, "Kulp", new Vector3(0.36f, 0.92f, -0.24f), new Vector3(0.04f, 0.22f, 0.04f), sec);
                AddBox(root, new Vector3(0f, 0.9f, 0f), new Vector3(0.96f, 1.8f, 0.48f));
                break;

            case Kind.Generator:
                Part(root, PrimitiveType.Cube, "Taban", new Vector3(0f, 0.14f, 0f), new Vector3(1.8f, 0.28f, 1.0f), sec);
                Part(root, PrimitiveType.Cube, "AnaGovde", new Vector3(-0.22f, 0.76f, 0f), new Vector3(1.1f, 0.96f, 0.82f), pri);
                GameObject drum = Part(root, PrimitiveType.Cylinder, "Bobin", new Vector3(0.52f, 0.72f, 0f), new Vector3(0.62f, 0.32f, 0.62f), sec);
                drum.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Part(root, PrimitiveType.Cube, "Cekirdek", new Vector3(-0.22f, 0.88f, -0.42f), new Vector3(0.42f, 0.22f, 0.04f), acc);
                AddBox(root, new Vector3(0f, 0.65f, 0f), new Vector3(1.82f, 1.3f, 1.02f));
                if (spec.AddGameplayComponent)
                {
                    var emitter = root.AddComponent<SoundEmitter>();
                    emitter.cue = JamKitAudioSetup.Cue("Elektrik");
                    emitter.playOnEnable = false;
                }
                break;

            case Kind.EnergyCell:
                Part(root, PrimitiveType.Cylinder, "KapakAlt", new Vector3(0f, 0.05f, 0f), new Vector3(0.28f, 0.05f, 0.28f), sec);
                Part(root, PrimitiveType.Cylinder, "Cekirdek", new Vector3(0f, 0.26f, 0f), new Vector3(0.22f, 0.18f, 0.22f), pri);
                Part(root, PrimitiveType.Cylinder, "KapakUst", new Vector3(0f, 0.47f, 0f), new Vector3(0.28f, 0.05f, 0.28f), sec);
                AddBox(root, new Vector3(0f, 0.26f, 0f), new Vector3(0.3f, 0.52f, 0.3f));
                if (spec.AddGameplayComponent)
                {
                    root.layer = GameLayers.Interactable;
                    root.AddComponent<Rigidbody>().mass = 3.5f;
                    var carry = root.AddComponent<Carryable>();
                    carry.key = "Pil";
                    carry.prompt = "Enerji pilini al";
                }
                break;

            case Kind.CeilingLamp:
                Part(root, PrimitiveType.Cube, "Kasa", new Vector3(0f, 0.14f, 0f), new Vector3(1.3f, 0.08f, 0.26f), sec);
                GameObject tube = Part(root, PrimitiveType.Cube, "Tup", new Vector3(0f, 0.08f, 0f), new Vector3(1.2f, 0.05f, 0.12f), acc);
                AddBox(root, new Vector3(0f, 0.11f, 0f), new Vector3(1.3f, 0.14f, 0.28f));
                var lampGo = new GameObject("Isik");
                lampGo.transform.SetParent(root.transform, false);
                lampGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                var light = lampGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 8f;
                light.intensity = 2.6f;
                light.color = new Color(0.95f, 0.96f, 1f);
                if (spec.AddGameplayComponent)
                {
                    var flicker = lampGo.AddComponent<LightFlicker>();
                    flicker.style = FlickerStyle.Faulty;
                    flicker.litOnly = new[] { tube };
                    flicker.cutSound = JamKitAudioSetup.Cue("Elektrik");
                }
                break;

            case Kind.WallAlarm:
                Part(root, PrimitiveType.Cylinder, "Taban", new Vector3(0f, 0.04f, 0f), new Vector3(0.24f, 0.04f, 0.24f), sec);
                Part(root, PrimitiveType.Sphere, "Kubbe", new Vector3(0f, 0.12f, 0f), new Vector3(0.18f, 0.16f, 0.18f), acc);
                AddBox(root, new Vector3(0f, 0.1f, 0f), new Vector3(0.26f, 0.22f, 0.26f));
                if (spec.AddGameplayComponent)
                {
                    var alarm = root.AddComponent<AlarmLight>();
                    alarm.siren = JamKitAudioSetup.Cue("Siren");
                }
                break;

            case Kind.SecurityCamera:
                Part(root, PrimitiveType.Cube, "DuvarPlakasi", new Vector3(0f, 0.2f, -0.22f), new Vector3(0.16f, 0.16f, 0.04f), sec);
                Part(root, PrimitiveType.Cube, "Kol", new Vector3(0f, 0.2f, -0.1f), new Vector3(0.05f, 0.05f, 0.22f), sec);
                GameObject camBody = Part(root, PrimitiveType.Cube, "Govde", new Vector3(0f, 0.16f, 0.08f), new Vector3(0.16f, 0.14f, 0.3f), pri);
                camBody.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
                Part(root, PrimitiveType.Sphere, "KayitIsigi", new Vector3(0.05f, 0.18f, 0.22f), Vector3.one * 0.04f, acc);
                AddBox(root, new Vector3(0f, 0.18f, 0f), new Vector3(0.24f, 0.24f, 0.48f));
                break;

            case Kind.ConcreteBarrier:
                surface = SurfaceType.Concrete;
                Part(root, PrimitiveType.Cube, "Taban", new Vector3(0f, 0.2f, 0f), new Vector3(2.2f, 0.4f, 0.65f), pri);
                Part(root, PrimitiveType.Cube, "UstGovde", new Vector3(0f, 0.72f, 0f), new Vector3(2.15f, 0.66f, 0.36f), pri);
                Part(root, PrimitiveType.Cube, "Serit", new Vector3(0f, 0.88f, -0.19f), new Vector3(1.9f, 0.12f, 0.02f), acc);
                AddBox(root, new Vector3(0f, 0.525f, 0f), new Vector3(2.2f, 1.05f, 0.65f));
                if (spec.AddGameplayComponent)
                    root.AddComponent<LDRole>().role = LDRoleType.AlcakSiper;
                break;

            case Kind.StorageRack:
                for (int s = 0; s < 4; s++)
                {
                    float sx = (s % 2 == 0 ? -0.95f : 0.95f);
                    float sz = (s < 2 ? -0.35f : 0.35f);
                    Part(root, PrimitiveType.Cube, $"Direk_{s}", new Vector3(sx, 1.1f, sz), new Vector3(0.06f, 2.2f, 0.06f), pri);
                }
                foreach (float y in new[] { 0.18f, 0.95f, 1.72f })
                    Part(root, PrimitiveType.Cube, $"Raf_{y:0}", new Vector3(0f, y, 0f), new Vector3(1.96f, 0.05f, 0.76f), pri);
                Part(root, PrimitiveType.Cube, "Kasa1", new Vector3(-0.42f, 0.52f, 0f), new Vector3(0.68f, 0.6f, 0.58f), sec);
                Part(root, PrimitiveType.Cube, "Kasa2", new Vector3(0.42f, 0.48f, 0f), new Vector3(0.56f, 0.52f, 0.52f), sec);
                Part(root, PrimitiveType.Cube, "Kasa3", new Vector3(0.1f, 1.28f, 0f), new Vector3(0.75f, 0.58f, 0.54f), acc);
                AddBox(root, new Vector3(0f, 1.1f, 0f), new Vector3(2.0f, 2.2f, 0.78f));
                if (spec.AddGameplayComponent)
                    root.AddComponent<LDRole>().role = LDRoleType.YuksekSiper;
                break;

            case Kind.WarningSign:
                Part(root, PrimitiveType.Cube, "Ayak", new Vector3(0f, 0.04f, 0f), new Vector3(0.5f, 0.08f, 0.5f), sec);
                Part(root, PrimitiveType.Cylinder, "Direk", new Vector3(0f, 0.75f, 0f), new Vector3(0.06f, 0.75f, 0.06f), sec);
                Part(root, PrimitiveType.Cube, "Levha", new Vector3(0f, 1.48f, 0f), new Vector3(0.95f, 0.42f, 0.05f), pri);
                AddBox(root, new Vector3(0f, 0.85f, 0f), new Vector3(0.95f, 1.7f, 0.5f));
                var lbl = new GameObject("Yazi");
                lbl.transform.SetParent(root.transform, false);
                lbl.transform.localPosition = new Vector3(0f, 1.48f, -0.04f);
                var tm = lbl.AddComponent<TextMesh>();
                tm.text = string.IsNullOrWhiteSpace(spec.SignText) ? "DİKKAT" : spec.SignText;
                tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tm.fontSize = 48;
                tm.characterSize = 0.032f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Color.black;
                lbl.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
                lbl.AddComponent<WorldText>();
                break;

            case Kind.FuelTank:
                Part(root, PrimitiveType.Cube, "Kizak", new Vector3(0f, 0.08f, 0f), new Vector3(1.1f, 0.16f, 0.9f), sec);
                Part(root, PrimitiveType.Cylinder, "Tank", new Vector3(0f, 0.85f, 0f), new Vector3(0.85f, 0.72f, 0.85f), pri);
                Part(root, PrimitiveType.Cylinder, "Serit", new Vector3(0f, 0.95f, 0f), new Vector3(0.88f, 0.09f, 0.88f), acc);
                Part(root, PrimitiveType.Cylinder, "Vana", new Vector3(0f, 1.62f, 0f), new Vector3(0.24f, 0.06f, 0.24f), sec);
                AddBox(root, new Vector3(0f, 0.82f, 0f), new Vector3(1.1f, 1.64f, 0.92f));
                if (spec.AddGameplayComponent)
                {
                    root.AddComponent<Health>().maximum = 50f;
                    var exp = root.AddComponent<ExplosiveProp>();
                    exp.radius = 6f;
                    exp.damage = 110f;
                    exp.sound = JamKitAudioSetup.Cue("Patlama") ?? JamKitAudioSetup.Cue("Silah_Ates");
                }
                break;
        }

        root.AddComponent<Surface>().type = surface;
        root.transform.localScale = Vector3.one * sc;
        return root;
    }

    public static GameObject SaveAsPrefab(Spec spec, string folder = "Assets/_Game/Prefabs/Props")
    {
        JamKitEditorUtil.EnsureFolder(folder);
        GameObject built = Build(spec);
        try
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{built.name}.prefab");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(built, path);
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            return prefab;
        }
        finally
        {
            Object.DestroyImmediate(built);
        }
    }

    private static GameObject Part(GameObject root, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(root.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static void AddBox(GameObject root, Vector3 center, Vector3 size)
    {
        var box = root.AddComponent<BoxCollider>();
        box.center = center;
        box.size = size;
    }
}
