using System;
using System.Linq;
using UnityEngine;

/// <summary>Lesson 4: the critical path and pacing — a tension corridor, the arena, a rest room, start and exit.</summary>
public static class Ders04Tempo
{
    public const string Id = "ders04-tempo";

    private static LDTableRow R(string name, LDRoleType role, float px, float py, float pz, float sx, float sy, float sz)
        => new LDTableRow { Name = name, Role = role, Position = new Vector3(px, py, pz), Scale = new Vector3(sx, sy, sz) };

    private static LDTableRow Z(string name, LDZoneType zone, float px, float py, float pz, float sx, float sy, float sz)
        => new LDTableRow { Name = name, Zone = zone, Position = new Vector3(px, py, pz), Scale = new Vector3(sx, sy, sz) };

    /// <summary>The 2 m tension corridor south of the arena's south door.</summary>
    public static readonly LDTableRow[] Corridor =
    {
        R("Zemin_Koridor", LDRoleType.Zemin, -6, -0.1f, -18.75f, 3, 0.2f, 11.5f),
        R("Koridor_G_Bati", LDRoleType.Duvar, -7.25f, 2, -18.375f, 0.5f, 4, 12.25f),
        R("Koridor_G_Dogu", LDRoleType.Duvar, -4.75f, 2, -18.375f, 0.5f, 4, 12.25f),
        R("Koridor_G_Son", LDRoleType.Duvar, -6, 2, -24.25f, 2, 4, 0.5f)
    };

    /// <summary>The 6 × 7 m rest room behind the arena's north door.</summary>
    public static readonly LDTableRow[] RestRoom =
    {
        R("Zemin_Oda", LDRoleType.Zemin, 0, -0.1f, 16.25f, 7, 0.2f, 7.5f),
        R("Oda_Bati", LDRoleType.Duvar, -3.25f, 2, 15.875f, 0.5f, 4, 7.25f),
        R("Oda_Dogu", LDRoleType.Duvar, 3.25f, 2, 15.875f, 0.5f, 4, 7.25f),
        R("Oda_Kuzey", LDRoleType.Duvar, 0, 2, 19.75f, 7, 4, 0.5f)
    };

    public static readonly LDTableRow[] Zones =
    {
        Z("Bolge_Baslangic", LDZoneType.Baslangic, -6, 1.5f, -22.5f, 2, 3, 2),
        Z("Bolge_Gerilim", LDZoneType.Gerilim, -6, 1.5f, -17.5f, 2, 3, 8),
        Z("Bolge_Catisma", LDZoneType.Catisma, 0, 2, 0, 20, 4, 24),
        Z("Bolge_Dinlenme", LDZoneType.Dinlenme, 0, 1.5f, 15.5f, 6, 3, 5),
        Z("Bolge_Cikis", LDZoneType.Cikis, 0, 1.5f, 18.5f, 2, 3, 1.5f)
    };

    /// <summary>Lesson 3's arena; the player now starts at the far end of the corridor.</summary>
    public static readonly LDTableRow[] Table = Ders03Rotalar.Table
        .Select(r => r.Name != "ScaleRef" ? r : R("ScaleRef", LDRoleType.OyuncuGirisi, -6, 1, -22.5f, 1, 1, 1))
        .Concat(Corridor).Concat(RestRoom).Concat(Zones).ToArray();

    public static LDLesson Create(Action bake = null) => new LDLesson
    {
        Id = Id,
        Title = "Ders 4: Kritik yol ve tempo",
        Table = Table,
        ExampleScenePath = "Assets/_LevelProject/LevelDesign/Scenes/LD_Ders04_Ornek.unity",
        Steps = new[]
        {
            new LDStep
            {
                Title = "0. Arenadan level'a",
                What = "Şimdiye kadar tek bir arena kurduk. Bir level, arenaları birbirine bağlayan bir yolculuktur: oyuncu bir yerden başlar, gerilir, savaşır, nefes alır ve bir sonraki yere geçer.",
                Why = "En iyi arena bile arka arkaya gelince yorar. Tempo, oyuncunun yorulmadan ve sıkılmadan ilerlemesini sağlar. FEAR'ın korku anları da bu sessiz aralarda yaşanır.",
                Terms = new[]
                {
                    ("Kritik yol", "Oyuncunun level'ı bitirmek için mutlaka geçtiği yol. Yan yollar ondan ayrılır ve ona geri döner."),
                    ("Tempo (pacing)", "Gerilim, çatışma ve dinlenme anlarının sırası. Hep çatışma yorar, hep sessizlik sıkar."),
                    ("İnci dizisi", "Arenaların (inciler) koridorlarla (ip) bağlandığı düzen: koridorda gerilim, arenada çatışma, sonra nefes.")
                },
                ManualChecks = new[] { "Kritik yol ve tempo farkını anladım" }
            },
            new LDStep
            {
                Title = "1. Önce kağıda",
                What = "Kağıda bir balon diyagramı çiz: Başlangıç → Gerilim koridoru → Arena → Dinlenme odası → Çıkış. Sonra kareli kağıtta koridoru ve odayı arenanın güney ve kuzey kapılarına bağla.",
                Why = "Tempo önce kağıtta kurulur. Unity'de parça taşırken bütün level'ı görmek zordur; kağıtta bir bakışta görürsün.",
                Terms = new[]
                {
                    ("Balon diyagramı", "Alanları daire, bağlantıları çizgi olarak çizdiğin ölçüsüz ilk taslak. 'Ne neye bağlı?' sorusunu cevaplar."),
                    ("Kuşbakışı plan", "Kareli kağıtta yukarıdan bakılarak çizilen ölçekli harita. 1 kare = 1 metre.")
                },
                ManualChecks = new[] { "Balon diyagramını kağıda çizdim" }
            },
            new LDStep
            {
                Title = "2. Gerilim koridoru",
                What = "Güney kapısından güneye 12 m uzanan, içi 2 m genişliğinde bir koridor kur: zemini, iki yan duvarı ve sonundaki kapak duvarı (tablo ve hayalet). Duvarları kapı kenarlarına değdir.",
                Why = "Dar ve uzun koridor oyuncuyu yavaşlatır, ileride ne olduğunu göstermez. Arenaya girmeden önceki bu sıkışıklık, açılan arenayı daha büyük ve tehlikeli hissettirir.",
                Table = Corridor,
                Rules = new[] { 4 },
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.Zemin) >= 2, "Koridorun zemini eksik.")
                    .Require(s.Count(LDRoleType.Duvar) >= 13, $"Koridor duvarları eksik (şu an {s.Count(LDRoleType.Duvar)} duvar, en az 13).")
            },
            new LDStep
            {
                Title = "3. Dinlenme odası",
                What = "Kuzey kapısının arkasına 6 × 7 m'lik bir oda kur: zemin, iki yan duvar ve kuzey duvarı. Kapıdan girilir.",
                Why = "Çatışmadan sonra oyuncunun nefes alacağı, can ve mermi bulacağı, hikâye parçası (not, ses kaydı) okuyacağı yer. Gerçek oyunda burası bir sonraki bölümün kapısıdır.",
                Table = RestRoom,
                Rules = new[] { 4 },
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.Zemin) >= 3, "Odanın zemini eksik.")
                    .Require(s.Count(LDRoleType.Duvar) >= 16, $"Oda duvarları eksik (şu an {s.Count(LDRoleType.Duvar)} duvar, en az 16).")
            },
            new LDStep
            {
                Title = "4. Bölgeleri işaretle",
                What = "Kit sekmesindeki Bölge parçalarıyla beş bölgeyi koy: Başlangıç (koridorun dibi), Gerilim (koridor), Çatışma (arena), Dinlenme (oda), Çıkış (odanın dibi). ScaleRef'i koridorun dibine taşı (-6; 1; -22,5). Sonra NavMesh'i yeniden bake et.",
                Why = "Bölgeler level'ın 'senaryosu'dur. Araç başlangıçtan çıkışa gerçek yürüme yolunu (kritik yol) çizer ve bölgeleri yolun onlara uğradığı sırayla okur.",
                Table = Zones,
                ActionLabel = "NavMesh'i yeniden bake et",
                Action = bake,
                Rules = new[] { 16 },
                Check = s => new LDStepResult()
                    .Require(s.HasZone(LDZoneType.Baslangic) && s.HasZone(LDZoneType.Cikis), "Başlangıç ve Çıkış bölgeleri gerekli.")
                    .Require(s.HasZone(LDZoneType.Gerilim) && s.HasZone(LDZoneType.Catisma) && s.HasZone(LDZoneType.Dinlenme), "Gerilim, Çatışma ve Dinlenme bölgeleri gerekli.")
                    .Require(!s.HasError(16), "Başlangıçtan çıkışa yürünemiyor; kapıları ve bake'i kontrol et.")
            },
            new LDStep
            {
                Title = "5. Tempoyu oku",
                What = "Bulgularda Kural 17'ye bak: 'Tempo: Başlangıç → Gerilim → Çatışma → Dinlenme → Çıkış' yazmalı. Scene'de kritik yol mavi çizgiyle görünür. Not: oyuncu girişi artık koridorun dibinde olduğu için düşmanlar sana aynı kapıdan gelir ve Kural 15 uyarı verebilir; flank, arenanın içinde yaşanır.",
                Why = "Bölgelerin sırası oyuncunun duygusunun sırasıdır. Isınmadan çatışma, art arda çatışma ya da hiç dinlenmemek oyuncuyu yorar; araç bunları yakalar.",
                Rules = new[] { 17 },
                Check = s => new LDStepResult()
                    .Require(s.ZoneOrder.Count >= 4, "Kritik yol bölgelerden geçmiyor; bölgeleri ve bake'i kontrol et.")
                    .Require(!s.ForRules(new[] { 17 }).Any(f => f.Severity == LDSeverity.Uyari), "Tempo uyarısı var; bölgelerin sırasını düzelt.")
            },
            new LDStep
            {
                Title = "6. Baştan sona oyna",
                What = "Play'e bas, koridorun dibinden başlayıp çıkışa kadar yürü. Test düşmanlarını da açabilirsin. Her bölgede ne hissettiğine dikkat et.",
                Why = "Tempo ancak oynanınca anlaşılır. Koridor fazla uzun mu, oda fazla mı yakın? Süreyi kritik yol uzunluğundan da tahmin edebilirsin (yaklaşık 4 m/sn).",
                ManualChecks = new[] { "Başlangıçtan çıkışa yürüdüm", "Her bölgenin hissini ya da neden hissettirmediğini not ettim" }
            }
        },
        Quiz = new[]
        {
            new LDQuestion("Kritik yol nedir?", 0,
                "Oyuncunun level'ı bitirmek için mutlaka geçtiği yoldur. Yan alanlar keşif ve ödül içindir, kritik yoldan ayrılıp ona döner.",
                "Level'ı bitirmek için mutlaka geçilen yol", "Düşmanların yürüdüğü yol", "En kısa koridor"),
            new LDQuestion("Arenadan önceki dar koridor neye hizmet eder?", 2,
                "Koridor oyuncuyu yavaşlatır, ileriyi göstermez ve gerilim kurar. Arena açılınca karşıtlık onu daha büyük hissettirir.",
                "Düşmanlara saklanacak yer vermeye", "NavMesh'i hızlandırmaya", "Gerilim kurup arenayı daha etkili kılmaya"),
            new LDQuestion("Arka arkaya iki çatışma alanı neden sorunludur?", 1,
                "Oyuncu nefes alamaz, yorulur; ikinci çatışmanın etkisi azalır. Araya dinlenme ya da gerilim alanı koymak gerekir.",
                "NavMesh bozulur", "Oyuncu yorulur, ikinci çatışmanın etkisi azalır", "Düşmanlar birbirini görür"),
            new LDQuestion("Dinlenme odasında oyuncuya neler verilebilir?", 0,
                "Can ve mermi, kayıt noktası, hikâye parçaları. Çatışmanın ödülü ve bir sonraki bölüme hazırlıktır.",
                "Can, mermi ve hikâye parçaları", "En zor düşmanlar", "Hiçbir şey, boş kalmalı"),
            new LDQuestion("İnci dizisi düzeninde 'inciler' nedir?", 1,
                "İnciler arenalar, ip ise onları bağlayan koridorlardır.",
                "Koridorlar", "Arenalar", "Düşman girişleri"),
            new LDQuestion("Kritik yolun uzunluğu neyi tahmin etmeye yarar?", 2,
                "Yürüme hızıyla (~4 m/sn) bölerek oyuncunun level'da ne kadar zaman geçireceğini kabaca bulursun.",
                "Düşman sayısını", "Işık sayısını", "Oyuncunun level'da geçireceği süreyi")
        }
    };
}
