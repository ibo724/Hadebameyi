# Jam Kiti rehberi

Jam'den önce hazırlanan kit `Assets/_JamKit` klasöründe durur. Sahibi takım lideri. Jam sırasında kitte yalnız hata düzeltilir; oyuna özel kod `Assets/_Game` altına yazılır ve kiti otomatik görür.

Planın tamamı: `docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md`.

## Hızlı başlangıç

1. **Tools → Hadebameyi → Vitrin → Vitrin sahnesini aç.** Her modülün bir odası var. Play'e bas, koridor boyunca yürü.
2. Kendi sahnende bir boş nesneye **Oyun Döngüsü** (`Hadebameyi/Akış/Oyun Döngüsü`), bir başkasına **Oyuncu Doğma Noktası** (`Hadebameyi/Oyuncu/Oyuncu Doğma Noktası`) ekle. Play'e basınca oyuncu doğar.
3. Sahnede LD kitinin `ScaleRef` kapsülü varsa kit onu doğma noktası olarak kullanır; ikinci bir oyuncu doğmaz.
4. **Kendi iş dalının örnek sahnesi:** **Tools → Hadebameyi → Örnek Sahneler** (aşağıda).

## AssetPack stili ("Maket-Çizgi")

Vitrin ve örnek sahneler kurulurken `KitArt` hepsini Antigravity'nin AssetPack stiline giydirir:

- Greybox malzemeleri `M_AP_*` malzemelerine dönüşür; doku kutu boyuna göre döşenir.
- Kütüphane parçaları eşleme tablosuyla AssetPack karşılıklarına dönüşür (`13_Istek_Kutuphane` ile kitin kullandığı her parçanın birebir ikizi var). Tabloda olmayan yeni bir parça için `KitArt.Fallbacks`'e geçici bir karşılık yazılabilir.
- Toplanabilirler model giyer:
  - cephane: cephane sandığı
  - can: ilk yardım çantası
  - pil: enerji pili
  - bomba: 2'li bomba paketi
  - fener: yerdeki el feneri
  - kart: anahtar kartı; adı "Belge" geçen eşya: belge klasörü
  - silahlar: kendi modelleri
- Düğmeler AssetPack düğme kolonu olur; basınca kırmızı düğme iner (Animatör Parametresi `Basildi`, `Pulse`). Kapı panelleri AssetPack kapısı, masalar ofis masası, poligon tezgâhı atış tezgâhı olur.
- Hedef mankenleri (`Hedef Mankeni` bileşeni) AssetPack mankenini giyer: menteşesi devrilir, kafası ×2 zayıf nokta.
- Örnek sahnelerdeki panolar ayaklı AssetPack bilgi panosudur; yazıya göre 2 × 1,2 / 3 × 1,5 / 4 × 2 boyu seçilir, yazı yüze sığacak gibi ölçeklenir.
- Uzun Atış Poligonu'nda 10 / 25 / 50 m AssetPack mesafe tabelaları var.
- HUD panellerinde ikon vardır; cephane panelindeki ikon elindeki silahınkidir (silah dosyasında "HUD ikonu").

Eksik parçalar ve teslim edilenler `Documents/Jam/Antigravity_Istek_Listesi.md`'de. Düz greybox istersen `KitArt.Styled = false` yapıp sahneleri yeniden kur.

## Örnek sahneler (her iş dalına bir tane)

Menü: **Tools → Hadebameyi → Örnek Sahneler**. Sahne yoksa ilk açılışta kurulur, **Hepsini yeniden kur** baştan üretir. Sahneler `Assets/_JamKit/Ornekler/` altında ve kodla üretilir: elle düzenleme yerine `Assets/_Game/Scenes/Sandbox/`'a kopyalayıp orada dene. Her sahnede, nasıl kurulduğunu ve hangi aracın kullanıldığını anlatan panolar var.

| Sahne | Kimin için | Ne gösterir |
|---|---|---|
| **Oynanış** (`Ornek_Oynanis`) | Game dev | Hareketli prop kanadı (bariyer, lazer kapı, sandık, asansör), kodsuz görev döngüsü: kartı al (Toplanabilir + Eşya), kartlı kapı, arenaya girince çatışma dalgaları, temizlenince çıkış kapısı ve sinyal, çıkışta oyunu kazanma. Yanında 3 düğme -> Sayaç -> dolap. |
| **Level tasarımı** (`Ornek_LevelTasarim`) | Level designer | Güvenli başlangıç, devriyeli karanlık oda (gizlenme ve fener), ölçü avlusu (00_Gelistirici ölçü parçaları ve oyuncu verisinden hesaplanan sınırlar), AssetPack siper örnekleri, darboğaz koridor, alçak / yüksek siper zinciri, yan yol, rampalı keskin nişancı platformu, görünmeyen düşman girişleri. |
| **Ses ve müzik** (`Ornek_SesMuzik`) | Ses | Altı zemin şeridi, rüzgârlı bahçe ve su deposu ortam bölgeleri, 12 düğmeli ses tezgâhı (her önemli sesi dünyada çal), 18 m uzaklık testi, gerilim bölgesi ve çatışmayla yükselen müzik. |
| **Görsel ve sanat** (`Ornek_Sanat`) | Sanat | AssetPack klasörlerinden otomatik dizilen prop galerisi (rig'li karakterler, hareketli nesneler, tabelalar ve boss avlusu dahil), hazır modüller, aynı ölçüde greybox oda ile sanatlı ikizi, karanlık oda (Işık Bölgesi, arızalı lamba, alarm, leke örnekleri). |
| **Arayüz** (`Ornek_Arayuz`) | UI | Etkileşim istemi (bas, basılı tut, kilitli), görev ve işaret (toplama sayacı "1 / 3"), telsiz altyazısı ve bildirim (HUD Mesajı), can ve hasar geri bildirimi, silah arayüzü ve isabet işaretleri, menüler. |
| **Oyun testi** (`Ornek_OyunTesti`) | Çaylak / QA | Test parkuru: koşu, zıplama boşlukları (çukur ve kontrol noktası), tırmanma blokları, çömelme tünelleri, rampa, merdiven ve kule (düşme hasarı), kapı ve silah. Her istasyonda "Ne yap / Beklenen"; beklenen sayılar oyuncu verisinden hesaplanır. Hata bulunca F8. |
| **Düşmanlar** (`Ornek_Dusmanlar`) | Yapay zekâ, game dev | On seçkin düşman türü galeride (yeteneği, uyarısı, çaresi yazılı); her heykelin önündeki düğme o türden ikisini siperli arenaya gönderir; dört karışık tim tarifi; yalnız sıçrayanların çıktığı yüksek nokta. |
| **Operasyon** (`Ornek_Operasyon`) | Herkes (örnek level) | Baştan sona bir görev, yedi oda: tim askerleri, kapı kırıcılar, keskin nişancı avlusu (kuleler), topçu sığınağı, karanlık depo (gölge ve fanatik, fener şart), sıçrayanlı çatılar, komuta merkezi (komutan, ağır makineli, sonra karışık dalga). Her oda panosuyla bir türü öğretir; temizlenmeden kapısı açılmaz; aradaki koridorlarda kontrol noktası, malzeme ve sıradaki odanın çaresi olan silah var. Çıkışta görev kazanılır. |

**Animatör Parametresi** (`Hadebameyi/Dünya/Animatör Parametresi`): bir Animator parametresini kodsuz sürer. `SetTrue`, `SetFalse`, `Toggle` ve `Fire`'ı düğme, tetik ya da sinyal olayına bağla. AssetPack'in hareketli prop'ları (`09_Hareketli_Hazir`: lazer kapı, bariyer ve sandıkta `Acik`; asansörde `Yukari`; tarette `Ates`) bununla çalışır. "Yanlışken engelle" listesindeki çarpıştırıcılar değer doğruyken kapanır: lazer ışınları kapanınca geçilir. Örnek: Oynanış sahnesinin doğu kanadı. Başlangıç odasının arkasındaki **tuzak koridorunda** ikinci set var: dönen lazer tuzağı (`Acik`, ışında Hasar Hacmi), üstünde durunca çöken köprü (`Coktu` tetiği; onar düğmesi `Animator.Rebind` çağırır) ve kepenkli kapı (`Acik`).

**HUD Mesajı** (`Hadebameyi/Arayüz/HUD Mesajı`): kod yazmadan bildirim, altyazı ya da hedef yazısı gösterir. `Show()`'u herhangi bir olaya bağla (tetik, düğme, kapı, sinyal); birden çok satır sırayla akar, istersen ses çalar.

Görev Zinciri'nde toplama adımının yazısına `{0}` koyarsan eldeki sayı görünür ("Belgeleri topla ({0} / 3)"); işaretli eşya alınınca işaret en yakın kalan eşyaya geçer.

## Kontroller

| Eylem | Klavye / fare | Gamepad |
|---|---|---|
| Yürü / bak | WASD, oklar / fare | sol çubuk / sağ çubuk |
| Koş | Sol Shift | sol çubuğa bas |
| Zıpla | Space | A |
| Çömel (koşarken basınca kayar; kayarak düşmana çarpmak tekme atar) | C ya da Sol Ctrl | B |
| Kullan (etkileşim) | F | Y |
| Ateş / nişan | Sol / sağ fare | sağ / sol tetik |
| Şarjör | R | X |
| Bıçak (dokun: kesme, basılı tut: saplama) | V | sağ çubuğa bas |
| Sola / sağa eğil | Q / E | yön sol / yön sağ |
| El bombası / fener | G / T | yön aşağı / yön yukarı |
| Silah seç | 1–3, tekerlek | omuz tuşları |
| İlk yardım çantası kullan (+40 can, en çok 3 taşınır) | 5 | Select |
| Refleks: yavaş çekimi aç / kapat (gösterge öldürmelerle dolar) | X | — |
| Nişanlı dürbünde nefes tut | Sol Shift | sol çubuğa bas |
| Duraklat | Esc | Start |

Tuşlar `Assets/_JamKit/Settings/JamKit_Input.inputactions` dosyasında (7 Aralık'ta Q/E eğilmeye verildi; etkileşim F'ye, bomba G'ye, fener T'ye taşındı; 12 Aralık'ta 5 ilk yardıma, X reflekse verildi). Kod girdiyi yalnız `GameInput` sınıfından okur; eski `Input.GetKey` projede çalışmaz.

## Modüller

### Kurulum (T2)
- **Tools → Hadebameyi → Kurulum → Proje ayarlarını uygula:** katmanları, URP varlıklarını, kalite ayarlarını, oyuncu ayarlarını ve girdiyi yeniden uygular. İstediğin kadar çalıştırabilirsin.
- Katmanlar (12–19): Player, Enemy, Interactable, Pickup, Projectile, Viewmodel, Ragdoll, Trigger. Kodda `GameLayers.Player` gibi kullanılır. Villa'nın 8–11 katmanları olduğu gibi duruyor.
- Görüntü: `JamKit_URP` (Forward+, SSAO, MSAA 4x, Decal). WebGL için `JamKit_URP_Web` (SSAO yok).
- **Kullanma:** `Tools → Villa FPS → Prepare game scene`. Build Settings'i siler.

### Oyun döngüsü ve sinyaller (T4)
- **Oyun Döngüsü** bileşeni durumu tutar: Hazır → Oynanıyor → Duraklatıldı / Kazanıldı / Kaybedildi. Esc duraklatır.
- Olaylar: `onStarted`, `onPaused`, `onResumed`, `onWon`, `onLost`. Başka bir nesneden `GameLoop.Current.Win()` ya da `Lose()` çağrılabilir.
- **Sinyal** (`Create → Hadebameyi → Sinyal`): adı olan bir olay dosyası. Bir UnityEvent'ten `Raise` çağırırsın; **Sinyal Dinleyici** bileşeni o sinyal gelince kendi olayını çalıştırır. Kod yazmadan "şalter → kapı" bağlantısı böyle kurulur. Oyun Döngüsü'ne kazanma ya da kaybetme sinyali de verilebilir.
- Zaman ölçeğini doğrudan değiştirme; `GameTime.SetFactor(sahip, oran)` kullan (duraklatma, hit-stop ve ağır çekim böylece çakışmaz).

### Oyuncu (T5)
- Prefab: `Assets/_JamKit/Prefabs/Player/Player_FPS.prefab`. Ayarlar: `Assets/_JamKit/Settings/PlayerData_Varsayilan.asset` (Play'deyken de değiştirilebilir).
- Varsayılan ölçüler: boy 1,8 m, çömelik 1,0 m, zıplama 1,1 m (kütüphanedeki 1 m blokların üstüne çıkar), yürüme 3,5, koşma 6 m/sn, basamak 0,3 m, eğim 45°.
- Kodla kullanım: `PlayerMotor.Current`, `Teleport`, `SetSpawn` (kontrol noktası), `AddImpulse` (itme, zıplama pedi), `AddLookKick` (geri tepme), `SetSpeedMultiplier`, `ExternalControl` (ara sahne).

### Siper ve eğilme (savaş çekirdeği A1)
- Oyuncuda **Siper ve Eğilme** bileşeni hazır. **Q / E** ile sola / sağa eğilinir: kamera yana kayar ve yatar, duvara girmez, eğilirken yavaş yürünür.
- **Alçak siper** (üst kenarı 0,7–1,45 m): arkasında **C** ile çömelince gizlenirsin; **sağ tık** ile siperin üstünden nişan alırsın, bırakınca geri inersin.
- **Yüksek siper** (1,7 m ve üstü): kenarında dururken **sağ tık** açık tarafa kendiliğinden eğdirir.
- Siper önce LD rolünden (Alçak siper / Yüksek siper; AssetPack ve Prefab Kütüphanesi parçalarında hazır), yoksa engelin yüksekliğinden tanınır. Gizliyken nişangâhın altında parlak bir kalkan simgesi, siperden bakarken soluk simge görünür.
- Ayarlar oyuncunun bileşeninde: eğilme açısı ve mesafesi, alçak siper aralığı, yüksek siper eşiği, siper üstü payı, otomatik bakma.
- Vitrin'de arenadan önceki **Siper** odası: üç alçak, iki yüksek AssetPack siperi ve hedefler.

### Can ve hasar (T6)
- **Can** bileşeni: en yüksek can, dokunulmazlık süresi, yenilenme, hasar türüne göre çarpan, ölünce yok olma.
- **Vuruş Bölgesi** (Hitbox): kafa gibi parçalara konur; çarpan (kafa ×2) ve zayıf nokta işareti.
- Koddan: `Damage.Apply(collider, info)`, alan hasarı için `Damage.Radial(merkez, yarıçap, hasar, tür, kaynak)`.
- Oyuncunun canı bitince oyun "Kaybedildi" olur. 12 m/sn'den hızlı düşüş (yaklaşık 3,3 m) hasar verir.

### Etkileşim (T7)
- **Etkileşimli Nesne** bileşeni: istem yazısı, basılı tutma süresi, kilit, tek kullanım. Ne olacağı `onInteract` olayına bağlanır.
- Bileşen, oyuncunun bakacağı **bütün** collider'ların üstündeki nesnede olmalı. Gövdesi ve kapağı ayrı olan bir sandıkta bileşen ikisinin ortak üst nesnesine konur.
- Kilitli nesne: `Unlock()` başka bir nesnenin olayından çağrılır (Vitrin'deki şalter ve panel örneği).

### Ses (T8)
- Mixer: `Assets/_JamKit/Audio/JamKit_Mixer.mixer`. Gruplar Master → Music, SFX, Ambient, UI. Ses düzeyleri `MusicVol`, `SFXVol`, `AmbientVol`, `UIVol`, `MasterVol` parametreleriyle ayarlanır (ayarlar menüsü bunları kullanır).
- **Ses Tanımı** (`Create → Hadebameyi → Ses Tanımı`, ön ek `Cue_`): klip çeşitleri, rastgele perde ve ses düzeyi, bekleme süresi, 2B/3B, grup. Ses sorumlusu klipleri burada değiştirir; kod ve sahneler yalnız tanımı kullanır.
- Koddan: `AudioService.Play(cue, konum)`, `AudioService.Play2D(cue)`, müzik için `AudioService.PlayMusic(cue)`, bastırmak için `AudioService.DuckMusic(0.5f, 1f)`.
- **Ses Kaynağı** bileşeni bir nesneden ses çalar (olaydan `Play()`, döngü için "Etkinleşince çal").
- **Ses Bölgesi** (`Hadebameyi/Hacim/Ses Bölgesi`): oyuncu içerideyken döngülü bir ortam sesini yumuşakça açar (oda uğultusu, yağmur, makine).
- Yer tutucu sesler: `Assets/_JamKit/Audio/Placeholder/SFX_Yer_*.wav` (Villa'nın sentez sesleri; patlama, roket, dipçik ve bomba sekmesi SFX Lab'dan). Jam'de gerçek seslerle değiştirilecek.

### Müzik ve yüzeyler (A7)
- **Müzik Yönetmeni** (`Hadebameyi/Ses/Müzik Yönetmeni`): bir **Müzik Seti**nin katmanlarını aynı anda, senkron çalar ve gerilime göre açıp kapatır. Düzey 0 sakin, 1 gerilim, 2 çatışma. Düzeyi şunların en yükseği belirler:
  - yakındaki düşmanlar (sese gidiyor ya da arıyor = 1, uyarı ya da çatışma = 2; sakinleşince 6 sn daha sürer),
  - oyuncunun içinde olduğu **Müzik Bölgesi** (`Hadebameyi/Hacim/Müzik Bölgesi`) ve LD aracının Gerilim / Çatışma bölgeleri (1),
  - koddan ya da bir olaydan `HoldLevel(2)` (senaryolu korku, alarm).
- Kazanınca ve kaybedince katmanlar susar, setin vurgu sesi çalar. Duraklatınca müzik kısılır. Müzik Bölgesi'ne başka bir set verilirse içerideyken o set çalar (boss odası).
- **Müzik Seti** (`Create → Hadebameyi → Müzik Seti`, `MSET_`): katmanlar (klip, ses düzeyi, en düşük ve en yüksek düzey), açılma ve kapanma süresi, setler arası geçiş, çatışma / kazanma / kaybetme vurguları. Katmanlar aynı tempoda ve aynı uzunlukta döngüler olmalı (müzisyen her katmanı ayrı dışa aktarır).
- Yer tutucu: `Assets/_JamKit/Audio/MSET_Yer_Nisanci` (100 BPM, Am–F; zemin, gerilim, çatışma katmanları, `MUS_Yer_*.wav`). **Yeni level sahnesi** müzik yönetmenini bu setle kurar; ses sorumlusu kendi setini verir.
- **Yüzeye göre ses:** adım, iniş ve mermi isabeti zeminin cinsine göre değişir (beton, metal, ahşap, çim/toprak, su, yumuşak). Cins önce nesnedeki **Yüzey** bileşeninden, yoksa fizik ya da görüntü malzemesinin adından okunur: `M_LVL_Metal`, `Tahta_Fizik`, `GrassTexture` kendiliğinden tanınır. Eşleme ve anahtar kelimeler: `Assets/_JamKit/Resources/JamKitSurfaces`.
- Vitrin'deki "Müzik ve yüzeyler" odasında altı zemin şeridi, bir müzik bölgesi ve çatışma düğmesi var.

### SFX Lab (A5)
- **Tools → Hadebameyi → Ses → SFX Lab.** Sesi katmanlardan kurar: ton (sinüs, üçgen, kare, testere, armonikli), metal çınlama ya da gürültü. Her katmanda zarf (vuruş, kabarma, sürekli), perde kayması, alt/üst kesme, tekrar ve yarım ton dizisi (arpej: `0 4 7 12`), ses düzeyi dalgalanması var. Genel ayarlar: süre, sertlik, yankı, döngü.
- **Ön ayar:** Villa'nın 14 sesi, arayüz seti (tık, üzerine gelme, onay, geri, hata, bildirim, panel), nişancı sesleri (tabanca, tüfek, pompalı, roket, patlama, sekme, dipçik, isabet, toplama), kapı, alarm, hırlama, üç ortam döngüsü (rüzgâr, su, oda uğultusu), yüzey sesleri (6 adım, 5 isabet) ve üç müzik katmanı.
- **Müzik katmanı** kategorisi `MUS_<Ad>.wav` olarak `Assets/_Game/Audio/Music`'e kaydeder. Mutasyon müzikte bütün katmanları birlikte aktarır, ritmi bozmaz. Bunlar yer tutucudur; asıl müzik insan elinden çıkmalı.
- **Rastgele** seçili kategoride yeni bir ses üretir, **Mutasyon** mevcut sesi biraz değiştirir, **Geri al** önceki hale döner. Her değişiklikte ses çalar (boşluk ya da dalga görüntüsüne tıklama da çalar).
- **Kaydet:** `Assets/_Game/Audio/SFX/SFX_<Kategori>_<Ad>.wav` (44,1 kHz mono). **Varyasyon** 2–6 seçilirse `_01`, `_02`... diye hafif farklı çekimler yazar; **Ses Tanımı da oluştur** hepsini tek bir `Cue_<Kategori>_<Ad>` tanımında toplar (adım ve atış sesi tekrar ediyormuş gibi duyulmaz).
- Tarif klibin `.meta` dosyasında saklanır: klibe sağ tıklayıp **SFX Lab'da aç** ile düzenlemeye devam edilir.
- Üretilen ses bir başlangıç noktasıdır. Ses sorumlusu "AI sesi" gibi duyulmaması için onu gerçek kayıtla katmanlayabilir ya da tamamen değiştirebilir; tanım (`Cue_`) aynı kaldığı için oyunda başka bir şey değişmez.

### Oyun hissi (T9)
- **Geri Bildirim** bileşeni tek yerden sarsıntı, hit-stop, ekran flaşı, ölçek vuruşu, görüş açısı vuruşu, ses ve efekt verir. Herhangi bir olaydan `Play()` çağır. Vitrin'deki "Oyun hissi" odasında üç örnek var.
- Koddan: `CameraShake.Add(0.5f)`, `HitStop.Do(0.06f)`, `ScreenFlash.Flash(renk, süre)`, `Pool.Spawn(prefab, konum, dönüş, ömür)`.
- Ayarlardaki "Kamera sarsıntısı" kapatılınca sarsıntı çalışmaz.

### Palet, malzeme ve atmosfer (T10, T11)
- **Palet** (`Assets/_JamKit/Art/Palettes/PAL_*`): stil cümlesi, ışık hikâyesi ve rollere ayrılmış renkler. Bir paleti seçip Inspector'da **Paletten malzeme üret** düğmesine bas: her rol için `Jam/Matte` shader'lı bir `M_<Rol>` malzemesi oluşur. Renkleri değiştirip tekrar basınca malzemeler aynı dosyada güncellenir.
- Başlangıç paletleri: `PAL_Villa_Gunduz`, `PAL_Endustriyel_Karanlik`, `PAL_Gece_Gerilim`. **Bu paleti projenin etkin paleti yap** düğmesi HUD ve menü renklerini de belirler (prefab'ları yeniden kurunca).
- `Jam/Matte` shader'ı: iki tonlu ışık, isteğe bağlı doku ve vertex rengi, kenar ışığı, vuruş flaşı (`_FlashAmount`), çözülme (`_Dissolve`).
- **Tools → Hadebameyi → Görünüm → Atmosfer:** Gündüz, Alacakaranlık, Gece/Korku, Endüstriyel karanlık. Tek tıkla güneşi, ortam ışığını, sisi, gökyüzünü ve son işlemeyi uygular.
- AI ile üretilen görseller bu palete ve shader'a bağlanınca tek bir sanat yönünde durur. Kural: sahnede `Default-Material`, varsayılan gökyüzü ya da paletten olmayan renk kalmasın.

### Arayüz (U1, U2)
- `UI_HUD` prefab'ı: nişangâh, can, cephane, hedef satırı ve ekran kenarına yapışan hedef işareti, etkileşim istemi ve basılı tutma halkası, bildirim, altyazı, hasar yönü, isabet işareti. Koddan: `HudController.Toast`, `SetObjective`, `SetObjectiveMarker`, `ShowSubtitle`, `ShowHitMarker`, `SetAmmo`.
- `UI_Menus` prefab'ı: başlık (arka planda canlı sahne), duraklatma, ayarlar, bitiş ekranları ve 0,3 sn geçişler. Başlık ekranı için Oyun Döngüsü'nde "Sahne açılınca oyun hemen başlasın" kapatılır.
- Ayarlar `GameSettings` ile saklanır: fare hassasiyeti, görüş açısı, sesler, Y ters, kamera sarsıntısı, tam ekran.
- Yazı tipi şimdilik TMP'nin LiberationSans'ı (Türkçe harfler var). Asıl yazı tipi seçilince prefab'lar **Tools → Hadebameyi → Arayüz** menüsünden yeniden kurulur.

### Yeni level (V2)
- **Tools → Hadebameyi → Yeni level sahnesi:** ad, Sandbox mı, başlık ekranı, atmosfer. Oyuncu girişi, döngü, HUD, menüler, EventSystem, 32×32 zemin ve atmosfer hazır gelir. Gerçek level'lar Build Settings'e eklenir.

### Etkileşim paketi (E1–E4)
- **Kapı:** menteşeli ya da sürgülü; F ile, koddan ya da yaklaşınca açılır. Kilit: gerekli eşya ya da `Unlock()`. Menteşeli kapı oyuncudan uzağa açılır, NavMesh'i oyar.
- **Eşya** (`Create → Hadebameyi → Eşya`, `ITM_`) ve oyuncudaki **Envanter**. **Toplanabilir:** eşya ya da can; üstünden geçince ya da F ile; istersen yeniden çıkar.
- **Şalter** (aç/kapa, tek yönlü, kendiliğinden geri dönen düğme), **Basınç Plakası** (oyuncu ya da ağır fizik nesnesi), **Şifreli Kilit** ve **Şifre Kadranı** (F ile çevrilen rakamlar).
- Mantık: **Mantık Kapısı** (VE / VEYA / TEK), **Sayaç**, **Olay Sırası** (gecikmeli adımlar).
- Hacimler: **Tetik Hacmi**, **Ölüm Hacmi**, **Hasar Hacmi**, **Kontrol Noktası**, **Ses Bölgesi**. Scene görünümünde renkli kutu olarak görünürler.
- **Görev Zinciri:** sırayla hedefler (sinyal bekle, nesneyi kullan, N eşya topla, alana ulaş, hedefleri yok et, süre boyunca dayan, elle). HUD'a hedef ve işaret yazar; son adım oyunu kazandırabilir.
- Oyuncu Doğma Noktası'nda "kontrol noktasında yeniden doğ" ve "hak sayısı" ayarları var.

### Taşı, fırlat, yerleştir (E5)
- **Taşınabilir** (`Hadebameyi/Etkileşim/Taşınabilir`): Rigidbody'si olan nesneye eklenir. F ile alınır, F ile bırakılır, sol tıkla fırlatılır. Hafif nesne hızlı, ağır nesne yavaş uçar; 40 kg'dan ağır olan alınamaz ("Çok ağır"), ama oyuncu yürüyerek iter.
  - Sert çarpınca nesnenin yüzey sesi çalar (metal kutu metal sesi) ve düşmanlar sesi duyar: şişe fırlatıp muhafızın dikkatini dağıtmak için.
  - Fırlatılınca ilk çarptığı canlıya hasar verir (varsayılan 15).
  - "key" alanı yuvaların onu tanıdığı addır (`Pil`, `Kafatasi`).
- Taşırken silah aşağı iner ve ateş etmez; nesne fizikle tutulur, duvardan geçmez, bir yere takılıp çok geride kalırsa düşer.
- **Yuva** (`Hadebameyi/Dünya/Yuva`): doğru anahtarlı nesne yakına getirilince istem "Yerleştir" olur; yanlış nesnede "Bırak (buraya uymuyor)". Yakına bırakılan ya da fırlatılan doğru nesne de kendiliğinden oturur. `onFilled` / `onEmptied` olayları ve isteğe bağlı sinyal; "Nesne kilitlensin" açıksa bir daha alınamaz. "Bütün yuvaları doldur" bulmacası: yuvaların `onFilled` olayını bir **Sayaç**'ın `Add`'ine bağla.
- Basınç Plakası'nda "En az kütle" verilirse taşınan kasa da plakaya basar.
- Vitrin'deki "Taşı · fırlat · yerleştir" odası: iki pil ve iki yuva (kapı açılır), kasa ve plaka (ikinci kapı), itilecek ağır kasa, mankene fırlatılacak kutular.

### Nişancı paketi (C1–C5)
- **Silah** (`Create → Hadebameyi → Silah`, `WPN_`): bütün sayılar dosyada, ayrıntısı aşağıdaki "Silahlar ve vuruş hissi" bölümünde. Hazır: `WPN_Tabanca`, `WPN_Magnum`, `WPN_Pompali`, `WPN_Taramali`, `WPN_Sniper`, `WPN_Roketatar` ve bıçak `WPN_Bicak`.
- Oyuncudaki **Oyuncu Silahları**: 3 silah yuvası; 1–3, tekerlek ve omuz tuşlarıyla geçiş; R ile şarjör; sağ tık ile nişan. Silah görünüşü AssetPack modelinden kurulur ve ayrı bir kamerada çizilir, duvara girmez. İsabet izleri ve kıvılcımlar havuzludur.
- Oyuncu Doğma Noktası'nda "Başlangıç silahları" listesi var. Toplanabilir'in "Silah", "Cephane" ve "El bombası" türleri silah, mermi ya da bomba verir. Eller doluyken silaha bakıp F'ye basınca elindeki silah yere (kendi mermisiyle) bırakılır; zaten taşıdığın silahın mermisi alınır.
- **Mermi atan silah:** Silah dosyasında "Mermi atan silah" açılınca anlık atış yerine görünen bir mermi uçar (hız, yerçekimi, patlama yarıçapı, boyut, patlama sesi). Hazır: `WPN_Roketatar`. Mermi nişangâhın baktığı noktaya gider; atan kişi kendi patlamasından %40 hasar alır.
- **Bıçak (V):** her zaman elde, aşağıya bakın. **El bombası (G):** sayı HUD'da cephanenin yanında görünür (başlangıç 2, en fazla 4); seker, 2,2 sn sonra patlar. Değerler Oyuncu Silahları bileşeninde.
- Koddan kendi mermini atmak için: `Projectile.Template(ad, renk, boyut)` ile bir kalıp kur, `Pool.Spawn` ile kopyala, `Launch(konum, yön, atan)` çağır.
- **Düşman** (`Create → Hadebameyi → Düşman`, `ENM_`) ve **Düşman** bileşeni (`EnemyBrain`). Döngü: devriye → sese gitme → uyarı (tepki süresi) → çatışma → arama → devriye.
  - Algı: görüş konisi ve görüş hattı (camdan görür), silah seslerini duyar (`NoiseSystem`), görünce yakındaki arkadaşlarına haber verir.
  - Aynı anda en fazla 2 düşman ateş eder (`AttackTokens.Max`).
  - Asker, LD aracının ürettiği siper noktalarına koşar; görülünce ya da 6 saniye sonra yer değiştirir. Kuşatıcı olan arkadaşından farklı açı seçer.
  - Başının üstünde Türkçe haykırışlar çıkar ("Orada!", "Yandan dolanıyorum!"). Ölünce devrilip çözülerek kaybolur.
- Hazır düşmanlar (`Assets/_JamKit/Prefabs/Enemies`): `Enemy_Asker` (siper, kuşatma, seri atış), `Enemy_Kosucu` (bıçaklı, yakın dövüş), `Enemy_Taret` (sabit, kırmızı göz zayıf nokta), `Enemy_Patlayan` (koşup patlar), `Enemy_Manken` (saldırmaz, atış talimi). Kafa ×2, kol ve bacak ×0,75 hasar alır.
- Düşman verisinde **Pasif** açıksa düşman yürümez ve saldırmaz, yalnız vurulunca tepki verir. Çatışma Dalgaları'nda **Döngü** açıksa hepsi ölünce bekleyip baştan başlar.
- **Devriye Yolu:** çocuk nesneler sırayla devriye noktaları olur.
- **Çatışma Dalgaları** (`Encounter`): tetik hacmine girince, oyun başlayınca ya da elle başlar. Dalga listesi (prefab, sayı, bekleme, "ölmeden sonrakini başlatma"). Doğma noktaları çocuk nesneler, yoksa yakındaki LD "Düşman girişi" işaretleri. Oyuncunun görmediği noktayı seçer. Bitince sinyal ve olay verir; görev zincirinde "Sinyal bekle" adımıyla kullanılır.
- **Hedef Mankeni:** atış talimi; vurulunca parlar, düşer, 2,5 sn sonra kalkar.
- Düşmanların siper kullanması için level'da önce **NavMesh'i bake et**, **Kütüphane parçalarına otomatik rol ata**, **Siper noktalarını üret** (Tools → Hadebameyi → Level).

### Silahlar ve vuruş hissi (savaş çekirdeği A2)
Altı silah birbirinden farklı hissettirsin diye ayarlandı. Sayılar `Assets/_JamKit/Weapons/WPN_*.asset` dosyalarında; Inspector'da gruplara ayrılmış, her alanın Türkçe ipucu var. Play'de değiştirdiğin sayı Play bitince de kalır (ScriptableObject), o yüzden denerken ayarla. Bozarsan **Tools → Hadebameyi → Kurulum → Silah ayarlarını varsayılana döndür**.

| Silah | Karakteri | Hasar | Şarjör | Not |
|---|---|---|---|---|
| Tabanca | Hızlı, isabetli, hafif | 28 | 12 | Saniyede 7 atış, tetik başına bir mermi |
| Magnum | Yavaş, ağır, tek atış | 80 | 6 | Bir gövdeyi deler; sert tepme, uzun sarsıntı |
| Pompalı | Yakında yıkıcı | 9 × 15 | 6 | Her atış sonrası pompa; fişek fişek dolar, ateş edince dolum kesilir; 6 m sonrası hasar hızla düşer |
| Taramalı | Otomatik, desenli tepme | 21 | 30 | Tepme önce sağa, sonra sola tırmanır; fareyi aşağı çekince geri dönüş iptal olur |
| Keskin Nişancı | Dürbünlü, sürgülü | 140 | 5 | Dürbünde sallanır, Shift ile nefes tut; iki gövde ve 50 cm siper deler |
| Roketatar | Patlayıcı | 110 | 1 | Görünen mermi, alan hasarı |

- **Kafadan vuruş:** kafa vuruş kutusu ×2, üstüne silahın kafa çarpanı (magnum ×1,4, sniper ×1,6). Kafa ve gövde bir mermide tek gövde sayılır.
- **Mesafe:** her silahın "hasar düşmeye başlar / en düşük hasar mesafesi" ve en düşük oranı var.
- **Delme:** "delme sayısı" kaç gövde ya da siperden geçtiğini, "delme hasarı" her geçişte kalan oranı, "siper kalınlığı" ne kadar ince siperi delebildiğini söyler.
- **Yayılma:** belden ve nişanda temel yayılma; her atışta açılır (bloom), yürürken, havadayken açılır, çömelince daralır. Nişangâh çizgileri gerçek yayılmayı gösterir.
- **Tepme:** yukarı ve yana derece, ilk atış çarpanı, tepme deseni (eğri: şarjör boyunca yana kayma), nişanda ve çömelikken azalma, ateş bitince geri dönüş oranı ve hızı, ekran sarsıntısı, FOV vuruşu.
- **El hissi:** belde ve nişanda silah konumu, geri itme ve dönme, salınım, yürüme sallanması, namlu ağzı ve kovan çıkış noktası, namlu alevi boyu, iz sıklığı.
- **İsabet hissi:** isabet işareti (kafada kırmızı ve büyük, öldürmede çarpı), isabet, kafa ve öldürme sesleri, kısa zaman durması (hit stop). Düşmana giden "sendeleme" ve "kan" gücü A3'te düşman tepkilerini sürer.
- **Bıçak (V):** dokun: hızlı kesme (sağ, sol diye sırayla, 55 hasar); 0,35 sn basılı tutup bırak: saplama (130). Seni fark etmemiş düşmana arkadan saplama ×10 (sessiz öldürme). Vururken ileri atılırsın.
- Silah modelleri `AssetPack/Prefabs/04_DisMekan_Silah/AP_WPN_*`; yenisini eklersen Silah dosyasındaki "Model" alanına sürükle, konumları Play'de ayarla.
- Silah dosyasında **HUD ikonu** (`UI_Ikon_*`, cephane panelinde) ve mermili silahlarda **Mermi görünüşü** var: roketatar `AP_EQP_Roket` atar. Oyuncunun ve düşmanların attığı bomba `AP_EQP_ElBombasi` (Oyuncu Silahları ve düşman dosyasında "Bomba görünüşü"); boşsa küre.
- **İsabet işareti:** AssetPack `UI_Nisangah_Isabet` (gövde), `UI_Nisangah_KafaIsabet` (kafa, vurgu rengi), `UI_Nisangah_Oldurme` (öldürme, tehlike rengi ve büyük). Yakına düşen bomba uyarısı `UI_Ikon_BombaUyari`.

- **Nişangâh simgesi:** silah dosyasında "Nişangâh simgesi" (AssetPack `UI_Nisangah_*`) ve "Simge yayılmayla büyür" var. Tabanca ve magnumda nokta, pompalıda saçmanın alanını gösteren ve yayılmayla büyüyen halka, roketatarda roket simgesi, keskin nişancıda belden atış simgesi kullanılıyor. Yayılma çizgileri her silahta kalıyor.

### Düşman bedeni, kan ve vuruş hissi (savaş çekirdeği A3)
- Asker, koşucu ve manken **eklemli beden** (`Düşman Bedeni` bileşeni): kalça, gövde, kafa, ikişer parçalı kollar ve bacaklar. Her parça ayrı vuruş bölgesi ve çarpıştırıcı; kod ile yürür, nişan alır (gövde ve kafa oyuncuya döner), alçak siperde çömelir ve ateş etmeden önce doğrulur.
- **Vurulunca:** vurulan parça mermi yönünde savrulup yay gibi geri döner, gövde sarsılır. Silahların "sendeletme" gücü birikince düşman sendeler: saldırısı ve yürüyüşü kesilir (bacak ve kafa vuruşu daha çok sendeletir). Ağır vuruş geri iter.
- **Ölüm:** beden ragdoll olur, öldüren vuruş itkisini verir (pompalı ve magnum fırlatır), silah elinden düşer. Ceset kalır, altında kan gölü büyür; en çok 14 ceset (fazlası eskiden başlayarak çözülür).
- **Kan:** her isabette çıkış yönüne fışkırma ve sis, arkadaki duvara ve yere kalıcı leke. Öldüren kafa vuruşu yeterince güçlüyse (magnum, sniper, yakından pompalı, bıçak saplaması) kafa parçalanır; kol ya da bacağa güçlü öldürücü vuruş uzvu koparır; patlama 2 uzva kadar koparır. Kesik yerlerden kalp atışı ritmiyle kan fışkırır.
- **Oyuncu:** yaralanınca ekran kenarı kana bular, can %30'un altına inince kalp atışı duyulur ve kenar nabız gibi atar.
- **Hepsi tek dosyada:** `Assets/_JamKit/Resources/JamKitHitFeel.asset` (**Vuruş Hissi Profili**): savrulma gücü ve yay sertliği, sendeleme eşiği ve süresi, geri itme, ragdoll itkisi, ceset sınırı ve ömrü, kan rengi ve miktarı, leke boyu, kan gölü çapı, kafa parçalanma ve uzuv kopma eşikleri (silahların "kan" değeriyle karşılaştırılır), parça sayısı, kanlı ekran gücü, düşük can eşiği, kalp atışı sesi, hit-stop çarpanı. Play'de değiştir, anında etkilenir. Kan rengini değiştirince lekeler için **Tools → Hadebameyi → Kurulum → Kan lekelerini yeniden üret**.
- Kan istemeyen bir level için profilde "kan miktarı" 0 ve eşikler 1,01 yeterli.
- Vitrin'de **Kan ve Tepki** odası: dört manken, ölünce 4 sn sonra yeniden gelir.

### Takım halinde düşünen düşmanlar (savaş çekirdeği A4)
- **Takım (`EnemySquad`):** çatışmadaki düşmanlar oyuncu hakkında bildiklerini paylaşır: son görülen yer, siperde saklanıyor mu, aynı yerde ne kadar oyalandı. Saniyede bir rol dağıtılır:
  - **Baskıcı:** oyuncuyu siperde tutar ve göremese de son yerine ateş eder. Ağır silahlı olan, yoksa oyuncuyu gören seçilir.
  - **Kuşatıcı:** takımın üçte biri kadar düşman, baskıcıdan en az 60° farklı açıdaki bir sipere koşar. Önce hücumcu seçilir.
  - **Bombacı:** oyuncu aynı yerde 3 sn oyalanırsa (siperde saklanıyorsa daha erken) bomba atar. Oyuncunun yanında arkadaşı varsa atmaz.
  - **Hücum:** yakın dövüşçüler ve patlayanlar doğrudan saldırır.
  - **Gözcü:** keskin nişancı uzaktan bekler.
- **Bireysel kararlar (`EnemyTactics`, fayda puanı):** her düşman 0,16–0,28 saniyede bir (ve bir şey değişince hemen) durumuna bakıp en yüksek puanlı taktiği seçer:
  - sipere geç, alçak siperde çömelip ara ara doğrularak ateş et
  - baskı ateşi, kör ateş (mermi yakından geçerken başını çıkarmadan)
  - kuşat, siperden sipere ilerle
  - yer değiştir (görüldüyse ya da yandan dolanıldıysa)
  - geri çekil (can azsa, bir kez), siperde şarjör değiştir
  - bombadan kaç, bomba at
  - kimse 4 sn oyuncuyu görmezse siperi bırakıp son görülen yere git, aramada yelpaze gibi dağıl

  Puanlar **Taktik ağırlıkları** dosyasında (Silah ve Vuruş Atölyesi > Düşman türleri), kod açmadan değişir.
- **Gerçekçi atış:** düşman oyuncunun görünen parçasına nişan alır (göğüs, kafa, kalça, diz sırasıyla); alçak siperin arkasındaysan yalnız kafan hedeftir, siper mermiyi gerçekten keser. Arkadaşı ateş hattındaysa ateş etmez; mermileri arkadaşına işlemez (bombası ise işler).
- **Baskı:** oyuncunun mermisi yakından geçen düşman siner, alçak siperde çömelir, isabeti düşer; arkadaşı ölünce yakındakiler irkilir ve "Adam vuruldu!" diye bağırır.
- **Zayıf anı kollamak:** oyuncu şarjör değiştirmeye başlayınca ya da canı %30'un altına inince, onu gören en yakın düşman "Şarjör değiştiriyor! Üstüne!" ya da "Yaralandı! Bitirin onu!" diye bağırır ve bütün takım yeniden düşünür. O anda siper daha az çekici olur: hücumcular ilerler, kuşatıcılar hızlanır, ötekiler açıkta ateşe devam eder. Yazılar düşman dosyasında.
- **Bomba uyarısı:** oyuncunun yakınına (patlama yarıçapı + 3 m) canlı bir bomba düşünce nişangâhın çevresinde, bombanın yönünde kırmızı, yanıp sönen bir "!" belirir. Bombacının "El bombası!" haykırışı da telsiz sesiyle duyulur.
- **Ayak sesleri:** düşmanların her adımı zemine göre (beton, metal, çim...) 3B çalar; koşarken daha yüksektir. Karanlıktaki devriyeyi ya da arkadan gelen hücumcuyu duyarsın. Güç: düşman dosyası > "Ayak sesi" (Ağır 1,5, Kalkanlı 1,25, 0 = sessiz).
- **Karanlık ve fener:** oyuncu karanlık bir Işık Bölgesi'ndeyken ve feneri kapalıyken düşman onu ancak 7 m'den görür (düşman dosyası > Algı > "Karanlıkta görme"). Fener açıksa 30 m'den görür. Fener devriyedeki ya da arayan bir düşmanın yüzüne tutulursa düşman "Işık! Kim var orada?" diye ışığın geldiği yere gider. Örnek: Level tasarımı sahnesindeki karanlık oda.
- **Düşman ateşini hissetmek:** düşman ateş edince namlusunda kısa alev ve ışık çakar. Iskalanan mermi oyuncunun 1,5 m yakınından geçerse yönlü bir vızıltı (`Cue_Vizilti`) ve hafif kamera sarsıntısı olur. Haykırışlardan önce telsiz cızırtısı (`Cue_Telsiz`) duyulur. Sesleri düşman dosyasındaki "Ses ve haykırışlar" bölümünden değiştir; SFX Lab ön ayarları: Düşman / Mermi vızıltısı, Telsiz cızırtısı.
- **Haykırışlar** planı duyurur: "Baskı ateşi!", "Yandan dolanıyorum!", "El bombası!", "Bomba! Dağılın!", "Geri çekiliyorum!", "Şarjör!", "İlerliyorum!", "Görüldüm, yer değiştiriyorum!". Takım sırayla konuşur; bomba uyarısı sırayı beklemez. Hepsi düşman dosyasındaki "Ses ve haykırışlar" bölümünde.
- **Karakter görünümü:** insan biçimli düşmanlar AssetPack'in rig'li karakterlerini giyer:

  | Düşman | Karakter |
  |---|---|
  | Tim Askeri, Manken | TaktikAsker |
  | Kapı Kırıcı | GuvenlikBotu |
  | Keskin Nişancı | KeskinNisanci |
  | Topçu | TaktikAsker (göğsünde `AP_EQP_BombaKemeri`, vurulunca patlar) |
  | Kalkan Öncüsü, Ağır Makineli | AgirZirhli (Ağır'da kırılan `AP_EQP_ZirhGogus` ve `AP_EQP_ZirhKask`, sırtında soğutucu) |
  | Gölge | KorkuGolge (iki kırmızı göz parıltısı) |
  | Fanatik | PatlayiciMinyon (göğsünde bomba yeleği) |
  | Komutan | TaktikAsker (telsiz, anten, kırmızı kol bantları) |
  | Sıçrayan | TaktikAsker (sırtında itici) |

  Karakter Görünümü bileşeni, karakterin kemiklerini her karede kuklanın duruşuna kopyalar: yürüme, nişan, çömelme, vurulma, sendeleme ve ölümde ragdoll. Vuruş bölgeleri, fizik ve parçalanma kuklada kalır; kafa ya da uzuv kopunca karakterin o parçası gizlenir. Kutu kuklayı görmek için prefab'da "Karakter görünümü"nü kapat. Karakter değiştirmek için `JamKitEnemyAssets` içindeki `Dressed(..., "CHR_AP_...")` satırını değiştir ve prefab'ları yeniden kur.
- **Türler:** on seçkin tür (Tim Askeri, Kapı Kırıcı, Keskin Nişancı, Topçu, Kalkan Öncüsü, Ağır Makineli, Gölge, Fanatik, Komutan, Sıçrayan). Her birinin insanüstü yeteneği, uyarısı ve çaresi, ortak tepkisel yapay zekâ ve yeni tür yapmak: [Düşman rehberi](Dusman_Rehberi.md). Dosyalar `Assets/_JamKit/Enemies/ENM_*`, prefab'lar `Prefabs/Enemies`, yetenekler `Runtime/AI/Abilities`. Örnek sahne: **Örnek Sahneler → Düşmanlar (yapay zekâ)**.

- **Yeni tür yapmak:** bir `ENM_` dosyasını kopyala. Davranış ayarları:
  - "Taktik": siper, kuşatma, baskı, ilerleme, kör ateş, geri çekilme eşiği, sendeleme çarpanı, sinme
  - "Saldırı": saçma sayısı, şarjör, doldurma süresi
  - "Nişan lazeri"
  - "El bombası"

  Prefab'ı da kopyalayıp yeni veriyi ver. Zırh ve kalkan, her **Vuruş Bölgesi**nin "Zırh ve kalkan" bölümünden kurulur: zırh dayanıklılığı, içeri geçen oran, kalkan.
- **Hata ayıklama:** **Oyun Testi Tezgâhı** penceresi çatışmadaki her düşmanın rolünü ve taktiğini gösterir.
- Vitrin'de iki oda daha var:
  - **Düşman Türleri** galerisi: saldırmazlar ama vurulunca tepki verirler; kalkanı, zırhı ve lazeri burada dene.
  - **Takım Savaşı**: asker, hücumcu, bombacı ve keskin nişancı birlikte gelir; ardından kalkanlı ve ağır.

### Silah ve Vuruş Atölyesi (savaş çekirdeği A5)
- **Tools → Hadebameyi → Stüdyolar → Silah ve Vuruş Atölyesi**; Jam Merkezi'nde de var.
- **Ne zaman değişir:** Play'de değiştirdiğin her şey anında etkiler ve Play bitince de kalır, çünkü sayılar veri dosyalarında.
- **Silahlar sekmesi:** silahı seç; Inspector'daki bütün bölümler pencerenin altında. Üstte şunlar var:
  - **Mesafe** (10 / 25 / 50 m düğmeleri) ve **nişanda / belden**.
  - Bir atışın gövde, kafa ve uzuv hasarı.
  - Atış arası (pompa ve sürgü dahil), boş şarjörden doldurma süresi (tek tek doldurma dahil), sürekli hasar/sn ve pompalıda saçmanın ne kadarının hedefe düştüğü.
  - **Öldürme süresi tablosu:** her düşman türüne gövde, kafa ve uzuv ayrı. Zırh "(zırh)" diye işaretlenir; kalkan önden "kalkan" yazar.
  - **Mesafeyle hasar** eğrisi ve **tepme deseni**: bir şarjör basılı tutunca nişanın nereye gittiği, belden ya da nişanda.
  - **Ön ayar:** ad yaz, Kaydet. Dosya `Assets/_JamKit/Weapons/OnAyarlar/` altına gider ve oradan yüklenir.
  - **Varsayılana dön:** yalnız kit silahları için; model ve sesler değişmez.
  - **Eline ver** ve **Poligona git** Play'de çalışır.
- **Türkçe alan adları:** Silah, Düşman, Vuruş Hissi, Taktik ve Zorluk dosyalarında alanlar Türkçe adla görünür (`[DisplayLabel("...")]`; koddaki ad İngilizce kalır). Kendi veri dosyanda da kullanabilirsin; `[Range]` / `[Min]`'den önce yaz.
- **Taktik ağırlıkları** (Düşman türleri sekmesinin en üstü; `Assets/_JamKit/Resources/JamKitTactics.asset`): bütün düşmanların taktik puanları. Her düşman yarım saniyede bir taktikleri puanlar ve en yükseğini seçer. Siper puanlarını artırınca düşmanlar daha çok saklanır, ilerleme ve kuşatmayı artırınca daha saldırgan olurlar. "Varsayılana dön" kitin ayarına döndürür.
- **Düşman türleri sekmesi:**
  - Türün açıklaması ve seri hasarı.
  - Oyuncunun tek başına ne kadar dayandığı.
  - Her silahla öldürme süresi.
  - **Önüme doğur** (saldırır) ve **Saldırmadan doğur** (zırhı ya da kalkanı denemek için).
  - Bütün ayarlar.
- **Zorluk sekmesi:** Kolay, Normal ve Zor düzeylerinin sayıları (`Assets/_JamKit/Resources/JamKitDifficulty.asset`): düşman hasarı, isabeti (sapma), tepki süresi, keskin nişancının kilitlenme süresi, düşman canı, aynı anda ateş eden en çok düşman, bomba sıklığı. Bu sayılar düşman dosyalarındaki değerlerle çarpılır; Normal düzey, dosyalardaki değerlerin kendisidir. Oyuncu düzeyi **Ayarlar → Zorluk**'tan seçer, seçim kalıcıdır.
- **Vuruş hissi sekmesi:** Vuruş Hissi Profili. **Hafif** (az kan, parçalanma yok), **Varsayılan** ve **Vahşi** (bol kan, kolay parçalanma) ön ayarları var; sesler korunur.
- **Uzun Atış Poligonu (Vitrin):**
  - Odanın sağındaki 56 m'lik şeritte 10, 25 ve 50 m'de mankenler var; ölünce 2,5 sn sonra yeniden gelirler.
  - Şeridin üstündeki tabela son isabeti yazar: hasar, parça, mesafe, kalan can.
  - Masalarda keskin nişancı, magnum ve taramalı var.
- **Keskin nişancı:** dürbündeyken Shift artık koşturmaz, nefes tutturur (nişan koşmanın önüne geçer).
- Oynanış ve Denge Stüdyosu'nun TTK satırı da aynı hesabı kullanır: mesafe sürgüsü, zırh ve kalkan.

### Fener ve ışık kiti (G1)
- **Fener** oyuncuda hazır: **T** (gamepad: yön yukarı) açar/kapar. Yumuşak gölgeli, sıcak bir huzme; eldeki silahı aydınlatmaz. Ayarlar oyuncunun **Fener** bileşeninde:
  - "Başta oyuncuda fener var" kapatılırsa fener bulunarak alınır (Toplanabilir → **Fener**).
  - Pil (varsayılan 150 sn) yanarken azalır, %20'nin altında titreyip kısılır, bitince söner. HUD'da canın üstünde **FENER** çubuğu görünür. Toplanabilir → **Fener pili** ("Doldurma oranı").
  - Koddan: `Flashlight.Current.Flicker(1.5f)` (korkutma anı), `SetOn`, `AddCharge`.
- **Işık Bölgesi** (`Hadebameyi/Hacim/Işık Bölgesi`): oyuncu içerideyken güneşi, ortam ışığını, yansımaları ve sisi kısar; gündüz dışarıdan karanlık binaya girilir. Palet malzemeleri (`Jam/Matte`) de kararır; yalnız fener, lambalar ve parlayan renkler kalır. Çıkınca her şey geri gelir.
- **Titreyen Işık** (bir Light'a eklenir): titreme, arızalı (ara sıra söner), nabız, yanıp sönme ya da harf deseni (`a` sönük, `m` normal, `z` iki kat; saniyede 10 harf). "Yalnız yanarken görünen nesneler" ampul parıltısı için; söndüğünde cızırtı sesi çalabilir.
- **Alarm Işığı**: dönen çakar (iki karşılıklı huzme), nabız ya da yanıp sönme; paletin Tehlike rengi. `Activate` / `Deactivate` / `Toggle`, döngülü siren sesi, istenirse açıkken müziği çatışma düzeyinde tutar.
- **Işık Grubu**: altındaki ışıkları birlikte açar, kapatır, titretir. `Blackout()`: lambalar en uzaktan oyuncuya doğru sırayla titreyip söner. Bir **Tetik Hacmi**'nin `onEnter` olayına bağla: "koridorun ışıkları söner" anı.
- Vitrin'deki "Işık ve karanlık" odası: karanlık bölge, sırayla sönen lamba dizisi (sona yürü, düğmeyle yeniden yak), arızalı ve desenli lamba, alarm düğmesi, fener pili.

### Efektler ve decal'ler (A12, C6)
- `Vfx.Play(VfxKind.Patlama..., konum, yön)`: patlama (duman ve ışık flaşıyla), kıvılcım, sıvı sıçraması, toplama parıltısı, toz, konfeti. Renkler etkin paletten gelir, havuzludur. Geri Bildirim bileşeninde "Kitin hazır efektlerinden biri" alanıyla da seçilir.
- `Decals.Spawn(DecalKind..., nokta, normal, boyut, ömür)`: mermi izi, yanık, leke (URP Decal). Palet değişince **Tools → Hadebameyi → Kurulum → Efekt ve decal varlıklarını kur** ile yeniden üret.
- **Ortam Tozu** bileşeni: bir kutu içinde yavaşça süzülen toz; iç mekânları canlı gösterir.
- **Patlayıcı Nesne** ve `Prop_PatlayanVaril` prefab'ı: canı bitince kısa bir gecikmeyle patlar (variller zincirleme patlar), alan hasarı, yanık izi, sarsıntı ve düşmanların duyduğu bir ses çıkarır.
- Düşmanlar vurulunca sıvı sıçrar, patlayan düşman yanık izi bırakır, toplanabilirler parıltı, sert inişler toz çıkarır.

### Test, hata ve build (A1, A14–A16)
- **F1:** hile paneli (ölümsüzlük, uçma, zaman ölçeği, ışınlanma, düşmanları öldür, hedefi atla, kazan/kaybet). **F3:** FPS ve durum katmanı. Yalnız editörde ve geliştirme build'inde çalışır.
- **F8:** hata bildir. Ekran görüntüsü `Documents/Jam/Hatalar/` altına kaydedilir ve `Documents/Jam/Hata_Listesi.md`'ye satır eklenir. Build'de dosyalar oyunun kayıt klasörüne yazılır.
- **Tools → Hadebameyi → Build:** Windows (yayın), WebGL, Windows (geliştirme). `_Game/Scenes`'teki sahneleri alır (henüz yoksa Vitrin'i; Sandbox'takiler girmez). **Windows (yayın, yalnız açık sahne)** yalnızca açık sahneyi alır ve oyun onunla açılır; Sandbox'taki `Roguelike_Deneme` oyununun build'i böyle alınır. Çıktı: `Builds/Jam/<Ad>_<sürüm>_<platform>.zip`, itch.io'ya yüklenmeye hazır. Unity kapalıyken: `powershell -NoProfile -File .\Tools\Build-Jam.ps1 [-WebGL]` (bu betik henüz denenmedi).
- **Tools → Hadebameyi → Level:** NavMesh'i bake et, siper noktalarını üret, kütüphane parçalarına otomatik rol ata, **Buradan oyna (Ctrl+Shift+P)**, seçimi bölüm prefab'ı yap (`_Game/Levels`).

## Bilinen notlar
- Sahneye 3B yazı (`TextMesh`) koyarsan **Dünya Yazısı** bileşenini (`Hadebameyi/Görünüm/Dünya Yazısı`) de ekle. Yoksa yazı Play'de duvarların arkasından görünür (ekrandaki HUD, Unity'nin yazı malzemesini "her şeyin önüne çiz" moduna sokuyor). Vitrin yazıları ve düşman haykırışları bunu kullanıyor.
- Unity bir sahne açıkken test çalıştırınca "Scene(s) Have Been Modified" diye sorabilir; önce sahneyi kaydet.
- Bir modülün kodu yeniden derlendikten sonraki ilk Play'de görüntü bir anlığına eksik görünebilir (shader'lar arka planda derleniyor).
- Villa'nın 8–11 katmanları ve menüleri kitle çakışmaz; "Prepare game scene" yine de kullanılmamalı.

## Claude ile çalışma

Unity açıkken Claude derleme, test ve Play denemesini kendisi yapar (CLAUDE.md → "Unity açıkken doğrulama"). Yeni bir mekanik isterken kitteki bileşen adlarını söylemen yeterli; Claude bu rehberi ve kit kodunu okur.
