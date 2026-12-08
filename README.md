# Hadebameyi — Game Jam projesi (6 kişi)

Unity 6 ile yapılan, F.E.A.R. tarzı düşmanlara sahip bir FPS prototipinin üzerine kurulu jam projesi. Jam'de üretilen her şey `Assets/_Game` klasörüne girer.

---

## 1. Kurulum (herkes bir kez yapar)

1. **Unity Hub**'ı kur ve **Unity 6000.3.11f1** sürümünü yükle. Başka sürüm kullanma: proje dosyaları sürüm farkında bozulabilir.
2. **Git**'i kur (Git for Windows, içinde Git LFS de gelir). Komut satırı istemeyenler **GitHub Desktop** kullanabilir.
3. **Fork al:** GitHub'da `https://github.com/ibo724/Hadebameyi` sayfasında sağ üstteki **Fork** düğmesine bas. Depo, kendi hesabında `kullanici-adin/Hadebameyi` olarak kopyalanır. (Takım lideri bu adımı yapmaz, ana depoda çalışır.)
4. **Kendi fork'unu klonla** (`kullanici-adin` yerine kendi GitHub adın):
   ```
   git clone https://github.com/kullanici-adin/Hadebameyi.git
   ```
   Klasör yolunda Türkçe karakter ve boşluk olmasın (örnek: `C:\Projects\Hadebameyi`).
5. **Ana depoyu `upstream` adıyla ekle.** Ana depodaki yenilikleri buradan alacaksın:
   ```
   cd Hadebameyi
   git remote add upstream https://github.com/ibo724/Hadebameyi.git
   ```
   `git remote -v` yazınca iki satır görmelisin: `origin` (senin fork'un) ve `upstream` (ana depo).
6. Klasörün içinde kurulum betiğini **bir kez** çalıştır. Git LFS'i açar, ses / görsel / model dosyalarını indirir ve Unity'nin sahne birleştiricisini tanıtır:
   ```
   powershell -ExecutionPolicy Bypass -File .\Tools\Setup-Git.ps1
   ```
   Ses ya da görseller yine de eksik (pembe, sessiz) gelirse: `git lfs pull upstream`.
7. Unity Hub → **Add project from disk** → klasörü seç → aç. İlk açılış birkaç dakika sürer.

---

## 2. Altın kurallar

1. **Bir sahneyi aynı anda yalnız bir kişi düzenler.** Her sahnenin bir sahibi var (`Assets/_Game/Scenes/README.md`). Deneme yapmak için kendi sahneni kullan: `Assets/_Game/Scenes/Sandbox/Sandbox_<Isim>.unity`.
2. **Sahneye konan her şey önce prefab olur.** İki kişi aynı sahne yerine farklı prefab'lar üzerinde çalışınca çakışma olmaz. Aynı prefab'ı, malzemeyi ya da veri dosyasını farklı sahnelerde **kullanmak** serbesttir. Ama iki kişi aynı asset'i **düzenlerse** sahneler farklı olsa da çakışır: düzenlemeden önce sahibine sor. Asset silmek, adını değiştirmek ya da taşımak onu kullanan herkesi etkiler; önce ekibe haber ver.
3. **Başlamadan önce güncelle, bitince gönder.** Sabah ilk iş `git pull upstream main`, iş bitince `commit` + `push` + Pull Request. Küçük ve sık commit at.
4. **Pull ya da dal değiştirmeden önce Unity'de Ctrl+S ile kaydet.** Mümkünse Unity'yi kapat.
5. **`.meta` dosyalarını her zaman dosyasıyla birlikte commit et.** `.meta` eksik kalırsa başkasının projesinde referanslar kopar.
6. **Dosya ve klasör adlarında Türkçe karakter ve boşluk kullanma.** `Kapi_Acilis.wav` doğru, `Kapı Açılış.wav` yanlış.
7. **Başkasının dosyasını değiştirmeden önce ona sor.** Klasör sahipliği aşağıdaki tabloda.
8. **Çakışma (conflict) çıkarsa, özellikle `.unity` dosyasında, elle düzeltmeye çalışma.** Takım liderine yaz.

---

## 3. Git akışı

Ekip **fork** ile çalışır. İki depo var:

| Ad | Adres | Ne |
|---|---|---|
| `upstream` | `github.com/ibo724/Hadebameyi` | Ana depo. Herkes buradan **çeker**, kimse doğrudan buraya **göndermez**. |
| `origin` | `github.com/kullanici-adin/Hadebameyi` | Senin fork'un. Sen buraya **gönderirsin**. |

- Ana deponun `main`'i her zaman **açılan ve oynanan** sürümdür. Oraya yalnız Pull Request ile girilir.
- Fork'unda da her iş için ayrı bir dal aç: `isim/konu`. Örnek: `ayse/silah-sesleri`, `mehmet/level01-greybox`. Aynı anda iki iş açık olabilir ve kendi `main`'in temiz kalır.
- İş bitince dalını **kendi fork'una** `push` et ve ana depoya **Pull Request** aç. Takım lideri kontrol edip `main`'e birleştirir.
- Gün içinde ana depodaki yenilikleri dalına al: `git pull upstream main`.
- Commit mesajı formatı: `[Alan] ne yapıldı`. Örnekler: `[Ses] silah sesleri eklendi`, `[Level] arena greybox`, `[Kod] düşman siper alıyor`, `[UI] ana menü`.

Her yeni iş için (önce Unity'de Ctrl+S, mümkünse Unity'yi kapat):
```
git switch main
git pull upstream main         # ana depodaki son hali al
git push origin main           # fork'unun main'ini de güncelle (isteğe bağlı)
git switch -c isim/konu        # yeni iş için yeni dal
# ... Unity'de çalış, kaydet ...
git add -A
git commit -m "[Alan] ne yapıldı"
git push -u origin isim/konu   # kendi fork'una gönder
```

Pull Request açmak: GitHub'da kendi fork'unun sayfasında çıkan **Compare & pull request** düğmesine bas. Üstteki satır şöyle olmalı:

- **base repository:** `ibo724/Hadebameyi`, **base:** `main` (içine alınacak yer)
- **head repository:** `kullanici-adin/Hadebameyi`, **compare:** `isim/konu` (getirdiğin iş)

Başlığa commit mesajı gibi `[Alan] ne yapıldı` yaz, **Create pull request**'e bas. Takım lideri düzeltme isterse aynı dalda commit atıp yine `git push` yap; Pull Request kendiliğinden güncellenir. Birleştirildikten sonra yeni iş için yukarıdaki adımlara baştan başla.

GitHub'da fork sayfasındaki **Sync fork → Update branch** düğmesi de fork'unun `main`'ini ana depoya eşitler; ardından bilgisayarında `git pull` yap. İkisi aynı işi görür, `git pull upstream main` daha kısadır.

Takım lideri (Halil) fork kullanmaz: ana depoda `halil/konu` dallarında çalışır, Pull Request'leri inceler ve birleştirir.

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
1. Projeyi kurup açmak, kendi `Sandbox_<Isim>` sahnesini oluşturup commit + push yapmak ve ilk Pull Request'i açmak (Git'i öğrenmek için).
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
