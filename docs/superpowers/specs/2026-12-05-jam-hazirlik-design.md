# Jam hazırlığı: mekanikler ve araçlar — tasarım

Tarih: 2026-12-05 · Durum: onaylandı (5 Aralık, oyun büyük ihtimalle nişancı) · Jam başlangıcı: 11 Aralık 2026 Cuma

## 1. Amaç

Jam'e, tema ne çıkarsa çıksın ilk saatlerde oynanabilir bir tabanla girmek. Bunun için jam'den önce üç şey hazırlanır:

1. **Mekanikler:** Jam'de sık lazım olan oynanış parçaları. Birbirine takılabilir olurlar ve Inspector'dan ayarlanırlar. Level designer ve çaylak da kod yazmadan kullanabilir.
2. **Araçlar:** Ekibi hızlandıran editör araçları: level kurma, ses ve görsel üretimi ve ayıklama, test, hata bildirme, build alma.
3. **Görünüm ve ses hattı:** AI ile üretilen görseller ve sesler bile tek bir sanat yönüne bağlanır, böylece "AI slop" gibi görünmez.

**Başarı ölçütü:** Tema açıklandıktan sonraki ilk 2 saatte ekip şunları yapabilmeli:
- Vitrin sahnesinden mekanikleri seçmek.
- Yeni level sihirbazıyla bir sahne açmak.
- Kütüphane parçalarıyla greybox kurmak.
- Oynanabilir bir döngü çalıştırmak: başla → hedef → kazan ya da kaybet → yeniden başla.

Bu arada ekran palet ve atmosfer ön ayarıyla tutarlı görünmeli, oyunun sesi de olmalı.

## 2. Halil'in söyledikleri ve benim varsayımlarım

**Halil'in söyledikleri:**
- Projeye olabildiğince çok mekanik ve jam'de işe yarayacak araç eklenecek.
- AI her konuda serbest: kodda, görselde, seste.
- Görseller ve sesler AI slop gibi görünmemeli. Ekip jam'de üzerlerinden geçecek.
- Önce plan yapılacak, sonra mekanikler ve araçlar tek tek hazırlanacak.

**Benim varsayımlarım (yanlışsa düzeltilir):**
- Oyun birinci şahıs 3B olacak. Halil'e göre büyük ihtimalle nişancı; bu yüzden çatışma paketi P0'da. Diğer paketler türden bağımsız kalır.
- Jam 48–72 saat sürüyor ve önceden hazırlanmış kod ve araçlar serbest. Kural "önceden yazılan kod beyan edilmeli" diyorsa kit ayrı klasörde ve depo herkese açık olduğu için beyan kolay.
- Hazırlık 5–10 Aralık arasında yapılır. 10 Aralık dondurma ve ekip tanıtımı günüdür.
- Uygulamayı Claude yapar. Halil her parçayı editörde birkaç dakika dener.

## 3. Hedefler, hedef olmayanlar, kaçınılacaklar

**Hedefler**
- Ortak temel: girdi, oyuncu, can ve hasar, etkileşim, oyun durumu, olaylar, ses, palet ve atmosfer, oyun hissi, arayüz.
- Türden bağımsız mekanik paketleri: etkileşim ve bulmaca, çatışma, gerilim ve gizlilik.
- Ekibin her rolü için araç: level designer, ses, görsel ve UI, test ve build.
- Her parça için bir Vitrin odası ve kısa bir Türkçe rehber bölümü.

**Hedef olmayanlar**
- Çok oyunculu oyun, mobil, hikâye ya da level içeriği (bunlar temaya bağlı).
- Son sanat varlıkları (jam'de yapılır).
- Villa prototipini bitirmek.

**Kaçınılacaklar** (teknik olarak çalışsa bile başarısızlık sayılır)
- Yarım kalan ve jam'de kırılan sistemler. Her parça bittiğinde çalışır ve Vitrin'de gösterilir; yarım parça `main`'e girmez.
- Yalnız Halil'in ya da Claude'un kullanabildiği araçlar.
- `VillaMission` gibi her şeyi tek sınıfta toplayan, birbirine dolanmış kod.
- AI ile üretilip kimsenin bakmadığı görsel ve ses.
- Ağır üçüncü taraf bağımlılıkları. Yalnız Unity'nin kendi paketleri kullanılır.

## 4. Mevcut durum ve kısıtlar

Proje haritası 4 okuyucuyla çıkarıldı. Planı etkileyen bulgular:

- **Kopyalanacak iyi kod var:**
  - Birinci şahıs hareket kodu: `LevelPlaytestController`.
  - Can sistemi: `VillaHealth`.
  - Işın sorgusu: `VillaQueries`.
  - Siper ve kuşatma kararları: `LDEnemyBrain` ve `LDCoverPoint`, testli.
  - Muhafız yapay zekâsı: `VillaGuard`.
  - Kapılar: `LevelDoor`.
  - Kod ile ses sentezi: `VillaAudioFactory`.
  - Kod ile köşeli mesh üretimi: `VillaModelFactory`.
  - Paletli toon shader'lar: `Villa/Matte`, `Villa/Sky`, `Villa/Water`.
  - Build iskeleti: `VillaBuildTools`.
- **Ama Villa kodu `VillaMission`'a bağlı ve hiç oynanmadı.** Belgelerde her şey "NOT RUN" olarak işaretli. Kopyalanan her parça yeniden adlandırılır, `VillaMission`'dan ayrılır ve Play'de denenir.
- **Girdi:** Projede yalnız yeni Input System açık. Proje geneli eylem dosyası var ama hiçbir kod kullanmıyor. Bu dosyada Reload, Aim ve Pause eylemleri eksik; Attack eylemi Enter'a da bağlı.
- **Görüntü:** Editör Forward+ ve SSAO ile çiziyor, Villa ise oyun sırasında başka bir hatta geçiyor. Bu yüzden editör görüntüsüyle oyun görüntüsü farklı. Decal, tam ekran efekt ve kenar çizgisi özellikleri yok. WebGL build'i depth texture olmayan Mobile ayarına düşüyor.
- **Hiç olmayanlar:**
  - AudioMixer, yazı tipi, TMP temel dosyaları, parçacık efekti, sahne şablonu.
  - Cinemachine ve Recorder paketleri.
  - `com.unity.pipeline` paketi. Bu paket Claude'un açık Unity'de derleme yapmasını, test ve Play çalıştırmasını ve ekran görüntüsü almasını sağlar. Makinede Unity CLI 1.1.0 kurulu ve paketin 1.0.1 sürümü indirilebilir durumda.
- **Level araçları güçlü ama birbirinden kopuk:**
  - Prefab kütüphanesinde 383 parça var; LD aracında 22 kurallı denetim var.
  - Kütüphane parçalarında rol bileşeni yok, bu yüzden denetim onları tanımıyor.
  - Kütüphanenin ölçüleri (3,5 m duvar, 1,5 m kapı, 0,25 m ızgara) LD kitininkinden farklı.
  - Kütüphane parçaları çömelme ve tırmanma varsayıyor, ama bunları yapan bir oyuncu kontrolü yok.
- **Tuzaklar:**
  - `LevelPlaytestBootstrap`, adı `ScaleRef` olan nesne bulunan her sahnede ikinci bir oyuncu doğurur.
  - `Tools → Villa FPS → Prepare game scene`, Build Settings'i yalnız Villa sahnesiyle değiştirir.
  - LD test düşmanı anahtarı açık kalırsa her Play'de düşman çıkar.
  - Build Settings'te bugün yalnız Villa sahnesi var.
- **Kurallar:**
  - `_LevelProject` değiştirilmez.
  - Ad kuralları: ASCII, boşluksuz, öneklerle.
  - `.meta` dosyasını yalnız Unity üretir.
  - Unity açıkken batch komutları çalışmaz.
  - Kod global namespace'te yazılır. Kopyalanan sınıfların adı değişmeli, yoksa derleme aynı ad hatası (CS0101) verir.

## 5. Yaklaşımlar

| | Yaklaşım | Artısı | Eksisi |
|---|---|---|---|
| **A (seçilen)** | **Ortak temel + modüler kit.** Önce küçük bir ortak temel kurulur. Sonra her biri tek başına çalışan mekanik paketleri ve araçlar eklenir; her biri Vitrin'de gösterilir. | Tema ne olursa olsun işe yarar. Jam'de yeni bir mekanik bu temele 30–60 dakikada eklenir. Ekip kod yazmadan bileşenleri birleştirir. | İlk 1,5 gün gösterişli oynanış az olur. Temel yanlış kurulursa her şey etkilenir; bu yüzden temel küçük tutulur. |
| B | **Villa'yı genişlet.** Villa `_Game`'e kopyalanır; silah, düşman ve görev eklenir. | En hızlı "etkileyici nişancı" yolu. | Tema nişancı değilse emeğin çoğu boşa gider. `VillaMission` bağımlılığı her eklemeyi zorlaştırır. Villa hiç oynanmadı. |
| C | **Önce araçlar, mekanikler jam'de.** Yalnız araçlar ve görünüm/ses hattı hazırlanır. | Hiçbir emek yanlış temaya harcanmaz. | Jam'in ilk günü kod yazmakla geçer. "Çok mekanik" isteği karşılanmaz. |

**Neden A:** Tema bilinmiyor, ekipte tek programcı var ve AI jam'de de yanımızda. Bu durumda en değerli hazırlık, jam'de kurulamayacak olanlardır: ortak temel, araçlar, görünüm ve ses hattı. Bunlar hazır olunca mekanikler hem önceden hazırlanabilir hem de jam'de hızlıca eklenebilir. B'nin artısı olan çatışma ayrı bir paket olarak planda yer alıyor. C'nin artısı olan araçlar da her gün mekaniklerle birlikte ilerliyor.

## 6. Mimari kararlar

- **K1. Klasör:** Kit `Assets/_JamKit/` altında durur. Alt klasörler:
  - `Runtime/`, `Editor/`, `Tests/`
  - `Art/` (shader, malzeme, palet)
  - `Audio/`, `Prefabs/`, `Settings/`
  - `Vitrin/`

  Assembly'ler: `JamKit` (runtime, otomatik referanslı), `JamKit.Editor`, `JamKit.Tests` (saf mantık için EditMode testleri).

  Jam'e özel kod eskisi gibi `Assets/_Game`'e yazılır ve kiti otomatik görür. Kitin sahibi Halil'dir; README'deki tabloya eklenir.

  Neden ayrı klasör:
  - Jam kuralı beyanı kolaylaşır.
  - Sahiplik net olur; `_Game/Scripts` game dev'in klasörü.
  - Kod daha hızlı derlenir.
  - `_Game`'de aynı adla bir sınıf açılırsa hata değil yalnız uyarı çıkar.
- **K2. Bağımlılık:** Kit Villa ya da `Level*` sınıflarına bağlanmaz; gerekenler kopyalanıp yeniden adlandırılır. Kit, LevelDesign runtime assembly'sine (`LDRole`, `LDZone`, `LDCoverPoint`, `LDEnemyBrain`) ve editörde `LDNavTools`, `LDCoverPointGenerator`, `LDSceneScanner`, `LDReport` sınıflarına doğrudan bağlanabilir.
- **K3. Kod biçimi:** CLAUDE.md'deki kurallar geçerli: global namespace, `sealed`, IMGUI editör pencereleri, Türkçe arayüz metni. Sınıf adları `Villa*`, `Level*`, `LD*` adlarıyla çakışmaz.
  - Menü kökü: `Tools → Hadebameyi → …`.
  - Bileşen menüsü: `Hadebameyi/…`, Türkçe adlarla.
- **K4. Tasarımcı dostu:**
  - Ayarlar ScriptableObject'te tutulur, Inspector'da Türkçe etiketlenir ve bir "varsayılana dön" düğmesi olur (`VillaBalance` deseni).
  - Bileşenler birbirine UnityEvent ve `GameSignal` olay kanallarıyla bağlanır.
  - Her parçanın bir prefab'ı, bir Vitrin odası ve `Documents/Jam/Kit_Rehberi.md`'de bir bölümü olur.
- **K5. Girdi:** Kitin kendi `JamKit_Input.inputactions` dosyası proje geneli eylem dosyası yapılır. Kod girdiyi yalnız `GameInput` sınıfından okur. Böylece gamepad ve tuş değiştirme ücretsiz gelir.
- **K6. Arayüz:** Oyun içi arayüz uGUI ve TextMeshPro ile yapılır; böylece UI/görsel sorumlusu editörde biçimlendirebilir. Hata ayıklama panelleri ve editör araçları IMGUI ile yapılır. Yazı tipi Türkçe karakterleri destekleyen, OFL lisanslı bir yazı tipi olur; seçimi Halil yapar.
- **K7. Katmanlar:** 12. slottan itibaren eklenir: Player, Enemy, Interactable, Pickup, Projectile, Viewmodel, Ragdoll, Trigger. Villa'nın 8–11 katmanları olduğu gibi kalır. Kod katmanları `GameLayers` sabitlerinden okur.
- **K8. Görüntü hattı:** Kitin tek bir URP varlığı olur: PC varlığının kopyası (Forward+, SSAO, HDR), artı Decal (Screen Space) ve Full Screen Pass özellikleri. Graphics ayarına ve PC kalite seviyesine atanır. WebGL için hafif bir kopyası olur. Editör görüntüsüyle oyun görüntüsü aynı olur. Özel çizim özellikleri Render Graph ile yazılır.
- **K9. Paketler:** `com.unity.pipeline` 1.0.1, Cinemachine 3.x ve Recorder eklenir. Sürümler kurulum adımında doğrulanır.
- **K10. Ölçü standardı:** Prefab kütüphanesinin ölçüleri esas alınır: 3,5 m iç duvar, 1,5 m kapı, 0,25 m ızgara. Oyuncu çömelir (1,1 m); böylece kütüphanedeki tüneller ve kanallar kullanılabilir. Tırmanma P1 önceliğinde.
- **K11. Tuzaklara karşı:**
  - Kitin oyuncu girişi `Awake`'te sahnedeki `ScaleRef`'i sahiplenir ve yeniden adlandırır. Böylece `LevelPlaytestBootstrap` ikinci oyuncu doğurmaz ve `_LevelProject`'e dokunmak gerekmez.
  - Jam build aracı Build Settings'i her seferinde `_Game/Scenes`'ten yeniden kurar.
  - Villa'nın "Prepare game scene" menüsü Kit Rehberi'nde "kullanmayın" olarak yazılır.
- **K12. Çalışma düzeni:**
  - Her parçanın kendi dalı olur: `halil/kit-<kisa-ad>`.
  - Parça denenince Halil'in onayıyla `main`'e birleştirilir; denetleyici `/denetle` ile kontrol eder.
  - Temel bittikten sonra paketler aynı anda en fazla 2–3 ayrı oturumda geliştirilebilir. Oturumlar birbirinin dosyalarına dokunmaz.
  - Yan oturum kendi worktree klasöründe çalışır. Orada Play'de doğrulama için o klasörde ikinci bir Unity açılır; yoksa yalnız batch derleme ve EditMode testleri yapılır. Worktree'de ilk içe aktarma uzun sürer.
  - Ortak dosyalara (assembly'ler, eylem dosyası, katmanlar, URP varlığı) yalnız temel parçalar dokunur.
- **K13. "Bitti" tanımı:** Bir parça şunların hepsi tamamsa biter:
  - Derleme hatasız.
  - Saf mantık varsa EditMode testi geçiyor.
  - Vitrin'de çalışan bir oda var.
  - Claude Play'de durumu okuyup ekran görüntüsü almış.
  - Halil 2–5 dakika elle denemiş.
  - Rehber bölümü yazılmış.

  Halil denemeden "doğrulandı" denmez.

## 7. Katalog

Süreler, Claude'un yazması ve Halil'in denemesi dahil kaba saatlerdir. **P0:** jam'den önce mutlaka. **P1:** zaman kaldıkça, sırayla. **P2:** gerekirse jam sırasında; temel hazır olduğu için her biri 30–60 dakika sürer.

### 7.1 Temel (P0, sırayla)

| ID | Ad | Ne yapar | Kaynak | Bağımlı | Süre |
|---|---|---|---|---|---|
| T1 | Claude–Unity köprüsü | `com.unity.pipeline` kurulur. Unity açıkken derleme, test, Play ve ekran görüntüsü döngüsü bir kez kanıtlanır. CLAUDE.md'ye "Unity açıkken doğrulama" bölümü eklenir. | Unity CLI 1.1.0 | — | 1 |
| T2 | Kit iskeleti ve proje ayarları | Yapılacaklar:<br>- `_JamKit` klasörleri ve assembly'ler<br>- 12+ katmanlar ve `GameLayers`<br>- Kit URP varlığı (Decal + Full Screen) ve atanması<br>- WebGL kalite düzeltmesi, kare hızı sınırı<br>- PlayerSettings: şirket, ürün, sürüm, pencere<br>- Boşluksuz yeni varlık adları<br>- `DefaultVolumeProfile`'daki kayıp bileşenlerin temizliği<br>- Güncel `.gitignore` şablonu<br>- Cinemachine ve Recorder<br>- README'de sahiplik satırı, CLAUDE.md klasör tablosunda kit satırı | `VillaRendering`, `unity vcs doctor` | T1 | 3 |
| T3 | Girdi | `JamKit_Input.inputactions`:<br>- Player haritası: Move, Look, Jump, Sprint, Crouch, Interact, Attack, Aim, Reload, Next/Previous, Use, Pause<br>- UI haritası<br><br>`GameInput` sınıfı: imleç kilidi, hassasiyet, Y ters çevirme, girdiyi kilitleme (menü ve ara sahne için).<br><br>`InputSystemUIInputModule` kullanan EventSystem prefab'ı. | şablon eylem dosyası | T2 | 2 |
| T4 | Oyun durumu ve olaylar | `GameLoop` (Hazır, Oynanıyor, Duraklatıldı, Kazanıldı, Kaybedildi) ve geçiş olayları. Duraklatma (`timeScale`). Yeniden başlatma: sahne yeniden yüklenir, statik alanlar sıfırlanır. `GameSignal` ScriptableObject olay kanalı ve `SignalListener` (UnityEvent). | `VillaMission` aşamaları | T2 | 3 |
| T5 | Oyuncu | `PlayerMotor` şunları yapar:<br>- hızlanma, çömelme<br>- coyote time, zıplama tamponu<br>- kafa sallanması, iniş tepkisi, FOV vuruşu<br>- hareketli platformda taşınma<br>- dışarıdan kontrol (`ExternalControl`)<br><br>Ayrıca `PlayerSpawn` (ScaleRef'i sahiplenir), `PlayerData` SO ve `Player_FPS` prefab'ı. | `LevelPlaytestController` | T3, T4 | 4 |
| T6 | Can ve hasar | `Health`: Damaged, Healed, Changed ve Died olayları, dokunulmazlık süresi. `IDamageable`. `DamageInfo` (tür, kaynak, nokta, itme). `Hitbox` (kafa ×2). Oyuncu ölünce `GameLoop` kaybedildi durumuna geçer. | `VillaHealth`, `VillaQueries` | T4 | 2 |
| T7 | Etkileşim | `IInteractable` ve `Interactable` bileşeni: istem metni, basılı tutma süresi, tek ya da çok kullanım, kilitli mesajı, UnityEvent. `Interactor`: bakış ışını, öncelik, vurgu. | `LevelDoorInteractor`, `VillaMission` | T3, T5 | 3 |
| T8 | Ses temeli | AudioMixer: Master → Music, SFX, Ambient, UI; açık parametreler; SFX'in müziği bastırması; Pause snapshot'ı.<br><br>`SoundCue` SO: klip çeşitleri, rastgele perde ve ses düzeyi, bekleme süresi, 2B/3B, grup.<br><br>`AudioService.Play(cue, konum)` havuzlu kaynaklarla çalar.<br><br>Villa'nın 16 sentez sesi `SFX_` adıyla yer tutucu olarak gelir.<br><br>Mixer script ile kurulamazsa Halil'e 5 dakikalık adım listesi verilir. | `VillaAmbience`, `VillaAudioFactory` çıktıları | T2 | 4 |
| T9 | Havuz ve oyun hissi | `Pool` (`UnityEngine.Pool` sarmalayıcısı). `Ease` ve `Tween` (ölçeklenmemiş zamanda). `Feedback` bileşeni: Cinemachine Impulse sarsıntısı, tek yöneticiden hit-stop, ekran flaşı, ölçek vuruşu, FOV vuruşu, ses. UnityEvent'ten tetiklenir. | — | T2 | 3 |
| T10 | Palet ve malzeme | Sanat kılavuzu şablonu: `Documents/Jam/Sanat_Kilavuzu.md` (3 satır + renk rol tablosu). `Palette` SO.<br><br>Shader'lar `Jam/Matte`, `Jam/Sky`, `Jam/Water` adıyla kopyalanır. Matte'ye isteğe bağlı doku ya da vertex rengi, kenar ışığı, vuruş flaşı ve çözülme eklenir.<br><br>"Paletten malzeme üret" komutu: palet değişince bütün `M_*` malzemeleri güncellenir.<br><br>3 başlangıç paleti. | `VillaArt`, Villa shader'ları, Sanat Rehberi | T2 | 4 |
| T11 | Atmosfer ön ayarları | `AtmospherePreset` SO: güneş, gradyan ortam ışığı, sis, gökyüzü, Volume profili, isteğe bağlı LUT. Tek tıkla uygulanır. 4 hazır ayar: Gündüz, Alacakaranlık, Gece/Korku, Endüstriyel karanlık (F.E.A.R.). | `VillaSceneBuilder.Lighting` | T10 | 3 |
| U1 | Arayüz temeli ve HUD | TMP temel dosyaları, Türkçe destekli yazı tipi, palet renkli stiller.<br><br>`UI_HUD` prefab'ı: nişangâh, can, cephane yuvası, hedef satırı, etkileşim istemi, bildirim, altyazı satırı, hasar yönü, ekran dışı hedef işareti. | `VillaHUD` hesapları | T3, T10 | 3 |
| U2 | Menüler, ayarlar, sahne akışı | Başlık ekranı (arka planda canlı sahne), Duraklatma, Bitiş ekranı (sonuç ve istatistik), 0,3 sn geçişler.<br><br>Ayarlar: hassasiyet, FOV, Y ters çevirme, mixer'a bağlı ses kaydırıcıları, tam ekran, sarsıntı aç/kapa.<br><br>`GameSettings` ayarları PlayerPrefs'te tutar. `SceneFlow` sahneleri soldurarak yükler: ana menü → level'lar → krediler. | `VillaHUD` menüleri, `VillaMission` ayarları | U1, T4, T8 | 4 |

### 7.2 Vitrin ve yeni level (P0)

| ID | Ad | Ne yapar | Bağımlı | Süre |
|---|---|---|---|---|
| V1 | Vitrin sahnesi ve Kit Rehberi | `Assets/_JamKit/Vitrin/Vitrin.unity` editör scriptiyle kurulur. Her modülün bir odası olur; yeni modül geldikçe oda eklenir. Yanında `Documents/Jam/Kit_Rehberi.md` ve CLAUDE.md'de kit bölümü yer alır. | T5 | 2 + modül başına 0,25 |
| V2 | Yeni level sihirbazı | `Tools → Hadebameyi → Yeni level sahnesi` komutu `_Game/Scenes` ya da `Sandbox` altında hazır bir sahne açar. Sahnede oyuncu girişi, GameLoop, HUD, EventSystem, atmosfer ön ayarı, Volume ve NavMeshSurface bulunur. Sahne Build Settings'e eklenir. | T5, T11, U1 | 2 |

### 7.3 Paket E — Etkileşim ve bulmaca

| ID | Ad | Ne yapar | Önc. | Bağımlı | Süre |
|---|---|---|---|---|---|
| E1 | Kapı, kilit, anahtar | `Door`: menteşeli ya da sürgülü, eğri ile hareket, anahtar kimliğiyle kilit, otomatik açılma tetiği, ses, NavMesh oyma, Açıldı/Kapandı olayları. Kütüphanedeki `KPI_` kanatlarıyla çalışır.<br><br>`KeyItem` ve basit envanter (HUD'da simge). | P0 | T7, T8 | 3 |
| E2 | Anahtarlar ve mantık | Kol, düğme, basınç plakası, şifreli tuş takımı. Mantık bileşenleri: VE, VEYA, Sayaç, Sıra (gecikmeli adımlar), Aç/Kapa. Hepsi `GameSignal` ve UnityEvent ile bağlanır. | P0 | T4, T7 | 3 |
| E3 | Tetik hacimleri | Runtime `TriggerVolume`: bir kez ya da tekrar; oyuncu, düşman ya da eşya filtresi; girince, çıkınca, içinde kalınca. Ayrıca `CheckpointVolume` ve yeniden doğma, `KillVolume`, `DamageZone`, `AudioZone`. Kütüphanedeki `HCM_*` boyutlarında prefab'lar; yalnız görsel çocuk EditorOnly. | P0 | T4, T6 | 3 |
| E4 | Görevler | `ObjectiveSequence` adımları: etkileşim, N tane topla, alana ulaş, N tane yok et, T saniye dayan, sinyal bekle. HUD hedef satırını ve ekran dışı işareti sürer. Son adım kazandırır. | P0 | T4, U1 | 3 |
| E5 | Taşı, fırlat, yuvaya koy | `Carryable` (al, bırak, kütleye göre fırlat) ve `Socket` (doğru eşya konunca sinyal verir). | P1 | T7 | 3 |
| E6 | Hareketli platform ve asansör | Spline ya da noktalar arasında gider, durakta bekler, düğmeyle çağrılır, oyuncuyu taşır. | P1 | T5, E2 | 2 |
| E7 | Not, altyazı, diyalog | `Readable` okuma ekranı. `DialogueSequence` SO: konuşan, metin, ses, süre. Kısa haykırışlar ve HUD altyazısı. | P1 | U1, T8 | 3 |
| E8 | Toplanabilir, skor, zamanlayıcı | Sayaçlı toplanabilir, geri sayım baskısı, skor ve istatistik. | P1 | E4 | 2 |
| E9 | Kısa ara sahne | Timeline ve Cinemachine ile `CutsceneTrigger`: girdiyi kilitler, kamerayı geçirir, altyazı gösterir. | P1 | T3, E7 | 3 |
| E10 | Işınlayıcı, merdiven, zıplama pedi | — | P2 | T5 | 3 |
| E11 | İlerleme kaydı | Son kontrol noktası, açılan level ve en iyi süre kaydedilir. | P2 | E3, U2 | 2 |

### 7.4 Paket C — Çatışma (C1, C3, C4, C5 P0)

| ID | Ad | Ne yapar | Önc. | Bağımlı | Süre |
|---|---|---|---|---|---|
| C1 | Silah çekirdeği | `WeaponData` SO: atış hızı, hasar, şarjör, yayılma, saçma sayısı, menzil, geri tepme, nişan alma, yarı ya da tam otomatik, sesler. `HitscanWeapon`: duvar kontrolü, iz. Viewmodel kamera katmanı. Kodla silah animasyonu. | P0 | T5, T6, T8, T9 | 5 |
| C2 | Silah çeşitleri ve toplanabilirler | Tabanca, pompalı ve tüfek verileri. `ProjectileWeapon`: roket, el bombası, ateş topu. Yakın dövüş. 1/2 tuşları ve tekerlekle silah değiştirme. `Pickup` ve `PickupData`: can, cephane, anahtar, güç. | P1 | C1 | 5 |
| C3 | Düşman temeli | `EnemyBrain` açık durum makinesi: Devriye, Uyarı, Kovalama, Saldırı, Arama, Ölü.<br><br>Algı: görüş konisi, `NoiseSystem` ile duyma, ekibe uyarı.<br><br>`AttackTokens`: aynı anda en fazla N düşman ateş eder.<br><br>Ayrıca `PatrolRoute` (sahnede tutamaklarla düzenlenir) ve `EnemyData` SO. | P0 | T6, T8 | 6 |
| C4 | Düşman türleri | Asker: siper alır, kuşatır, eğilip ateş eder; `LDEnemyBrain` ve `LDCoverPoint` kullanır. Ayrıca koşucu (yakın dövüş), taret, patlayan düşman. Kodla bacak ve gövde animasyonu. | P0 | C3 | 6 |
| C5 | Doğurucu ve dalgalar | `Encounter`: düşmanları `DusmanGirisi` işaretlerinde doğurur. LDZone Çatışma bölgesi ya da bir tetikle başlar. Dalga listesi var; oyuncu görmüyorken doğurur; bitince sinyal verir. | P0 | C3, E3 | 3 |
| C6 | Ölüm ve vuruş geri bildirimi | Ragdoll ya da kodla devrilme, isabet işareti, düşen eşya, patlayan varil (kütüphanedeki `VRL_Varil_Patlayici`), alan hasarı. | P1 | C3, A12 | 3 |
| C7 | Ağır çekim (F.E.A.R. refleksi) | Süre kaynaklıdır. Renk Volume'u ve ses perdesi değişir. | P2 | T9 | 2 |

### 7.5 Paket G — Gerilim, gizlilik, korku

| ID | Ad | Ne yapar | Önc. | Bağımlı | Süre |
|---|---|---|---|---|---|
| G1 | Fener ve ışık kiti | Pilli fener, titreyen ışık, alarm ışığı, tetikle ışık söndürme. | P1 | T3, T11 | 2 |
| G2 | Takipçi ve saklanma | Yakalayınca kaybettiren takipçi; silahsız temalar için. Dolap gibi saklanma noktası. | P1 | C3 | 3 |
| G3 | Gizlilik | Görünürlük göstergesi: ışığa, çömelmeye ve harekete göre. Ses çıkaran yüzeyler. Fırlatılınca dikkat dağıtan nesne. | P2 | C3, E5 | 3 |
| G4 | Korku olayları | `ScareEvent` tek bileşende ses, ışık, nesne hareketi ve sarsıntı verir. Nesneyi oyuncunun göremediği yere koyar; `LDExposure` mantığıyla. | P2 | T9, E3 | 2 |
| G5 | Eşlikçi NPC | NavMesh ile takip eder, "bekle" komutu alır. | P2 | C3 | 3 |

### 7.6 Araçlar

| ID | Ad | Kimin için | Ne yapar | Önc. | Süre |
|---|---|---|---|---|---|
| A1 | Level hızlı menüsü | level designer | `Tools → Hadebameyi → Level` altında şu komutlar:<br>- NavMesh'i bake et<br>- Siper noktalarını üret<br>- Otomatik rol ata (kütüphane önekine ve yüksekliğe göre `LDRole`)<br>- Buradan oyna (Scene kamerasının baktığı yerde doğ)<br>- Seçimi bölüm prefab'ı yap (`_Game/Levels`) | P0 | 4 |
| A2 | Prefab paleti | level designer, çaylak | Kütüphane, `_Game/Levels` ve kit prefab'ları küçük resimle listelenir. Arama var. Tıklayınca ızgaraya ve yüzeye 90° adımla yerleştirir. | P1 | 4 |
| A3 | Greybox'tan sanata | level designer, görsel | Eşleme SO'suyla seçili parçalar değiştirilir. "Tema uygula" komutu kütüphanenin 24 `M_LVL_*` malzemesini palete çevirir. | P1 | 3 |
| A4 | Sahne doğrulayıcı | herkes, denetleyici | Hem tek tık hem batch çalışır. Kontrol ettikleri:<br>- oyuncu girişi, kamera ve AudioListener sayısı<br>- NavMesh, kayıp script, `Default-Material`<br>- EditorOnly'de kalmış oyun hacmi<br>- sahne Build Settings'te mi<br>- LD kuralları (çatışma kuralları kapatılabilir)<br><br>Sonuç bir rapor olarak yazılır. | P1 | 3 |
| A5 | SFX Lab | ses | `VillaAudioFactory`'nin DSP kodu bir pencereye taşınır:<br>- 14 Villa tarifi ve bir UI ses seti ön ayar olarak gelir<br>- Rastgele ve Mutasyon düğmeleri, önizleme<br>- 44,1 kHz `SFX_<Kategori>_<Ad>.wav` olarak kaydeder<br>- Ambiyans döngüsü üretir | P1 | 5 |
| A6 | Ses toplu işlem | ses | İçe aktarılan sesler (AI dahil) için ses düzeyi eşitleme, sessizlik kırpma, 5 ms solma, mono, import ayarı ve ad kontrolü. | P1 | 3 |
| A7 | Müzik ve ambiyans yöneticisi | ses | `MusicDirector`: çapraz geçiş yapar; gerilim katmanları LDZone'a, oyun durumuna ve çatışmaya göre değişir. Ayrıca `AmbienceZone` ve yüzeye göre ayak sesi. | P1 | 4 |
| A8 | Stil geçişleri | görsel | Tam ekran efektler: kenar çizgisi (derinlik ve normalden), palet posterize, dither, pikselleştirme, PS1 benzeri seçenek. Volume ile açılıp kapanır. Farklı kaynaklardan gelen varlıkları tek görünüme bağlar. | P1 | 5 |
| A9 | Doku işleyici | görsel | AI dokularında şunları yapar: palete indirger, küçültür, döşenebilir yapar. Nokta filtresi, `T_` adı ve import ayarını uygular. | P1 | 4 |
| A10 | Model düzeltici | görsel | Ölçek ve pivotu düzeltir, malzemeleri palet malzemelerine eşler, collider ekler, `SM_` adını verir. | P2 | 3 |
| A11 | Kodla prop kiti | görsel, Claude | `VillaModelFactory` çekirdeğinden tarif tabanlı prop, silah ve düşman gövdesi üretir. | P2 | 4 |
| A12 | VFX ve decal kütüphanesi | herkes | Havuzlu, palet renkli efektler: namlu alevi, yüzeye göre isabet, kıvılcım, sıvı, patlama, toplama patlaması, toz zerresi, adım tozu. Decal'ler: mermi izi, yanık, leke. | P1 | 5 |
| A13 | Slop kontrolü ve AI varlık kaydı | görsel, Halil | Makine taraması: `Default-Material`, palet dışı renk, varsayılan yazı tipi, beyaz parçacık, varsayılan gökyüzü. 3 kare yakalar ve 6 eksenli görsel karne çıkarır. `Documents/Jam/AI_Varlik_Kaydi.md`'de her varlık için dosya, araç, istem, lisans, gözden geçiren ve durum tutulur. | P1 | 3 |
| A14 | Hata ayıklama ve hile paneli | herkes | F1'de ölümsüzlük, noclip, zaman ölçeği, kontrol noktasına ışınlanma, eşya verme, düşman doğurma ya da hepsini öldürme, hedef atlama, sahne yükleme. F3'te FPS ve durum katmanı. Yalnız editörde ve geliştirme build'inde çalışır. | P0 | 3 |
| A15 | Oyun içi hata bildirici | çaylak, herkes | F8 ekran görüntüsü alır; sahne, konum, son konsol hataları ve sürümü kaydeder. `Documents/Jam/Hata_Listesi.md`'ye satır ekler. | P0 | 2 |
| A16 | Jam build | Halil | Tek tıkla Windows (release) ve WebGL build'i. Sürüme git kısa kimliği eklenir. Build Settings `_Game/Scenes`'ten kurulur. `DoNotShip` klasörleri hariç itch'e hazır zip çıkar. Unity kapalıyken `Tools/Build-Jam.ps1` ile de çalışır. | P0 | 3 |
| A17 | Denetim eklentisi | denetleyici | `Denetim.sh`'ye eklenecek kontroller: ad önekleri, sınıf ve dosya adı uyumu, `_Game`, `_JamKit` ve `_LevelProject` arasında aynı sınıf adı, `_Game` sahneleri Build Settings'te mi. | P1 | 2 |
| A18 | Import ön ayarları | ses, görsel | Klasöre göre ses, doku ve model import ayarları (Preset Manager). | P1 | 2 |
| A19 | Claude komutları ve sahne raporu | herkes | `.claude/commands/` altına `/mekanik`, `/ses`, `/hata`, `/build`, `/sahne-raporu` komutları. Aktif sahne JSON'a ve özete dökülür (`VillaSceneReport` deseniyle). | P1 | 3 |
| A20 | Ekran görüntüsü ve video | çaylak | Büyük boyutlu ekran görüntüsü kısayolu ve itch sayfası için Recorder ön ayarları (GIF/MP4). | P2 | 1 |
| A21 | Jam Merkezi penceresi | herkes | Bütün araçlara tek pencereden erişim. "Tema geldi" kontrol listesini içerir. | P1 | 2 |
| A22 | Ayar profili inspector'u | game dev, level designer | Bütün `*Data` SO'ları için Türkçe etiket ve "varsayılana dön" düğmesi. | P1 | 2 |

### 7.7 Süreç

| ID | Ad | Ne yapar | Önc. | Süre |
|---|---|---|---|---|
| S1 | Jam oyun kitabı | `Documents/Jam/Jam_Oyun_Kitabi.md`:<br>- Tema açıklanınca ilk 2 saat: fikir → 3 satırlık sanat kılavuzu → palet ve atmosfer → Vitrin'den mekanik seçimi → yeni level → ilk oynanabilir döngü<br>- Günlük build ve oyun testi saatleri<br>- Dondurma saatleri<br>- Son 3 saat ve itch yükleme kontrol listeleri | P0 | 1 |
| S2 | Ekip tanıtımı (10 Aralık) | 45 dakikalık Vitrin turu. Sonra herkes kendi araçlarını dener:<br>- level designer: A1, A2<br>- ses: T8, A5, A6, A7<br>- UI/görsel: T10, T11, U1, A9<br>- çaylak: V2, A15 ve LD dersleri 1–2 | P0 | 2 |
| S3 | LD aracının elle denenmesi | Ders penceresi ve Scene çizimleri hiç tıklanmadı; 30 dakikalık kısa bir deneme. | P1 | 0,5 |

## 8. Öncelik ve takvim

**P0 toplamı:** 29 parça, yaklaşık 90 saat. Temel kısım sırayla ilerler. Temel bittikten sonra işler iki hatta yürür: bu oturum ve bir yan oturum.

Takvim sıkı ve saatler kaba tahmin. Özellikle 6 ve 9 Aralık yüklü; yan hat 7 Aralık'ta açılır. Her akşam durum gözden geçirilir. Geride kalırsak yan hat bir gün erken açılır ya da aşağıdaki kesme sırası uygulanır.

| Gün | Ana hat | Yan hat |
|---|---|---|
| 5 Ara Cmt | Plan onayı, T1, T2 | — |
| 6 Ara Paz | T3, T4, T5, T6, T7, V1 (ilk oda) | — |
| 7 Ara Pzt | T8, T9, T10, T11 | A14, A15, C1 |
| 8 Ara Sal | U1, U2, V2 | C3, E1 |
| 9 Ara Çar | E2, E3, E4, A1, A16 | C4, C5, sonra P1 sırası |
| 10 Ara Per | **Dondurma:** her şey `main`'de; tam kontrol; Windows ve WebGL deneme build'i; S1, S2. 18:00'den sonra yalnız hata düzeltilir. | — |
| 11 Ara Cum | Jam | |

**P1 sırası** (zaman kaldıkça): A12 → C6 → C2 → A5 → A7 → E5 → G1 → A2 → A4 → A13 → A8 → A9 → A6 → E7 → E8 → E9 → G2 → A3 → A17 → A18 → A19 → A21 → A22 → E6 → S3.

**Nişancı kararı (5 Aralık):** C1, C3, C4 ve C5 P0'a çıktı. Yer açmak için U2'nin krediler ekranı ve V2'nin Sandbox varyantı P1'e indi. A12 (VFX ve decal) ve C6 (ölüm ve vuruş geri bildirimi) P1'in başına geçti, çünkü nişancıda vuruş hissini bunlar taşır.

**P0 yetişmezse kesilecek sıra:** önce C4'te yalnız asker ve koşucu yapılır (taret ve patlayan P1'e iner), sonra E4'ün "T saniye dayan" adımı, sonra E2'nin şifreli tuş takımı. Temel parçalar (T1–T11, U1) ve C1, C3 kesilmez.

## 9. Jam'de kullanım

- Kit `main`'de dondurulmuş hâliyle girer. Jam'de kitte yalnız hata düzeltilir; yeni oyun kodu `_Game`'e yazılır.
- Tema açıklanınca Jam Oyun Kitabı'ndaki ilk 2 saat adımları izlenir.
- P2 parçaları ve kitte olmayan mekanikler, temel hazır olduğu için jam sırasında Claude'a 30–60 dakikada yazdırılır. Kit Rehberi ve CLAUDE.md'deki kit bölümü bunun için yazılır.
- AI ile üretilen her görsel ve ses AI Varlık Kaydı'na girer, sonra paletten, doku işleyiciden ya da ses toplu işlemden geçer. Halil'in ya da sanat sorumlusunun onayı olmadan sahneye konmaz.

## 10. Kararı Halil'e kalanlar ve uygulayıcıya bırakılanlar

**Halil'e kalanlar:**
1. ~~Jam oyunu nişancı mı?~~ Cevap (5 Aralık): büyük ihtimalle nişancı. Paket C'nin dört parçası P0'da.
2. Jam'in kuralları önceden hazırlanmış koda ve hazır varlığa izin veriyor mu, beyan isteniyor mu?
3. Paket eklemeleri: `com.unity.pipeline`, Cinemachine, Recorder. Plan onayı bunları da onaylamış sayılır.
4. Yazı tipi seçimi: U1 sırasında 2–3 OFL seçenek sunulur. İndirme Halil'in onayıyla yapılır.
5. Ekip listesindeki isimler ve 5. üyenin görevi (UI ya da görsel). S2'deki rol eşleşmesi buna göre yapılır.

**Uygulayıcıya bırakılanlar:** sınıf ve dosya adları; her parçanın iç tasarımı (her parça başlamadan kısa bir uygulama planı yazılır); test kapsamı; Vitrin odalarının yerleşimi; paket sürümlerinin seçimi.

## 11. İlerleme (6 Aralık öğlen)

Bitti, açık Unity'de Claude tarafından denendi (Halil'in elle denemesi bekleniyor):

| Parça | Durum |
|---|---|
| T1–T11, U1, U2, V1, V2 | Bitti |
| E1–E4 (kapı, kilit, eşya, şalter, plaka, şifreli kilit, mantık, hacimler, görev zinciri) | Bitti |
| A1, A14, A15, A16 (level menüsü, hile paneli, hata bildirici, build) | Bitti; Windows build alındı ve 12 sn hatasız çalıştı. `Tools/Build-Jam.ps1` denenmedi. |
| C1, C3, C4, C5 (silahlar, düşman beyni, 4 düşman türü, dalgalar) | Bitti |
| C2 Silah çeşitleri | Bitti (P1): `Projectile` (havuzlu, süpürmeli mermi; sekme, fitil, alan hasarı), `WPN_Roketatar`, yakın dövüş (V), el bombası (Q) ve bomba toplanabiliri. Q/V girdisi Play'de yansıma ile denendi (editör odakta değilken klavye olayları oyuna gitmiyor). |
| S1 Jam oyun kitabı | Bitti: `Documents/Jam/Jam_Oyun_Kitabi.md` |
| A12 Efekt ve decal kütüphanesi | Bitti (P1) |
| C6 Ölüm ve vuruş geri bildirimi | Bitti (P1): patlayan varil eklendi; devrilme, isabet işareti ve eşya bırakma C3'te vardı. |
| A5 SFX Lab | Bitti (P1): katmanlı sentezleyici penceresi, 38 ön ayar (Villa 14, arayüz 7, nişancı 11, dünya 3, ortam döngüsü 3), kategoriye göre rastgele, mutasyon, varyasyonlu kayıt ve Ses Tanımı; tarif klibin `.meta`'sında. Önizleme sesi Claude tarafından dinlenemedi: kulakla kontrol Halil'de. |
| A7 Müzik ve ambiyans | Bitti (P1): `MusicDirector` (senkron katmanlar; düşman durumu, `MusicZone` ve `LDZone` ile düzey; kazanma/kaybetme vurgusu), `MusicSet`, yüzeye göre adım ve isabet sesleri (`Surface`, `SurfaceAudio`, malzeme adından tanıma). Ambiyans bölgesi T8'deki `AudioZone`. Yer tutucu müzik SFX Lab'ın müzik katmanı ön ayarlarıyla üretildi; kulakla kontrol Halil'de. |
| E5 Taşı, fırlat, yerleştir | Bitti (P1): `Carryable`, oyuncuda `Carrier` (fizikle tutma, kütleye göre fırlatma, yürüyerek itme, taşırken silah iner), `Socket` (anahtar, olay, sinyal). Play'de sanal gamepad ile gerçek girdiyle denendi. Vitrin kurucusu hareketli parçaları statik birleştirmeden çıkarıyor. |
| G1 Fener ve ışık kiti | Bitti (P1): `Flashlight` (pil, HUD çubuğu, titreme), `LightingZone` (güneş, ortam, sis ve `Jam/Matte` için `_JamDarkness`), `LightFlicker`, `AlarmLight`, `LightGroup` (karartma); 4 boyutlu çok ajanlı inceleme bulguları düzeltildi (`halil/kit-g1-bitis`). |
| Antigravity Jam Stüdyosu | Başka bir yapay zekâ (Antigravity) `halil/antigravity-jam-studyosu` dalında 13 editör penceresi (A2, A3, A4, A6, A9, A10, A11, A13, A18, A20, A21, A22 ve fazlası) ve 93 prefab'lık AssetPack ekledi. Ayrıntı: `Documents/Jam/Jam_Studyosu_Rehberi_ve_Devir.md`. |
| S2 Ekip tanıtımı | 10 Aralık, Halil |

Halil 7 Aralık'ta önceliği değiştirdi: önce savaş çekirdeği (siper, altı silah, vuruş hissi ve kan, takım halinde düşünen düşman türleri). Plan: `docs/superpowers/specs/2026-12-07-savas-cekirdegi-plan.md`.

Ondan sonra kalan P1 sırası: A2 → A4 → A13 → A8 → A9 → A6 → E7 → E8 → E9 → G2 → A3 → A17 → A18 → A19 → A21 → A22 → E6 → S3.

Kit dalları zincir hâlinde: `halil/jam-hazirlik-plani` → `halil/kit-t1-pipeline` → … → `halil/kit-c-catisma` → `halil/kit-a12-vfx` → `halil/kit-c6-varil` → `halil/kit-c2-silahlar` → `halil/kit-a5-sfx-lab` → `halil/kit-a7-muzik` → `halil/kit-e5-tasima` → `halil/kit-vitrin-yazi` (Vitrin yazıları duvar arkasından görünmüyor) → `halil/kit-g1-isik` → `halil/antigravity-jam-studyosu` (Antigravity) → `halil/kit-g1-bitis` → `halil/savas-cekirdegi`. Hepsi en sondaki dalın içinde; o tek dal `main`'e birleştirilebilir. Push yapılmadı.
