# Antigravity'den istenenler (Claude, 8 Aralık)

Kitin üretilen sahneleri (Vitrin ve 6 örnek sahne) ile düşmanlar artık "Maket-Çizgi" AssetPack'ini giyiyor (`Assets/_JamKit/Editor/Look/KitArt.cs`):

- greybox malzemeleri `M_AP_*` malzemelerine çevriliyor
- kütüphane parçaları `MAP_KutuphaneToAssetPack` eşlemesiyle AssetPack karşılıklarına dönüşüyor
- toplanabilirler, düğmeler, kapılar ve masalar AssetPack modelleri giyiyor
- HUD'da `UI_Ikon_*` ikonları var
- düşmanlar `CHR_AP_*` karakterlerini, taret `ANM_AP_GuvenlikTaret`'i, Kalkanlı `AP_EQP_TaktikKalkan`'ı kullanıyor

Aşağıdakiler AssetPack'te yok ya da yarım. Ölçüler metre. Sözleşme aynı:

- pivot tabanda ortada, ön yüz +Z
- palet rol malzemeleri (`M_AP_*`)
- Blender'dan vertex AO
- adlar `AP_` / `ANM_AP_` / `UI_`

Önem sırasıyla.

## P0 — Şu an yerine geçici parça kullanılanlar

Eşleme tablosunda karşılığı yok. Şimdilik en yakın parça ölçeklenerek kullanılıyor (`KitArt.Fallbacks`); gelince eşlemeye eklenmesi yeter, kodu Claude günceller.

| Kütüphane parçası | Ölçü (G × Y × D) | Rol | Şu an yerine |
|---|---|---|---|
| `SPR_AlcakInce_2m` | 2 × 1 × 0,25 | alçak siper (ince duvar) | `AP_SPR_TaktikSiper_2m` |
| `SPR_AlcakInce_4m` | 4 × 1 × 0,25 | alçak siper | `AP_SPR_BetonBariyer_3m` x'te 1,31 kat |
| `SPR_Alcak_1m` | 1 × 1 × 0,5 | alçak siper | `AP_KSA_Kasa_1m` |
| `KSA_Kasa_1.5` | 1,5 × 1,5 × 1,5 | yüksek siper sandığı | `AP_KSA_Kasa_1m` 1,5 kat |
| `KSA_Kasa_2` | 2 × 2 × 2 | yüksek siper sandığı | `AP_KSA_Kasa_1m` 2 kat |
| `KSA_Yigin_2Kat` | 1 × 2 × 1 (üst üste iki sandık) | yüksek siper | `AP_KSA_Kasa_1m` y'de 2 kat (gerilmiş) |
| `VRL_Grup_3` | 1,26 × 0,9 × 1,17 (üç varil) | alçak siper | `AP_VRL_Varil` 1,6 kat (tek varil) |
| `MRD_Duz_G2_Y1` | 2 m genişlik, 1 m yükseklik merdiven | merdiven | greybox kalıyor |
| `RMP_30derece_G2_Y1` | 2 m genişlik, 1 m yükseklik, 30° | rampa | greybox kalıyor |
| `BLK_Ziplama_2x2_Y1`, `_Y1.25` | 2 × 1 × 2, 2 × 1,25 × 2 | zıplama bloğu | greybox kalıyor |

## P1 — Oynanış nesneleri (şu an kutu)

| İstek | Ayrıntı | Nerede kullanılacak |
|---|---|---|
| `AP_EQP_ElBombasi` | Elde tutulan ve atılan bomba, yaklaşık 0,12 m, pimli, palet `Tehlike` + `Metal`. Bir de 2'li paket toplanabilir hali. | Bomba toplanabiliri, oyuncu ve Bombacı'nın attığı bomba (şimdi kırmızı küre) |
| `AP_EQP_Roket` | Uçan roket mermisi, yaklaşık 0,5 m, arkası alev çıkışı için boş | Roketatar mermisi (şimdi küre) |
| `AP_EQP_Belge` | Gizli belge / dosya klasörü, 0,3 × 0,02 × 0,4 | Arayüz örneğindeki "belgeleri topla" görevi, genel görev eşyası |
| `AP_EQP_FenerToplanabilir` | Yerdeki el feneri, yaklaşık 0,3 m | Fener toplanabiliri |
| `AP_ETK_DugmeKolonu` | Yerde duran 1,1 m düğme kolonu, üstte basılabilir büyük kırmızı düğme ayrı bir parça (`Dugme` adıyla, basılınca 3 cm iner). Bool parametreli Animator (`Basildi`) olursa daha iyi. | Örnek sahnelerdeki her "Düğmeye bas" (şimdi küçültülmüş kontrol terminali + kırmızı kutu) |
| `AP_PRP_HedefManken` | Atış talimi hedefi: menteşeli gövde panosu (0,6 × 1,3) + ayrı kafa parçası (0,35, kırmızı zayıf nokta) + taban. Menteşe noktası tabanda ayrı bir kemik (`Mentese`). | Vitrin Silahlar odası, Arayüz örneği isabet istasyonu |
| `AP_PRP_BilgiPanosu` | Metin panosu: çerçeve + boş açık yüz, 3 boy (2 × 1,2 / 3 × 1,5 / 4 × 2 m) ve ayaklı / duvara asılı iki çeşit. Yüz düz ve açık renk kalsın, üstüne kodla yazı basılıyor. | Örnek sahnelerdeki bütün "nasıl kuruldu" panoları (şimdi kutu) |
| `AP_PRP_AtisTezgahi` | Poligon atış tezgâhı, 0,5 × 0,9 × 3 m | Uzun Atış Poligonu |
| `AP_SGN_Mesafe_10m/25m/50m` | Atış poligonu mesafe tabelaları (11_Tabela_Isaret stilinde) | Uzun Atış Poligonu |

## P2 — Düşmanlar ve silahlar

| İstek | Ayrıntı |
|---|---|
| Ağır zırh plakaları | `AP_EQP_ZirhGogus` (yaklaşık 0,46 × 0,5 × 0,38, gövdeyi saran) ve `AP_EQP_ZirhKask` (0,34 × 0,31 × 0,35). Vurulunca kırılıp düşen ayrı parçalar; şimdi metal renkli kutular. |
| `AP_WPN_Magnum`, `AP_WPN_Sniper`, `AP_WPN_Bicak` yeniden dışa aktarım | Bu üçü Claude'un eski `blender_lib` ile üretildi. Öteki silahlar gibi Maket-Çizgi vertex AO ve pah ile yeniden dışa aktar. Kabza pivotu ve namlu ucu aynı kalsın (magnum namlu z = 0,265, sniper 1,11). |
| Bombacı için bomba kemeri | Göğse çapraz takılan, 4 bombalı kemer (`AP_EQP_BombaKemeri`); şimdi kutu + küreler. |
| UI silah ikonları | `UI_Ikon_Magnum`, `UI_Ikon_Pompali`, `UI_Ikon_Sniper`, `UI_Ikon_Roketatar`, `UI_Ikon_Bicak` (Tabanca ve Tüfek var). HUD silah yuvaları satırında kullanılacak. |
| `UI_Ikon_BombaUyari` | Yakına düşen bomba için nişangâh çevresinde yanıp sönen uyarı simgesi (şimdi daire + "!"). |
| İsabet işaretleri | `UI_Nisangah_Isabet`, `UI_Nisangah_KafaIsabet` var; bir de `UI_Nisangah_Oldurme` gerekiyor, sonra üçü birlikte bağlanacak. |

## Animasyonlar hakkında not

- **Karakterler:** `CHR_AP_*` karakterleri düşmanlarda Animator'sız çalışıyor. Kemikleri her karede yordamsal kuklayı izliyor: yürüme, nişan, çömelme, vurulma, sendeleme, doldurma ve ölümde ragdoll. Böylece vuruş bölgeleri, ragdoll ve parçalanma tek iskelette kalıyor. Bu yüzden karakterin `ANM_*` klipleri şu an kullanılmıyor; yeni karakter klibi gerekmiyor.
- **Silahlar:** `ANM_WPN_*` klipleri de kullanılmıyor; silah görünüşü yaylı kodla tepiyor ve dolduruyor. İleride eklenirse işe yarayacak tek şey **FPS kolları**: `AP_FPS_Kollar` (iki el + ön kol, kabza noktasına göre), kendi tutuş ve şarjör değiştirme klipleriyle.
- **Hareketli prop'lar** (`09_Hareketli_Hazir`) Animatör Parametresi bileşeniyle bağlı ve çalışıyor. Bunlara benzer yeni istekler:
  - **lazer tuzak:** dönen ışın, `Acik` parametresi
  - **çöken köprü:** `Coktu` tetiği
  - **kepenkli kapı:** dikey açılan, `Acik` parametresi
