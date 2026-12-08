# Hadebameyi Jam Stüdyosu — Ekip Rehberi ve Diğer AI (Claude) Devir Notu

> **Oluşturan:** Antigravity · **Tarih:** 2026-12-06 / 2026-12-07  
> **Dal:** `halil/antigravity-jam-studyosu` (taban: `halil/kit-g1-isik` @ `d5eb859`)  
> **İzolasyon Garantisi:** `halil/kit-g1-isik`, `main`, `CLAUDE.md`, `.claude/*`, `docs/superpowers/*`, `Documents/Jam/Kit_Rehberi.md`, `Assets/_JamKit/Runtime/*`, `Assets/_JamKit/Vitrin/*` ve `Assets/_LevelProject/*` dosyalarından **hiçbiri değiştirilmedi**. Tüm yeni araçlar ve hazır varlıklar yalnızca `Assets/_JamKit/Editor/Studio/`, `Assets/_JamKit/Tests/Studio/`, `Assets/_JamKit/AssetPack/` ve `Tools/AssetPack/` altındaki yeni dosyalardadır.

---

## 1. Ekip İçin Jam Stüdyosu Araç Haritası

Level Design dışındaki bütün dalların jam boyunca hızla ve kod yazmadan çalışabilmesi için **13 yeni Editör penceresi** ve **A22 Inspector geliştirmeleri** eklendi. Hepsine tek noktadan **Tools → Hadebameyi → Jam Merkezi (Tüm Araçlar)** penceresinden ulaşılır.

| Rol | Pencere / Menü | Ne İşe Yarar? |
|---|---|---|
| **Herkes / Takım Lideri** | **Jam Merkezi** (`Tools → Hadebameyi → Jam Merkezi (Tüm Araçlar)`) | Proje nabzı, 6 rol başlatıcı kartı, kalıcı *"Tema Geldi (İlk 2 Saat)"* kontrol listesi, Sahne Doğrulayıcı (**A4**), Hata Panosu (**QA**), İtch.io Medya (**A20**) ve Import Denetimi (**A18**). |
| **Ses ve Müzik** | **Ses ve Müzik Stüdyosu** (`Tools → Hadebameyi → Stüdyolar → Ses ve Müzik Stüdyosu`) | Tüm `SoundCue` bankası, yer tutucu (`SFX_Yer_`) ilerleme çubuğu, editörde tek tıkla dinleme & klip değiştirme, **A6 Toplu WAV DSP İşleyici** (tepe normalizasyonu, sessizlik kırpma, 5 ms kenar solması, mono, Jam Import ayarları), katmanlı `MusicSet` senkron doğrulama, canlı `SurfaceAudio` malzeme testi ve ses denetimi. |
| **Görsel ve Sanat** | **Sanat ve Görünüm Stüdyosu** (`Tools → Hadebameyi → Stüdyolar → Sanat ve Görünüm Stüdyosu`) | Palet yönetimi ve tek tıkla *"Tümünü Senkronla"* (Malzeme + HUD + Menü + VFX), **A3 Greybox'tan Sanata** (`M_LVL_*` / `Default-Material` → etkin palet `Jam/Matte` ve prefab değişimi), **A9 Doku İşleyici** (canlı Önce/Sonra, palete indirgeme, Bayer 4×4 dither, seamless döşeme, `T_*.png`), **A10 Model Doktoru** (1,8 m oyuncu ölçeği, taban pivot, collider, `SM_` prefab), **A13 Slop Denetimi & AI Varlık Kaydı** (`Documents/Jam/AI_Varlik_Kaydi.md`) ve `Sanat_Kilavuzu.md` üretici. |
| **Görsel / Level** | **Kodsuz Prop Atölyesi (A11)** (`Tools → Hadebameyi → Stüdyolar → Kodsuz Prop Atölyesi (A11)`) | Blender açmadan 12 adet çok parçalı, etkin paletli (`Jam/Matte`), taban pivotlu, collider'lı, yüzey etiketli ve opsiyonel mekanikli (`Interactable`, `Carryable`, `LightFlicker`, `AlarmLight`, `ExplosiveProp`, `LDRole`, `WorldText`) prop üretir; sahneye koyar veya `_Game/Prefabs/Props/` paketine kaydeder. |
| **Görsel / Level (G1)** | **Işık ve Atmosfer Stüdyosu (G1)** (`Tools → Hadebameyi → Stüdyolar → Işık ve Atmosfer Stüdyosu (G1)`) | Aktif sahnedeki tüm ışıkların mikseri, URP/WebGL gerçek zamanlı gölge bütçesi uyarısı, tek tıkla G1 pratik ışık kurulumları (arızalı floresan, dönen alarm, karanlık bölge, sıcak aplik, koridor karartma) ve canlı `AtmospherePreset` ayarlayıcısı. |
| **Arayüz (UI)** | **Arayüz (UI) Stüdyosu** (`Tools → Hadebameyi → Stüdyolar → Arayüz (UI) Stüdyosu`) | Palet UI renkleri için canlı **WCAG 2.1 kontrast oranı (AA/AAA)**, projedeki tüm `TMP_FontAsset` dosyalarında otomatik **Türkçe harf (`çğıöşüÇĞİÖŞÜ`)** taraması, tek tıkla paletli hazır ekranlar (`UI_Krediler`, `UI_Kontroller`, `UI_NotPaneli`, `UI_SayacKarti`), tekil bileşen üretici ve sahne Canvas/EventSystem/`InputSystemUIInputModule` denetimi. |
| **Game Dev / Tasarım** | **Oynanış ve Denge Stüdyosu** (`Tools → Hadebameyi → Stüdyolar → Oynanış ve Denge Stüdyosu`) | Tüm `WeaponData` için anlık/sürekli DPS ve her `EnemyData`'ya karşı **Gövde / Kafa TTK matrisi**: savaş çekirdeğinden (A5) beri seçilen mesafede hasar düşüşü, silahın kafa bonusu, saçma isabeti, pompa / sürgü süresi, tek tek doldurma, zırh ve kalkan sayılır; ayrıntı için **Silah ve Vuruş Atölyesi**, kodsuz **Yeni Düşman Türü Sihirbazı** (`ENM_` + `Enemy_` prefab), sahne `Encounter` tehdit analizi, `PlayerData` zıplama/boşluk/güvenli düşüş/1 m blok/1,1 m tünel matematiği ve 3 hareket ön ayarı, canlı **Sinyal & UnityEvent Bağlantı Haritası** (kırık olay ve eksik anahtar avcısı) + **7 tek tıkla ön bağlantılı bulmaca/çatışma şablonu**. Ayrıca `WeaponData`, `EnemyData`, `PlayerData` Inspector'larında özet bilgi + **Varsayılana dön (A22)**. |
| **Yazar / Tasarımcı / Çaylak** | **Metin, Görev ve Haykırış Stüdyosu** (`Tools → Hadebameyi → Stüdyolar → Metin, Görev ve Haykırış Stüdyosu`) | Tüm düşman haykırışlarının (6 replik) tek ekranda düzenlenmesi + 4 ton ön ayarı (Askeri Taktik, Korku/Tarikat, Robot, Komedi) ve aktif sahnedeki bütün oyuncu metinlerinin (`ObjectiveSequence`, `Interactable`, `Door`, `Switch`, `Carryable`, `Counter`, `TextMesh`, `TMP_Text`) tek listede yazım/ton düzenlemesi + Markdown dışa aktarım. |
| **Level / Sanat / Çaylak** | **Hızlı Yerleştirme Paleti (A2)** (`Tools → Hadebameyi → Stüdyolar → Hızlı Yerleştirme Paleti (A2)`) | `_JamKit/Prefabs`, `_Game` ve `PrefabKutuphanesi` prefab'larını küçük resim ve aramayla listeler; SceneView'de `0,25 m` ızgara, `R` ile 90° döndürme ve tek tıkla yerleştirme fırçası sunar. |
| **Çaylak / Ekip Tanıtımı (S2)** | **Jam Akademisi** (`Tools → Hadebameyi → Stüdyolar → Jam Akademisi (Rol Dersleri & Sözlük)`) | `LDLessonWindow` modelinde ama diğer 5 dal için (Ses, Sanat, UI, Oynanış, QA/Çaylak) canlı otomatik kontrollü adım adım dersler, bilgi testleri ve 19 terimli ortak Türkçe Jam Sözlüğü. |
| **Game Dev / Görsel (T9/A12)** | **Oyun Hissi ve Efekt Stüdyosu** (`Tools → Hadebameyi → Stüdyolar → Oyun Hissi ve Efekt Stüdyosu`) | Sahnedeki `Feedback` bileşenlerine 6 tek tıkla oyun hissi ("juice") tarifi ve Play modunda canlı tetikleme, `VfxConfig` kontrolü, tek tıkla `AmbientMotes` ortam tozu kurulumları, canlı VFX/Decal testi ve animasyonlu `Ease` eğri galerisi. |
| **Takım Lideri / WebGL** | **Performans ve Build Doktoru** (`Tools → Hadebameyi → Stüdyolar → Performans ve Build Doktoru`) | Aktif sahne üçgen/gölge/collider röntgeni, en ağır 15 mesh listesi, hareketli nesneleri hariç tutan tek tıkla `BatchingStatic` optimizasyonu, `_Game`/`_JamKit` disk boyut bütçesi ve WebGL/itch.io yayın kontrol listesi. |
| **QA / Çaylak / Game Dev** | **Hızlı Oyun Testi Masası** (`Tools → Hadebameyi → Stüdyolar → Hızlı Oyun Testi Masası (QA)`) | Play modunda canlı telemetri (`GameLoop`, `PlayerMotor`, `Health`, `PlayerWeapons`, `Flashlight`, `MusicDirector`, `ObjectiveSequence`, `EnemyBrain` durumları & `AttackTokens`), tek tıkla test aksiyonları, hızlı sahne değiştirici (`_Game`, `Sandbox`, `Vitrin`) ve doğma/kontrol noktasına ışınlanma. |

---

## 2. Claude İçin Teknik Devir Özeti

### Git ve İzolasyon Durumu
- **Dal zinciri:** `halil/kit-g1-isik` (`d5eb859`, **dokunulmadı**) → `halil/antigravity-jam-studyosu` (tüm yeni commit'ler burada).
- **Çakışma riski:** Sıfır. Var olan hiçbir dosya düzenlenmedi; `CLAUDE.md`, `.claude/`, `docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md`, `Kit_Rehberi.md` ve `Vitrin.unity` olduğu gibi bırakıldı.
- **Assembly:** Yeni `.asmdef` açılmadı. Tüm yeni editör kodları `Assets/_JamKit/Editor/Studio/` altında (`JamKit.Editor.asmdef` kapsamında), tüm yeni EditMode testleri `Assets/_JamKit/Tests/Studio/` altında (`JamKit.Tests.asmdef` kapsamında). Runtime build'e sıfır ek yük biner.
- **Doğrulama:** Unity 6000.3.11f1 açık editörde 0 derleme hatası, 0 uyarı; `JamKit.Tests` EditMode **103/103 test geçti** (70 mevcut + 27 Studio + 6 AssetPack/LD uyumluluk testi); `LevelDesign.Tests` **184/184 test geçti** (**toplam 287/287**); `Tools/Denetim.sh` **0 hata, 0 uyarı** ile geçti.

### `docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md` Katalog Eşleşmesi

Aşağıdaki araç kalemleri bu dalda **Editör aracı olarak tamamlandı** — Claude bunları yeniden yazmak zorunda değil, doğrudan üzerine inşa edebilir:

| Katalog ID | Ad | Bu Daldaki Karşılığı |
|---|---|---|
| **A2** | Prefab paleti | `Studio/Hub/JamAssetPaletteWindow.cs` |
| **A3** | Greybox'tan sanata | `Studio/Art/JamGreyboxArtMap.cs` + `JamArtStudioWindow.cs` (Sekme 1) |
| **A4** | Sahne doğrulayıcı | `Studio/Hub/JamSceneValidator.cs` + `JamHubWindow.cs` (Sekme 2) |
| **A6** | Ses toplu işlem | `Studio/Audio/JamWavCodec.cs` (`JamAudioProcessor`) + `JamAudioStudioWindow.cs` (Sekme 2) |
| **A9** | Doku işleyici | `Studio/Art/JamTextureProcessor.cs` + `JamArtStudioWindow.cs` (Sekme 2) |
| **A10** | Model düzeltici | `Studio/Art/JamModelDoctor.cs` + `JamArtStudioWindow.cs` (Sekme 3) |
| **A11** | Kodla prop kiti | `Studio/Props/JamPropRecipes.cs` + `JamPropWorkshopWindow.cs` (12 parametrik prop) |
| **A13** | Slop kontrolü ve AI varlık kaydı | `Studio/Art/JamSlopAuditor.cs` + `JamArtStudioWindow.cs` (Sekme 4) |
| **A18** | Import ön ayarları (denetim & uygulama) | `Studio/Hub/JamMediaCapture.cs` (`JamImportAuditor`) + `JamHubWindow.cs` (Sekme 4) |
| **A20** | Ekran görüntüsü ve itch kapağı | `Studio/Hub/JamMediaCapture.cs` + `JamHubWindow.cs` (Sekme 4) |
| **A21** | Jam Merkezi penceresi | `Studio/Hub/JamHubWindow.cs` |
| **A22** | Ayar profili inspector'u (varsayılana dön) | `Studio/Design/JamDataResetContextMenu.cs` (`WeaponData`, `EnemyData`, `PlayerData`) |
| **Ekstra** | Rol Akademisi (5 dal), Metin/Bark Stüdyosu, Işık Mikseri, Sinyal Haritası & 7 Bulmaca Şablonu, Hata Panosu (XYZ ışınlanma), His & VFX Stüdyosu, Performans & WebGL Doktoru, Canlı Oyun Testi Masası | `Studio/Academy/`, `Studio/Narrative/`, `Studio/Lighting/`, `Studio/Design/`, `Studio/Hub/JamBugBoard.cs`, `Studio/Feel/`, `Studio/Perf/`, `Studio/QA/` |

---

## 3. Claude İçin Sonraki Yüksek Etkili İş Önerileri

Aşağıdaki kalemlere **bilinçli olarak dokunulmadı** (ya çalışma ortamına/plan dosyalarına ait oldukları için, ya da runtime/Vitrin/shader geliştirme gerektirdikleri için). Claude sıradaki oturumlarda bunlara odaklanarak kiti %100 tamamlayabilir:

1. **G1 Kapanışı + Dal Birleştirme (Öncelik 1):**
   - `halil/kit-g1-isik` üzerindeki G1 (Fener, Işık Bölgesi, Titreyen Işık, Alarm, Işık Grubu) Play doğrulamasını tamamla.
   - `halil/antigravity-jam-studyosu` dalı `halil/kit-g1-isik` üstünden açıldığı ve sıfır ortak dosya değiştirdiği için doğrudan fast-forward veya temiz merge ile dal zincirine eklenebilir.
   - İlerleme tablosunu (`docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md` §11) ve `Documents/Jam/Kit_Rehberi.md` dosyasını güncelleyerek yukarıdaki A2–A22 kalemlerini işaretle.

2. **A8 — Stil Geçişleri (URP Render Graph Full Screen Pass — Görsel Bütünlük Kaldıracı):**
   - `JamKit_URP` üzerine derinlik/normal tabanlı **kenar çizgisi (outline)**, **palet posterize / dither** ve opsiyonel **pikselleştirme (PS1/retro)** Volume bileşeni eklenmesi, jam'de farklı kaynaklardan gelen her 3B modeli anında tek elden çıkmış gibi gösterir.
   - Eklendiğinde `JamLightingStudioWindow`'un *"Canlı Atmosfer Ayarı"* sekmesine bu Volume bileşeninin 3-4 kaydırıcısı kolayca bağlanabilir.

3. **Runtime Oynanış Paketleri (Tema Esnekliği İçin En Değerli Eksikler):**
   - **E7 — Not, Altyazı ve Diyalog (`Readable` + `DialogueSequence` SO):** Bizim `JamUiStudioWindow`'daki `UI_NotPaneli` şablonu ve `JamNarrativeStudioWindow`'daki metin tarayıcısıyla doğrudan birleştirilebilir.
   - **E8 — Toplanabilir Sayacı, Skor ve Geri Sayım Zamanlayıcısı:** Bizim `UI_SayacKarti` şablonuyla anında çalışacak şekilde bağlanabilir.
   - **E6 — Hareketli Platform ve Asansör:** `PlayerMotor` zaten hareketli platform taşımayı destekliyor; düğmeyle çağrılan asansör bulmaca/dikey level'larda çok iş görür.
   - **G2 — Takipçi ve Saklanma Noktası (silahsız korku temaları için)** ve **G4 — Korku Olayı (`ScareEvent`, `LDExposure` ile oyuncunun görmediği yere yerleştirme)**.
   - **C7 — F.E.A.R. Ağır Çekim Refleksi** (`GameTime.SetFactor` + ses perdesi + soğuk renk Volume — temel hazır olduğu için hızlı çıkar).
   - **E9 — Kısa Ara Sahne (`CutsceneTrigger` + Timeline/Cinemachine)** ve **E10 (Işınlayıcı / Merdiven / Zıplama Pedi)**.

4. **Claude Ortamına Özgü Araçlar (Bilinçli Olarak Claude'a Bırakıldı):**
   - **A17 — `Tools/Denetim.sh` genişletmesi:** `_Game` ad önekleri (`SFX_`, `MUS_`, `T_`, `M_`, `SM_`, `UI_`), sınıf/dosya adı eşleşmesi, `_Game`/`_JamKit`/`_LevelProject` arası sınıf adı çakışması ve `_Game/Scenes` Build Settings kontrolü.
   - **A19 — `.claude/commands/` kısayol komutları:** `/mekanik`, `/ses`, `/hata`, `/build`, `/sahne-raporu`. Özellikle `/sahne-raporu` komutu doğrudan bizim `JamSceneValidator.ValidateActiveScene().ToMarkdown()` ve `JamWiringAnalyzer.AnalyzeActiveScene()` API'lerini `unity command script eval` ile çağırıp sıfır tekrar kodla zengin sahne raporu alabilir.
   - **A18 — Unity `PresetManager` Otomatik İçe Aktarma Ön Ayarları:** Biz şu an isteğe bağlı tarama/uygulama (`JamImportAuditor`) yaptık; Claude isterse `ProjectSettings/PresetManager.asset` üzerinden klasör bazlı otomatik `.preset` eşlemesi ekleyebilir.

5. **10 Aralık Dondurma Öncesi Son Doğrulamalar:**
   - `Tools/Build-Jam.ps1` (Windows + WebGL) gerçek çalıştırma testi (plan notunda henüz denenmediği yazıyor).
   - **S3 — LD aracının elle/CLI ile canlı kontrolü** ve **S2 — Ekip tanıtımında** `JamHubWindow` + `JamAcademyWindow` üzerinden her rolün kendi 5 dakikalık canlı kontrolünü geçmesi.
   - **İleri entegrasyon fikri:** `JamSceneValidator` batch giriş noktası eklenerek `Tools/Denetim.sh` veya CI akışından tüm `_Game/Scenes/*.unity` sahneleri tek komutla doğrulanabilir.

---

## 4. Level Design Uyumlu Hazır Asset Paketi (`Assets/_JamKit/AssetPack/`)

Blender 5.2 `bmesh` + Python üreticileri (`Tools/AssetPack/*.py`) ve Unity `JamAssetPackBuilder` ile **Level Design aracına (`LDRoles` / `LDRules` / `PrefabKutuphanesi` metrikleri ve pivotları) %100 uyumlu, tek tıkla tema paletine bürünen eksiksiz hazır varlık paketi** üretildi.

### İçerik Özeti
| Kategori | Klasör | Adet | Özellikler |
|---|---|---:|---|
| **01 · Mimari** | `AssetPack/Prefabs/01_Mimari/` | **16** | `4×4` karo zemin (`Y=-0.25..0`), 4m/2m iç duvarlar, **açık geçitli** tek kapı (`1.5×2.5m` + `LDRole.Kapi` lento), açık pencere (`2×1.2m`), çömelme kanalı ağzı + içi boş `3m` havalandırma kanalı, kare/yuvarlak sütun, menteşeli & sürgülü kapı kanadı, `32°` LD-uyumlu düz merdivenler (`Y2` & `Y4`, kaygan rampa collider'lı), korkuluk, tavan kirişi. |
| **02 · Siper, Endüstriyel & Araç** | `AssetPack/Prefabs/02_Siper_Endustriyel/` | **16** | Beton Jersey bariyer, kum torbası, taktik çelik siper, `L` siper (2 parçalı cepli collider), yüksek bariyer (`2.15m`), 1m/2m kasa, varil, yüklü palet, `6m` konteyner, `3.5m` yüklü depo rafı, jeneratör, yatay tank, forklift, kamyonet, flanşlı boru. Tüm alçak siperler kesin `0.90–1.20 m`, yüksek siperler `≥ 1.90 m`. |
| **03 · Ofis, Etkileşim, Işık & Ekipman** | `AssetPack/Prefabs/03_Ofis_Etkilesim/` | **16** | Ofis masası, döner sandalye, bilgisayar, dosya dolabı (`1.12m` alçak siper), sunucu rafı (`2.20m` yüksek siper), kontrol terminali, duvar şalteri, enerji pili & yuvası, tavan floresanı, duvar alarmı, sokak lambası (`YerIsareti`), ilkyardım çantası, cephane sandığı, anahtar kartı, güvenlik kamerası. |
| **04 · Dış Mekân & Silahlar** | `AssetPack/Prefabs/04_DisMekan_Silah/` | **12** | Çam & geniş yapraklı ağaç (`YerIsareti`), büyük kaya (`1.10m` alçak siper) & küçük kaya, park bankı, çöp konteyneri (`1.14m` alçak siper), `4m` güvenlik tel çiti, güvenlik kulübesi, **4 stilize FPS silahı** (Tabanca, Tüfek, Pompalı, Roketatar — kabza pivot `(0,0,0)`, namlu `+Z`). |
| **05 · Etkileşimli Hazır JamKit Prefab'ları** | `AssetPack/Prefabs/05_Etkilesimli_Hazir/` | **13** | Sahneye sürükle-bırak anında çalışan ve **sesleri (`SC_AP_*`) önceden bağlı** prefab'lar: Menteşeli/Sürgülü Kapı (`Door`), Patlayıcı Varil (`Health+ExplosiveProp`), Taşınabilir Kasa & Enerji Pili (`Carryable`), Enerji Yuvası (`Socket` key=`Pil`), Kontrol Terminali (`Interactable`), Duvar Şalteri (`Switch`), Arızalı Tavan Lambası (`LightFlicker`), Döner Duvar Alarmı (`AlarmLight`), İlkyardım/Cephane/Anahtar Kartı (`Pickup`). |
| **06 · Korku/Zindan & Bilim-Kurgu Teması** | `AssetPack/Prefabs/06_Tema_Korku_BilimKurgu/` | **16** | **Korku (8):** Taş kemer kapı duvarı (`1.5×2.5m` lento), demir parmaklık, mezar taşı, ahşap sandık, kırık sütun, mumlu ritüel masası, gotik fener direği, taş lahit. **Bilim-Kurgu (8):** Stasis kapsülü, altıgen bölme kapı duvarı, 3 ekranlı kavisli konsol, `4.6m` reaktör çekirdeği (`YerIsareti`), hologram masası, kablo köprüsü, enerji kalkanı siperi, uçan güvenlik dronu görseli. |
| **07 · Hazır Giydirilmiş Oda Modülleri** | `AssetPack/Prefabs/07_Hazir_Moduller/` | **4** | `4m` ızgaraya oturan, köşe kolonlu, kapılı/siperli/etkileşimli hazır odalar: `Mod_AP_Koridor_4x8`, `Mod_AP_GuvenlikOdasi_8x8` (pil+yuva bulmacalı), `Mod_AP_DepoOdasi_8x12` (siper zincirli), `Mod_AP_BilimLab_8x8` (reaktör + stasis odası). |
| **Kusursuz Dokular & Palet Malzemeleri** | `AssetPack/Textures/` & `AssetPack/Materials/` | **8 PNG + 14 Mat** | 512×512 seamless gri-tonlu dokular (`T_AP_BetonPanel`, `MetalPlaka`, `TuglaDuvar`, `AhsapTahta`, `IzgaraZemin`, `TehlikeSeridi`, `OlukluSac`, `ZeminKaro`) + etkin `Palette`'e bağlı `Jam/Matte` malzemeleri (`M_AP_*`). |
| **UI İkonları (Sprite)** | `AssetPack/UI/UI_Ikon_*.png` | **16 Sprite** | 256×256 SDF anti-aliased, kenar çizgili beyaz ikonlar (`Can`, `Cephane`, `Kalkan`, `AnahtarKarti`, `EnerjiPili`, `Fener`, `Bomba`, `Uyari`, `Hedef`, `Kilitli`, `AcikKilit`, `Kapi`, `Tehlike`, `Etkilesim`, `Tabanca`, `Tufek`) — `ItemDefinition.icon` ve HUD için doğrudan hazır. |
| **Prosedürel SFX & SoundCue** | `AssetPack/Audio/` & `Audio/Cues/` | **16 WAV + 16 Cue** | Mono 44.1 kHz 16-bit WAV efektler + hazır `SC_AP_*.asset` `SoundCue` varlıkları (tüm 13 etkileşimli prefab'a otomatik bağlı). |
| **Tek Tıkla Greybox → Sanat Eşlemesi** | `AssetPack/MAP_KutuphaneToAssetPack.asset` | **55 çift** | `PrefabKutuphanesi` greybox prefab'larını tek tıkla Blender AssetPack sanat prefab'larına dönüştürür (`Sanat Stüdyosu → Greybox'tan Sanata`). |
| **Katalog & Animasyon Vitrin Sahneleri** | `AssetPack_Katalog.unity` & `AssetPack_Animasyon_Vitrini.unity` | **2 sahne** | Tüm statik/etkileşimli prefab'ları, 6 rig'li karakteri, 10 hareketli hero prop'u, 12 yönlendirme tabelasını ve Pack 9/11 parçalarını sergiler. |

---

## 5. Maket-Çizgi Stil Yükseltmesi, 62 Animasyon ve Pack 7–12 (`halil/antigravity-stil-ve-animasyon`)

`halil/savas-cekirdegi` (`abdea1e`) tabanı üzerine **sıfır çakışma ile** eklenen 2. büyük paket (ayrıntılar: `Documents/Jam/Stil_Rehberi_ve_Varlik_Plani.md`):

- **İmza Stil Şablonu ("Hadebameyi Maket-Çizgi"):** Tüm Pack 1–12 modellerinde (124+ FBX) Blender aşamasında pişirilmiş Vertex Color temas AO'su, pahlı mimari silüetler ve `JamAnimationStudioWindow` (14. Stüdyo penceresi) üzerinden tek tıkla değiştirilebilen **4 stil ön ayarı** (`MaketCizgiKlasik`, `KeskinCizgiRoman`, `KaranlikEndustriyel`, `PastelMinyatur`).
- **62 Snappy Stilize Animasyon Klibi + 13 AnimatorController:** 22 Karakter (`AC_AP_Karakter`), 12 FPS Silah (`AC_AP_Silah`), 20 Dünya/Mekanizma (`AC_PRP_*`), 8 UI/HUD (`AC_AP_UI`).
- **6 Rig'li Stilize Karakter + Taktik Kalkan (`08_Karakterler/`):** `CHR_AP_TaktikAsker`, `CHR_AP_AgirZirhli`, `CHR_AP_KorkuGolge`, `CHR_AP_GuvenlikBotu`, `CHR_AP_KeskinNisanci`, `CHR_AP_PatlayiciMinyon` + `AP_EQP_TaktikKalkan` (tamamı aynı 12 kemikli rig + `Weapon_R` soketi).
- **10 Hareketli Hero Mekanizma (`09_Hareketli_Hazir/`):** Tavan fanı, dönen radar (`YerIsareti`), açılan sandık, lazer kapı, piston presi, sallanan ışıklı fener, ikiz namlulu taret, `4×4m` yük asansörü, kollu güvenlik bariyeri ve dönen kırmızı spot ışıklı alarm sireni.
- **Pack 9 (16 Yer İşareti, Dikeylik & Detay) · Pack 10 (8 FPS Nişangah/İsabet Sprite + 12 Duvara Sıfır Yönlendirme Tabelası `SGN_AP_*`) · Pack 11 (12 Geniş Mimari, Boss Arenası & Avlu Parçası):** Tamamı LD Kuralları uyumlu (`AlcakSiper 0.90–1.20m`, `YuksekSiper ≥ 1.90m`, `Rampa ≤ 35°`, açık geçitli çift kapı `LDRole.Kapi`).

### Ekip İçin Kullanım Kısayolları
- **Hızlı Yerleştirme Paleti (A2):** `Asset Paketi` sekmesinden 93 prefab'ı arayarak `0,25 m` ızgara + `R` döndürme ile doğrudan sahneye damgala.
- **Tema Paleti Değişince (0.1 sn):** `Tools → Hadebameyi → Stüdyolar → Asset Paketi → 2 - Etkin Paleti Tüm AssetPack'e Uygula` (veya **Jam Merkezi** üst çubuğundaki düğme) tüm 93 prefab'ın rengini anında yeni palete çevirir.
- **Blender / Python Üreticilerini Yeniden Çalıştırma / Genişletme:** Tüm 76 modelin, 8 dokunun, 16 ikonun ve 16 sesin kaynak üreteçleri `Tools/AssetPack/` klasöründedir (`blender_lib.py`, `gen_pack1_arch.py` .. `gen_pack5_themes.py`, `gen_textures.py`, `gen_ui_icons.py`, `gen_sfx_pack.py`). Claude yeni tema paketi eklemek isterse doğrudan `blender_lib.py` üstünden aynı koordinat/materyal sözleşmesiyle yeni modeller üretip `JamAssetPackBuilder` listesine ekleyebilir.
