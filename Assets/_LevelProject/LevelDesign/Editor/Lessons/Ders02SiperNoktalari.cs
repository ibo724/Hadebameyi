using System;
using System.Linq;
using UnityEngine;

/// <summary>Lesson 2: cover points — where the AI hides, which side protects it, and whether the level really hides it.</summary>
public static class Ders02SiperNoktalari
{
    public const string Id = "ders02-siper-noktalari";

    /// <summary>Lesson 1's arena plus the high cover and column suggested in step 5.</summary>
    public static readonly LDTableRow[] Table = Ders01Arena.Table.Concat(new[]
    {
        new LDTableRow { Name = "Yuksek_Siper_1", Role = LDRoleType.YuksekSiper, Position = new Vector3(-3.5f, 1, 5), Scale = new Vector3(2, 2, 0.5f) },
        new LDTableRow { Name = "Kolon_1", Role = LDRoleType.Blok, Position = new Vector3(-6, 2, -1), Scale = new Vector3(1, 4, 1) }
    }).ToArray();

    public static LDLesson Create(Action openArena, Action bake, Action generatePoints) => new LDLesson
    {
        Id = Id,
        Title = "Ders 2: Yapay zekâ siper noktaları",
        Table = Table,
        ExampleScenePath = "Assets/_LevelProject/LevelDesign/Scenes/LD_Ders02_Ornek.unity",
        AfterExampleBuilt = generatePoints,
        Steps = new[]
        {
            new LDStep
            {
                Title = "0. Arenanı aç",
                What = "Ders 1'de kurduğun LD_Ders01_Arena sahnesini aç. Bu derste aynı arenaya yapay zekânın kullanacağı noktaları ekleyeceğiz. Ders 1'i bitirmediysen 'Örnek sahneyi aç' ile hazır arenadan da başlayabilirsin.",
                Why = "Level design ile yapay zekâ birlikte çalışır: düşmanın ne kadar akıllı görüneceğini, level'ın ona verdiği seçenekler belirler.",
                ActionLabel = "Ders 1 sahnesini aç",
                Action = openArena,
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.AlcakSiper) >= 5, "Sahnede en az 5 alçak siper olan arena açık olmalı.")
                    .Require(s.Count(LDRoleType.Blok) >= 1, "Orta blok eksik.")
                    .Require(s.Count(LDRoleType.OyuncuGirisi) >= 1, "Oyuncu girişi (ScaleRef) eksik.")
            },
            new LDStep
            {
                Title = "1. Siper noktası nedir?",
                What = "F.E.A.R.'daki düşmanlar siperleri 'görmez'; level tasarımcısının koyduğu siper noktalarını kullanır. Her nokta iki şey bilir: saklanılacak yer ve hangi yönden koruduğu. Bu araçta noktanın oku sipere bakar: tehdit okun gösterdiği taraftaysa nokta korur.",
                Why = "Düşman 'siper al' kararı verdiğinde en yakın, oyuncuya karşı koruyan noktayı seçer. Nokta yoksa ya da yanlış yerdeyse düşman açıkta durur ve aptal görünür.",
                Terms = new[]
                {
                    ("Siper noktası", "Yapay zekânın saklanmak için kullandığı işaretli konum. Hangi yönden koruduğunu bilir."),
                    ("GOAP", "Hedef odaklı eylem planlama. F.E.A.R.'daki düşmanlar 'siper al', 'flank yap' gibi eylemleri duruma göre kendisi planlar."),
                    ("Pusu noktası", "Düşmanın oyuncuyu beklediği, oyuncunun geleceği yöne bakan saklı konum.")
                },
                ManualChecks = new[] { "Siper noktasının iki bilgisini anladım: yer ve koruma yönü" }
            },
            new LDStep
            {
                Title = "2. NavMesh'i bake et",
                What = "Düğmeye bas: sahnede NavMesh Surface yoksa eklenir ve bake edilir, varsa yeniden bake edilir. Veri sahnenin yanına kaydedilir.",
                Why = "Siper noktaları NavMesh'in üstünde olmalı; yoksa düşman oraya yürüyemez. Noktalar üretilirken en yakın NavMesh noktasına oturtulur.",
                Terms = new[] { ("NavMesh", "Yapay zekânın 'nereye yürüyebilirim' haritası."), ("Bake", "Unity'nin bu haritayı zeminden hesaplaması. Parçaları değiştirince yeniden bake et.") },
                ActionLabel = "NavMesh'i bake et",
                Action = bake,
                Rules = new[] { 10 },
                Check = s => new LDStepResult().Require(!s.HasError(10), "NavMesh eksik ya da düşman oyuncuya yürüyemiyor.")
            },
            new LDStep
            {
                Title = "3. Siper noktalarını üret",
                What = "Düğmeye bas: her alçak ve yüksek siperin uzun kenarlarına, blokların dört kenarına 1,5 m arayla nokta konur. Noktalar LD_SiperNoktalari nesnesinin altında toplanır. Parça ekleyip çıkardıkça yeniden üret.",
                Why = "Bir siperin iki yüzü vardır: hangi yüzün işe yarayacağı tehdidin nereden geldiğine bağlıdır. Bu yüzden iki tarafa da nokta koyarız; düşman duruma göre seçer.",
                ActionLabel = "Siper noktalarını üret",
                Action = generatePoints,
                Rules = new[] { 12, 13 },
                Check = s => new LDStepResult()
                    .Require(s.CoverPoints.Count >= 10, $"En az 10 siper noktası gerekli, şu an {s.CoverPoints.Count}.")
                    .Require(!s.ForRules(new[] { 12 }).Any(), "Bazı siperlerin noktası yok; yeniden üret.")
                    .Require(!s.HasError(13), "Bazı noktalar NavMesh dışında; önce bake et, sonra yeniden üret.")
            },
            new LDStep
            {
                Title = "4. Noktalar oyuncudan saklanıyor mu?",
                What = "Scene'de noktalara bak: yeşil noktalar oyuncu girişinden gerçekten saklı, kırmızılar siperin arkasında olduğu hâlde görünüyor, griler başka yönlere karşı kullanılır. Ders 1 arenasında Siper_C ve Siper_E'nin uçlarındaki noktalar kırmızıdır: oyuncu girişinden çapraz bakınca siperin kenarı yetmez.",
                Why = "Düşman kırmızı bir noktada 'saklandığını' sanır ama oyuncu onu vurur; yapay zekâ aptal görünür. Siperi uzatmak, yanına kolon koymak ya da açıyı değiştirmek çözümdür.",
                Terms = new[] { ("Maruziyet", "Bir noktanın düşmana ne kadar açık olduğu. Açık alanlar tehlikeli, siper arkaları güvenlidir.") },
                Rules = new[] { 14 },
                Check = s => new LDStepResult()
                    .Require(s.ProtectedShare >= LDSceneScanner.MinProtectedShare,
                        s.ProtectedShare < 0f ? "Oyuncu girişi ve siper noktaları gerekli." : $"Oyuncuya karşı noktaların %{Mathf.RoundToInt(s.ProtectedShare * 100)}'i saklı, en az %{Mathf.RoundToInt(LDSceneScanner.MinProtectedShare * 100)} olmalı."),
                ManualChecks = new[] { "Kırmızı noktaları buldum ve neden göründüklerini anladım" }
            },
            new LDStep
            {
                Title = "5. Yüksek siper ve kolon ekle",
                What = "Kit sekmesinden bir Yüksek siper ve bir Kolon ekle (önerilen yerler tabloda ve hayalette). Sonra 3. adımdaki düğmeyle noktaları yeniden üret.",
                Why = "Alçak siper ateş etmeye, yüksek siper ve kolon saklanmaya ve yön değiştirmeye yarar. Çeşitlilik düşmana farklı davranışlar (eğilip ateş etmek, kolondan yana bakmak) seçtirir.",
                Table = Table.Where(r => r.Name == "Yuksek_Siper_1" || r.Name == "Kolon_1").ToArray(),
                Rules = new[] { 2, 12 },
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.YuksekSiper) >= 1, "En az bir yüksek siper ekle.")
                    .Require(s.Count(LDRoleType.Blok) >= 2, "Orta bloğa ek olarak bir kolon ekle.")
                    .Require(!s.ForRules(new[] { 12 }).Any(), "Yeni siperlerin noktası yok; noktaları yeniden üret.")
            },
            new LDStep
            {
                Title = "6. Düşman gözüyle bak",
                What = "Bir siper noktasını seç, Scene kamerasını o noktanın arkasına, yaklaşık 1 m (alçak) ya da 1,6 m (yüksek) yüksekliğe getir ve oyuncu girişine doğru bak. Sonra Analiz sekmesindeki maruziyet haritasını aç.",
                Why = "Level'ı hep oyuncu gözüyle test ederiz; FEAR tarzı bir oyunda düşmanın gözünden de bakmak gerekir. İyi bir arena, düşmana da oyuncuya da seçenek verir.",
                ManualChecks = new[] { "Bir siper noktasından oyuncu girişine baktım", "Kendi eklediğim siperin noktalarını kontrol ettim", "Analiz sekmesinden test düşmanlarını açıp Play'de izledim" }
            }
        },
        Quiz = new[]
        {
            new LDQuestion("Bir siper noktası hangi iki bilgiyi taşır?", 2,
                "Nokta, saklanılacak yeri ve hangi yönden koruduğunu bilir. Yapay zekâ tehdidin geldiği yöne göre doğru noktayı seçer.",
                "Rengi ve boyutu", "Düşmanın canı ve silahı", "Saklanılacak yer ve koruma yönü"),
            new LDQuestion("Bir siperin iki yanına neden nokta konur?", 0,
                "Tehdit her iki taraftan da gelebilir. Oyuncu siperin öbür tarafına geçince düşman karşı taraftaki noktayı kullanır.",
                "Tehdit her iki yönden de gelebileceği için", "Daha çok düşman sığsın diye", "NavMesh tek tarafta çalışmadığı için"),
            new LDQuestion("Siper noktası NavMesh dışında kalırsa ne olur?", 1,
                "Yapay zekâ yalnız NavMesh üstünde yürür. Dışarıdaki noktaya hiç ulaşamaz; nokta boşa gider.",
                "Düşman oraya ışınlanır", "Düşman oraya hiç gidemez", "Hiçbir şey değişmez"),
            new LDQuestion("Kırmızı (saklı olmayan) bir siper noktası neden kötüdür?", 2,
                "Düşman orada saklandığını sanır ama oyuncu onu görür ve vurur. Oyuncunun gözünde yapay zekâ aptal görünür.",
                "Rengi oyuncuyu rahatsız eder", "NavMesh'i bozar", "Düşman saklandığını sanır ama oyuncu onu vurur"),
            new LDQuestion("Alçak siperin arkasında düşman nasıl korunur?", 0,
                "Alçak siperde düşman eğilerek saklanır, ateş ederken doğrulup üstünden bakar. Yüksek siperde ayakta saklanır, yanından bakar.",
                "Eğilerek", "Ayakta durarak", "Zıplayarak"),
            new LDQuestion("Arenaya kolon eklemek yapay zekâya ne kazandırır?", 1,
                "Kolon hem saklanılacak yeni noktalar hem de etrafından dolaşılacak küçük bir döngü verir; düşman yandan bakıp yer değiştirebilir.",
                "Hiçbir şey, sadece süstür", "Yeni saklanma noktaları ve küçük bir döngü", "Daha hızlı koşmasını")
        }
    };
}
