# Hata listesi

Oyun testinde bulunan her hata bir satır. Düzelten kişi "Durum"u günceller.

| # | Tarih | Bulan | Sahne / yer | Ne oldu | Nasıl tekrar edilir | Önem (Yüksek / Orta / Düşük) | Sorumlu | Durum |
|---|---|---|---|---|---|---|---|---|
| 1 | | | | | | | | Açık |
| 2 | 2026-12-08 21:04 | halil | Ornek_OyunTesti (-3.5; 0; 5.5) | Hata değil ama test ederken farkettim,yürüme ve koşma sesi kötü ,onu ya çok daha iyi bi şey yap yada direkt kaldır,söylemeyi unutursam buradan bakarsın. <br>[ekran görüntüsü](Hatalar/hata_20261208_210453.png) <br>Sürüm 0.1.0 | | Orta | Claude | Düzeltildi: oyuncunun adım sesi varsayılan olarak kapalı (d8920ae) |
| 3 | 2026-12-08 21:08 | halil | Ornek_OyunTesti (0.5; 0; 71.1) | Ses efektlerini genel olarak gözden geçir ve çok daha iyisini yap <br>[ekran görüntüsü](Hatalar/hata_20261208_210850.png) <br>Sürüm 0.1.0 | | Orta | Yiğit | Kısmen: tabanca, pompalı, taramalı ve bıçak Yiğit'in kayıtlarıyla (4280410); Magnum, keskin nişancı ve roketatar hâlâ yer tutucu |
| 4 | 2026-12-11 23:34 | burak | Ornek_Dusmanlar (0.7; 0; -3.9) | reload sesi silah değiştirme sesi yaptı <br>[ekran görüntüsü](Hatalar/hata_20261211_233431.png) <br>Sürüm 0.1.0 | | Orta | Claude | Düzeltildi: silah değiştirince ayrı, kısa "çekme sesi" çalıyor; sürgü sesi yalnız boş şarjörü doldurunca |
