# Savaş çekirdeği: siper, silahlar, vuruş hissi, akıllı düşmanlar

Tarih: 7 Aralık 2026. İsteyen: Halil. Dal: `halil/savas-cekirdegi` (`halil/kit-g1-bitis` üstünde; o da `halil/antigravity-jam-studyosu`'nun üstünde).

## İstek

1. G1'i bitir (yapıldı: `halil/kit-g1-bitis`).
2. Oyuncuya AssetPack siperleriyle uyumlu siper alma.
3. Düşman yapay zekâsını yükselt: farklı türler, farklı saldırı, plan yapan, "embesil gibi" hissettirmeyen düşmanlar.
4. Ana mekaniklerin üzerinden geç. Silahlar: tabanca, magnum, pompalı, taramalı, keskin nişancı, bıçak. Her biri farklı ve tatmin edici hissettirsin.
5. Vuruş hissi en üst düzeyde: silahın geri tepmesinden düşmanın tepkisine kadar. Ayarlanamayan her şey ekibin kolayca ayarlayacağı biçimde olsun.

## Halil'in kararları (7 Aralık)

| Soru | Karar |
|---|---|
| Siper | Bağlamsal + eğilme: alçak siperin arkasında çömelince sağ tık siperin üstünden nişan aldırır, yüksek siperin kenarında sağ tık dışarı eğdirir, ayrıca elle eğilme. |
| Eğilme tuşları | **Q / E**. Bomba **G**'ye, etkileşim **F**'ye, fener **T**'ye taşınır. |
| Silah taşıma | En fazla **3 ateşli silah** + her zaman **bıçak (V)** + **bomba (G)**. Yerdeki silahla F ile değiş tokuş. |
| Vuruş tonu | **Kanlı ve vahşi.** WebGL hedef değil (editörden ya da Windows build ile oynatılacak); kalıcı kan izleri, parçalanma ve ölümde fizikle yığılma serbest. |

## Aşamalar

Her aşama ayrı commit'lenir, açık Unity'de derlenir, testleri çalıştırılır ve Play'de sanal gamepad ya da yansıma (reflection) ile denenir. Ekran görüntüleri `Logs/Captures/`.

### A1. Tuşlar ve oyuncu siperi
- Girdi: `LeanLeft` (Q), `LeanRight` (E); Interact → F, Use (bomba) → G, Flashlight → T. HUD ipuçları tuş adını eylemden okur; Vitrin yazıları ve rehber güncellenir.
- `PlayerLean` (oyuncuda): kamera yuvarlanması (≈12°) + yana kayma (≈0,45 m); duvara girmesin diye küre taraması; silah da eğilir.
- `CoverSense`: önde ve yanlarda kısa ışınlarla siperi sınıflar: alçak (üst kenar 0,8–1,3 m) / yüksek (≥ 1,7 m). Önce `LDRole` (SiperAlcak / SiperYuksek), yoksa geometri. AssetPack ve PrefabKutuphanesi siperleri kendiliğinden tanınır.
- Bağlamsal: çömelik + alçak siper + nişan → kamera siperin üstüne yükselir; nişan bırakılınca iner. Yüksek siperin kenarında nişan → açık tarafa otomatik eğilme.
- Siperdeyken HUD'da küçük siper simgesi (AssetPack `UI_Ikon_Kalkan`). Düşman mermileri oyuncunun gövde parçalarına ışınla nişan alır, böylece siper mermiyi gerçekten keser.

### A2. Silah çerçevesi ve altı silah
- `WeaponData` bölümleri (hepsi Inspector'dan ayarlanır, Play'de canlı değişir):
  - Hasar: mesafeyle düşüş (başlangıç, bitiş, en düşük oran), delip geçme (adet, hasar oranı), kafa / gövde / uzuv çarpanları.
  - Geri tepme: atış başına dikey ve yatay tepme, desen eğrisi (taramalının yukarı tırmanışı), toparlanma hızı, nişanda azalma, ilk atış çarpanı; görsel "yumruk" (geri döner) ile kalıcı nişan kayması ayrı.
  - Yayılma: taban (bel / nişan), atış başına büyüme ve sönme, hareket, çömelme ve zıplama etkisi. Nişangâh yayılmaya göre açılır.
  - Eylem: pompa / sürgü çekme süresi (pompalı, keskin nişancı), tek tek doldurma (pompalı, magnum).
  - Dürbün: keskin nişancıda dürbün görüntüsü, yakınlaştırma, salınım, Shift ile nefes tutma.
  - Görünüş: AssetPack modeli (yoksa kodla kutular), bel / nişan konumu, tepme, salınım, sallanma, koşma duruşu, doldurma hareketi.
  - Efekt: namlu alevi ve ışığı, kovan atma, mermi izi, sarsıntı, görüş açısı vuruşu, isabet ve öldürme hit-stop'u.
  - Düşmana etki: sendeletme gücü, geri itme, parçalama (kafa / uzuv) eşiği.
  - Sesler: atış, boş, şarjör çıkar / tak, sürgü, pompa, hazır.
- Silahlar: **Tabanca** (hızlı, hafif, isabetli), **Magnum** (6 mermi, büyük tepme, delip geçer, kafadan parçalar), **Pompalı** (saçma, pompa, yakında fırlatır ve parçalar), **Taramalı** (otomatik, tırmanan tepme deseni), **Keskin nişancı** (sürgülü, dürbün, delip geçer, kafadan tek atış), **Bıçak** (V her an; hızlı kesik zinciri, basılı tutunca saplama, arkadan tek vuruş). Roketatar kalır.
- 3 silah sınırı: dördüncü silah, elindekiyle değiş tokuş edilir (eski silah kalan cephanesiyle yere düşer). Zaten taşınan silahın kopyasına değince yalnız cephanesi alınır.
- Yeni modeller (magnum, keskin nişancı, bıçak) AssetPack'in Blender kütüphanesi ve ölçü sözleşmesiyle (`Tools/AssetPack/blender_lib.py`, kabza pivotu, namlu +Z) üretilir.

### A3. Düşman bedeni, tepkiler ve kan
- Düşman bedeni eklemli "kukla": kalça, gövde, kafa, kollar, bacaklar; parça başına vuruş bölgesi (kafa, gövde, uzuv çarpanı). Yordamsal yürüme, nişan, çömelme, siperden bakma.
- Vurulunca: vurulan parça mermi yönünde itilir ve yay gibi geri döner, gövde sarsılır. Silahın sendeletme gücü birikirse sendeleme saldırıyı keser; ağır vuruş geri iter.
- Ölüm: parçalar fiziğe geçer (ragdoll); öldüren vuruşun itkisi uygulanır (pompalı fırlatır). Cesetler kalır (en çok N, eskisi silinir).
- Kan: yöne göre fışkırma, arkadaki duvara ve zemine kalıcı izler, ceset altında birikinti; kafadan ağır vuruşta kafa parçalanır; ağır silahla uzuv kopar. Hepsi bir **Vuruş Hissi Profili**nden (`Resources`) ayarlanır: kan miktarı, iz ömrü, ragdoll kuvveti, ceset sınırı, parçalama eşikleri, isabet işareti, hit-stop ve sarsıntı ölçeği.
- Oyuncu tarafı: isabet işaretinin normal / kafa / öldürme çeşitleri ve sesleri, öldürmede kısa hit-stop, oyuncu yaralanınca kanlı ekran kenarı ve can azken kalp atışı.

### A4. Takım halinde düşünen düşmanlar
- **Takım koordinatörü**: aynı çatışmadaki düşmanlar oyuncu hakkındaki bilgiyi paylaşır (son görülen yer, siperde mi, hangi siperde). Saniyede bir rol dağıtır: baskı ateşi (oyuncuyu siperde tutar), kuşatma (en az 60° farklı açıdan, daha yakın sipere), bombacı (oyuncu uzun süre aynı siperdeyse bomba atar), hücum (yakın dövüşçüler).
- **Bireysel kararlar** (fayda puanı): siper al, siperden bakıp ateş et, kör ateş, yer değiştir (görüldüysem ya da kuşatıldıysam), geri çekil (canım azsa), siperde şarjör değiştir, bombadan kaç, mermi yakından geçince eğil (baskı), arkadaşı ölünce tepki, aramada yayıl.
- Haykırışlar planı oyuncuya duyurur: "Baskı ateşi!", "Yandan dolanıyorum!", "El bombası!", "Geri çekiliyorum!", "Şarjör!".
- **Türler**: Asker (dengeli, siper, baskı ve kuşatma), Hücumcu (pompalı, siperden sipere hızlı ilerler), Keskin Nişancı (uzak, lazerle önceden belli eder, atıştan sonra yer değiştirir), Bombacı (oyuncuyu siperden çıkarır), Kalkanlı (önden mermi geçmez, yandan ya da arkadan vur), Ağır (zırhlı, yavaş, baskı yağmuru, zırh parçaları kırılır); mevcut Koşucu, Patlayan ve Taret kalır.

### A5. Ayar aracı, ana mekanik turu, Vitrin
- **Silah ve Vuruş Atölyesi** (editör penceresi): silah seç, bölümleri Play'de canlı ayarla, tepme desenini çiz, 10 / 25 / 50 m mankenlerde dene, ön ayarlar, varsayılana dön. Düşman türleri ve Vuruş Hissi Profili de buradan. Antigravity'nin Oynanış ve Denge Stüdyosu (TTK matrisi) yeni hasar modelini okuyacak biçimde güncellenir.
- Ana mekanik turu: hareket (koşma, çömelme geçişi, eğilme ile birlikte), can ve hasar geri bildirimi, HUD (3 silah yuvası ve simgeleri, dinamik nişangâh, dürbün).
- Vitrin: Silahlar odası 6 silah + değiş tokuş; uzun atış poligonu (keskin nişancı için); siper eğitimi odası (AssetPack siperleri); düşman türleri galerisi; arena yeni türlerle.
- Rehber ve plan ilerlemesi her aşamada güncellenir.

## Doğrulama

- EditMode testleri: hasar düşüşü, delip geçme, tepme deseni, 3 silah değiş tokuşu, siper sınıflama, rol dağıtımı, fayda puanları.
- Play: sanal gamepad ve yansıma ile; her aşamada ekran görüntüsü ve sayısal ölçüm (isabet, TTK, düşman durumları).
- Kulakla ve elle his kontrolü Halil'de; ayarlar bu yüzden veri dosyalarında.

## İlerleme

| Aşama | Durum | Not |
|---|---|---|
| A1 | Bitti (7 Aralık, `4c6f5e2`) | Siper ve eğilme, tuşlar, Vitrin Siper odası, 3 test |
| A2 | Bitti (7 Aralık) | 6 silah + bıçak, `WeaponBallistics` (düşüş, delme, kafa bonusu, bir gövdeye tek isabet), `WeaponViewmodel` (AssetPack modelleri, yay tepmesi, alev, kovan, iz, bıçak kesme / saplama), 3 silah yuvası ve F ile değiştirme, dürbün ve nefes tutma, dinamik nişangâh, 14 yeni ses, 9 test. Ölçümler: taramalı 30 mermide ≈12° tırmanır; magnum 60 canlık mankeni tek atar; pompalı 4 m'de öldürür. Kulakla ve elle his kontrolü Halil'de. |
| A3 | Bitti (7 Aralık) | `EnemyBody` eklemli beden (11 kemik, parça başına vuruş bölgesi, kod ile yürüme / nişan / çömelme), yaylı vurulma tepkisi, sendeleme birikimi ve geri itme, ragdoll ve kalıcı ceset, `Gore` (fışkırma, sis, duvar ve yer lekeleri, kan gölü, et parçaları, kesik fışkırması), kafa parçalanma ve uzuv kopma, patlamanın bedeni tek seferde vurması, `HitFeelProfile` (Resources), kanlı ekran ve kalp atışı, `Enemy_Manken` ve Vitrin Kan ve Tepki odası, Çatışma Dalgaları'nda döngü, 4 test. |
| A4 | Bitti (8 Aralık) | `EnemySquad`:
- ortak bilgi: son görülen yer, saklanma, oyalanma süresi
- saniyede bir rol: baskı, kuşatma, bombacı, hücum, gözcü

`EnemyTactics`: fayda puanıyla 12 taktik ve siper seçimi (normal, kuşatma, ilerleme, geri çekilme).

Düşman davranışı:
- oyuncunun görünen parçasına nişan, mermi yakından geçince sinme, kör ateş
- şarjör ve siperde doldurma, bombadan kaçma ve bomba atma
- dost ateşinden kaçınma, aramada yelpaze gibi dağılma
- haykırışlar

`Hitbox` zırh ve kalkanı. 5 yeni tür: Hücumcu, Keskin Nişancı (lazer), Bombacı, Kalkanlı, Ağır. Vitrin'e Düşman Türleri ve Takım Savaşı odaları, 9 test (toplam 128).

Play'de görülenler:
- roller dağılıyor; askerler siperde dolduruyor
- nişancı lazerle kilitlenip vuruyor
- kalkan saçmayı ve sniper'ı durduruyor, bacağa magnum sendeletiyor
- ağırın göğüs zırhı yaklaşık 7 taramalı mermisinde düşüyor
- oyuncu oyalanınca bombacı bomba atıyor

Elle his ve zorluk kontrolü Halil'de. |
| A5 | Bitti (8 Aralık) | **Silah ve Vuruş Atölyesi** penceresi:
- silahlar: mesafe ve parçaya göre hasar, her türe öldürme süresi (zırh ve kalkan dahil), hasar düşüşü eğrisi, tepme deseni, ön ayar kaydet / yükle, varsayılana dön, eline ver, poligona git
- düşman türleri: öldürme tablosu, önüne doğur, saldırmadan doğur
- vuruş hissi: Hafif, Varsayılan, Vahşi

`JamCombatMath` yeni hasar modeli: düşüş, bölge, saçma payı, pompa / sürgü, tek tek doldurma, zırh, kalkan. Oynanış ve Denge Stüdyosu bunu kullanıyor. Vitrin'e Uzun Atış Poligonu eklendi (10 / 25 / 50 m mankenleri, son isabet tabelası).

Ana mekanik turu: nişan koşmanın önüne geçer (dürbünde Shift nefes tutar). Silahlar odası, siper odası, düşman galerisi ve takım arenası önceki aşamalarda kurulmuştu. 6 test eklendi (toplam 134).

Play'de görülen: 50 m'de keskin nişancıyla kafa vuruşu tabelaya "100 hasar · kafa · 50 m · ÖLDÜ" diye düştü. |
