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
| **P0** | **Stil Şablonu & Mevcut Varlık Güncellemesi** | `blender_lib.py` Vertex AO pişirme, `M_AP_*` Maket-Çizgi gölge/rim kalibrasyonu, mevcut Pack 1–5 (76 model) yeniden dışa aktarımı + 4 Stil Ön Ayarı | Bütün projenin ilk kareden itibaren tek elden ve anti-slop görünmesi | **Uygulanıyor** |
| **P1** | **Rig'li Stilize Karakterler + 16 İskelet Animasyonu** | 4 farklı silüette 1,80 m rig'li karakter (`TaktikAsker`, `AgirZirhli`, `KorkuGolge`, `GuvenlikBotu`) + ortak 15 kemikli iskelet + **16 snappy iskelet animasyonu** (Idle, Yürü, Koş, Siper Çömel, Siper Bakış, Ateş, Şarjör, Yakın Vuruş, Bomba At, Fark Et, Hasar, Sendele, Ölüm, Etkileşim, Haykırış) + `AC_AP_Karakter.controller` | Düşmanların, NPC'lerin ve ara sahnelerin kutu adamlıktan çıkıp canlı, karakterli görünmesi | **Sırada** |
| **P2** | **FPS Silah & El Animasyon Kütüphanesi (12 Klip)** | Tüm `AP_WPN_*` silahlarla uyumlu **12 FPS animasyon klibi** (Nefes, Yürüme, Koşma, Tabanca/Tüfek/Pompalı/Roket Tepmesi, Şarjör Değiştirme, Çekme/İndirme, Bıçak Savurma & Saplama) + `AC_AP_Silah.controller` | Oyuncunun her saniye baktığı silah hissinin ve görsel vuruşunun güçlenmesi | **Sırada** |
| **P3** | **Hareketli Dünya & Mekanik Hero Prop'ları (8 Model + 16 Klip)** | Tavan fanı, dönen radar anteni, açılan sandık, lazer kapı bariyeri, tehlikeli piston presi, sallanan fener, ikiz namlulu stilize taret, `4×4 m` yük asansörü platformu + mevcut kapı/şalter/kamera/reaktör/drone/toplanabilir animasyon klipleri | Sahnelerin donuk maket yerine yaşayan, hareketli ve tehlikeli mekânlara dönüşmesi | **Sırada** |
| **P4** | **UI / HUD Mikro-Animasyonları (8 Klip)** | Panel aç/kapa pop-in, buton vurgu, isabet işareti patlaması, kritik can kalp atışı, bildirim kayması, yeni hedef damgası, bomba/tehlike uyarısı yanıp sönme | Arayüzün "oyun jam prototipi" değil cilalı indie oyun gibi hissettirmesi | **Sırada** |
| **P5** | **Hikâye, Dikeylik ve Yer İşareti Paketi (Pack 9 — 16 Model)** | Su kulesi, anten kulesi, heykel kaidesi, 4 m giriş kemeri tabelası (`YerIsareti`); 4 m kafesli tırmanma merdiveni, 4 m yüksek yürüyüş köprüsü, `20°` LD-uyumlu rampa, 4×4 ışıklık tavan ızgarası; büyük kablo makarası (`AlcakSiper`), el arabası, yangın tüpü, trafik konisi, stilize saksı, taktik beyaz tahta, ışıklı otomat (`YuksekSiper`), taşınabilir jeneratör (`AlcakSiper`) | Level Design Kuralları 18–22 (dikeylik, rampa, görünen yer işareti) ve atmosferik doldurma için eksiksiz repertuar | **Sırada** |
| **P6** | **Animasyon & Stil Stüdyosu + Vitrin Sahnesi + Otomatik Testler** | `JamAnimationStudioWindow` (tek tıkla stil profili değiştirme, 50+ klip kataloğu, karakter/hareketli prop sahneye ekleme), `AssetPack_Animasyon_Vitrini.unity` canlı sergi sahnesi ve `JamAnimationAndStyleTests.cs` | Ekibin kod yazmadan tüm animasyon ve stilleri 5 saniyede kullanabilmesi + otomatik regresyon güvencesi | **Sırada** |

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
  - `CHR_AP_*` rig'li karakterler, `EnemyBody` / `EnemyBrain` yanında doğrudan alternatif animasyonlu görsel (NPC, ara sahne, düşman görünümü) olarak kullanılabilir; kemik adları standarttır (`Hips`, `Spine`, `Chest`, `Head`, `UpperArm_L/R`, `LowerArm_L/R`, `Thigh_L/R`, `Shin_L/R`, `Weapon_R`).
  - `ANM_WPN_*` klipleri, `AP_WPN_*` silahlarının `(0,0,0)` kabza pivotu ve `+Z` namlu yönü sözleşmesini birebir takip eder.
  - `Jam/Matte` shader'ına **sıfır değişiklik** yapıldı — shader'ın mevcut `_VertexColorStrength`, `_ShadeSoftness`, `_RimStrength`, `_AccentStrength` özellikleri doğrudan değerlendirildi.
