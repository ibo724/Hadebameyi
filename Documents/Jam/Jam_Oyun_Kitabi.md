# Jam oyun kitabı

Jam süresince ne zaman ne yapacağımızın listesi. Ayrıntılar: `Documents/Jam/Kit_Rehberi.md`. Kitin tamamı Vitrin sahnesinde: **Tools → Hadebameyi → Vitrin → Vitrin sahnesini aç**.

## Jam öncesi (10 Aralık, dondurma günü)

- [ ] Kit dalları `main`'e birleşti; herkes `git pull` yaptı ve Unity hatasız açılıyor.
- [ ] Herkes Vitrin'i 10 dakika oynadı.
- [ ] Rol başına deneme:
  - Level designer: Yeni level sahnesi + kütüphane parçaları + NavMesh + siper noktaları + Buradan oyna.
  - Ses: SFX Lab'da bir ön ayarı değiştirip varyasyonlu kaydetmek; Ses Tanımı'na klip koyup Vitrin'de duymak; kendi 3 katmanlı döngüsüyle bir Müzik Seti kurmak; mixer ses düzeyleri.
  - UI/görsel: Palet değiştirip malzemeleri yeniden üretmek; Atmosfer penceresi.
  - Çaylak: F8 ile deneme hata kaydı (sonra silinir), Sandbox sahnesi.
- [ ] Windows build alındı, başka bir bilgisayarda açıldı.
- [ ] Jam'in kuralları okundu: hazır kod ve varlık beyanı gerekiyorsa `Assets/_JamKit` "jam öncesi hazırlanmış kit" olarak yazılacak.

## Tema açıklanınca: ilk 2 saat

| Süre | Kim | Ne |
|---|---|---|
| 0:00–0:30 | Herkes | Fikir. Tek cümlelik oyun: "Oyuncu ___ yapar, ___ olmazsa kaybeder." Nişancı mı, gerilim mi, bulmaca mı? Kitteki hangi paket işe yarar? |
| 0:30–0:45 | Halil + UI/görsel | Sanat kılavuzu: 1 stil cümlesi, ışık hikâyesi, 6–10 renklik palet. Yeni bir `PAL_` paleti (başlangıç paletlerinden kopyala), malzemeleri üret, etkin palet yap. HUD ve menü prefab'larını yeniden kur. |
| 0:30–0:45 | Level designer | Yeni level sahnesi (Sandbox), kütüphane parçalarıyla kaba yerleşim. |
| 0:30–0:45 | Ses | Tema için ses listesi: silah, adım, kapı, düşman, ortam, müzik. Yer tutucu sesler hangi Ses Tanımlarında değişecek? |
| 0:45–1:30 | Game dev + Claude | Kitte olmayan çekirdek mekanik (varsa). Önce Vitrin'deki benzerine bak; yoksa `_Game/Scripts` altında kit bileşenlerini kullanarak yaz. |
| 0:45–1:30 | Level designer | İlk level'ın greybox'ı: oyuncu girişi, görev zinciri, 1 çatışma ya da bulmaca, çıkış. |
| 1:30–2:00 | Herkes | **İlk oynanabilir döngü:** başla → hedef → kazan ya da kaybet → yeniden. Build al, herkes 5 dakika oynasın, F8 ile hataları yaz. |

## Günlük düzen

- **Her sabah:** `git pull upstream main`, sonra Unity. Fork'unda kendi dalında çalış (`isim/konu`), bitince Pull Request aç (README, bölüm 3).
- **Öğlen ve akşam:** Halil Pull Request'leri `main`'e birleştirir (önce `/denetle`). Ardından build alınır ve herkes 10 dakika oynar.
- **Hatalar:** oyunda F8. Liste: `Documents/Jam/Hata_Listesi.md`. Sorumlu ve durum sütununu doldur.
- **Kitte değişiklik:** jam sırasında yalnız hata düzeltmesi. Yeni oyun kodu `_Game`'e yazılır.
- **AI ile üretilen görsel ve ses:** önce palete, Jam/Matte shader'ına ve atmosfere uydurulur. Uymuyorsa sahneye girmez.

## Son gün

| Teslimden önce | Ne |
|---|---|
| 6 saat | Yeni özellik yok. Yalnız içerik, ses, ışık ve hata düzeltme. |
| 4 saat | Başlık ekranı, krediler metni, kontroller yazısı, ayarlar menüsü kontrolü. |
| 3 saat | **Tools → Hadebameyi → Build → Windows (yayın)** ve **WebGL**. Zip'leri başka bilgisayarda aç. |
| 2 saat | itch.io sayfası: açıklama, 4–5 ekran görüntüsü, kısa GIF (Recorder), kontroller, ekip listesi, kullanılan hazır varlıklar ve AI araçları. |
| 1 saat | Yükle, sayfadan indirip bir kez daha oyna. Teslim et. |

## itch.io kontrol listesi

- [ ] Windows zip'i (`Builds/Jam/*_Windows.zip`) ve/veya WebGL zip'i ("This file will be played in the browser" işaretli).
- [ ] Kapak görseli (630×500), ekran görüntüleri, kısa açıklama, kontroller.
- [ ] Jam sayfasına gönderildi.
