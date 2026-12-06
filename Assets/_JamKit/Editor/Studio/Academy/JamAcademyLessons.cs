using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Step-by-step interactive onboarding lessons, live automatic checks, mini-quizzes and a shared
/// cross-discipline glossary for the 5 non-LD jam roles (mirroring LDLessonWindow's teaching model).
/// </summary>
public static class JamAcademyLessons
{
    public sealed class CheckResult
    {
        public bool Passed;
        public string Note;
        public static CheckResult Ok(string note) => new CheckResult { Passed = true, Note = note };
        public static CheckResult Fail(string note) => new CheckResult { Passed = false, Note = note };
    }

    public sealed class Step
    {
        public string Title;
        public string What;
        public string Why;
        public string ActionLabel;
        public Action Action;
        public Func<CheckResult> AutoCheck;
    }

    public sealed class QuizQuestion
    {
        public string Question;
        public string[] Options;
        public int Correct;
        public string Explanation;
    }

    public sealed class Track
    {
        public string Id;
        public string RoleTitle;
        public string Summary;
        public Step[] Steps;
        public QuizQuestion[] Quiz;
    }

    public sealed class GlossaryTerm
    {
        public string Discipline;
        public string Term;
        public string Meaning;
    }

    private static Track[] cachedTracks;

    public static Track[] AllTracks => cachedTracks ??= BuildTracks();

    public static readonly GlossaryTerm[] Glossary =
    {
        new GlossaryTerm { Discipline = "Ses", Term = "SoundCue (Ses Tanımı)", Meaning = "Klip varyasyonları, rastgele perde/ses düzeyi, bekleme ve 2B/3B ayarını tutan ScriptableObject. Kod yalnız Cue'yu bilir; klibi değiştirmek kodu bozmaz." },
        new GlossaryTerm { Discipline = "Ses", Term = "AudioMixer & Ducking", Meaning = "Master → Music / SFX / Ambient / UI grupları. Ayarlar menüsü ses düzeyini buradan kısar; önemli efektlerde müzik kısa süreliğine alçalır." },
        new GlossaryTerm { Discipline = "Ses", Term = "Tepe Normalizasyonu (dB)", Meaning = "Bir ses dosyasının en yüksek noktasını -1 dB gibi ortak bir tavan değere getirir; bazı seslerin aşırı kısık ya da patlak çıkmasını engeller." },
        new GlossaryTerm { Discipline = "Ses", Term = "Katmanlı Müzik (MusicSet)", Meaning = "Aynı tempo ve aynı uzunluktaki 3 döngü (Zemin/Gerilim/Çatışma) senkron çalar; düşman durumuna göre katmanlar yumuşakça açılır." },
        new GlossaryTerm { Discipline = "Ses", Term = "SurfaceAudio (Yüzey Sesi)", Meaning = "Zemin malzemesinin adından (ör. M_LVL_Metal) veya Surface bileşeninden adım ve mermi isabet sesini otomatik seçer." },
        new GlossaryTerm { Discipline = "Sanat", Term = "Palet (PAL_) ve Jam/Matte", Meaning = "Oyunun tek renk anayasası. Tüm modeller Jam/Matte shader'ı ve palet malzemelerini kullanınca farklı kaynaklı varlıklar tek oyun gibi görünür." },
        new GlossaryTerm { Discipline = "Sanat", Term = "Bayer 4×4 Dither", Meaning = "Renk sayısını palete indirgerken oluşan bantlaşmayı estetik nokta deseniyle yumuşatan stilize geçiş yöntemi." },
        new GlossaryTerm { Discipline = "Sanat", Term = "Seamless Tile (Döşenebilir Doku)", Meaning = "Kenarları birbirine ek yeri bırakmadan tekrar eden doku; duvar ve zeminlerde tekrar izi görünmez." },
        new GlossaryTerm { Discipline = "Sanat", Term = "AI Slop", Meaning = "Ham hâliyle oyuna atılmış, paletsiz, tutarsız ışıklı veya varsayılan malzemeli varlıklar. Doku İşleyici ve Slop Denetimi bunu engeller." },
        new GlossaryTerm { Discipline = "UI", Term = "WCAG 2.1 Kontrast Oranı", Meaning = "Metin ile arka plan arasındaki okunabilirlik ölçüsü. Normal metin için en az 4,5:1 (AA), büyük başlık/yüksek erişilebilirlik için 7:1 (AAA)." },
        new GlossaryTerm { Discipline = "UI", Term = "TMP Font Atlas & Türkçe Karakter", Meaning = "TextMeshPro yazı tipleri ç, ğ, ı, ö, ş, ü karakterlerini atlasında barındırmazsa ekranda boş kare (□) görünür." },
        new GlossaryTerm { Discipline = "UI", Term = "InputSystemUIInputModule", Meaning = "Yeni Input System kullanan projelerde uGUI düğmelerinin tıklanması için EventSystem'de bulunması zorunlu modül." },
        new GlossaryTerm { Discipline = "Oynanış", Term = "TTK (Time To Kill)", Meaning = "Bir silahın belirli candaki bir düşmanı öldürmesi için gereken saniye (şarjör değişimi dahil). Çatışma temposunu belirler." },
        new GlossaryTerm { Discipline = "Oynanış", Term = "GameSignal (Sinyal Kanalı)", Meaning = "Sahne nesnelerini koda dokunmadan birbirine bağlayan olay dosyası (ör. Arena temizlenince kapı açılsın ve görev ilerlesin)." },
        new GlossaryTerm { Discipline = "Oynanış", Term = "AttackTokens", Meaning = "Aynı anda en fazla N (varsayılan 2) düşmanın oyuncuya ateş etmesini sağlayan adalet mekanizması (F.E.A.R. tarzı)." },
        new GlossaryTerm { Discipline = "Oynanış", Term = "Coyote Time & Jump Buffer", Meaning = "Kenardan düştükten hemen sonra (0,12 sn) ve yere değmeden hemen önce basılan zıplamayı kabul ederek oyuncuya adil his verir." },
        new GlossaryTerm { Discipline = "QA / Git", Term = "EditorOnly Etiketi Tuzağı", Meaning = "Unity'de 'EditorOnly' etiketli nesneler build alınırken silinir. Tetik hacmi veya kapı bu etikette kalırsa oyun build'de kırılır." },
        new GlossaryTerm { Discipline = "QA / Git", Term = ".meta Dosyası", Meaning = "Unity'nin her dosya için ürettiği GUID kimliği. Dosyayı .meta'sız commit etmek başka bilgisayarda 'Missing Script/Prefab' hatasına yol açar." },
        new GlossaryTerm { Discipline = "QA / Git", Term = "F8 Hata Bildirici", Meaning = "Oyunda F8'e basınca ekran görüntüsü, sahne, XYZ konum ve son konsol hatasını otomatik olarak Documents/Jam/Hata_Listesi.md'ye yazar." },
    };

    private static Track[] BuildTracks() => new[]
    {
        // 1. AUDIO & MUSIC
        new Track
        {
            Id = "audio",
            RoleTitle = "1. Ses ve Müzik Sorumlusu",
            Summary = "Yer tutucu sesleri temizleme, A6 toplu WAV işleme, katmanlı müzik senkronu ve yüzey sesleri.",
            Steps = new[]
            {
                new Step
                {
                    Title = "Ses temelinin (Mixer + Cue) hazır olduğunu doğrula",
                    What = "JamKit_Mixer ve Resources/JamKitAudioConfig varlıklarının projede kurulu olduğunu kontrol et.",
                    Why = "Oyundaki ayarlar menüsü ses kaydırıcıları doğrudan bu Mixer'ın Master/Music/SFX/Ambient/UI gruplarını sürer.",
                    ActionLabel = "Ses Stüdyosu'nu Aç",
                    Action = () => JamAudioStudioWindow.Open(),
                    AutoCheck = () => AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(JamKitAudioSetup.MixerPath) != null
                        ? CheckResult.Ok("JamKit_Mixer kurulu.")
                        : CheckResult.Fail("JamKit_Mixer yok: Tools → Hadebameyi → Kurulum → Ses temelini kur."),
                },
                new Step
                {
                    Title = "Kendi ses dosyalarını _Game/Audio altına ekle ve A6'dan geçir",
                    What = "SFX_<Kategori>_<Ad>.wav dosyalarını Assets/_Game/Audio/SFX içine koy; Ses Stüdyosu → Toplu İşleyici (A6) ile normalize et, sessizliği kırp ve 5 ms kenar solması uygula.",
                    Why = "Ham AI ve kayıt seslerinde başta gecikme (sessizlik), tıkırtı ve tutarsız ses düzeyi olur. A6 bunları tek tıkla temizler.",
                    ActionLabel = "Ses Stüdyosu → Toplu İşleyici",
                    Action = () => JamAudioStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        if (!AssetDatabase.IsValidFolder("Assets/_Game/Audio"))
                            return CheckResult.Fail("Assets/_Game/Audio klasörü yok.");
                        int count = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Audio" }).Length;
                        return count > 0
                            ? CheckResult.Ok($"Assets/_Game/Audio altında {count} ses klibi bulunuyor.")
                            : CheckResult.Fail("Henüz _Game/Audio altında kendi klibin yok. SFX Lab ile veya dışarıdan WAV ekleyebilirsin.");
                    },
                },
                new Step
                {
                    Title = "Katmanlı Müzik Seti (MSET_) senkronunu kontrol et",
                    What = "Ses Stüdyosu → Müzik & Yüzeyler sekmesinde tüm Müzik Setlerinin 'SENKRON' yeşil rozeti aldığını gör.",
                    Why = "Müzik Yönetmeni tüm katmanları aynı anda çalar; 0,1 saniyelik uzunluk farkı bile döngü tekrarlandıkça ritmi kaydırır.",
                    ActionLabel = "Müzik & Yüzeyler Sekmesine Bak",
                    Action = () => JamAudioStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        string[] guids = AssetDatabase.FindAssets("t:MusicSet");
                        if (guids.Length == 0) return CheckResult.Fail("Projede hiç MusicSet yok.");
                        foreach (string g in guids)
                        {
                            var set = AssetDatabase.LoadAssetAtPath<MusicSet>(AssetDatabase.GUIDToAssetPath(g));
                            if (!JamAudioStudioWindow.IsMusicSetSynced(set, out string msg))
                                return CheckResult.Fail($"{set.name}: {msg}");
                        }
                        return CheckResult.Ok($"Tüm Müzik Setleri ({guids.Length}) senkron.");
                    },
                },
                new Step
                {
                    Title = "Yüzey seslerinin (SurfaceAudio) etkin olduğunu doğrula",
                    What = "Beton, metal, ahşap, çim, su ve yumuşak yüzey eşlemelerini kontrol et; kendi malzeme adını kutuda test et.",
                    Why = "Level designer yeni bir malzeme adı koyduğunda adım ve mermi isabet sesi kod yazmadan doğru tınlar.",
                    ActionLabel = "SFX Lab'ı Aç",
                    Action = () => SfxLabWindow.Open(),
                    AutoCheck = () => SurfaceAudio.Active != null && SurfaceAudio.Active.entries.Length >= 6
                        ? CheckResult.Ok("JamKitSurfaces 6 yüzey türüyle hazır.")
                        : CheckResult.Fail("Resources/JamKitSurfaces eksik."),
                },
            },
            Quiz = new[]
            {
                new QuizQuestion
                {
                    Question = "Bir silahın atış sesini yer tutucudan gerçek sese çevirmenin en temiz yolu nedir?",
                    Options = new[]
                    {
                        "WeaponData kodunu değiştirip yeni WAV yolunu yazmak",
                        "İlgili SoundCue (Cue_) dosyasının klip listesini değiştirmek",
                        "Sahnedeki her düşmana ayrı AudioSource eklemek",
                    },
                    Correct = 1,
                    Explanation = "Kod ve sahneler yalnız SoundCue'yu referans alır; klibi Cue içinde değiştirince bütün oyun anında güncellenir.",
                },
                new QuizQuestion
                {
                    Question = "3B bir SFX klibi için en doğru Import ayarı hangisidir?",
                    Options = new[] { "Stereo + Streaming", "Force To Mono + kısa klipte DecompressOnLoad", "5.1 Surround + yüksek gecikme" },
                    Correct = 1,
                    Explanation = "Unity 3B konumsal sesleri tek kanaldan hesaplar; kısa SFX'lerde Mono + DecompressOnLoad sıfır gecikme sağlar.",
                },
            },
        },

        // 2. ART & LOOK
        new Track
        {
            Id = "art",
            RoleTitle = "2. Görsel ve Sanat Sorumlusu",
            Summary = "Tek renk paleti, Sanat Kılavuzu, AI dokularını palete indirgeme (A9), model düzeltme (A10) ve slop temizliği.",
            Steps = new[]
            {
                new Step
                {
                    Title = "Tema için etkin Palet (PAL_) seç ve malzemeleri üret",
                    What = "Sanat Stüdyosu → Palet & Tema sekmesinde tema paletini klonla ve 'Tümünü Senkronla'ya bas.",
                    Why = "Malzemeler, HUD, Menüler ve VFX aynı paletten beslenir; oyunun ilk saatten sanat yönetimi oturur.",
                    ActionLabel = "Sanat Stüdyosu'nu Aç",
                    Action = () => JamArtStudioWindow.Open(),
                    AutoCheck = () => Palette.Active != null
                        ? CheckResult.Ok($"Etkin palet: {Palette.Active.name}")
                        : CheckResult.Fail("Etkin palet atanmamış!"),
                },
                new Step
                {
                    Title = "3 satırlık Sanat Kılavuzu'nu üret (Sanat_Kilavuzu.md)",
                    What = "Paletin stil ve ışık hikâyesi cümlelerini doldurup 'Sanat Kılavuzu (.md) Üret' düğmesine bas.",
                    Why = "Tüm ekip (ve AI araçları) aynı 3 kurala bakarak varlık üretir.",
                    ActionLabel = "Sanat Stüdyosu'nu Aç",
                    Action = () => JamArtStudioWindow.Open(),
                    AutoCheck = () => File.Exists(JamSlopAuditor.ArtBibleFullPath)
                        ? CheckResult.Ok("Documents/Jam/Sanat_Kilavuzu.md mevcut.")
                        : CheckResult.Fail("Documents/Jam/Sanat_Kilavuzu.md henüz üretilmemiş."),
                },
                new Step
                {
                    Title = "Aktif sahnedeki görsel slop ve Default-Material'ı temizle",
                    What = "Sanat Stüdyosu → Palet & Tema'dan 'Palet Temasını Sahneye Uygula' (A3) ve Slop Denetimi'ni (A13) kontrol et.",
                    Why = "Default-Material ve varsayılan gökyüzü, jam jüri gözünde oyunun bitmemiş görünmesinin 1 numaralı sebebidir.",
                    ActionLabel = "Sanat Stüdyosu → Slop Denetimi",
                    Action = () => JamArtStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        List<JamSlopAuditor.Finding> findings = JamSlopAuditor.ScanActiveSceneAndArt();
                        int errs = findings.Count(f => f.Severity == MessageType.Error);
                        return errs == 0
                            ? CheckResult.Ok($"Aktif sahnede kritik slop hatası yok ({findings.Count} uyarı).")
                            : CheckResult.Fail($"Aktif sahnede {errs} kritik görsel slop hatası var.");
                    },
                },
                new Step
                {
                    Title = "AI ile üretilen varlıkları Doku İşleyici'den geçirip kaydet",
                    What = "Ham AI görsellerini Doku İşleyici (A9) ile palete indirge, döşenebilir yap ve AI Varlık Kaydı'na (A13) ekle.",
                    Why = "Hem şeffaf jam beyanı hazır olur hem de yapay zekâ dokuları oyunun sanat diliyle birebir uyuşur.",
                    ActionLabel = "Prop Atölyesi'ni Aç (A11)",
                    Action = () => EditorApplication.ExecuteMenuItem("Tools/Hadebameyi/Stüdyolar/Kodsuz Prop Atölyesi (A11)"),
                    AutoCheck = () => File.Exists(JamSlopAuditor.AiLogFullPath)
                        ? CheckResult.Ok($"AI Varlık Kaydı aktif ({JamSlopAuditor.LoadAiLog().Count} kayıt).")
                        : CheckResult.Fail("Henüz AI Varlık Kaydı yok (AI görsel kullanıyorsan Slop & AI Kaydı sekmesinden ekle)."),
                },
            },
            Quiz = new[]
            {
                new QuizQuestion
                {
                    Question = "Bir AI dokusu sahneye doğrudan konursa neden 'slop' gibi görünür?",
                    Options = new[]
                    {
                        "Unity PNG okuyamadığı için",
                        "Farklı renk gamı, çözünürlük yoğunluğu ve görünür döşeme ek yerleri sahnenin geri kalanıyla çatıştığı için",
                        "Sadece boyutu küçük olduğu için",
                    },
                    Correct = 1,
                    Explanation = "Doku İşleyici (A9) dokuyu palet renklerine indirgeyip döşenebilir ve tutarlı çözünürlükte yaparak bu kopukluğu giderir.",
                },
            },
        },

        // 3. UI & ACCESSIBILITY
        new Track
        {
            Id = "ui",
            RoleTitle = "3. Arayüz (UI) Sorumlusu",
            Summary = "Kontrast okunabilirliği, Türkçe karakterli TMP yazı tipleri, HUD/Menü prefab'ları ve hazır ekranlar.",
            Steps = new[]
            {
                new Step
                {
                    Title = "UI metin / panel kontrastını WCAG AA (≥ 4,5:1) üstünde tut",
                    What = "UI Stüdyosu → Tema, Kontrast & Yazı Tipi sekmesinde Yazı/Panel kontrast oranını kontrol et.",
                    Why = "Karanlık sahnelerde veya farklı monitörlerde düşük kontrastlı HUD yazıları okunmaz.",
                    ActionLabel = "UI Stüdyosu'nu Aç",
                    Action = () => JamUiStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        Palette p = Palette.Active;
                        if (p == null) return CheckResult.Fail("Etkin palet yok.");
                        Color panel = JamStudioStyle.CompositeOver(p.uiPanel, new Color(0.18f, 0.2f, 0.22f, 1f));
                        float ratio = JamStudioStyle.ContrastRatio(p.uiText, panel);
                        return ratio >= 4.5f
                            ? CheckResult.Ok($"Yazı/Panel kontrastı {ratio:0.1}:1 (AA geçti).")
                            : CheckResult.Fail($"Yazı/Panel kontrastı düşük ({ratio:0.1}:1 < 4,5:1).");
                    },
                },
                new Step
                {
                    Title = "Varsayılan TMP yazı tipinde Türkçe harfleri doğrula",
                    What = "çğıöşüÇĞİÖŞÜ harflerinin tamamının etkin TMP yazı tipinde bulunduğunu test et.",
                    Why = "Tek bir eksik 'ğ' veya 'ş' bile başlık ekranında ve görev satırında boş kutu (□) olarak görünür.",
                    ActionLabel = "UI Stüdyosu'nda Test Et",
                    Action = () => JamUiStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        TMP_FontAsset f = TMP_Settings.defaultFontAsset;
                        if (f == null) return CheckResult.Fail("Varsayılan TMP yazı tipi yok.");
                        string missing = JamUiStudioWindow.FindMissingTurkishChars(f);
                        return string.IsNullOrEmpty(missing)
                            ? CheckResult.Ok($"'{f.name}' tüm Türkçe harfleri destekliyor.")
                            : CheckResult.Fail($"'{f.name}' içinde eksik Türkçe harfler: {missing}");
                    },
                },
                new Step
                {
                    Title = "EventSystem'de InputSystemUIInputModule olduğunu doğrula",
                    What = "Sahnedeki EventSystem bileşeninin yeni Input System UI modülünü kullandığını kontrol et.",
                    Why = "Unity'nin eski StandaloneInputModule bileşeni bu projede çalışmaz; düğmelere basılamaz.",
                    ActionLabel = "Arayüz Denetimi'ni Çalıştır",
                    Action = () => JamUiStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        EventSystem[] all = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                        if (all.Length == 0) return CheckResult.Fail("Aktif sahnede EventSystem yok.");
                        return all.All(e => e.GetComponent<InputSystemUIInputModule>() != null)
                            ? CheckResult.Ok("EventSystem yeni Input System ile uyumlu.")
                            : CheckResult.Fail("EventSystem'de InputSystemUIInputModule eksik!");
                    },
                },
            },
            Quiz = new[]
            {
                new QuizQuestion
                {
                    Question = "Etkin paletin UI renklerini değiştirdikten sonra HUD ve Menü prefab'larını güncellemek için ne yapılır?",
                    Options = new[]
                    {
                        "Her metnin rengini sahnede tek tek elle boyamak",
                        "UI Stüdyosu'ndan HUD ve Menü Prefab'ını Yeniden Kur düğmesine basmak",
                        "Unity'yi kapatıp açmak",
                    },
                    Correct = 1,
                    Explanation = "UI_HUD ve UI_Menus koddan palet renkleriyle kurulduğu için tek tıkla tutarlı biçimde yenilenir.",
                },
            },
        },

        // 4. GAME DEV & DESIGN
        new Track
        {
            Id = "design",
            RoleTitle = "4. Game Dev ve Oynanış Tasarımcısı",
            Summary = "Silah TTK dengesi, kodsuz düşman üretimi, oyuncu ölçü uyumu ve sinyal/bulmaca bağlantıları.",
            Steps = new[]
            {
                new Step
                {
                    Title = "Oyuncu hareket ölçülerinin Prefab Kütüphanesi ile uyumunu kontrol et",
                    What = "Oynanış Stüdyosu → Oyuncu Hissi sekmesinde 1 m bloğa çıkma ve 1,1 m tünele sığma rozetlerinin yeşil olduğunu gör.",
                    Why = "Level designer 1 m blok ve 1,1 m havalandırma tüneli koyduğunda oyuncu takılmamalı.",
                    ActionLabel = "Oynanış Stüdyosu'nu Aç",
                    Action = () => JamDesignStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        string[] guids = AssetDatabase.FindAssets("t:PlayerData");
                        if (guids.Length == 0) return CheckResult.Fail("PlayerData bulunamadı.");
                        var pd = AssetDatabase.LoadAssetAtPath<PlayerData>(AssetDatabase.GUIDToAssetPath(guids[0]));
                        JamCombatMath.PlayerMetrics m = JamCombatMath.EvaluatePlayer(pd);
                        return m.ClearsLibraryBlock1m && m.FitsLibraryTunnel110cm
                            ? CheckResult.Ok($"Oyuncu ölçüleri uyumlu (koşarak atlama: {m.SprintJumpGapMeters:0.1} m).")
                            : CheckResult.Fail("PlayerData ölçüleri 1 m blok veya 1,1 m tünel standardıyla uyumsuz!");
                    },
                },
                new Step
                {
                    Title = "Silah DPS ve TTK dengesini düşman canlarıyla karşılaştır",
                    What = "Oynanış Stüdyosu → Silah & TTK sekmesinde her silahın her düşmanı kaç saniyede indirdiğini incele.",
                    Why = "Oynamadan önce sayısal aşırı güçlü veya aşırı zayıf silahları anında yakalarsın.",
                    ActionLabel = "Silah & TTK Matrisi'ni Aç",
                    Action = () => JamDesignStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        int w = AssetDatabase.FindAssets("t:WeaponData").Length;
                        int e = AssetDatabase.FindAssets("t:EnemyData").Length;
                        return w > 0 && e > 0
                            ? CheckResult.Ok($"{w} silah ve {e} düşman profili karşılaştırmaya hazır.")
                            : CheckResult.Fail("Silah veya düşman verisi eksik.");
                    },
                },
                new Step
                {
                    Title = "Sahnedeki Sinyal ve UnityEvent bağlantılarında kırık hedef olmadığını doğrula",
                    What = "Oynanış Stüdyosu → Sinyal & Şablonlar sekmesinde bağlantı haritasını tara.",
                    Why = "Silinen bir nesneye bakan kırık UnityEvent oyunda sessizce başarısız olur ve bulmacayı kilitler.",
                    ActionLabel = "Sinyal Haritası'nı Aç",
                    Action = () => JamDesignStudioWindow.Open(),
                    AutoCheck = () =>
                    {
                        JamWiringAnalyzer.Report r = JamWiringAnalyzer.AnalyzeActiveScene();
                        int errs = r.Problems.Count(p => p.Severity == MessageType.Error);
                        return errs == 0
                            ? CheckResult.Ok($"Kırık olay yok ({r.Signals.Count} sinyal, {r.PersistentEventCount} kalıcı olay).")
                            : CheckResult.Fail($"Sahnede {errs} kırık olay / eksik görev bağlantısı var!");
                    },
                },
            },
            Quiz = new[]
            {
                new QuizQuestion
                {
                    Question = "Kod yazmadan '2 pil yuvası dolunca kapı açılsın' bulmacası hangi bileşenlerle kurulur?",
                    Options = new[]
                    {
                        "2× Taşınabilir + 2× Yuva → Sayaç (target=2) → Kapı.Unlock & Open",
                        "Yalnız Rigidbody ekleyerek",
                        "Her karede FindObjectsOfType çağıran yeni bir Update scripti yazarak",
                    },
                    Correct = 0,
                    Explanation = "Oynanış Stüdyosu → Sinyal & Şablonlar sekmesindeki '2 Pil Yuvası Bulmacası' bunu tek tıkla kurar.",
                },
            },
        },

        // 5. ROOKIE / QA / ITCH
        new Track
        {
            Id = "qa",
            RoleTitle = "5. Çaylak, Oyun Testi (QA) ve İtch.io Teslimi",
            Summary = "Kişisel Sandbox sahnesi, F8 hata bildirimi, Sahne Doğrulayıcı (A4) ve itch.io kapak/metin hazırlığı.",
            Steps = new[]
            {
                new Step
                {
                    Title = "Kendi Sandbox_<Isim> sahneni açmayı öğren",
                    What = "Tools → Hadebameyi → Yeni level sahnesi ile 'Kişisel deneme (Sandbox)' işaretli bir sahne oluştur.",
                    Why = "Başkasının ana sahnesinde çakışma çıkarmadan mekanikleri ve prefab'ları güvenle denersin.",
                    ActionLabel = "Yeni Level Sihirbazı'nı Aç",
                    Action = () => EditorApplication.ExecuteMenuItem("Tools/Hadebameyi/Yeni level sahnesi"),
                    AutoCheck = () => AssetDatabase.IsValidFolder("Assets/_Game/Scenes/Sandbox")
                        ? CheckResult.Ok("Assets/_Game/Scenes/Sandbox klasörü hazır.")
                        : CheckResult.Fail("Sandbox klasörü bulunamadı."),
                },
                new Step
                {
                    Title = "Sahne Doğrulayıcı (A4) ile aktif sahneyi hatasız geçir",
                    What = "Jam Merkezi → Sahne Doğrulayıcı sekmesinde 'Aktif Sahneyi Doğrula'ya bas; kırmızı HATA sayısını 0'a indir.",
                    Why = "Unutulan PlayerSpawn, EditorOnly tuzağı veya kayıp script build alınmadan yakalanır.",
                    ActionLabel = "Sahne Doğrulayıcı'yı Aç",
                    Action = () => JamHubWindow.OpenValidator(),
                    AutoCheck = () =>
                    {
                        JamSceneValidator.Report r = JamSceneValidator.ValidateActiveScene(false, false);
                        return r.ErrorCount == 0
                            ? CheckResult.Ok($"'{r.SceneName}' temel doğrulamadan 0 hatayla geçti ({r.WarningCount} uyarı).")
                            : CheckResult.Fail($"'{r.SceneName}' içinde {r.ErrorCount} hata var.");
                    },
                },
                new Step
                {
                    Title = "Hata Panosu (Documents/Jam/Hata_Listesi.md) akışını doğrula",
                    What = "Oyun sırasında F8 ile hata kaydet, Jam Merkezi → Hata Panosu'nda 'Konuma Git' ile sahnede hatanın XYZ noktasına uç.",
                    Why = "Ekip hatayı 'bir yerde takıldım' diye aramak yerine tam ekran görüntüsü ve koordinatla saniyeler içinde çözer.",
                    ActionLabel = "Jam Merkezi → Hata Panosu",
                    Action = () => JamHubWindow.OpenHub(),
                    AutoCheck = () => File.Exists(JamBugBoard.FullPath)
                        ? CheckResult.Ok("Documents/Jam/Hata_Listesi.md hazır.")
                        : CheckResult.Fail("Documents/Jam/Hata_Listesi.md bulunamadı."),
                },
            },
            Quiz = new[]
            {
                new QuizQuestion
                {
                    Question = "Bir sahnedeki Tetik Hacmi (TriggerVolume) üzerinde yanlışlıkla 'EditorOnly' etiketi kalırsa ne olur?",
                    Options = new[]
                    {
                        "Hiçbir şey olmaz, sadece rengi değişir",
                        "Windows/WebGL build alınırken nesne tamamen silinir ve oyun kırılır",
                        "Sadece ses çalmaz",
                    },
                    Correct = 1,
                    Explanation = "Unity build sırasında EditorOnly nesneleri dışlar. Sahne Doğrulayıcı (A4) bunu otomatik yakalar ve tek tıkla düzeltir.",
                },
            },
        },
    };
}
