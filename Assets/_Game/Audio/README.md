# Ses ve müzik

Sahibi: **ses ve müzik**.

| Alt klasör | İçerik |
|---|---|
| `Music/` | Müzik parçaları (`.ogg` ya da `.wav`) |
| `SFX/` | Efektler: silah, adım, kapı, düşman, arayüz |
| `Mixers/` | Audio Mixer dosyaları |

- Ad formatı: `SFX_Kategori_Ad` (örnek: `SFX_Weapon_Shot`, `SFX_Door_Open`), müzik için `MUS_Ad` (`MUS_MainMenu`).
- Ses dosyaları Git LFS ile saklanır; kurulum betiğini (`Tools/Setup-Git.ps1`) çalıştırmış olman yeter.
- Kısa efektler `.wav`, uzun müzikler `.ogg` olsun (depo küçük kalır).
- Mevcut prototip sesleri: `_LevelProject/FPS/Audio/Generated`.
