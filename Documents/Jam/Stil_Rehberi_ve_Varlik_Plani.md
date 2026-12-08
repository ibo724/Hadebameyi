# Hadebameyi Görsel Stil Kılavuzu ve Öncelikli Varlık Planı
## İmza Stil Şablonu: **"Hadebameyi Maket-Çizgi"** *(Brutalist Architectural Maquette × Graphic Novel)*

> **Hazırlayan:** Antigravity · **Dal:** `halil/antigravity-stil-ve-animasyon` (taban: `halil/savas-cekirdegi` @ `abdea1e`)  
> **Amaç:** İnternette sık görülen erimiş/yamuk *"AI slop"* görünümünden tamamen uzak, **tek elden çıkmış, özgün, okunabilir, WebGL/Windows'ta 60+ FPS çalışan** ve jam teması ne gelirse gelsin (korku, bilim-kurgu, askeri, villa, soygun) tek tıkla renk paletine uyum sağlayan bir görsel + animasyon dili kurmak.

---

## 1. Neden "Maket-Çizgi" Stili? (Anti-Slop 5 Altın Kural)

1. **Pahlı ve Konik Mimari Silüetler (Sıfır Ham Kutu, Sıfır Erimiş Organik Çamur):**
   - Her büyük kütlede belirgin sert pahlar (`0.015–0.05 m`), genişletilmiş taban/omuz ve daralan bel/gövde oranı (heroic taper), koyu yapısal iskelet çerçeveleri (`Mat_Koyu`) ve asimetrik hikâye detayları (`Mat_Vurgu` / `Mat_Tehlike`) bulunur.
   - Bir parça 25 metre uzaktan yalnız siyah silüetiyle bile ne olduğu anlaşılır.
2. **Vertex Renkli Taban Gölgelendirmesi (Baked Maquette AO):**
   - Her 3B modelde Blender aşamasında pişirilmiş dikey gradyan + alt temas gölgesi (`Y=0` çevresinde `0.68`, orta gövdede `0.97`, üst taçta `1.06`, aşağı bakan yüzeylerde `×0.84`) bulunur.
   - `Jam/Matte` shader'ının `_VertexColorStrength` (`0.42`) özelliğiyle sahnede ışık haritası (bake) olmasa bile tüm objeler zemine ağır ve oturaklı basar — havada yüzüyormuş gibi durmaz.
3. **Keskin İki Tonlu Çizgi-Roman Gölge Geçişi + Renkli Kenar Işığı (Rim):**
   - Bulanık plastik PBR yok. `Jam/Matte` üstünde keskin iki ton (`_ShadeSoftness = 0.032`), paletin soğuk gölge tonu ve seçili metal/karakter/vurgu yüzeylerde okunaklı kenar ışığı (`_RimStrength = 0.18–0.38`) kullanılır.
4. **Tek Tıkla Tema Değişimi (Palet Özgürlüğü):**
   - Bütün modeller ve dokular gri-tonlu / palet-rol slotlu üretilir. Jam teması açıklandığı anda tek palet seçilip **"Etkin Paleti AssetPack'e Uygula"** denince tüm 100+ model ve karakter 0,1 saniyede yeni temanın renklerine geçer.
5. **Çizgi-Roman / "Snappy Graphic Punch" Animasyon Zamanlaması:**
   - Robotik sabit hızlı ya da jöle gibi yumuşak AI/sinüs salınımı yok!
   - Her harekette **Ön Hazırlık (Anticipation)** → **Hızlı Patlama (2–4 kare)** → **Hafif Aşım (Overshoot)** → **Keskin Oturma (Crisp Settle)** prensibi uygulanır (Spider-Verse / ULTRAKILL / Deep Rock Galactic hissi).

---

## 2. Öncelik Sırasına Göre Tüm Jam Varlık Planı (En Lazım → En Ekstra)

| Öncelik | Kategori | İçerik | Jam'deki Kritik Rolü | Durum |
|---|---|---|---|---|
| **P0** | **Stil Şablonu & Mevcut Varlık Güncellemesi** | `blender_lib.py` Vertex AO pişirme (`colors_type='SRGB'`), `M_AP_*` Maket-Çizgi gölge/rim kalibrasyonu, mevcut Pack 1–5 (76 model) yeniden dışa aktarımı + 4 Stil Ön Ayarı | Bütün projenin ilk kareden itibaren tek elden ve anti-slop görünmesi | **Tamamlandı ✓** |
| **P1** | **Rig'li Stilize Karakterler + 22 İskelet Animasyonu** | 6 farklı silüette rig'li karakter (`TaktikAsker`, `AgirZirhli`, `KorkuGolge`, `GuvenlikBotu`, `KeskinNisanci`, `PatlayiciMinyon`) + Taktik Kalkan + ortak 12 kemikli iskelet & `Weapon_R` soketi + **22 snappy iskelet animasyonu** (Idle Rahat/Çatışma, Yürü, Koş, Yan Adım Sol/Sağ, Siper Çömel/Bakış, Ateş, Şarjör, Yakın Vuruş, Bomba At, Fark Et, Hasar, Sendele, Yuvarlan Kaçın, Kalkan Savun, Keskin Nişan, Ölüm Geri/Ön, Etkileşim, Haykırış) + `AC_AP_Karakter.controller` | Düşmanların, NPC'lerin ve ara sahnelerin kutu adamlıktan çıkıp canlı, okunabilir ve karakterli görünmesi | **Tamamlandı ✓** |
| **P2** | **FPS Silah & El Animasyon Kütüphanesi (12 Klip)** | Tüm `AP_WPN_*` silahlarla uyumlu **12 FPS animasyon klibi** (Nefes, Yürüme, Koşma, Tabanca/Tüfek/Pompalı/Roket Tepmesi, Şarjör Değiştirme, Çekme/İndirme, Bıçak Savurma & Saplama) + `AC_AP_Silah.controller` | Oyuncunun her saniye baktığı silah hissinin ve görsel vuruşunun güçlenmesi | **Tamamlandı ✓** |
| **P3** | **Hareketli Dünya & Mekanik Hero Prop'ları (10 Model + 20 Klip)** | Tavan fanı, dönen radar anteni (`YerIsareti`), açılan sandık, lazer kapı bariyeri, tehlikeli piston presi, sallanan ışıklı fener, ikiz namlulu stilize taret, `4×4 m` yük asansörü platformu, kollu güvenlik bariyeri ve dönen kırmızı spot ışıklı alarm sireni + 10 otomatik `AC_PRP_*.controller` + kapı/drone/toplanabilir/kafes klipleri | Sahnelerin donuk maket yerine yaşayan, hareketli ve tehlikeli mekânlara dönüşmesi | **Tamamlandı ✓** |
| **P4** | **UI / HUD Mikro-Animasyonları + Nişangah/Tabela Paketi (Pack 10)** | **8 UI mikro-animasyonu** + `AC_AP_UI.controller` + **8 SDF nişangah/isabet/hasar yönü Sprite'ı** (toplam 24 UI Sprite) + **12 çerçeveli duvara sıfır yönlendirme ve tehlike tabelası** (`SGN_AP_*`: Çıkış, Oklar, Voltaj, Yasak Bölge, İlkyardım, Cephane, Sektör 01–03, Hedef Merkez) | Arayüzün cilalı indie FPS hissi vermesi + koridor/level yönlendirmesinin anında okunması | **Tamamlandı ✓** |
| **P5** | **Hikâye, Dikeylik, Boss Arenası & Avlu Paketleri (Pack 9 + Pack 11 — 28 Model)** | **Pack 9 (16):** Su kulesi, anten kulesi, heykel kaidesi, 4 m giriş kemeri (`YerIsareti`); 4 m tırmanma merdiveni, 4 m köprü, `20°` rampa, `4×4` ışıklık tavan; kablo makarası (`AlcakSiper`), el arabası, yangın tüpü, trafik konisi, saksı, beyaz tahta, otomat (`YuksekSiper`), alet arabası (`AlcakSiper`). **Pack 11 (12):** Çift kapılı duvar (`2.5×2.6m` + `LDRole.Kapi`), `1.05m` yarım duvar (`AlcakSiper`), `8×8m` avlu zemini, `4×4m` eğimli oluklu çatı, büyük boss kontrol masası (`AlcakSiper`), `3.5m` ikiz bobinli enerji kulesi (`YerIsareti`), asılı içi boş demir kafes, `2×2m` dikenli tuzak pedi, kollu bariyer, kırmızı telefon kabini (`YuksekSiper`), şemsiyeli avlu masası, `4×4m` açık taktik çadır. | Level Design Kuralları 18–22 (dikeylik, rampa, yer işareti), boss arenaları, avlu sahneleri ve **55 çiftlik Greybox → Sanat dönüşümü** için eksiksiz repertuar | **Tamamlandı ✓** |
| **P6** | **14. Stüdyo Penceresi + Canlı Vitrin + Otomatik Testler** | `JamAnimationStudioWindow` (4 tek tık stil şablonu, 62 klip canlı SceneView önizleme kaydırıcısı, 1 tıkla karakter/prop/tabela yerleştirme), `AssetPack_Animasyon_Vitrini.unity` canlı sergi sahnesi ve `JamAnimationAndStyleTests.cs` | Ekibin kod yazmadan tüm animasyon ve stilleri 5 saniyede kullanabilmesi + otomatik regresyon güvencesi | **Tamamlandı ✓** |

---

## 3. Jam Ekibi İçin 4 Hazır Stil Ön Ayarı (`Animasyon ve Stil Stüdyosu`)

Aynı modeller ve animasyonlar, jam temasına göre tek tıkla 4 farklı görsel dokuya çevrilebilir:
1. **Maket-Çizgi Klasik (Varsayılan):** Keskin cel (`softness 0.032`), güçlü taban AO (`vertexColor 0.46`), sıcak kenar ışığı, temiz yüzey dokusu (`0.28`).
2. **Keskin Çizgi Roman (Comic Ink):** Ultra sert cel (`softness 0.012`), yüksek kontrast taban gölgesi (`vertexColor 0.58`), parlak kenar ışığı (`rim 0.42`), belirgin yüzey çizgisi (`0.38`).
3. **Karanlık Endüstriyel / Korku:** Derin taban karartması (`vertexColor 0.55`), parlak vurgu/tehlike emisyonu (`accent 0.55`), soğuk sönük kenar ışığı (`rim 0.24`), dokulu metal (`0.34`).
4. **Pastel Minyatür (Diorama / Monument Valley):** Yumuşak pastel geçiş (`softness 0.075`), temiz dokusuz yüzey (`texture 0.10`), zarif taban gölgesi (`vertexColor 0.30`).

---

## 4. Claude İçin Entegrasyon Notu

- **İzolasyon:** `halil/savas-cekirdegi` (`abdea1e`) dalına ve Claude'un hiçbir dosyasına dokunulmadı; tüm yeni çalışma `halil/antigravity-stil-ve-animasyon` dalındadır.
- **Doğrudan Uyum:**
  - `CHR_AP_*` (6 rig'li karakter: `TaktikAsker`, `AgirZirhli`, `KorkuGolge`, `GuvenlikBotu`, `KeskinNisanci`, `PatlayiciMinyon`) doğrudan `EnemyBrain` / NPC / ara sahne görseli olarak kullanılabilir; tüm 6 karakter aynı 12 kemikli hiyerarşiyi (`Hips`, `Spine`, `Chest`, `Head`, `UpperArm_L/R`, `LowerArm_L/R`, `Thigh_L/R`, `Shin_L/R` + `Weapon_R` soketi) ve `AC_AP_Karakter.controller`'daki 22 klibi paylaşır.
  - `ANM_WPN_*` (12 klip + `AC_AP_Silah.controller`), `AP_WPN_*` silahlarının `(0,0,0)` kabza pivotu ve `+Z` namlu yönü sözleşmesini birebir takip eder — `WeaponViewmodel` üzerine isteğe bağlı Animator katmanı olarak kolayca eklenebilir.
  - `UI_Nisangah_*` / `UI_Hasar_Yon` (8 SDF Sprite) doğrudan `WeaponData.crosshair` veya HUD nişangah/isabet sistemine bağlanabilir.
  - `JamGreyboxArtMap` (`MAP_KutuphaneToAssetPack.asset`) **55 çift** ile güncellendi (Pack 1–5 + Pack 9 + Pack 11).
  - `Jam/Matte` shader'ına **sıfır değişiklik** yapıldı — shader'ın mevcut `_VertexColorStrength`, `_ShadeSoftness`, `_RimStrength`, `_AccentStrength` özellikleri doğrudan değerlendirildi.
- **Claude İçin Sonraki Önerilen Entegrasyonlar:**
  1. `halil/antigravity-stil-ve-animasyon` dalını `halil/savas-cekirdegi` üzerine temiz merge et (sıfır çakışma).
  2. İsteğe bağlı olarak `EnemyBrain` / `EnemyBody` prefab'larında `CHR_AP_*` rig'li karakterleri görünüm seçeneği olarak destekle (örn. `TaktikAsker` → Tüfekçi, `AgirZirhli` → Kalkanlı/Tank, `KorkuGolge` → Yakın Dövüş, `KeskinNisanci` → Nişancı, `PatlayiciMinyon` → Patlayıcı Koşucu, `GuvenlikBotu` → Robot/Taret).
  3. `ANM_AP_Asansor_Platform`, `ANM_AP_LazerKapi`, `ANM_AP_Bariyer_Kollu`, `ANM_AP_HazineSandigi` prefab'larındaki bool parametreleri (`Yukari`, `Acik`) `Switch`/`Interactable`/`TriggerZone` UnityEvent'lerinden doğrudan `Animator.SetBool` ile tetiklenebilir.
  4. **A8 — URP Render Graph Stil Geçişi (Kenar Çizgisi / Posterize Volume):** Maket-Çizgi stilini kamera sonrası ince çizgi roman konturu ile taçlandırmak için harika bir sonraki adım.

## 5. Claude'un entegrasyonu (8 Aralık, `halil/antigravity-stil-ve-animasyon` üstünde)

Bu daldaki iş denetlendi:
- derleme temiz, 145 test geçiyor, depo denetiminde hata ya da uyarı yok
- 168 prefab'ın hiçbirinde kayıp mesh ya da script yok
- silah modellerinin ölçüleri ve namlu uçları değişmemiş

Sonra yapılanlar:

- **Rig'li karakterler düşmanlarda:** Karakter Görünümü bileşeni (`EnemyRigVisual`) `CHR_AP_*` kemiklerini her karede eklemli kuklanın (`EnemyBody`) duruşuna kopyalıyor. Vuruş bölgeleri, ragdoll, kan ve parçalanma kuklada kaldı; karakterin çarpıştırıcısı kaldırıldı ve Animator'ı kapalı. Eşleme:

  | Düşman | Karakter |
  |---|---|
  | Asker, Manken, Bombacı | TaktikAsker |
  | Hücumcu | GuvenlikBotu |
  | Keskin Nişancı | KeskinNisanci |
  | Kalkanlı, Ağır | AgirZirhli |
  | Koşucu | KorkuGolge |
  | Patlayan | PatlayiciMinyon (artık kuklalı ve patlayınca parçalanıyor) |

  Animator parametreleri (Speed, Fire, Reload...) şimdilik kullanılmıyor, çünkü duruşu kukla veriyor.
- **Taret:** `ANM_AP_GuvenlikTaret` görünümünde. Kafa, beynin nişan kafasının altında; Animator kapalı.
- **Hareketli prop'lar:** Animatör Parametresi bileşeni (`AnimatorParameter`) `Acik` / `Yukari` / `Ates` parametrelerini olaylardan sürüyor. Oynanış örnek sahnesinde bariyer, lazer kapı (ışın çarpıştırıcısı açılıp kapanıyor), sandık ve 4 m'lik asansör çalışıyor.
- **Görsel ve Sanat örnek sahnesi:** galeride 08–12 numaralı paketler de dizili.
- **Nişangâh:** `UI_Nisangah_*` silah verisindeki "Nişangâh simgesi" ile bağlandı: tabanca ve magnumda nokta, pompalıda yayılmayla büyüyen halka, roketatarda roket, keskin nişancıda belden atış simgesi.
- **Düşmanlar:** şarjör değiştirirken kukla (ve karakter) doldurma duruşuna geçiyor.
- **Bağlanmadı:**
  - `ANM_WPN_*` silah klipleri (silah görünüşü kodla yaylı tepme yapıyor)
  - isabet sprite'ları
  - Render Graph kontur geçişi (A8)

---

## 6. Antigravity İstek Paketi Teslimi (Claude İstek Listesi P0–P3 · Dal: `halil/antigravity-istek-paketi`)

`Documents/Jam/Antigravity_Istek_Listesi.md` dosyasındaki **bütün P0, P1, P2 ve hareketli prop / FPS kolları istekleri** `halil/savas-cekirdegi` (`9671c08`) tabanı üstünde sıfır çakışmayla tamamlandı:

### P0 — 11 Birebir Ölçülü Kütüphane İkizi (`Prefabs/13_Istek_Kutuphane/` + `MAP_KutuphaneToAssetPack` = 66 Kural)
- `AP_SPR_AlcakInce_2m` (`2×1×0,25`), `AP_SPR_AlcakInce_4m` (`4×1×0,25`), `AP_SPR_Alcak_1m` (`1×1×0,5`)
- `AP_KSA_Kasa_1.5` (`1,5³`), `AP_KSA_Kasa_2` (`2³`, `YuksekSiper`), `AP_KSA_Yigin_2Kat` (`1×2×1`, üst üste iki ayrı kasa, `YuksekSiper`)
- `AP_VRL_Grup_3` (`min=(-0,63, 0, -0,30)`, `max=(0,63, 0,90, 0,87)`, 3 şeritli varil, `AlcakSiper`)
- `AP_MRD_Duz_G2_Y1` (`2×1×1,46`, 4 basamak, `34,4°` LD Kural 18 uyumlu), `AP_RMP_30deg_G2_Y1` (`2×1×1,732`, `30°`)
- `AP_BLK_Ziplama_2x2_Y1` (`2×1×2`), `AP_BLK_Ziplama_2x2_Y1.25` (`2×1,25×2`, üst kenar sarı parkur şeridi)
- **Not:** Hepsi `MAP_KutuphaneToAssetPack.asset` tablosuna eklendi (`55 → 66` kural); `KitArt.Fallbacks` artık devreye girmeksizin doğrudan birebir ikizleri kullanır (Claude isterse `Fallbacks` sözlüğünü temizleyebilir).

### P1 — Oynanış Nesneleri, Düğme Kolonu, Hedef Manken, Bilgi Panoları & Poligon (`Prefabs/14_Oynanis_Poligon/` + `11_Tabela_Isaret/`)
- `AP_EQP_ElBombasi` (`0,125 m`, pim + emniyet kaşıklı), `AP_EQP_ElBombasi_Paket` (2'li toplanabilir taşıyıcı)
- `AP_EQP_Roket` (`0,50 m`, `+Z` yönlü, `-Z` egzoz ağzı alev efekti için boş)
- `AP_EQP_Belge` (`0,30×0,025×0,40 m` gizli dosya klasörü), `AP_EQP_FenerToplanabilir` (`0,30 m`)
- `AP_ETK_DugmeKolonu` (`1,10 m` kaide + ayrı `Dugme` parçası + `AC_PRP_DugmeKolonu`, **`Basildi`** `Bool` parametresi → basılınca `-3 cm` iner)
- `AP_PRP_HedefManken` (`Taban` + taban menteşe kemiği **`Mentese`** → altında ayrı `Govde` `0,6×1,3` ve kırmızı zayıf nokta `Kafa` `0,35` — `TargetDummy.visual = Mentese` doğrudan bağlanır; ayrıca opsiyonel `ANM_PRP_Hedef_Dik/Dus` klipleri de üretildi)
- `AP_PRP_BilgiPanosu_{2x1.2, 3x1.5, 4x2}_{Ayakli, Duvar}` (6 prefab, özel düz açık krem `M_AP_PanoYuz.mat` yazı yüzeyi — stil ön ayarları bu yüzeyi bozmaz)
- `AP_PRP_AtisTezgahi` (`0,50×0,90×3,00 m`)
- `AP_SGN_Mesafe_10m`, `AP_SGN_Mesafe_25m`, `AP_SGN_Mesafe_50m` (`Prefabs/11_Tabela_Isaret/`)

### P2 — Kırılabilir Zırhlar, Pack 6 Silah Yükseltmesi & 7 Yeni UI Sprite'ı
- `Prefabs/08_Karakterler/`: `AP_EQP_ZirhGogus` (`0,46×0,50×0,38`), `AP_EQP_ZirhKask` (`0,34×0,31×0,35`), `AP_EQP_BombaKemeri` (çapraz 4 bombalı kemer)
- `SM_WPN_Magnum` (`z=0,265`), `SM_WPN_Sniper` (`z=1,110`), `SM_WPN_Bicak`: Maket-Çizgi pahları + Blender Vertex AO ile yeniden dışa aktarıldı (kabza pivotu ve namlu uçları korundu)
- `AssetPack/UI/` (toplam **31 Sprite**): `UI_Ikon_Magnum`, `UI_Ikon_Pompali`, `UI_Ikon_Sniper`, `UI_Ikon_Roketatar`, `UI_Ikon_Bicak`, `UI_Ikon_BombaUyari`, `UI_Nisangah_Oldurme`

### P3 — 3 Yeni Hareketli Mekanizma (`Prefabs/09_Hareketli_Hazir/`) + Bonus FPS Kolları
- `ANM_AP_LazerTuzak` (`AC_PRP_LazerTuzak`, **`Acik`** `Bool` — `true` iken `Rotor/Beams` açılır ve `360°` tarar, `false` iken geri çekilir)
- `ANM_AP_CokenKopru` (`AC_PRP_CokenKopru`, **`Coktu`** `Trigger` — titreyerek iki kanat `Kanat_Sol/Sag` aşağı açılır)
- `ANM_AP_KepenkKapi` (`AC_PRP_KepenkKapi`, **`Acik`** `Bool` — `Kepenk` dikey `+2,48 m` üst kutuya sarılır)
- `AP_FPS_Kollar` (`Prefabs/08_Karakterler/`, `AC_AP_FPS_Kollar`, `ANM_FPS_Tut_Tufek`, `ANM_FPS_Tut_Tabanca`, `ANM_FPS_Sarjor_Degistir` — kabza `(0,0,0)`, `+Z` yönlü)
