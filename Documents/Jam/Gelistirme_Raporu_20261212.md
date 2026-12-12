# Geliştirme raporu — 12 Aralık 2026

Halil bilgisayar başında değilken Claude tarafından yapıldı. Bütün iş `halil/gelistirme` dalında (5 commit). Dal GitHub'a push'landı, **main'e alınmadı**.

## 1. Benzer oyunlardan çıkarılanlar

Hadebameyi kısa, taktik ve zor bir roguelike FPS. Benzer oyunlara ve tasarım yazılarına baktım:

| Oyun | Ondan aldığımız fikir |
|---|---|
| **Roboquest** | Koşu içinde yükselen yetenekler. Koşular arası kalıcı ilerleme (üs yükseltmeleri). Bölüm ilerledikçe sertleşen düşmanlar. |
| **Gunfire Reborn** | Nadirlik dereceli ödüller. Her koşuda başka bir "yapı" kurabilme. |
| **Deadlink** | Koşu boyunca toplanan rastgele yükseltmeler. Hızlı, saldırgan çatışma. |
| **Hades** | Ödülün nadirliği renkle gösterilir. Aynı yükseltme tekrar alınınca kademesi artar (II, III). |
| **Curse of the Dead Gods** | Lanetler: oyunu zorlaştıran ama güçlü bir şey veren seçimler. |
| **Slay the Spire** | Elit düşman = daha çok risk, daha iyi ödül. |
| **Trepang2 / F.E.A.R.** | Yavaş çekim (refleks), kayma ve tekmeyle sert yakın dövüş. |
| Tasarım yazıları | Koşu sonu ekranı neden kaybettiğini ve ne kadar ilerlediğini bir bakışta göstermeli. Yeniden deneme hızlı olmalı. Kısa ve başarısız koşu bile oyuncuyu ilerletmeli. |

## 2. Eklenenler

### 2.1 Kart sistemi: nadirlik, kademe, lanet
Bölüm sonu kart havuzu 4 karttan 20 karta çıktı.

| Nadirlik | Kartlar |
|---|---|
| **Sıradan** (gri) | +30 mermi, +25 can, +%15 hasar, +2 el bombası, Geniş cep (+1 ilk yardım taşıma ve 1 çanta), Hızlı eller (doldurma %20 kısa), Hafif adım (hız +%8) |
| **Nadir** (mavi) | Seri tetik (atış hızı +%15), Keskin göz (kafa vuruşu +%35), Kan emici (öldürme başına 6 can), Kevlar (alınan hasar −%12), Uzun refleks, Kasap (bıçak +%60), Yağmacı (öldürmede çeyrek şarjör mermi) |
| **Efsane** (turuncu) | Zincirleme (öldürülen düşman %30 olasılıkla patlar, sana zarar vermez), İkinci şans (ölümcül darbeden bir kez yarı canla kalkarsın), Adrenalin (can %35'in altındayken +%40 hasar, refleks iki kat hızlı dolar) |
| **Lanet** (kırmızı) | Cam top (+%40 hasar, −35 en yüksek can), Hırs (her kart ekranında bir kart fazla, düşmanlar %15 daha canlı), Kana susamış (öldürme başına 10 can, ama can yenilenmez ve ilk yardım 20 verir) |

- Aynı kart tekrar alınınca kademesi artar (örneğin "Kan emici II"). Her kartın bir üst sınırı var.
- Efsane kart olasılığı bölüm ilerledikçe artar.
- 2. bölümden sonra %30 olasılıkla bir kart lanetli çıkar.
- Kartlar soldan sağa en nadirden lanete doğru dizilir. Ekranın altında o ana kadar seçilen kartlar yazar.
- 4 kart da gösterilebilir; seçim tuşları 1–4.

### 2.2 Elit düşmanlar
- 2. bölümden başlayarak bir düşmanın elit olma olasılığı sırasıyla %12, %20, %28, %35.

| Elit | Özelliği |
|---|---|
| Zırhlı | 2,1 kat can |
| Öfkeli | Daha sert ve daha sık ateş eder, hızlı tepki verir |
| Çevik | 1,4 kat hızlı ve isabetli |
| Patlayan | Öldükten 1,1 sn sonra patlar: 4 m çapında 70 hasar |

- Başlarının üstünde renkli bir elmas ve adı yazar. Üstlerinde aynı renkte bir ışık da var.
- Ölünce ilk yardım çantası (%40) ya da cephane bırakırlar.

### 2.3 Patron
- Her 3 bölümde bir (3., 6., 9.) son odaya mor işaretli bir patron gelir. Model `Enemy_Agir`.
- Canı normal düşmanın yaklaşık 9 katı. Daha sert vurur, daha çabuk tepki verir.
- Hedef satırında canı yüzde olarak görünür: "PATRON %63".
- Patron ölmeden oda açılmaz.
- Ölünce ilk yardım ve cephane bırakır, bölüm sonunda bir efsane kart garantilenir.

### 2.4 Bölüm olayları
- 2. bölümden sonra her bölümün %50 olasılıkla bir olayı olur. Olay, bölüm başında ve hedef satırında yazar.

| Olay | Risk | Ödül |
|---|---|---|
| Takviye | Odalara 12 sn sonra ikinci dalga gelir, elitler 1,5 kat sık | Bölüm sonunda bir kart fazla |
| Yıldırım baskını | 4 dakika sayaç (hedef satırında) | Süre bitmeden bölüm bitirilirse efsane kart ve bir kart fazla |
| Kan banyosu | Düşmanlar %25 sert vurur | Her öldürme 5 can |

### 2.5 Refleks (yavaş çekim)
- **X** tuşu, F.E.A.R. tarzı yavaş çekimi açıp kapatır.
- Dünya %35 hıza iner. Oyuncu görece daha hızlı kalır (1,6 kat).
- Ekran soluklaşır: renk kaybı, kenar kararması, hafif renk kayması.
- Gösterge 5 gerçek saniye yeter. Kendiliğinden 45 sn'de dolar; her öldürme %12 doldurur.
- HUD'da can panelinin üstünde "REFLEKS [X]" çubuğu var.
- Yalnız klavyede bağlı; gamepad'de boş tuş kalmadı.

### 2.6 Kayma tekmesi
- Kayarken düşmana çarpınca tekme atılır: 45 hasar ve tam sendeleme. Düşman bir an ateş edemez.
- Vuruşta kısa duraklama, sarsıntı ve isabet işareti var. Oyuncu da çarpınca yavaşlar.
- Her kaymada bir tekme atılabilir.

### 2.7 Rütbe: koşular arası kalıcı ilerleme
- Her koşu puan kazandırır: öldürme +1, kafadan +1, elit +5, geçilen her bölüm +15.
- Puanlar bilgisayarda saklanır.
- 7 rütbe var. Her yeni rütbe bütün yeni koşulara küçük bir başlangıç ödülü ekler:

| Rütbe | Puan | Ödül |
|---|---|---|
| Er | 0 | — |
| Onbaşı | 40 | 1 ilk yardım çantasıyla başla |
| Çavuş | 100 | +1 el bombası |
| Başçavuş | 180 | +%10 hasar |
| Asteğmen | 280 | +15 can |
| Teğmen | 400 | Refleks %25 uzun |
| Yüzbaşı | 550 | Kart ekranlarında bir kart fazla |

### 2.8 Ölüm ekranı ve hızlı yeniden deneme
- Ölüm ekranında şunlar yazar:
  - ulaşılan bölüm ve zorluk;
  - öldürme, kafadan vuruş ve elit sayısı;
  - koşunun toplam süresi;
  - seçilen kartlar;
  - en iyi koşu ya da "YENİ REKOR!";
  - kazanılan rütbe puanı, terfi ve sonraki rütbenin ödülü.
- **R** tuşu hemen yeni bir koşu başlatır. Buton da artık "YENİDEN DENE [R]".

### 2.9 Duraklatma ekranı
ESC menüsünde koşunun durumu yazar: bölüm, olay, öldürmeler, seçilen kartlar ve rütbe.

### 2.10 Ödül akışı
- Bir oda temizlenince son düşmanın düştüğü yerde cephane kutusu çıkar.
- Cepteki ilk yardım çantaları bölümden bölüme taşınır. Önceden her bölümde sıfırlanıyordu.

### 2.11 Düzeltme
Patlama hasarı korkuluk ve raf gibi içbükey çarpıştırıcılarda her patlamada konsola uyarı basıyordu. Düzeltildi.

## 3. Nerede ayarlanır

| Ne | Nerede |
|---|---|
| Kartların değerleri, nadirlik olasılıkları, lanet olasılığı | `Assets/_Game/Scripts/Systems/Roguelike/RoguelikePerks.cs` |
| Elit olasılık tablosu; elit ödül payı; patronun hangi bölümlerde geldiği ve can çarpanı; olay olasılığı; yıldırım süresi | Sahnedeki **Bölüm Yöneticisi** (`RoguelikeLevel`) bileşeni, Inspector'da Türkçe açıklamalı |
| Elit türlerinin can ve hız çarpanları | `RoguelikeElite.cs` |
| Takviyenin gelme süresi | Her **Oda** (`RoguelikeRoom`): `reinforcementDelay` |
| Rütbe eşikleri ve ödülleri | `RoguelikeRank.cs` |
| Refleks: zaman hızı, süre, dolma, oyuncu hızı | Oyuncu prefab'ı `Player_FPS` → **Refleks (Yavaş Çekim)** bileşeni |
| Kayma tekmesi: hasar, menzil, sendeleme | `Player_FPS` → **Kayma Tekmesi** bileşeni |

Rütbe ve rekor `PlayerPrefs`'te tutulur. Anahtarlar: `Roguelike_Rutbe_Puan`, `Roguelike_EnIyi_Bolum`, `Roguelike_EnIyi_Oldurme`. Denemelerde yazdığım değerleri sildim; sıfırdan başlıyorsun.

## 4. Kitte yapılan değişiklikler

Bunlar yalnız roguelike'ı değil, kiti kullanan her sahneyi etkiler. Varsayılan değerlerle hiçbir şey değişmez.

- `PlayerModifiers` (yeni): oyuncunun hasar, atış hızı, doldurma, kafa vuruşu ve bıçak çarpanları. Hepsinin varsayılanı 1.
- `Health`:
  - `IncomingScale`: alınan hasar çarpanı.
  - `ExtraLives` ve `Revived`: ölümcül darbeyi bir kez atlatma.
  - `Kill()` artık hasar azaltmasına rağmen öldürür.
- `PlayerReflex` ve `PlayerSlideKick` (yeni): oyuncu prefab'ına, `PlayerFactory`'ye ve `PlayerSpawn`'a eklendi.
- `GameInput`: `Reflex` eylemi, X tuşu.
- HUD: refleks çubuğu eklendi. Fener pili çubuğu onun üstüne taşındı.
- Menü:
  - `MenuController.EndSummary` ve `PauseSummary`: oyun modunun bitiş ve duraklatma ekranına satır ekleyebilmesi.
  - Bitiş ekranında R ile yeniden dene.
- `PlayerWeapons.ReportKill`: tekmeyle öldürme de oyuncunun öldürmesi sayılır.
- `Damage.Radial`: içbükey mesh düzeltmesi.

`UI_HUD`, `UI_Menus` ve `Player_FPS` prefab'ları kurucu araçlarla yeniden üretildi.

## 5. Denemeler

Hepsi Unity açıkken Play modunda, kodla sürülerek denendi:

- **Refleks:** X ile zaman 0,35'e indi, fizik adımı küçüldü, ekran efekti açıldı. Tekrar X ile normale döndü. Gösterge bitince kendiliğinden kapandı. Düşmanlar ateş ederken 6 sn çatışmada hata çıkmadı.
- **Kartlar:**
  - Kevlar ×2 ile 50 hasar 38,7 olarak geldi.
  - Kan emici öldürmede 6 can verdi.
  - Hırs ile 4 kart çıktı.
  - Kart seçilince 2. bölüm açıldı. Kartlar, çarpanlar ve cepteki çantalar korundu.
  - Ekran görüntüsünde nadirlik renkleri ve "Kan emici II" doğru göründü.
- **Elit:** can çarpanları doğru. Ölünce ödül bıraktı. Patlayan elit 3,4 m'deki oyuncuya 30 hasar verdi.
- **Patron:** 3. bölümün son odasında çıktı, hedefte yüzde göründü. Diğer düşmanlar ölünce oda açılmadı; patron ölünce açıldı.
- **Olaylar:** Takviye ile oda 12 sn sonra 6'dan 10 düşmana çıktı ve "TAKVİYE GELDİ" yazdı. Yıldırım baskınında sayaç işledi. Patron ya da yıldırım ödülü olarak efsane kart garantisi çalıştı.
- **Kayma tekmesi:** kayan oyuncu duran düşmana çarptı, düşmanın canı 85'ten 51'e indi ve oyuncu yavaşladı.
- **İkinci şans:** 500 hasar yiyen oyuncu 50 canla kalktı. İkinci darbede öldü ve ölüm ekranı açıldı.
- **Ölüm ekranı:** özet, rekor ve rütbe puanı doğru. R ile yeni koşu başladı. Çavuş rütbesinde koşu 1 çanta ve 3 bombayla başladı.
- **Testler:** kit testleri 155/155 geçti. Depo denetimi 0 hata, 0 uyarı.
- **Play konsolu:** yeni hata yok. Konsolda duran 9 TMP hatası Play'den önce, menü prefab'ı yeniden kurulurken çıktı. Bunlar yalnız editörde görülür (`OnValidate`); Play sırasında bir daha çıkmadı.

## 6. Denenip vazgeçilen

**Gece baskını olayı:** ışıkları kısıp sis açmayı denedim.
- Projenin düz gölgeli malzemeleri ışık değişimine neredeyse tepki vermiyor; sahne karanlık görünmedi.
- Sis açılınca görüntü tamamen bozuldu (malzemeler sis desteksiz).
- Bu yüzden yerine "Yıldırım baskını" geldi.
- Karanlık bir bölüm isteniyorsa ayrı bir aydınlatma işi gerekir: malzemeler ve ışık ayarı.

## 7. Senin bakman gerekenler

Elle oynanarak denenmedi; his ve denge sana kalıyor:
- refleksin süresi ve oyuncu hızı;
- tekme hasarı;
- elit ve patron zorluğu;
- yıldırım süresi (240 sn şimdilik tahmin);
- kartların güç dengesi.

Ayrıca:
- Refleks gamepad'de bağlı değil.
- Elit adları uzakta küçük kalabilir. Boyut `RoguelikeElite.AddMarker` içinde.

## 8. Sonraki adım önerileri

1. **Sesler:** refleks giriş ve çıkış için ayrı bir ses. Şimdilik kalp atışı ve silah hazır sesi kullanılıyor.
2. **Patron için ayrı model ya da tavır:** şimdilik `Enemy_Agir` mor işaretle. Kalkanlı patron, çağırdığı muhafızlar gibi bir yetenek eklenebilir.
3. **Ana menüde rütbe ekranı:** kazanılan ve sıradaki ödüller.
4. **Yeni bölüm sahneleri:** şu an her bölüm aynı sahnenin sertleşmiş hali. Batu'nun ya da Kroki'nin başka bir bölümü sıraya eklenebilir (`RoguelikeLevel.nextScene`).

## Commit'ler (`halil/gelistirme`)

| Commit | İçerik |
|---|---|
| `c258567` | Nadirlikli kartlar, lanetler, elit düşmanlar, refleks, koşu özeti |
| `c7a9568` | Kayma tekmesi, rütbe ilerlemesi, bölüm olayları |
| `fab40e0` | Elit işaretleri, patron, duraklatma ekranı |
| `271077d` | Patlama hasarı uyarısı düzeltmesi |
| (bu rapor) | Rapor ve belgeler |

## Kaynaklar

- [Roboquest incelemesi (TechRaptor)](https://techraptor.net/gaming/reviews/roboquest-review-rust-belt)
- [Roboquest VR incelemesi (UploadVR)](https://uploadvr.com/roboquest-vr-review)
- [Roboquest başlangıç rehberi (IBTimes)](https://ibtimes.com/roboquest-beginners-guide-successful-run-3652138)
- [Gunfire Reborn (PC Gamer)](https://pcgamer.com/how-the-hell-did-i-miss-this-great-dollar12-roguelite-shooter)
- [Deadlink incelemesi (God is a Geek)](https://www.godisageek.com/reviews/deadlink-review)
- [FPS roguelike'lar listesi (Rogueliker)](https://rogueliker.com/fps-roguelikes/)
- [Hades boon ve nadirlik mekaniği](https://saschb2b.github.io/game-mechanics/games/hades/boons-and-gods)
- [Hades 2 kapı ödülleri](https://hades2.game-vault.net/wiki/Doors)
- [Curse of the Dead Gods incelemesi (GameRant)](https://gamerant.com/curse-dead-gods-review/)
- [Slay the Spire: oyuncu kontrolü](https://buymeacoffee.com/lunajavier/slay-spire-player-control?l=en)
- [Trepang2: F.E.A.R. mirası (PC Gamer)](https://www.pcgamer.com/this-intense-bullet-time-filled-fps-is-a-glorious-tribute-to-fear-and-the-spirit-of-2000s-era-gaming)
- [Trepang2 incelemesi (TechRadar)](https://techradar.com/reviews/trepang2-review)
- [En iyi koşu sonu ekranı tartışması (r/roguelites)](https://redlib.belloworld.it/r/roguelites/comments/1ephz8t/what_game_has_the_best_end_of_run_screen)
- [Roguelite'larda ölüm ve anlatı (Hades)](https://saschb2b.github.io/game-mechanics/games/hades/death-as-narrative)
