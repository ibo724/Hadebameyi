using System.Linq;
using UnityEngine;

/// <summary>Lesson 5: verticality — a 2 m platform with stairs in the arena, high ground and its price.</summary>
public static class Ders05Dikeylik
{
    public const string Id = "ders05-dikeylik";

    /// <summary>Against the west wall, between the column and the north-west cover; the stairs rise north onto it.</summary>
    public static readonly LDTableRow[] Additions =
    {
        new LDTableRow { Name = "Platform_Bati", Role = LDRoleType.Zemin, Position = new Vector3(-8, 1, 2.5f), Scale = new Vector3(3.5f, 2, 4) },
        new LDTableRow { Name = "Merdiven_Bati", Role = LDRoleType.Merdiven, Position = new Vector3(-8.75f, 1, -1.25f), Scale = new Vector3(2, 2, 3.5f) }
    };

    public static readonly LDTableRow[] Table = Ders04Tempo.Table.Concat(Additions).ToArray();

    public static LDLesson Create(System.Action bake = null) => new LDLesson
    {
        Id = Id,
        Title = "Ders 5: Dikeylik ve yükseklik avantajı",
        Table = Table,
        ExampleScenePath = "Assets/_LevelProject/LevelDesign/Scenes/LD_Ders05_Ornek.unity",
        Steps = new[]
        {
            new LDStep
            {
                Title = "0. Neden yükseklik?",
                What = "Düz bir arenada herkes aynı seviyede savaşır. Bir platform ya da balkon çatışmaya yeni bir eksen ekler: yukarıdan aşağı daha çok yer görünür, aşağıdan yukarı saklanmak zorlaşır.",
                Why = "FEAR tarzı düşmanlar yüksekliği kullanırsa (balkona çıkıp oyuncuyu yukarıdan sıkıştırmak) oyuncu başını kaldırmak zorunda kalır; çatışma üç boyutlu hissettirir.",
                Terms = new[]
                {
                    ("Dikeylik", "Level'ın katlar, platformlar ve merdivenlerle yükseklik kazanması. Çatışmaya yeni açılar ekler."),
                    ("Yükseklik avantajı", "Yüksekte duranın aşağıyı daha iyi görmesi ve vurması. Platform ve balkonlarla kurulur, ulaşılabilir olmalıdır.")
                },
                ManualChecks = new[] { "Yükseklik avantajının ne olduğunu anladım" }
            },
            new LDStep
            {
                Title = "1. Platformu kur",
                What = "Kit sekmesinden 'Platform 2 m' ekle ve tablodaki yere koy (batı duvarına dayalı, kolonla kuzeybatı siperi arasında). Rolü Zemin olarak gelir.",
                Why = "2 m, bir insanın başının üstüdür: aşağıdaki biri platformdakini ancak kenara yaklaşınca görür. Duvara dayalı olması arkadan saldırıyı keser.",
                Table = Additions.Where(r => r.Role == LDRoleType.Zemin).ToArray(),
                Check = s => new LDStepResult().Require(
                    s.OfRole(LDRoleType.Zemin).Any(p => LDRules.HasFloorUnder(s.Pieces, p.Bounds) && LDRules.HeightAboveFloor(s.Pieces, p.Bounds) >= 1.5f),
                    "En az 1,5 m yüksek bir zemin (platform) gerekli.")
            },
            new LDStep
            {
                Title = "2. Merdiveni ekle",
                What = "Kit sekmesinden 'Merdiven 2 m' ekle ve platformun güneyine koy: alt ucu güneyde, üst ucu platformun kenarında olmalı (tablo ve hayalet). Merdiven kuzeye doğru yükselir.",
                Why = "Merdiven eğimi 35°'yi geçmemeli; 45°'den dik yüzeyde yapay zekâ yürüyemez. 2 m çıkış için 3,5 m uzunluk yaklaşık 30° verir.",
                Table = Additions.Where(r => r.Role == LDRoleType.Merdiven).ToArray(),
                Terms = new[] { ("Merdiven eğimi", "Merdiven ya da rampanın açısı. 35°'ye kadar rahat; NavMesh 45°'den dik yüzeyde yürüyemez.") },
                Rules = new[] { 18 },
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.Merdiven) >= 1, "Merdiven rolü olan bir parça yok.")
                    .Require(!s.HasError(18), "Merdiven çok dik.")
            },
            new LDStep
            {
                Title = "3. Çıkılabiliyor mu?",
                What = "NavMesh'i yeniden bake et ve Kural 19'a bak: platform 'çıkılabiliyor' demeli. Scene'de NavMesh'in merdivenden platforma kesintisiz uzandığını gör.",
                Why = "Ulaşılamayan bir platform süstür. Hem oyuncu hem yapay zekâ çıkabilmeli; yoksa düşman yükseklik avantajını hiç kullanamaz.",
                ActionLabel = "NavMesh'i yeniden bake et",
                Action = bake,
                Rules = new[] { 19 },
                Check = s => new LDStepResult()
                    .Require(s.ForRules(new[] { 19 }).Any(f => f.Severity == LDSeverity.Bilgi), "Platform bulunamadı ya da NavMesh bake edilmedi.")
                    .Require(!s.ForRules(new[] { 19 }).Any(f => f.Severity == LDSeverity.Uyari), "Platforma çıkılamıyor; merdiveni kontrol edip yeniden bake et.")
            },
            new LDStep
            {
                Title = "4. Yukarıdan bak",
                What = "Platformun üstüne boş bir nesne koyup seç (ya da platformu seç) ve Analiz sekmesinde maruziyet haritasını 'Seçili nesneden' hesapla. Sonra 'Oyuncu girişinden' hesaplayıp karşılaştır.",
                Why = "Yüksekten görünen alan, yerden görünenden çok daha büyüktür. Bu güç pahalı olmalı: platformun tek girişi (merdiven) bir boğazdır ve platformdaki kişi de herkes tarafından görülür.",
                Terms = new[] { ("Maruziyet", "Bir noktanın düşmana ne kadar açık olduğu. Açık alanlar tehlikeli, siper arkaları güvenlidir.") },
                ManualChecks = new[] { "Platformdan ve yerden maruziyet haritalarını karşılaştırdım" }
            },
            new LDStep
            {
                Title = "5. Dengele",
                What = "Platforma bir alçak siper koymayı ya da merdivenin dibini görecek bir siper eklemeyi dene. Sonra test düşmanlarıyla oyna ve platformun çatışmayı nasıl değiştirdiğini izle.",
                Why = "İyi yükseklik avantajı bedavaya gelmez: çıkması riskli, inmesi kolay olmalıdır. Tek yönlü güç arenayı tek taktikli yapar.",
                ManualChecks = new[] { "Platformun bir bedeli olduğunu (riskli çıkış, açıkta durmak) gördüm" }
            }
        },
        Quiz = new[]
        {
            new LDQuestion("Platform neden en az ~2 m yüksek yapılır?", 1,
                "2 m bir insanın başının üstüdür; aşağıdaki biri platformdakini kolayca göremez. Daha alçak bir platform yükseklik avantajı sağlamaz.",
                "Merdiven daha ucuz olsun diye", "Baş hizasını geçip aşağıdakine göre gerçek avantaj sağlasın diye", "NavMesh 2 m'nin altını görmez"),
            new LDQuestion("2 m çıkış için merdiven yaklaşık ne kadar uzun olmalı?", 2,
                "2 / 3,5 oranı yaklaşık 30° verir; rahat ve yapay zekânın yürüyebileceği bir eğimdir.",
                "1 m", "2 m", "3,5 m"),
            new LDQuestion("NavMesh en fazla kaç derecelik eğimde yürür (varsayılan)?", 0,
                "Varsayılan ajan 45°'den dik yüzeyde yürüyemez. Rahat bir merdiven için 35°'nin altı önerilir.",
                "45°", "60°", "90°"),
            new LDQuestion("Ulaşılamayan bir platform neden işe yaramaz?", 1,
                "Kimse çıkamazsa yükseklik avantajı kullanılamaz; platform yalnızca görüntüden ibaret kalır.",
                "Çünkü çok ışık alır", "Çünkü kimse çıkıp avantajı kullanamaz", "Çünkü NavMesh'i bozar"),
            new LDQuestion("Yükseklik avantajının 'bedeli' ne olabilir?", 2,
                "Tek ve görünür bir merdiven (boğaz), platformda açıkta kalmak ya da geri çekilme yolunun olmaması.",
                "Hiç bedeli olmamalı", "Daha fazla mermi", "Riskli bir çıkış yolu ve açıkta kalmak")
        }
    };
}
