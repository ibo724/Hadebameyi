# Kod

Sahibi: **game dev**. Başkası kod yazacaksa önce game dev ile konuşur.

| Alt klasör | İçerik |
|---|---|
| `Player/` | Oyuncu hareketi, silah, can |
| `Enemies/` | Düşman yapay zekâsı |
| `Systems/` | Oyun yöneticisi, sahne geçişi, kayıt, ses yöneticisi gibi ortak sistemler |
| `Editor/` | Yalnız editörde çalışan araçlar (oyuna girmez) |

Kurallar:
- Sınıf ve dosya adı aynı olur: `PlayerHealth.cs` içinde `PlayerHealth` sınıfı.
- Bir dosyada bir ana sınıf.
- Başka sistemleri bozmamak için önce kendi sandbox sahnende dene.
- Hazır parçalar: `_LevelProject/FPS/Scripts` (Villa FPS prototipi: silah, muhafız, HUD, can) ve `_LevelProject/LevelDesign` (test düşmanı, siper noktaları). Oradan kopyalayıp buraya alabilirsin.
