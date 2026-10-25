using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public readonly struct LDGlossaryEntry
{
    public readonly string Term, Meaning, Category;

    public LDGlossaryEntry(string category, string term, string meaning)
    {
        Category = category;
        Term = term;
        Meaning = meaning;
    }
}

/// <summary>Every term the lessons use, plus the wider vocabulary of FPS level design and enemy AI.</summary>
public static class LDGlossary
{
    public const string Temel = "Temel", Catisma = "Çatışma", YapayZeka = "Yapay zekâ", Unity = "Unity / ProBuilder";

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static readonly LDGlossaryEntry[] Entries =
    {
        new LDGlossaryEntry(Temel, "Level design", "Oyuncunun oynadığı alanı, akışını ve karşılaşmalarını tasarlamak. Mimari kadar zamanlama ve yönlendirme işidir."),
        new LDGlossaryEntry(Temel, "Greybox", "Level'ı süssüz gri kutularla kurmak. Amaç güzel görünmek değil, oynanışı denemek. Blockout da denir."),
        new LDGlossaryEntry(Temel, "Metrikler", "Hep aynı kalan ölçüler: kapı genişliği, siper yüksekliği, koridor genişliği. Oyuncu bunları hissederek öğrenir."),
        new LDGlossaryEntry(Temel, "Grid / snapping", "Sahnedeki görünmez kareli kağıt ve nesnelerin taşınırken ona yapışması. Ctrl basılı taşırsan değerler yuvarlanır."),
        new LDGlossaryEntry(Temel, "Balon diyagramı", "Alanları daire, bağlantıları çizgi olarak çizdiğin ölçüsüz ilk taslak. 'Ne neye bağlı?' sorusunu cevaplar."),
        new LDGlossaryEntry(Temel, "Kuşbakışı plan", "Kareli kağıtta yukarıdan bakılarak çizilen ölçekli harita. 1 kare = 1 metre."),
        new LDGlossaryEntry(Temel, "Kritik yol", "Oyuncunun level'ı bitirmek için mutlaka geçtiği yol. Yan yollar ondan ayrılır ve ona geri döner."),
        new LDGlossaryEntry(Temel, "Tempo (pacing)", "Gerilim, çatışma ve dinlenme anlarının sırası. Hep çatışma yorar, hep sessizlik sıkar."),
        new LDGlossaryEntry(Temel, "İnci dizisi", "Arenaların (inciler) koridorlarla (ip) bağlandığı düzen: koridorda gerilim, arenada çatışma, sonra nefes."),
        new LDGlossaryEntry(Temel, "Yer işareti (landmark)", "Uzaktan görünen, oyuncunun yönünü bulmasını sağlayan belirgin yapı: kule, ışık, büyük bir makine."),
        new LDGlossaryEntry(Temel, "Okunabilirlik", "Oyuncunun bir alana bakınca nereden gidileceğini, nerenin tehlikeli olduğunu hemen anlayabilmesi."),
        new LDGlossaryEntry(Temel, "Yönlendirme", "Işık, renk, çizgi ve açıklıklarla oyuncunun gözünü doğru yola çekmek."),
        new LDGlossaryEntry(Temel, "Kapı kilidi (gating)", "Oyuncunun bir koşulu yerine getirmeden ilerleyememesi: anahtar, düşmanları temizlemek, şalter."),
        new LDGlossaryEntry(Temel, "Ortografik görünüm", "Derinliği olmayan, harita gibi düz görünüm. Planı kontrol etmek için Scene'de üstten ortografik bakılır."),
        new LDGlossaryEntry(Temel, "Pivot", "Nesnenin tutulduğu nokta. Position, küpün tam ortasını gösterir."),

        new LDGlossaryEntry(Catisma, "Arena", "Çatışma için tasarlanmış geniş alan. Siperleri, döngüleri ve birden çok girişi vardır."),
        new LDGlossaryEntry(Catisma, "Siper (cover)", "Arkasına saklanılan nesne. Alçak siper bel hizasında, yüksek siper insanı tamamen gizler."),
        new LDGlossaryEntry(Catisma, "Siper zinciri", "Birbirinden 3–6 m arayla dizilmiş siperler. Düşman siperden sipere sıçrayarak ilerleyebilir."),
        new LDGlossaryEntry(Catisma, "Döngü (loop)", "Bir bloğun etrafında tam tur atılabilen yol. Flank ancak böyle bir yol varsa mümkün olur."),
        new LDGlossaryEntry(Catisma, "Flank", "Düşmanın yandan dolanıp seni kuşatması."),
        new LDGlossaryEntry(Catisma, "Görüş hattı (sightline)", "Bir noktadan neyin görülebildiği."),
        new LDGlossaryEntry(Catisma, "Boğaz (choke point)", "Herkesin geçmek zorunda olduğu dar geçit. Savunması kolay, saldırması zordur; az ve bilinçli kullanılır."),
        new LDGlossaryEntry(Catisma, "Yükseklik avantajı", "Yüksekte duranın aşağıyı daha iyi görmesi ve vurması. Platform ve balkonlarla kurulur, ulaşılabilir olmalıdır."),
        new LDGlossaryEntry(Catisma, "Maruziyet", "Bir noktanın düşmana ne kadar açık olduğu. Açık alanlar tehlikeli, siper arkaları güvenlidir."),
        new LDGlossaryEntry(Catisma, "Spawn / giriş", "Oyuncunun ya da düşmanın oyuna girdiği nokta. Play'e basınca oyuncu ScaleRef'in yerinde başlar."),
        new LDGlossaryEntry(Catisma, "Lento", "Kapı boşluğunun üstündeki duvar parçası."),
        new LDGlossaryEntry(Catisma, "Dikeylik", "Level'ın katlar, platformlar ve merdivenlerle yükseklik kazanması. Çatışmaya yeni açılar ekler."),
        new LDGlossaryEntry(Catisma, "Merdiven eğimi", "Merdiven ya da rampanın açısı. 35°'ye kadar rahat; NavMesh 45°'den dik yüzeyde yürüyemez."),
        new LDGlossaryEntry(Catisma, "Çatışma alanı", "Çatışmanın geçtiği bölge. Düşman ve oyuncu için seçenekler (siper, rota, yükseklik) dengeli olmalıdır."),

        new LDGlossaryEntry(YapayZeka, "GOAP", "Hedef odaklı eylem planlama. F.E.A.R.'daki düşmanlar 'siper al', 'flank yap' gibi eylemleri duruma göre kendisi planlar."),
        new LDGlossaryEntry(YapayZeka, "Siper noktası", "Yapay zekânın saklanmak için kullandığı işaretli konum. Hangi yönden koruduğunu bilir."),
        new LDGlossaryEntry(YapayZeka, "Pusu noktası", "Düşmanın oyuncuyu beklediği, oyuncunun geleceği yöne bakan saklı konum."),
        new LDGlossaryEntry(YapayZeka, "NavMesh", "Yapay zekânın 'nereye yürüyebilirim' haritası."),
        new LDGlossaryEntry(YapayZeka, "Bake", "Unity'nin bu haritayı zeminden hesaplaması. Parçaları değiştirince yeniden bake et."),
        new LDGlossaryEntry(YapayZeka, "Agent", "NavMesh üstünde yürüyen yapay zekâ karakteri. Yarıçapı (0,5 m) dar geçitleri belirler."),
        new LDGlossaryEntry(YapayZeka, "Rota", "Düşmanın bir noktadan ötekine NavMesh üstünde izlediği yol."),
        new LDGlossaryEntry(YapayZeka, "Takım davranışı", "Düşmanların birlikte hareket etmesi: biri bastırırken öbürü ilerler ya da yandan dolanır."),
        new LDGlossaryEntry(YapayZeka, "Bastırma ateşi", "Oyuncuyu siperde tutmak için atılan ateş; bu sırada başka düşman pozisyon değiştirir."),
        new LDGlossaryEntry(YapayZeka, "Algı", "Yapay zekânın oyuncuyu görmesi ve duyması. Görüş açısı, mesafe ve engeller belirler."),
        new LDGlossaryEntry(YapayZeka, "Konuşma (bark)", "Düşmanın 'Sol taraftan dolanıyorum!' gibi seslenmesi. Oyuncu yapay zekânın planını böyle anlar."),

        new LDGlossaryEntry(Unity, "ProBuilder", "Unity içinde mesh modellemeye yarayan araç. Greybox'ı bununla kuruyoruz."),
        new LDGlossaryEntry(Unity, "Extrude", "Bir yüzü ya da kenarı dışarı çekerek yeni geometri üretmek."),
        new LDGlossaryEntry(Unity, "Edge loop", "Bir nesnenin etrafını saran kenar halkası. Yüzü bölmek, kapı boşluğu açmak için eklenir."),
        new LDGlossaryEntry(Unity, "Yüz / kenar / köşe", "Mesh'in parçaları (face / edge / vertex). ProBuilder'da bunları ayrı ayrı seçip düzenlersin."),
        new LDGlossaryEntry(Unity, "Normal", "Bir yüzün hangi yöne baktığı. Ters normal yüzü içten görünmez yapar."),
        new LDGlossaryEntry(Unity, "Collider", "Fizik için nesnenin çarpışma şekli. Collider'ı olmayan nesneden mermi ve oyuncu geçer."),
        new LDGlossaryEntry(Unity, "Prefab", "Tekrar kullanılabilen hazır nesne kalıbı. Kalıbı değiştirince bütün kopyalar değişir."),
        new LDGlossaryEntry(Unity, "Scene / Hierarchy / Inspector", "Sahne görünümü, sahnedeki nesnelerin listesi ve seçili nesnenin ayarları."),
        new LDGlossaryEntry(Unity, "NavMesh Surface", "NavMesh'i bake eden bileşen. Boş bir nesneye eklenir, Bake düğmesi ondadır."),
        new LDGlossaryEntry(Unity, "NavMesh Modifier", "Bir nesneyi bake'e dahil etmeyen ya da alan türünü değiştiren bileşen. Hayaletler ve ScaleRef bununla dışarıda tutulur."),
        new LDGlossaryEntry(Unity, "Play modu", "Oyunu editörde çalıştırma. Play'deyken yapılan değişiklikler Play bitince geri alınır.")
    };

    /// <summary>Entries whose term or meaning contains the text (Turkish case rules); everything for blank text.</summary>
    public static IEnumerable<LDGlossaryEntry> Search(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Entries;
        string needle = text.Trim().ToLower(Turkish);
        return Entries.Where(e => e.Term.ToLower(Turkish).Contains(needle) || e.Meaning.ToLower(Turkish).Contains(needle));
    }
}
