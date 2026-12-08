# Hadebameyi — Game Jam projesi (6 kişi)

Unity 6 ile yapılan, F.E.A.R. tarzı düşmanlara sahip bir FPS prototipinin üzerine kurulu jam projesi. Jam'de üretilen her şey `Assets/_Game` klasörüne girer.

---

## 1. Kurulum (herkes bir kez yapar)

1. **Unity Hub**'ı kur ve **Unity 6000.3.11f1** sürümünü yükle. Başka sürüm kullanma: proje dosyaları sürüm farkında bozulabilir.
2. **Git**'i kur (Git for Windows, içinde Git LFS de gelir). Komut satırı istemeyenler **GitHub Desktop** kullanabilir.
3. Takım liderinden GitHub deposuna davet iste, sonra depoyu klonla:
   ```
   git clone https://github.com/ibo724/Hadebameyi.git
   ```
   Klasör yolunda Türkçe karakter ve boşluk olmasın (örnek: `C:\Projects\Hadebameyi`).
4. Klasörün içinde kurulum betiğini **bir kez** çalıştır. Git LFS'i açar ve Unity'nin sahne birleştiricisini tanıtır:
   ```
   powershell -ExecutionPolicy Bypass -File .\Tools\Setup-Git.ps1
   ```
5. Unity Hub → **Add project from disk** → klasörü seç → aç. İlk açılış birkaç dakika sürer.

---

## 2. Altın kurallar

1. **Bir sahneyi aynı anda yalnız bir kişi düzenler.** Her sahnenin bir sahibi var (`Assets/_Game/Scenes/README.md`). Deneme yapmak için kendi sahneni kullan: `Assets/_Game/Scenes/Sandbox/Sandbox_<Isim>.unity`.
2. **Sahneye konan her şey önce prefab olur.** İki kişi aynı sahne yerine farklı prefab'lar üzerinde çalışınca çakışma olmaz.
3. **Başlamadan önce güncelle, bitince gönder.** Sabah ilk iş `pull`, iş bitince `commit` + `push`. Küçük ve sık commit at.
4. **Pull ya da dal değiştirmeden önce Unity'de Ctrl+S ile kaydet.** Mümkünse Unity'yi kapat.
5. **`.meta` dosyalarını her zaman dosyasıyla birlikte commit et.** `.meta` eksik kalırsa başkasının projesinde referanslar kopar.
6. **Dosya ve klasör adlarında Türkçe karakter ve boşluk kullanma.** `Kapi_Acilis.wav` doğru, `Kapı Açılış.wav` yanlış.
7. **Başkasının dosyasını değiştirmeden önce ona sor.** Klasör sahipliği aşağıdaki tabloda.
8. **Çakışma (conflict) çıkarsa, özellikle `.unity` dosyasında, elle düzeltmeye çalışma.** Takım liderine yaz.

---

## 3. Git akışı

- `main` her zaman **açılan ve oynanan** sürümdür. Doğrudan `main`'e commit atma.
- Herkes kendi dalında çalışır: `isim/konu`. Örnek: `ayse/silah-sesleri`, `mehmet/level01-greybox`.
- İş bitince dalını `push` et ve GitHub'da **Pull Request** aç. Takım lideri kontrol edip `main`'e birleştirir.
- Gün içinde `main`'deki yenilikleri kendi dalına al: `git pull origin main`.
- Commit mesajı formatı: `[Alan] ne yapıldı`. Örnekler: `[Ses] silah sesleri eklendi`, `[Level] arena greybox`, `[Kod] düşman siper alıyor`, `[UI] ana menü`.

Komut satırı özeti:
```
git switch main
git pull
git switch -c isim/konu        # yeni iş için yeni dal
# ... Unity'de çalış, kaydet ...
git add -A
git commit -m "[Alan] ne yapıldı"
git push -u origin isim/konu   # sonra GitHub'da Pull Request aç
```

---

## 4. Ekip ve sahiplik

| Rol | Kişi | Sahibi olduğu klasörler |
|---|---|---|
| Takım lideri | Halil | `_Game/Scenes` (ana sahneler), `main` dalı, birleştirmeler |
| Game dev | | `_Game/Scripts`, oyun prefab'ları |
| Ses ve müzik | | `_Game/Audio` |
| Level designer | | `_Game/Levels`, level sahneleri |
| Üye 5 (görev belirlenecek) | | Öneri: `_Game/UI` ya da `_Game/Art` |
| Üye 6 (çaylak) | | Aşağıdaki başlangıç görevleri |

İsimleri doldurun; görev değişirse tabloyu güncelleyin.

### Her iş dalının örnek sahnesi

Unity'de **Tools → Hadebameyi → Örnek Sahneler**: Oynanış, Level tasarımı, Ses ve müzik, Görsel ve sanat, Arayüz, Oyun testi. Her biri oynanabilir küçük bir alan; panolar nasıl kurulduğunu anlatır. Ayrıntı: `Documents/Jam/Kit_Rehberi.md`.

### Çaylak için başlangıç görevleri

Kolaydan zora, her biri tek başına yapılabilir:
1. Projeyi kurup açmak, kendi `Sandbox_<Isim>` sahnesini oluşturup commit + push yapmak (Git'i öğrenmek için).
2. **Oyun testi:** her yeni sürümü oynayıp bulduğu hataları `Documents/Jam/Hata_Listesi.md`'ye yazmak.
3. Sandbox sahnesinde **Tools → Level Design → Prefab Kütüphanesi** parçalarıyla küçük bir oda kurmak (level designer'a yardım).
4. Ses sorumlusuyla ses dosyalarını adlandırma kuralına göre düzenleyip içe aktarmak.
5. Ana menüye ve krediler ekranına metin ve düğme yerleştirmek.
6. Jam sayfası (itch.io) için açıklama metni ve ekran görüntüleri hazırlamak.

---

## 5. Klasör haritası

| Klasör | Ne var | Dokunulur mu? |
|---|---|---|
| `Assets/_Game/` | **Jam oyunu.** Her alanın içinde kendi README'si var. | Evet, burada çalışın |
| `Assets/_JamKit/` | **Jam kiti** (takım lideri): jam'den önce hazırlanan mekanikler, araçlar, görünüm ve ses temeli. Rehber: `Documents/Jam/Kit_Rehberi.md` | Kullan; değişiklik için takım liderine sor |
| `Assets/_LevelProject/FPS/` | Villa FPS prototipi: silah, muhafız yapay zekâsı, HUD, can, görev | Kopyalayıp `_Game`'e al, orijinali değiştirme |
| `Assets/_LevelProject/LevelDesign/` | Level design öğrenme aracı ve test düşmanı | Kullan, değiştirme |
| `Assets/_LevelProject/PrefabKutuphanesi/` | 13 kategorili hazır parça kütüphanesi | Kullan, değiştirme |
| `Assets/_LevelProject/Scripts/` | Kapı ve hızlı oyun testi kodu | Kullan, değiştirme |
| `Documents/` | Rehberler ve notlar | |
| `Tools/` | Kurulum, test ve build betikleri | |

### Hazır araçlar (Unity menüsü)

- **Tools → Level Design → Ders Penceresi:** level design dersleri, parça kiti, analiz, sözlük. Rehber: `Documents/LD_Ogrenme_Araci_Rehberi.md`.
- **Tools → Level Design → Prefab Kütüphanesi:** hazır duvar, kapı, siper, merdiven, platform...
- **Tools → Level Design → Sahneyi Denetle:** level'ı kurallara göre kontrol eder.
- **Tools → Villa FPS:** prototip sahnesini aç ve build al.

### Hızlı oyun testi

Sahneye adı tam olarak `ScaleRef` olan bir nesne (kapsül) koyup Play'e basarsan oyuncu orada doğar. Kontroller: WASD, fare, Shift koşu, Space zıplama, E etkileşim, Esc fareyi bırakır.
