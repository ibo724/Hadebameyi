# Düşman rehberi: seçkin timler

Hedef his: Doom Eternal'ın hızı ve F.E.A.R.'ın akıllı takımı. Düşmanların hepsi insan, ama her türün bir insanüstü yeteneği var. Her yeteneğin bir **uyarısı** (önce görürsün ya da duyarsın) ve bir **çaresi** (doğru silah, doğru hareket) var. Ölüm her zaman oyuncunun hatası gibi hissettirmeli.

Örnek level: **Örnek Sahneler → Operasyon (örnek level)**. Yedi odada türleri tek tek öğretir, sonunda karışık timlerle bitirir. Kendi level'ını kurarken oda düzenini (pano, tetik, dalgalar, kilitli kapı, kontrol noktalı koridor) örnek al: `Assets/_JamKit/Editor/Ornekler/OrnekSahne_Operasyon.cs`.

Dene: **Tools → Hadebameyi → Örnek Sahneler → Düşmanlar (yapay zekâ)**. Galeride her tür yeteneği ve çaresiyle duruyor. Önündeki düğmeye (F) basınca o türden iki tane arenaya girer. Sağ duvardaki düğmeler karışık timler gönderir.

## Hepsinde ortak: tepkisel yapay zekâ

| Özellik | Ne yapar | Nereden ayarlanır |
|---|---|---|
| Hızlı düşünme | Çatışmada 0,16–0,28 sn'de bir karar verir (Zor'da daha sık). Oyuncu görünür ya da kaybolursa, nişan alırsa ya da yakına bomba düşerse hemen yeniden düşünür. | Zorluk > "Düşman tepki süresi" |
| Nişan alındığını fark eder | Oyuncunun nişangâhı üstünde 0,35 sn kalırsa: açıktaysa sipere koşar, alçak siperdeyse başını kaldırmaz ve kör ateş eder. | Taktik ağırlıkları > "+ nişan alınınca", "Nişan alınma eşiği" |
| İnsan gibi nişan | Oyuncuyu bir an geç görür: sürekli hareket eden oyuncuyu ıskalar, duranı vurur. Seçkin nişancılar düz koşuyu tahmin eder; yalnız yön değiştirmek kurtarır. | Düşman dosyası > Tepki ve nişan > "Nişan gecikmesi", "Önden nişan" |
| Yana kayma | Siper yokken ateş ederken hiç durmaz, kısa yan adımlar atar. Yakın dövüşçüler zikzakla koşar. | "Yana kayma" |
| Dipçik | Dibine girersen silahın dipçiğiyle vurup iter. Kısa bir kalkış hareketi var: geri adım atan kurtulur. | "Dipçik vurur", "Dipçik hasarı" |
| Kıskaç kuşatma | İki kuşatıcı varsa biri soldan, öteki sağdan dolanır. | (otomatik) |
| Tahminli takip | Oyuncuyu kaybedince son görüldüğü yere değil, koştuğu yöne gider. | (otomatik) |
| Bombayı gideceğin yere atar | İlk bomba oyuncunun gideceği yere, seri bombanın diğerleri kaçış yollarına düşer. | "Seri bomba", "Bomba hevesi" |
| Zayıf anı kollar | Oyuncu şarjör değiştirirken ya da yaralıyken bir düşman daha ateşe katılır, takım üstüne gelir. | Zorluk > "Aynı anda ateş eden" |

## On tür

| Tür (prefab) | Rol | İnsanüstü yetenek | Uyarı | Çare |
|---|---|---|---|---|
| **Tim Askeri** (`Enemy_Asker`) | Er | **Yuvarlanma:** nişan alınınca yana fırlar (3,5 sn bekleme). Siper, baskı ateşi, kuşatma, 1 bomba. | "Nişan aldı!", çömelme, ayağının dibinde toz | Nişanı uzatma, ani ateş et. Ya da yuvarlanmayı harcatıp hemen vur. Siperdekini bombayla çıkar. |
| **Kapı Kırıcı** (`Enemy_Hucumcu`) | Hücum | **Atılma:** 4,5–13 m'den 17 m/sn hızla üstüne atılıp pompalıyla dipten vurur. | 0,45 sn çömelip yanıp söner, cızırtı; "Geliyorum!". Atılırken arkasında toz izi. Kasklı, göğüs plakalı. | Parlarken vur: vurulursa atılamaz, sendeler. Ya da son anda yana adım at (atılırken zor döner). |
| **Keskin Nişancı** (`Enemy_KeskinNisanci`) | Uzak menzil | Lazerle kilitlenir, düz koşanı önden vurur. **Geri sıçrama:** 9 m'ye yaklaşınca 7–11 m geriye sıçrar. | Kırmızı lazer (1,5 sn); geri sıçrarken ayaklarından alev izi | Lazer kilitlenince siper al, zikzak koş, siperden sipere yaklaş. |
| **Topçu** (`Enemy_Bombaci`) | Alan baskısı | **Bomba yağmuru:** 3 bombayı üst üste atar (9 bomba). Oyalanana 0,75 sn içinde atar. | "Bombalar geliyor, üç tane!" | Hiç durma. Göğsündeki bomba kemerini vur: patlar, onu ve yanındakileri götürür. |
| **Kalkan Öncüsü** (`Enemy_Kalkanli`) | Tank | **Kalkan hücumu:** 2,5–9 m'den kalkanla üstüne koşar, çarparsa savurur (22 hasar). | Ayak diretir, kalkanı kaldırır, parlar; "Kalkan önde, eziyorum!". Koşarken toz izi, çarpınca kıvılcım. | Yana çekil. Hücumdan sonra 1,6 sn kalkan yana açık sendeler: o an vur. Bomba ve roket kalkanı açar. |
| **Ağır Makineli** (`Enemy_Agir`) | Ağır | **Minigun:** 0,9 sn döner, 2,6 sn tarar (yavaş döner), sonra 2,2 sn aşırı ısınır. Zırhlı, sendelemez. | Namlu dönme sesi, namlu turuncu kızarır ve kıvılcım saçar; "Yağdırıyorum!". Isınınca sırtından buhar çıkar. | Dönerken saklan. Isınınca sırtındaki soğutucu parlar ve 10 kat hasar alır: yandan dolan, sırtını vur. |
| **Gölge** (`Enemy_Kosucu`) | Suikastçı | **Görünmezlik:** fark edince kaybolur, 7,2 m/sn zikzakla gelir, bıçaklar. | Kırmızı göz parıltısı, ayak sesi; saldırmadan 0,45 sn önce belirir, "Arkandayım." | Feneri aç (ışıkta görünür). Vurulunca 2,5 sn görünür kalır: pompalı. |
| **Fanatik** (`Enemy_Patlayan`) | Kamikaze | **Son sıçrayış:** 6,5 m'ye girince bip sesleriyle gideceğin yere sıçrar ve patlar. | Yelekteki ışık boştayken yavaş yanıp söner (uzaktan tanınır). Yakında bip sesleri ve yanıp sönme hızlanır; "Benimle geliyorsun!" | Uzaktan vur (göğsündeki yelek ×2). Arkadaşlarının yanındayken patlat: onları da götürür. |
| **Komutan** (`Enemy_Komutan`) | Öncelikli hedef | **Komuta:** 16 m içindeki arkadaşları %30 hızlı düşünür, %25 isabetli, sık ateş eder. 9 sn'de bir emir verir. | Uzun anten, kırmızı kol bantları; arkada durur | Önce onu indir (uzun menzil, kafa). Ölünce kalanlar 5 sn bozguna uğrar: yavaş ve isabetsiz. |
| **Sıçrayan** (`Enemy_Sicrayan`) | Kuşatıcı | **Süper sıçrama:** 6–13 m sıçrayıp oyuncunun yanına ya da yüksek noktaya iner, iner inmez tarar. | Omuzlarının üstünde iki sarı uçlu itici borusu (önden de görünür). Çömelir, parlar, "Yukarıdan!"; havada iticilerden alev izi ve ışık. | Havadayken yön değiştiremez ve ateş edemez: havada vur. Havada vurulan kötü iner, sendeler. |

Taret (`Enemy_Taret`) ve manken (`Enemy_Manken`) yardımcı türlerdir, on türe sayılmaz.

## Karışık tim tarifleri

| Tim | Neden zor | Çözüm |
|---|---|---|
| Komutan + 3 Tim Askeri | Hızlı ve isabetli askerler, kıskaç kuşatma | Önce komutan; sonra bozgundaki askerler |
| Kalkan Öncüsü + Topçu | Kalkan seni yerinde tutar, bombalar yağar | Hücumdan yana kaç, Topçu'nun kemerini vur |
| Keskin Nişancı + Gölge | Lazerden saklanırken arkadan Gölge | Feneri açık tut, sırtını koruyan siper seç |
| Ağır + 2 Sıçrayan + Fanatik | Ağır seni siperde tutar, diğerleri yandan gelir | Havadakini vur, fanatiği uzaktan patlat, ısınınca Ağır'ın sırtı |

## Zorluk

Zorluk seviyesi (Ayarlar) hepsini ölçekler: tepki ve düşünme süresi, nişan gecikmesi, hasar, sapma, aynı anda ateş eden sayısı, bomba ve yetenek bekleme süreleri. Dosya: `Assets/_JamKit/Resources/JamKitDifficulty` ("Bomba ve yetenek bekleme" Zor'da 0,7).

## Yeni tür yapmak

1. Bir `ENM_` dosyasını ve prefab'ını kopyala, prefab'a yeni dosyayı ver.
2. Prefab'a yetenek bileşenlerinden birini ya da birkaçını ekle (**Add Component → Hadebameyi → Yapay Zekâ → Yetenek: ...**). Hepsinin değerleri Türkçe etiketli:
   - `AbilityDodge` (Yuvarlanma), `AbilityDash` (Atılma), `AbilityLeap` (Sıçrama, yön: yandan ya da geri)
   - `AbilityShieldCharge` (Kalkan hücumu; prefab'da kalkan olmalı), `AbilityMinigun` (Minigun; soğutucu vuruş kutusu isteğe bağlı)
   - `AbilityCloak` (Görünmezlik), `AbilityKamikaze` (Son sıçrayış; saldırı türü "Yaklaşıp patla" olmalı), `AbilityCommandAura` (Komuta)
   - `ExplosiveWeakPoint` (Patlayan zayıf nokta): vuruş kutusu olan bir parçaya ekle.
3. Kod yazmak istersen: `EnemyAbility`'den türet. Beyin düşündükçe yeteneğe `Score` sorar (taktik puanlarıyla yarışır: bakıp ateş ≈ 50, siper ≈ 45–80, bombadan kaçma 95). Kazanırsa `OnBegin` / `OnTick` / `OnEnd` çalışır. Tepkiler için `TryActivate()`, güçlendirme için beynin `SetBoost` / `ClearBoost` yöntemleri var. Örnek olarak `Assets/_JamKit/Runtime/AI/Abilities/` içindeki dosyalara bak.

Kitin prefab'larını yeniden kurmak: **Tools → Hadebameyi → Kurulum → Düşman prefab'larını yeniden kur**. Bu, kit düşmanlarının ayarlarını bir kez günceller; senin kopyaladığın türlere dokunmaz.

## Denge ölçümü (10 Aralık, Normal)

Düşmanlar sahnesinde her türden iki tanesi arenaya gönderildi. Oyuncu arena girişinde 20 sn bekledi: bir kez yerinde durarak, bir kez sağa sola koşarak (ateş etmeden). Ateş eden bir oyuncu çatışmayı çok daha kısa sürede bitirir, bu yüzden sayılar türleri birbiriyle kıyaslamak içindir.

| Tür | Duran oyuncu | Koşan oyuncu | Not |
|---|---|---|---|
| Tim Askeri | 55 | 7 | Hasarın çoğu bombadan |
| Kapı Kırıcı | 99 | 36 | Hareket hasarı üçte bire indirir |
| Keskin Nişancı | 360 | 80 | Zikzak işe yarar (nişan gecikmesi 0,55 sn) |
| Topçu | 83 | 23 | Durana bomba yağar |
| Kalkan Öncüsü | 36 | 97 | Yana koşan oyuncuya kalkan hücumu yetişir: geri değil, çapraz kaç |
| Ağır Makineli | 11 | 0 | Yavaş yaklaşır; asıl tehlike yakın mesafede tarama |
| Gölge | 465 | 450 | Koşarak kaçılmaz: fenerle bul, pompalıyla vur (vuruş 15, aralık 1 sn) |
| Fanatik | 67–93 | 32 | Uzaktan vurulmazsa patlamaya yetişir |
| Komutan (+ destek) | 206 | 136 | Bombalar ve destekli atışlar |
| Sıçrayan | 187 | 105 | Havadayken vur |

## Hata ayıklama

- **Oyun Testi Masası** (Tools → Hadebameyi → Stüdyolar → Hızlı Oyun Testi Masası) çatışmadaki her düşmanın rolünü ve taktiğini gösterir. Yetenek çalışırken taktik "Özel yetenek: Atılma" gibi görünür. Altındaki satırda her yeteneğin durumu (hazır, çalışıyor, kaç saniye beklemesi kaldığı), oyuncunun ona kaç saniyedir nişan tuttuğu, Komutan desteği ve kalan bomba sayısı yazar.
- Düşmanların siper kullanması için level'da NavMesh, rol atama ve siper noktaları gerekir (Tools → Hadebameyi → Level).
- Sıçrayan ve Keskin Nişancı'nın sıçraması için iniş yerinde NavMesh olmalı. Merdiveni olmayan yüksek bir platform yalnız sıçrayanların çıkabildiği bir nokta olur (Düşmanlar sahnesinde var).
