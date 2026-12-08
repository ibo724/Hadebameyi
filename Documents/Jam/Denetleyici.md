# Denetleyici sohbet (takım lideri için)

İki ayrı Claude Code sohbeti kullanılıyor:

1. **Proje sohbeti:** Projeyi yürütür, kendi işini yapar. Ana klasörde açılır: `C:\Projects\Hadebameyi`.
2. **Denetleyici sohbet:** Ekip arkadaşları bir şey gönderdiğinde kontrol eder. Güvenli sorunları ayrı bir dalda düzeltir, gerisini sana rapor eder. **Ayrı bir klasörde** açılır: `C:\Projects\Hadebameyi-Denetim`.

Denetleyicinin ayrı klasörde çalışmasının sebebi: dal değiştirmesi ve Unity'yi arka planda açıp derlemeyi denemesi, senin açık Unity'ni ve proje sohbetini bozmasın.

## Kurulum (bir kez)

`C:\Projects\Hadebameyi` içinde:
```
git fetch origin
git worktree add --detach ../Hadebameyi-Denetim origin/main
```
Bu, aynı depoya bağlı ikinci bir klasör oluşturur; ayrıca klonlamak gerekmez. Sonra Claude Code'da yeni bir sohbeti **`C:\Projects\Hadebameyi-Denetim`** klasöründe aç ve ilk mesaj olarak aşağıdakini yapıştır.

İlk denetimde Unity projeyi arka planda bir kez içe aktarır. Bu birkaç dakika sürer, sonraki denetimler kısadır.

## Görev mesajı (denetleyici sohbetin ilk mesajı)

```
Bu sohbette Hadebameyi projesinin denetleyicisisin. Projeyi sen geliştirmiyorsun;
ekip arkadaşlarımın GitHub'a gönderdiklerini kontrol edip bana rapor veriyorsun.
CLAUDE.md'deki kurallara ve .claude/commands/denetle.md'deki görev tanımına uy.
Ben /denetle yazdığımda tam denetim yap: main'i ve son denetimden beri güncellenen
bütün dalları kontrol et, yalnızca güvenli mekanik sorunları ayrı bir denetim dalında
düzelt, kimsenin sahnesine/koduna dokunma ve bana sormadan push, merge ya da
Pull Request açma. Raporu kısa ve Türkçe yaz; kişilere iletebileceğim hazır
mesajlar ekle. Şimdi kurulumun doğru olduğunu kontrol et ve ilk denetimi yap.
```

## Kullanım

| Yaz | Ne olur |
|---|---|
| `/denetle` | main ve son denetimden beri güncellenen bütün Pull Request'ler ve dallar |
| `/denetle 12` | Yalnızca 12 numaralı Pull Request (birleştirmeden önce) |
| `/denetle halil/konu` | Yalnızca ana depodaki o dal |
| `/denetle tumu` | Hepsi |

Ekip fork ile çalıştığı için arkadaşların işi ana depoda dal olarak değil, Pull Request olarak görünür; denetleyici onları `origin/pr/<numara>` olarak indirir.

Rapor bölümleri: **Acil**, **Kişilere iletilecekler** (kopyalayıp gönderebileceğin hazır mesajlarla), **Benim düzelttiklerim**, **Birleştirmeye hazır dallar**, **Bilgi**. Raporlar `C:\Projects\Hadebameyi-Denetim\Logs\Denetim\` altında da saklanır.

## Denetleyici neyi kendisi düzeltir, neyi düzeltmez

| Kendisi düzeltir (ayrı dalda, senin onayınla gönderilir) | Yalnızca haber verir |
|---|---|
| LFS'e girmemiş ses / görsel dosyaları | Eksik `.meta` (sahibi commit'lemeli) |
| Yanlışlıkla commit'lenmiş `Library`, `Temp`, `.csproj` gibi dosyalar | Kopya GUID, kayıp script / prefab |
| Sahipsiz `.meta`, boş klasör kalıntıları | Çakışma işaretleri, derleme hataları |
| | Başka sürümle açılmış proje, adlandırma hataları, başkasının sahnesini değiştirme |

Elle hızlı kontrol için (Unity açık olsa da çalışır): `./Tools/Denetim.sh`.
