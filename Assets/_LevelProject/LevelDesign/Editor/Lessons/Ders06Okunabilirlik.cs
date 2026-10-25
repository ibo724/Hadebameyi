using System.Linq;
using UnityEngine;

/// <summary>Lesson 6: readability — light the doors and the exit, put up a landmark, and let the player find the way without signs.</summary>
public static class Ders06Okunabilirlik
{
    public const string Id = "ders06-okunabilirlik";

    public static readonly LDTableRow[] Additions =
    {
        new LDTableRow { Name = "Isik_Kapi_G", Light = true, Position = new Vector3(-6, 3, -10.5f) },
        new LDTableRow { Name = "Isik_Kapi_K", Light = true, Position = new Vector3(0, 3, 10.5f) },
        new LDTableRow { Name = "Isik_Cikis", Light = true, Position = new Vector3(0, 3, 18) },
        // Off the corridor's axis so the column at x = -6 doesn't hide it; visible through the south door from the start.
        new LDTableRow { Name = "Yer_Isareti_Kule", Role = LDRoleType.YerIsareti, Position = new Vector3(-3.5f, 3, 9.5f), Scale = new Vector3(1, 6, 1) }
    };

    public static readonly LDTableRow[] Table = Ders05Dikeylik.Table.Concat(Additions).ToArray();

    public static LDLesson Create() => new LDLesson
    {
        Id = Id,
        Title = "Ders 6: Okunabilirlik, ışık ve yer işaretleri",
        Table = Table,
        ExampleScenePath = "Assets/_LevelProject/LevelDesign/Scenes/LD_Ders06_Ornek.unity",
        Steps = new[]
        {
            new LDStep
            {
                Title = "0. Okunabilirlik nedir?",
                What = "Oyuncu bir alana girdiğinde üç soruyu bir saniyede cevaplayabilmeli: Nereden geldim? Nereye gidiyorum? Tehlike nerede? Bunu tabela ile değil ışık, renk ve şekille yaparız.",
                Why = "FEAR karanlık bir oyundur ama oyuncu hiç kaybolmaz: kapılar ve çıkışlar her zaman ışıkla işaretlidir. Karanlık korkutmalı, kaybettirmemeli.",
                Terms = new[]
                {
                    ("Okunabilirlik", "Oyuncunun bir alana bakınca nereden gidileceğini, nerenin tehlikeli olduğunu hemen anlayabilmesi."),
                    ("Yönlendirme", "Işık, renk, çizgi ve açıklıklarla oyuncunun gözünü doğru yola çekmek."),
                    ("Yer işareti (landmark)", "Uzaktan görünen, oyuncunun yönünü bulmasını sağlayan belirgin yapı: kule, ışık, büyük bir makine.")
                },
                ManualChecks = new[] { "Okunabilirliğin üç sorusunu anladım" }
            },
            new LDStep
            {
                Title = "1. Kapıları aydınlat",
                What = "Kit sekmesinden 'Işık' ekle ve iki arena kapısının 4 m yakınına (tavana yakın, 3 m yükseğe) koy. Directional Light sayılmaz; o her yeri aydınlatır.",
                Why = "Oyuncunun gözü ışığa gider. Aydınlık bir kapı 'buradan geçilir' der; karanlıkta kalan kapı fark edilmez ve oyuncu duvarlara çarparak yol arar.",
                Table = Additions.Where(r => r.Name.StartsWith("Isik_Kapi")).ToArray(),
                Rules = new[] { 20 },
                Check = s => new LDStepResult()
                    .Require(s.Lights.Count >= 2, $"En az 2 nokta ışık gerekli, şu an {s.Lights.Count}.")
                    .Require(!s.ForRules(new[] { 20 }).Any(), "Karanlıkta kalan kapı var.")
            },
            new LDStep
            {
                Title = "2. Çıkışı işaretle",
                What = "Dinlenme odasındaki çıkışın yanına bir ışık daha koy. Gerçek oyunda bu ışığın rengi diğerlerinden farklı olabilir (örneğin yeşil ya da soğuk beyaz).",
                Why = "Çatışmadan sonra oyuncu 'şimdi nereye?' diye sorar. Çıkıştaki belirgin ışık cevabı tek bakışta verir.",
                Table = Additions.Where(r => r.Name == "Isik_Cikis").ToArray(),
                Rules = new[] { 21 },
                Check = s => new LDStepResult()
                    .Require(s.HasZone(LDZoneType.Cikis), "Çıkış bölgesi gerekli (Ders 4).")
                    .Require(s.Lights.Count >= 3, "Çıkış için bir ışık daha gerekli.")
                    .Require(!s.ForRules(new[] { 21 }).Any(), "Çıkış karanlıkta.")
            },
            new LDStep
            {
                Title = "3. Yer işareti koy",
                What = "Kit sekmesinden 'Yer işareti (kule)' ekle ve arenanın kuzeyine koy (tablo). Kural 22, başlangıçtan bakınca kulenin bir parçasının görünüp görünmediğini kontrol eder.",
                Why = "Oyuncu koridorun dibinden, güney kapısının açıklığından kuleyi görür ve 'oraya gidiyorum' der. Kolonun tam arkasına koysaydık görünmezdi; yer işaretleri görüş hattına göre yerleştirilir.",
                Table = Additions.Where(r => r.Role == LDRoleType.YerIsareti).ToArray(),
                Rules = new[] { 22 },
                Check = s => new LDStepResult()
                    .Require(s.Count(LDRoleType.YerIsareti) >= 1, "Yer işareti rolü olan bir parça yok.")
                    .Require(s.ForRules(new[] { 22 }).Any(f => f.Severity == LDSeverity.Bilgi), "Yer işareti başlangıçtan görünmüyor.")
            },
            new LDStep
            {
                Title = "4. Renk dili",
                What = "Greybox renklerine bak: gri yapı, sarı siper, kırmızı tehlike ve işaret. Flat Kit aşamasında bu dili koruyacağız: siperler hep aynı renk ailesinde, tehlike hep sıcak renkte.",
                Why = "Oyuncu renk dilini birkaç dakikada öğrenir ve sonra hiç düşünmeden okur. Dil bozulursa (sarı bir duvar, gri bir siper) oyuncu tereddüt eder.",
                ManualChecks = new[] { "Level'ın renk dilini (yapı / siper / tehlike) kontrol ettim" }
            },
            new LDStep
            {
                Title = "5. Yabancı gözüyle oyna",
                What = "Play'e bas ve hiçbir şey bilmiyormuş gibi başlangıçtan çıkışa git. Durup 'nereye gitmeliyim?' diye düşündüğün her yeri not et. Mümkünse bir arkadaşına oynat ve sessizce izle.",
                Why = "Tasarımcı level'ı ezbere bilir, yeni oyuncu bilmez. Okunabilirlik ancak başkasının gözüyle test edilir.",
                ManualChecks = new[] { "Başlangıçtan çıkışa tabela olmadan yolumu buldum (ya da kaybolduğum yerleri not ettim)" }
            }
        },
        Quiz = new[]
        {
            new LDQuestion("Okunabilir bir alanda oyuncu hangi soruları hemen cevaplayabilmeli?", 0,
                "Nereden geldim, nereye gidiyorum, tehlike nerede. Bunları ışık, renk ve şekille cevaplarız.",
                "Nereden geldim, nereye gidiyorum, tehlike nerede?", "Kaç düşman var, kaç mermim kaldı?", "Level kaç metre?"),
            new LDQuestion("Kapıların yanına neden ışık koyarız?", 2,
                "Göz ışığa gider. Aydınlık kapı 'buradan geçilir' der; karanlık kapı fark edilmez.",
                "Düşmanlar görsün diye", "NavMesh için", "Oyuncunun gözü ışığa gittiği için yolu göstersin diye"),
            new LDQuestion("Yer işareti nereye konmalı?", 1,
                "Önemli noktalardan (başlangıç, kavşaklar) görülebilecek yere. Görünmeyen yer işareti işe yaramaz.",
                "Kimsenin göremeyeceği köşeye", "Başlangıç ve kavşaklardan görülebileceği yere", "Her odaya bir tane"),
            new LDQuestion("Directional Light kapı ışığı sayılır mı?", 2,
                "Hayır. Directional Light her yeri aynı aydınlatır; bir yeri öne çıkarmaz. Yönlendirme için yerel (nokta / spot) ışık gerekir.",
                "Evet, her ışık sayılır", "Yalnızca gündüz sayılır", "Hayır, her yeri aynı aydınlattığı için"),
            new LDQuestion("Greybox renk dili neden korunmalı?", 0,
                "Oyuncu dili öğrenir ve düşünmeden okur. Siper hep aynı renkteyse oyuncu çatışmada siperi anında tanır.",
                "Oyuncu öğrenip düşünmeden okusun diye", "Daha az malzeme kullanmak için", "Flat Kit böyle istediği için")
        }
    };
}
