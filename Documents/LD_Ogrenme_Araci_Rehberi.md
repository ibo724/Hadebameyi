# Level Design Öğrenme Aracı — Başlangıç rehberi

Unity içinde, FEAR tarzı düşman yapay zekâsına uygun FPS level'ı kurmayı adım adım öğreten araç.

## Açmak

Unity'de **Tools → Level Design → Ders Penceresi**. Pencereyi ekranın bir kenarına sabitle. Beş sekmesi var:

| Sekme | Ne işe yarar |
|---|---|
| **Ders** | Altı ders, her biri adım adım. Her adımda ne yapacağın, nedeni, ölçü tablosu, terimler ve otomatik kontrol (✓ / ✗ / •) var. Her dersin sonunda bir bilgi testi var. |
| **Denetim** | Sahnedeki bütün kural bulguları. **Göster** düğmesi ilgili parçayı seçer ve kamerayı ona çevirir. |
| **Kit** | Doğru ölçüde hazır parçalar: duvar, kapılı duvar, alçak ve yüksek siper, kolon, blok, platform, merdiven, giriş işaretleri, ışık, yer işareti, tempo bölgeleri. Parça, Scene penceresinin ortasına, 0,5 m grid'e oturtulmuş olarak eklenir. |
| **Analiz** | Test düşmanı anahtarı, maruziyet haritası, düşman rotaları (uzunluk ve geldikleri yön), siper noktası özeti, level özeti. |
| **Sözlük** | 50'den fazla terim, aranabilir. |

Scene penceresindeki **LD Görünümü** katmanı her şeyi çizer:
- rol renkleri;
- siperlerin üstünde 1 m çizgisi;
- siperler arası mesafeler (3–6 m yeşil);
- siper noktaları: yeşil saklı, kırmızı açıkta, gri başka yön için;
- düşman rotaları (turuncu) ve kritik yol (mavi);
- bölgeler ve maruziyet haritası.

## Dersler

| Ders | Konu | Ne öğrenirsin |
|---|---|---|
| 1 | Çatışma arenası | Ölçüler, siper zinciri, döngü, iki giriş, NavMesh |
| 2 | Yapay zekâ siper noktaları | Düşmanın nerede saklandığı, hangi yönden korunduğu, gerçekten saklı olup olmadığı |
| 3 | Düşman rotaları ve flank | Düşmanın gerçekte hangi yoldan geldiği; flank açısı; boğaz noktası |
| 4 | Kritik yol ve tempo | Gerilim koridoru → arena → dinlenme odası; bölgelerle tempo okuma |
| 5 | Dikeylik | 2 m platform, merdiven eğimi, ulaşılabilirlik, yükseklik avantajının bedeli |
| 6 | Okunabilirlik | Kapı ve çıkış ışıkları, yer işareti, renk dili |

Her ders bir öncekinin üstüne kurulur. Takılırsan:
- **Tüm hayaletler:** dersin bitmiş hâlini yarı saydam gösterir; üstünden geçerek kurarsın.
- **Bu adımın hayaletini göster:** yalnız o adımın parçalarını gösterir.
- **Örnek sahneyi aç:** dersin bitmiş hâlini ayrı bir sahnede kurar ve NavMesh'i bake eder. Kendi sahnene dokunmaz.

## Test düşmanı

Analiz sekmesinde **"Play'e basınca test düşmanlarını çıkar"** kutusunu işaretle. Play'e basınca her düşman girişinde bir düşman çıkar:
- **Kırmızı düşman** oyuncudan saklı bir siper noktasına koşar. Alçak siperde eğilir ve üstünden bakar; yüksek siperde ve kolonda yandan eğilip bakar. "Ateş ederken" kısa bir an görünür olur. Hasar vermez, sadece bir çizgi görünür.
- **Turuncu kuşatıcı** oyuncunun etrafında ilk düşmandan en az 60° farklı bir açıdan saklanmayı seçer.
- Oyuncu siperin öbür tarafına geçerse düşman açığa çıktığını anlar ve yer değiştirir.
- Ne yaptıklarını başlarının üstünde yazarlar ("Yandan dolanıyorum!").

Düşmanların çalışması için iki şey gerekir: siper noktaları (Ders 2'deki düğmeyle üretilir) ve bake edilmiş NavMesh.

## Level karnesi

Analiz sekmesinin en altındaki **Level karnesini kaydet** düğmesi, sahnenin o anki özetini `Documents/Karneler` altına tarihli bir Markdown dosyası olarak yazar: yapı, siper, rotalar, tempo, okunabilirlik ve bütün bulgular. Aynı level'ın farklı günlerdeki karnelerini karşılaştırarak neyi düzelttiğini görebilirsin.

## Kurallar (kısa liste)

| No | Kontrol |
|---|---|
| 1–2 | Siper yükseklikleri: alçak 0,9–1,2 m, yüksek ≥ 1,9 m |
| 3 | Kapı ≥ 1,5 m geniş, ≥ 2,2 m yüksek |
| 4 | 1,2 m'den dar geçit yok |
| 5 | Siper zinciri 3–6 m |
| 6–8 | Giriş sayıları ve mesafeleri |
| 9 | Girişten düşman kapısı doğrudan görünmesin |
| 10 | NavMesh var ve düşman oyuncuya yürüyebiliyor |
| 11 | Rolü olmayan ProBuilder parçası |
| 12–14 | Siper noktaları: her siperde var mı, NavMesh üstünde mi, oyuncuya karşı gerçekten saklı mı (≥ %70) |
| 15 | Rotalar oyuncuya ≥ 45° farklı yönlerden yaklaşıyor mu (flank) |
| 16–17 | Başlangıçtan çıkışa yol var mı, tempo sırası doğru mu |
| 18–19 | Merdiven eğimi ≤ 35°, platformlara çıkılabiliyor mu |
| 20–22 | Kapı ve çıkış ışıkları, başlangıçtan görünen yer işareti |

## Derslerin ilginç bulguları

- **Ders 1 arenası:** Oyuncu girişinden kuzey kapısı görünüyor (kural 9). Ayrıca iki düşman da oyuncuya kuzeyden geliyor (~38°), çünkü koridordaki düşman koridorun kuzey ağzını kullanıyor. Ders 3 bunu düzeltmeyi öğretiyor.
- **Ders 2:** Oyuncuya karşı kullanılacak siper noktalarının %88'i saklı. Açıkta kalan iki nokta, Siper_C ve Siper_E'nin uçlarında.

## Testler (geliştirici notu)

Testler Unity kapalıyken batch modda çalıştırılır. Unity açıkken **Window → General → Test Runner**'dan çalıştırılabilir:
- EditMode: `LevelDesign.Tests` (182 test)
- PlayMode: `LevelDesign.PlayTests` (6 test)

Komut satırından (Unity kapalıyken): `./Tools/Run-LD-Tests.sh` ve `./Tools/Run-LD-Tests.sh PlayMode`.

Tasarım ve kararlar: `docs/superpowers/plans/2026-10-25-ld-kapsamli-arac.md`.
