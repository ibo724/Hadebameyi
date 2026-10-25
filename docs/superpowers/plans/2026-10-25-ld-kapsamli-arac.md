# Kapsamlı level design öğrenme aracı — tasarım ve ilerleme

Tarih: 2026-10-25 · Kullanıcı bilgisayar başında değil. İsteği: "Unity'ye çok kapsamlı bir level design öğrenme aracı kur, yapabildiğin kadar yap ve test et." Kararları uygulayıcı verdi; her karar aşağıda.

Temel: `ld-ogretim-sistemi` dalındaki Ders 1 sistemi (roller, kural motoru, ders penceresi, Scene çizimleri). Dal henüz main'e birleşmedi; bu iş de aynı dala gider.

## Hedef

Kullanıcı FEAR tarzı düşman yapay zekâsına uygun FPS level'ları kurmayı öğrenir. Araç beş şeyi yapar:
1. Konuyu adım adım öğretir: dersler, sözlük, bilgi testleri.
2. Doğru ölçüde parçaları tek tıkla kurdurur (parça kiti).
3. Neyi nereye koyacağını gösterir: hayalet rehberler ve hazır örnek sahneler.
4. Level'ı analiz eder: kurallar, düşman rotaları, flank, maruziyet haritası.
5. Level'ı bir test düşmanıyla Play'de dener.

## Bileşenler (öncelik sırasıyla)

| # | Bileşen | Ne yapar | Test |
|---|---|---|---|
| A | Parça kiti (`LDKit`) | Pencerede **Kit** sekmesi. Duvar, kısa duvar, kapılı duvar (iki yan parça ve lento), alçak siper, yüksek siper, kolon, orta blok, zemin, platform, merdiven, oyuncu girişi (ScaleRef) ve düşman girişi. Her parça Scene kamerasının baktığı noktaya, 0,5 m grid'e oturtulmuş, rolü ve malzemesiyle oluşur; Undo desteklidir | EditMode: her parçanın ölçüsü, rolü ve konum hesabı |
| B | Hayalet rehber ve örnek sahne | Adımın tablosundaki parçalar yarı saydam hayalet olarak gösterilir; bunlar collider'sız ve `EditorOnly`'dir. "Örnek sahneyi kur", dersin tamamlanmış hâlini ayrı bir sahnede kurar ve NavMesh'i bake eder | EditMode: hayaletler taramaya girmiyor; örnek sahnede gerçek NavMesh ile kural 10 temiz, kural 9 uyarı veriyor |
| C | Sözlük ve bilgi testleri | **Sözlük** sekmesi: aranabilir terim listesi. Her dersin sonunda çoktan seçmeli test; doğru cevap ve açıklama gösterilir, skor kaydedilir | EditMode: her derste geçen terim sözlükte var; soruların cevap dizini geçerli |
| D | Ders 2: AI siper noktaları | Runtime `LDCoverPoint` (siperin hangi yönden koruduğunu taşır). Üretici her siperin uzun kenarlarına 1,5 m arayla, yüzeyden 0,6 m uzağa nokta koyar. Kurallar 12–14: siper noktası var mı, NavMesh üstünde mi, oyuncu girişinden saklıyor mu | EditMode: üretilen nokta sayısı ve yönü; örnek sahnede NavMesh ve koruma oranı |
| E | Ders 3: Düşman rotaları ve flank | Her düşman girişinden oyuncu girişine NavMesh rotası çizilir. Kural 15: en az iki rota oyuncuya ≥ 45° farklı yönden yaklaşmalı | Saf geometri testi + örnek sahne |
| F | Maruziyet haritası | **Analiz** sekmesi: NavMesh üstünde 1 m arayla örnekler. Oyuncu girişinden (ya da seçili noktadan) görünen yerler kırmızı, saklı yerler yeşil | Örnek sahnede saklı/görünen örnek sayıları |
| G | Test düşmanı (`LDTestEnemy`) | Play'de düşman girişlerinde çıkan basit FEAR benzeri ajan: en yakın korunaklı siper noktasına koşar, siperden bakar, ikinci ajan farklı açıdan flank yapar. Hasar vermez; niyetini başının üstünde yazar ve çizer | Saf karar mantığı testleri (siper noktası seçimi, flank açısı) |
| H | Ders 4–6 | Ders 4 kritik yol ve tempo (`LDZone`: gerilim / çatışma / dinlenme), Ders 5 dikeylik (merdiven eğimi ≤ 35°, platform avantajı), Ders 6 okunabilirlik ve ışık | Zaman kaldıkça |

İlk gözden geçirmeden ertelenen küçük düzeltmeler de bu işle birlikte yapılır.

## Kararlar

- Hayaletler ProBuilder değil, düz Unity küpü. Böylece kural 11 ("rolsüz ProBuilder parçası") onları saymaz. Collider'ları olmadığı için görüş ve NavMesh hesaplarını da etkilemezler. Tag'leri `EditorOnly` olduğu için build'e girmezler.
- Örnek sahne kullanıcının sahnesinden ayrıdır (`LD_Ders0N_Ornek.unity`). Kullanıcının parçaları ile örnek parçalar karışmaz.
- NavMesh bake'i `NavMeshSurface.BuildNavMesh()` ile yapılır, veri asset olarak kaydedilir. Bunun için Editor assembly'si `Unity.AI.Navigation` referansı alır.
- Test düşmanı runtime `LevelDesign` assembly'sindedir, oyuncuyu `Camera.main` üzerinden bulur. `Assembly-CSharp`'a (Villa koduna) bağımlılık yoktur.
- Testler Unity kapalıyken batch modda çalışır (`.superpowers/sdd/2026-10-24-ld-ogretim-sistemi/run-tests.sh`). Unity açıksa testler bekler.

## İlerleme

- [x] A Parça kiti (63 test)
- [x] B Hayalet rehber ve örnek sahne (72 test; gerçek NavMesh ile Ders 1 doğrulandı)
- [x] C Sözlük (50+ terim) ve bilgi testleri (79 test)
- [x] D Ders 2: AI siper noktaları (99 test). Karar: kural 14 yalnız oyuncuya karşı kullanılacak noktaları sayar (tüm noktalarda oran hep ~%50 çıkıyordu); eşik %70; Ders 1 arenası %88
- [x] E Ders 3: rotalar ve flank (112 test). Bulgu: Ders 1 arenasında rotalar ~38° — koridor kuzey ağzı flank vermiyor; Ders 3 bunu öğretir
- [x] F Maruziyet haritası ve Analiz sekmesi (120 test)
- [x] G Test düşmanı (karar mantığı 9 EditMode testi + 3 PlayMode testi; flank ve yer değiştirme testleri mutasyonla doğrulandı)
- [x] H Ders 4 tempo (kural 16–17), Ders 5 dikeylik (kural 18–19), Ders 6 okunabilirlik (kural 20–22) — 165 EditMode testi. Bulgu: örnek kurucu merdivenleri kutu kuruyordu, düzeltildi
- [x] Ertelenen küçük düzeltmeler (overlay görünür, Undo adı, önbellek, Göster gizleme)
- [ ] Son gözden geçirme

## Son gözden geçirme (bağımsız inceleyici) ve düzeltmeler

İnceleyici sonucu: 1 kritik, 3 önemli, 9 küçük bulgu; "düzeltmelerle birleştirilebilir". Düzeltilenlerin her biri önce başarısız olan bir testle doğrulandı (IMGUI hariç).

| Bulgu | Durum | Test |
|---|---|---|
| (Kritik) Maruziyet haritası platform olan level'da zemini örneklemiyordu; "Seçili nesneden" göz yüksekliği yanlıştı | Düzeltildi | `Harita_PlatformluLeveldaZeminDeOrneklenir`, `Goz_*` |
| Hayaletler sonraki derslerde taşınan parçayı güncellemiyordu | Düzeltildi | `Hayalet_SonrakiDersteTasinanParcayiGunceller` |
| Ders 3–6 örnek sahnelerinde siper noktası yoktu | Düzeltildi | `OrnekSahneler_Ders2denItibarenSiperNoktasiUretir` |
| Bölge ve ışık satırları "(Zemin)" görünüyordu | Düzeltildi | `TabloSatiri_TuruneGoreEtiketlenir` |
| Test düşmanı alçak siperin arkasında ayakta duruyordu (küçükten önemliye çekildi: yanlış öğretiyordu) | Düzeltildi: eğilir, ateşte doğrulur | PlayMode `AlcakSiperde_Egilir` |
| Ders 4 adımları sabit duvar sayısı istiyordu (küçükten önemliye çekildi: öğrenci takılırdı) | Düzeltildi | `Ders4_DahaAzDuvarParcasiylaDaGecer` |
| Analiz'de diyalog sonrası IMGUI hatası | Düzeltildi (`ExitGUI`) | Otomatik test yok, elle denenmeli |

Düzeltme sırasında bulunan ek hata: gövdeyi `Renderer` ile aramak, kökteki `LineRenderer`'ı seçiyordu ve eğilme kodu düşmanı (0, 1, 0)'a ışınlıyordu. PlayMode testleri yakaladı, düzeltildi.

### Ertelenen küçük bulgular

- Geniş merdivenlerde (genişlik > derinlik) kural 18 eğimi düşük ölçer; kit merdivenleri etkilenmez.
- y = 0'da kurulmamış level'larda zeminler yanlışlıkla "platform" sayılabilir (kural 19).
- Maruziyet haritası çizimi büyük level'da yavaş (~1100 dikdörtgen); harita sahne değişince temizlenmiyor.
- `NavMesh.CalculateTriangulation()` her taramada birkaç kez çağrılıyor.
- Test düşmanı: NavMesh yokken `SetDestination` hata yazar; oyuncu bir "Gameplay" nesnesinin altındaysa o nesnenin altındaki her şey görüşü engellemiyor sayılır; yüksek siper arkasında ateş etmez; `OnGUI` sonunda `GUI.color` sıfırlanmıyor.
- Pencere: Play'deki düşman listesi kendiliğinden yenilenmiyor; "Şimdi düşman çıkar" her basışta yeni bir set ekliyor.
- Boş sahnede bake, `CreateAsset(null)` hatası verebilir.
- `LDTestEnemy` oyun build'ine girer (zararsız); test düşmanı anahtarı açık kalırsa her Play'de sessizce düşman çıkar.
- Ders 3'e Ders 4'ten sonra dönülürse 3. adım (oyuncu girişi taşındığı için) ✗ görünür.

### Kararlar (özet)

- Kural 14 yalnız oyuncuya karşı kullanılacak noktaları sayar; eşik %70.
- Kural 15 uyarısı Ders 1 arenasında bilinçli olarak çıkar (Ders 3'ün konusu).
- Ders 4'te oyuncu girişi koridorun dibine taşındığı için kural 15 uyarı verebilir; ders metni açıklıyor.
- Test betiği: `Tools/Run-LD-Tests.sh` (Unity kapalıyken; `PlayMode` argümanıyla oyun testleri).
- Son durum: EditMode 173/173, PlayMode 4/4. Pencere ve Scene çizimleri hiç elle tıklanmadı (NOT RUN).

## 25 Ekim akşamı: ek çalışma (kullanıcı yine bilgisayar başında değil)

Ertelenen küçük bulgulardan düzeltilenler (her biri önce başarısız olan bir testle):

| Bulgu | Test |
|---|---|
| "Şimdi düşman çıkar" her basışta yeni set ekliyordu | `IkiKezCikarmakCiftlemez` |
| Yüksek siper ve kolon arkasında düşman hiç ateş edemiyordu: artık yandan 1,3 m eğilip bakıyor | PlayMode `YuksekSiperde_YandanBakipAtesEder` |
| y = 0'da kurulmamış level'larda ana zemin "platform" sayılıyordu (kural 19) | `YuksekteKurulanLevelinZeminiPlatformSayilmaz` |
| Geniş merdivenlerde eğim düşük ölçülüyordu (kural 18): kit merdiveni için yerel Z derinliği kullanılıyor | `GenisMerdivenGercekEgimleOlculur` |

Testle kanıtlanamayan ama eklenen korumalar (karar):
- NavMesh yokken test düşmanı `SetDestination` çağırmıyor, "NavMesh yok: bake et" deyip bekliyor. İnceleyicinin bahsettiği hata batch PlayMode'da oluşmadı; koruma ucuz olduğu için yine de eklendi. Test `NavMeshYokkenHataYazmadanBekler` regresyon olarak duruyor.
- Görüş kontrolü yalnız oyuncunun kendisini ve üst zincirini (kamera → CharacterController gövdesi) yok sayıyor; "Gameplay" gibi ortak bir kökün altındaki her şeyi değil.
- `OnGUI` sonunda `GUI.color` sıfırlanıyor.
- Analiz sekmesi Play'de `OnInspectorUpdate` ile yenileniyor.
- Boş bake'te asset yazılmıyor; sahne açılınca maruziyet haritası temizleniyor.
- Tarama başına `CalculateTriangulation` bir kez; maruziyet çiziminde bellek ayırma yok.

Yeni özellik: **Level karnesi** (`LDReport`): Analiz sekmesinden `Documents/Karneler/Karne_<sahne>_<tarih>.md`. Testler: `LDReportTests` (5).

Son durum: EditMode 182/182, PlayMode 6/6. Hâlâ ertelenenler: maruziyet haritasının çok büyük level'larda yavaşlığı (çağrı sayısı), `LDTestEnemy`'nin oyun build'ine girmesi (zararsız), Ders 3'e Ders 4'ten sonra dönülünce 3. adımın ✗ görünmesi.

### Akşam gözden geçirmesi (bağımsız inceleyici, gece yarısından önce)

Kritik bulgu yok. Düzeltilenler (önce başarısız olan testlerle):
- Kural 18, bu akşam eklenen "yerel Z derinliği" yüzünden rol verilmiş kutuda ve döndürülmüş merdivende yanlış hata verip Ders 5'i kilitleyebiliyordu. Yükseliş yönü artık geometriden (en üst ve en alt köşelerin merkezleri) bulunuyor; yön belirsizse eski kutu ölçüsü kullanılıyor. Testler: `MerdivenRoluVerilmisKutuYanlisHataVermez`, `DondurulmusMerdivenDogruOlculur`.
- Test düşmanı NavMesh dışındayken hiç yeniden denemiyordu ve sebep 2 sn sonra kayboluyordu. Artık saniyede bir deniyor ve sebebi gösteriyor. Test: `NavMeshYokkenHataYazmadanBekler` (genişletildi).
- "Şimdi düşman çıkar" sonrası IMGUI hatası: `ExitGUI` eklendi (küçükten önemliye çekildi; elle denenmeli).

Ertelenen küçük bulgular:
- Platform kenarında yana eğilen düşman havada durabilir (eğilme noktasının altında zemin kontrol edilmiyor).
- Yer değiştirdikten sonraki 0,4 sn içinde eski eğilme ofseti kalabilir.
- Karne: 0,5 sn eski taramayı kaydedebilir; aynı dakikadaki ikinci kayıt öncekinin üstüne yazar; dosya hatası yakalanmıyor.
- Maruziyet haritası `NewScene` ile açılan sahnede temizlenmiyor (yalnız `sceneOpened`'da).
- Rolsüz bir ProBuilder zemini ya da Terrain üstündeki platform kural 19'da hiç görünmüyor; Ders 5'in 1. adımı hâlâ `HeightAboveFloor` kullanıyor.

Son durum (26 Ekim 00:00 öncesi): EditMode 184/184, PlayMode 6/6. Pencere, Scene çizimleri ve Play'deki gerçek oyuncu kontrolcüsüyle test düşmanı hiç elle denenmedi.
