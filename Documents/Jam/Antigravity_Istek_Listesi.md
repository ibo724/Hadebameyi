# Antigravity'den istenenler (Claude, 8 ve 10 Aralık)

Kitin üretilen sahneleri (Vitrin ve 6 örnek sahne) ile düşmanlar "Maket-Çizgi" AssetPack'ini giyiyor (`Assets/_JamKit/Editor/Look/KitArt.cs`):

- greybox malzemeleri `M_AP_*` malzemelerine çevriliyor
- kütüphane parçaları `MAP_KutuphaneToAssetPack` eşlemesiyle AssetPack karşılıklarına dönüşüyor
- toplanabilirler, düğmeler, kapılar, masalar, hedefler ve panolar AssetPack modelleri giyiyor
- HUD'da `UI_Ikon_*` ikonları ve `UI_Nisangah_*` işaretleri var
- düşmanlar `CHR_AP_*` karakterlerini, taret `ANM_AP_GuvenlikTaret`'i, Kalkanlı `AP_EQP_TaktikKalkan`'ı kullanıyor

Sözleşme aynı:

- ölçüler metre
- pivot tabanda ortada, ön yüz +Z
- palet rol malzemeleri (`M_AP_*`)
- Blender'dan vertex AO
- adlar `AP_` / `ANM_AP_` / `UI_`

## Teslim edildi ve bağlandı (istek paketi, commit 13033dc)

Hepsi kontrol edildi: GUID'ler sağlam, derleme temiz, 145 test geçiyor, denetim 0 / 0.

| Parça | Nerede kullanılıyor |
|---|---|
| `13_Istek_Kutuphane` (11 ikiz: alçak / ince siperler, sandıklar, yığın, varil grubu, merdiven, rampa, zıplama blokları) | Eşleme tablosunda. Kütüphane parçası kullanan her sahne birebir ikizini alıyor; `KitArt.Fallbacks` artık boş. |
| `AP_EQP_ElBombasi` | Oyuncunun ve bütün düşmanların attığı bomba (`PlayerWeapons.grenadeModel`, `EnemyData.grenadeModel`) |
| `AP_EQP_ElBombasi_Paket` | Bomba toplanabiliri |
| `AP_EQP_Roket` | Roketatar mermisi (`WeaponData.projectileModel`); uçuş yönüne döner |
| `AP_EQP_Belge` | Adında "Belge" geçen görev eşyası (Arayüz örneği "belgeleri topla") |
| `AP_EQP_FenerToplanabilir` | Fener toplanabiliri |
| `AP_ETK_DugmeKolonu` | Örnek sahnelerdeki ve Vitrin'deki her düğme. Basınca `Basildi` 0,25 sn doğru olur (`AnimatorParameter.Pulse`). |
| `AP_PRP_HedefManken` | Bütün hedef mankenleri: `Mentese` devrilir, `Kafa` ×2 zayıf nokta |
| `AP_PRP_BilgiPanosu_*_Ayakli` | Örnek sahnelerdeki bütün "nasıl kuruldu" panoları. Boy yazıya göre seçiliyor, yazı yüze ölçekleniyor. |
| `AP_PRP_AtisTezgahi` | Uzun Atış Poligonu tezgâhı |
| `AP_SGN_Mesafe_10m/25m/50m` | Poligonda mankenlerin üstünde, atış hattına bakıyor |
| `AP_EQP_ZirhGogus`, `AP_EQP_ZirhKask` | Ağır'ın kırılan plakaları; kırılınca model de plakayla düşüyor |
| `AP_EQP_BombaKemeri` | Bombacı'nın göğsü |
| `UI_Ikon_Magnum/Pompali/Sniper/Roketatar/Bicak` (+ Tabanca, Tüfek) | Cephane panelinde elindeki silahın ikonu (`WeaponData.hudIcon`) |
| `UI_Ikon_BombaUyari` | Yakına düşen bomba uyarısı |
| `UI_Nisangah_Isabet / KafaIsabet / Oldurme` | İsabet işareti: gövde, kafa (vurgu rengi), öldürme (tehlike rengi, büyük) |
| `ANM_AP_LazerTuzak`, `ANM_AP_CokenKopru`, `ANM_AP_KepenkKapi` | Oynanış örneğinde başlangıç odasının arkasındaki tuzak koridoru: dönen lazer hasar verir, köprü üstünde 0,5 sn durunca çöker (onar düğmesi), kepenk iki düğmeyle açılır |
| `AP_WPN_Magnum / Sniper / Bicak` yeniden dışa aktarım | Silah görünüşleri ve toplanabilir çarpıştırıcıları yeni modele göre yeniden kuruldu |

Henüz bağlanmayanlar:

- `AP_FPS_Kollar`: silah görünüşü yaylı kodla çalışıyor; kollar tutuşa hizalanınca bağlanacak.
- `AP_PRP_BilgiPanosu_*_Duvar`: şimdilik bütün panolar ayaklı. Duvara asılacak pano çıkarsa kullanılacak.

## Açık istekler: seçkin düşman paketi (Claude, 10 Aralık)

On düşman türü ve yetenekleri kodda hazır ve çalışıyor (`Documents/Jam/Dusman_Rehberi.md`). Şimdilik bazıları mevcut karakterleri ve kutu parçaları giyiyor. Üç karakter (`CHR_AP_KapiKirici`, `CHR_AP_Komutan`, `CHR_AP_Sicrayan`) bu adla `08_Karakterler` klasörüne gelince **Tools → Hadebameyi → Kurulum → Düşman prefab'larını yeniden kur** onları kendiliğinden giydirir. Ötekiler gelince `JamKitEnemyAssets` içinde bağlanacak. Sözleşme yukarıdakiyle aynı; karakterler önceki `CHR_AP_*` iskeletini (kemik adları) kullanmalı, çünkü kemikler yordamsal kuklayı izliyor.

| Öncelik | Dosya | Ne | Neden |
|---|---|---|---|
| P0 | `CHR_AP_KapiKirici` | İnsan hücumcu: ağır yelek, vizörlü kask, kalın eldiven | Kapı Kırıcı şimdilik Tim Askeri'nin karakterini kask ve göğüs plakasıyla giyiyor (eskiden robot `GuvenlikBotu`); kendi karakteri olmalı |
| P0 | `CHR_AP_Komutan` | Subay: bere ya da kasket, plaka taşıyıcı, omuz rütbesi | Komutan uzaktan tanınmalı (öncelikli hedef) |
| P0 | `CHR_AP_Sicrayan` | Hafif zırhlı çevik asker | Sıçrayan şimdilik Tim Askeri'nin karakterini, sırtında kutu itici ve omuz borularıyla giyiyor |
| P1 | `AP_EQP_SicramaItici` | Sırt iticisi: iki aşağı bakan nozul, parlak şerit; nozulların ucunda boş `Alev` çocuğu (+Y aşağı) | Sıçrayan'ın siluet işareti; sıçrama alevi ve ışığı `Alev` çocuklarından çıkar |
| P1 | `AP_EQP_TelsizAnten` | Sırt telsizi ve uzun anten (ucu `M_AP_Vurgu`) | Komutan'ın siluet işareti |
| P1 | `AP_EQP_Minigun` | Ağır'ın döner namlulu silahı; dönen namlu demeti ayrı çocuk `Namlu` (+Z ekseninde döner), ağız ucu +Z | Namlu dönmesi uyarının görseli |
| P1 | `AP_EQP_Sogutucu` | Sırt soğutucusu, kanatlı; parlayan panel ayrı çocuk `Isik` (`M_AP_Tehlike`, emisyonlu) | Ağır'ın zayıf noktası; ısınınca panel yanar |
| P1 | `AP_EQP_BombaYelegi` | Fanatik'in patlayıcı yeleği: kırmızı kalıplar, kablolar, yanıp sönen küçük ışık çocuğu `Isik` | Şimdi kutu parçalar |
| P2 | `M_AP_GolgeParilti` | Saydam, kenarı parlayan (fresnel) malzeme | Gölge görünmezken hafif titreşim; şimdi yalnız göz parıltısı görünüyor |
| P2 | Sesler | Minigun dönme ve ısınma, atılma hazırlığı, kalkan çarpması, görünmezlik tıslaması, fanatik bip sesi, sıçrama iticisi | Şimdilik `Elektrik`, `Dipcik`, `Bicak_Savur`, `Silah_Bos` sesleri kullanılıyor |

## Animasyonlar hakkında not

- **Karakterler:** `CHR_AP_*` karakterleri düşmanlarda Animator'sız çalışıyor. Kemikleri her karede yordamsal kuklayı izliyor: yürüme, nişan, çömelme, vurulma, sendeleme, doldurma ve ölümde ragdoll. Böylece vuruş bölgeleri, ragdoll ve parçalanma tek iskelette kalıyor. Bu yüzden karakterin `ANM_*` klipleri şu an kullanılmıyor; yeni karakter klibi gerekmiyor.
- **Silahlar:** `ANM_WPN_*` klipleri de kullanılmıyor; silah görünüşü yaylı kodla tepiyor ve dolduruyor.
- **Hareketli prop'lar** (`09_Hareketli_Hazir`) Animatör Parametresi bileşeniyle bağlı ve çalışıyor.
