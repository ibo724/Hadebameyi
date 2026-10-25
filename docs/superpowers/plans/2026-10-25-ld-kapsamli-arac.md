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
