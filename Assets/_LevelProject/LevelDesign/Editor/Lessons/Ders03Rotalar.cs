using System;
using System.Linq;
using UnityEngine;

/// <summary>Lesson 3: enemy routes and flanking — where enemies really walk, and from which side they reach the player.</summary>
public static class Ders03Rotalar
{
    public const string Id = "ders03-rotalar";

    /// <summary>Lesson 2's arena with the corridor's north mouth closed: the long east wall piece replaces Duvar_D_3.</summary>
    public static readonly LDTableRow[] Table = Ders02SiperNoktalari.Table
        .Select(r => r.Name != "Duvar_D_3" ? r
            : new LDTableRow { Name = "Duvar_D_3", Role = LDRoleType.Duvar, Position = new Vector3(10, 2, 9.5f), Scale = new Vector3(0.5f, 4, 5) })
        .ToArray();

    public static LDLesson Create(Action openArena, Action bake) => new LDLesson
    {
        Id = Id,
        Title = "Ders 3: Düşman rotaları ve flank",
        Table = Table,
        ExampleScenePath = "Assets/_LevelProject/LevelDesign/Scenes/LD_Ders03_Ornek.unity",
        Steps = new[]
        {
            new LDStep
            {
                Title = "0. Arenanı aç ve bake et",
                What = "Ders 1–2'de kurduğun arenayı aç ve NavMesh'i bake et. Rotalar NavMesh üstünden hesaplanır.",
                Why = "Düşmanın nereden geleceğini sen sanmazsın, NavMesh söyler. Kafandaki rota ile gerçek rota çoğu zaman farklıdır.",
                ActionLabel = "Ders 1 sahnesini aç",
                Action = openArena,
                Rules = new[] { 10 },
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.DusmanGirisi) >= 2, "En az iki düşman girişi gerekli.")
                    .Require(!s.HasError(10), "NavMesh eksik ya da düşman oyuncuya yürüyemiyor; bake et.")
            },
            new LDStep
            {
                Title = "1. Rota nedir?",
                What = "Rota, düşmanın girişinden sana kadar NavMesh üstünde izlediği en kısa yoldur. Scene'de turuncu çizgilerle görünür; çizginin sonundaki ok düşmanın sana hangi yönden geldiğini gösterir.",
                Why = "FEAR tarzı yapay zekâda bir düşman seni oyalarken öbürü yandan gelir. Bunun olması için rotaların sana farklı yönlerden ulaşması gerekir; bunu level belirler.",
                Terms = new[]
                {
                    ("Rota", "Düşmanın bir noktadan ötekine NavMesh üstünde izlediği yol."),
                    ("Takım davranışı", "Düşmanların birlikte hareket etmesi: biri bastırırken öbürü ilerler ya da yandan dolanır."),
                    ("Flank", "Düşmanın yandan dolanıp seni kuşatması.")
                },
                ManualChecks = new[] { "Scene'de iki turuncu rota çizgisini buldum" }
            },
            new LDStep
            {
                Title = "2. Flank açısını ölç",
                What = "Bulgular listesindeki Kural 15'e bak. Ders 1 arenasında iki rota arasındaki açı yaklaşık 38°: koridordaki düşman, koridorun kuzey ağzından girip arenayı çaprazlama geçiyor. İki düşman da sana kuzeyden geliyor.",
                Why = "45°'nin altındaki açılarda oyuncu iki düşmanı aynı anda görür; 'kuşatıldım' hissi oluşmaz. Koridoru yaptık ama düşman onu flank için kullanmıyor; bu level design'ın en sık hatasıdır.",
                Rules = new[] { 15 },
                Check = s => new LDStepResult().Require(s.Routes.Count >= 2, "İki rota gerekli; bake et ve düşman girişlerini kontrol et."),
                ManualChecks = new[] { "Koridordaki düşmanın kuzey ağzını kullandığını gördüm" }
            },
            new LDStep
            {
                Title = "3. Koridorun kuzey ağzını kapat",
                What = "Duvar_D_3'ü seç ve tablodaki değerleri yaz (Position 10; 2; 9,5 / Scale 0,5; 4; 5). Böylece koridor arenaya yalnız güneyden açılır. Sonra NavMesh'i yeniden bake et ve Kontrol et'e bas.",
                Why = "Koridordaki düşman artık güney ağzına kadar inmek zorunda ve sana doğudan geliyor. Kapıdaki düşman kuzeyden geldiği için açı 45°'nin üstüne çıkar: gerçek flank.",
                Table = Table.Where(r => r.Name == "Duvar_D_3").ToArray(),
                ActionLabel = "NavMesh'i yeniden bake et",
                Action = bake,
                Rules = new[] { 15, 10 },
                Check = s => new LDStepResult()
                    .Require(s.Routes.Count >= 2, "İki rota gerekli; bake et.")
                    .Require(!s.ForRules(new[] { 15 }).Any(f => f.Severity == LDSeverity.Uyari), "Düşmanlar hâlâ aynı yönden geliyor; kuzey ağzını kapatıp yeniden bake et.")
            },
            new LDStep
            {
                Title = "4. Boğaz noktasını düşün",
                What = "Koridorun tek ağzı kaldı: güneydeki 2 m'lik açıklık. Bu bir boğaz (choke point). Oyuncu orayı tutarsa koridordan gelen düşman sıkışır; düşman orayı geçerse oyuncu yandan vurulur.",
                Why = "Boğazlar çatışmaya karar anı ekler ama fazlası level'ı tıkar. Bir arenada bir ya da iki bilinçli boğaz yeterlidir. Yapay zekâ boğazdan geçerken bastırma ateşiyle oyuncuyu siperde tutmaya çalışır.",
                Terms = new[]
                {
                    ("Boğaz (choke point)", "Herkesin geçmek zorunda olduğu dar geçit. Savunması kolay, saldırması zordur; az ve bilinçli kullanılır."),
                    ("Bastırma ateşi", "Oyuncuyu siperde tutmak için atılan ateş; bu sırada başka düşman pozisyon değiştirir.")
                },
                ManualChecks = new[] { "Güney ağzının bir boğaz olduğunu ve hangi siperden tutulabileceğini buldum" }
            },
            new LDStep
            {
                Title = "5. Test düşmanlarıyla dene",
                What = "Analiz sekmesinde 'Play'e basınca test düşmanlarını çıkar' kutusunu işaretle ve Play'e bas. Kırmızı düşman kapıdan gelip siperden seni tutar; turuncu kuşatıcı koridordan dolanıp farklı bir açıdan saklanır. Siperin öbür yanına geçince düşmanların yer değiştirdiğini izle.",
                Why = "Kurallar ve çizgiler ne olacağını tahmin eder; test düşmanı gerçekten olanı gösterir. FEAR hissi, düşmanın level'ı senin tasarladığın gibi kullanmasıyla oluşur.",
                ManualChecks = new[]
                {
                    "Kuşatıcının koridordan dolandığını gördüm",
                    "Siperin arkasına geçince düşmanın yer değiştirdiğini gördüm"
                }
            }
        },
        Quiz = new[]
        {
            new LDQuestion("Düşmanın rotasını en doğru ne belirler?", 1,
                "Yapay zekâ NavMesh üstündeki en kısa yolu izler. Kafandaki 'olması gereken' rota değil, geometrinin verdiği yol geçerlidir.",
                "Tasarımcının niyeti", "NavMesh üstündeki en kısa yol", "Rastgele seçim"),
            new LDQuestion("Ders 1 arenasında koridor neden flank sağlamıyordu?", 2,
                "Koridorun kuzey ağzı en kısa yoldu; düşman oradan girip arenayı çaprazlama geçti ve kapıdaki düşmanla neredeyse aynı yönden geldi.",
                "Koridor çok genişti", "NavMesh koridorda yoktu", "Düşman kuzey ağzını kullanıp kapıdakiyle aynı yönden geliyordu"),
            new LDQuestion("Flank hissi için iki rota arasındaki yaklaşma açısı en az ne olmalı?", 1,
                "45°'nin altında oyuncu iki düşmanı aynı anda görür. Açı büyüdükçe oyuncu başını çevirmek zorunda kalır ve kuşatıldığını hisseder.",
                "10°", "45°", "180°"),
            new LDQuestion("Bir rotayı değiştirmenin en basit yolu nedir?", 0,
                "Bir ağzı kapatmak ya da yeni bir yol açmak en kısa yolu değiştirir; düşman da yeni yolu izler.",
                "Bir geçidi kapatmak ya da yeni bir yol açmak", "Düşmanın hızını artırmak", "Işıkları değiştirmek"),
            new LDQuestion("Boğaz (choke point) nedir?", 2,
                "Herkesin geçmek zorunda olduğu dar geçittir. Tutan taraf avantajlıdır; bu yüzden level'da az ve bilinçli kullanılır.",
                "Arenanın ortası", "Bir yüksek siper", "Herkesin geçmek zorunda olduğu dar geçit"),
            new LDQuestion("Parçaları değiştirdikten sonra rotalar neden eskisi gibi görünebilir?", 1,
                "Rotalar NavMesh'ten hesaplanır. Parçayı değiştirip yeniden bake etmezsen NavMesh eski geometriyi gösterir.",
                "Rotalar hiç değişmez", "NavMesh yeniden bake edilmemiştir", "Düşman girişi silinmiştir")
        }
    };
}
