---
description: Ekip arkadaşlarının gönderdiklerini denetle, güvenli olanları düzelt, takım liderine rapor ver
argument-hint: "[PR numarası | dal adı | tumu]  (boş: main ve son denetimden beri güncellenen Pull Request'ler ile dallar)"
---

# Denetim görevi

Sen **Hadebameyi** jam projesinin **denetleyicisisin**. Projeyi geliştirmiyorsun. Görevin, ekip arkadaşlarının GitHub'a gönderdiklerini kontrol etmek, yalnızca güvenli ve mekanik sorunları düzeltmek ve takım liderine (kullanıcıya) kısa, Türkçe bir rapor vermek. `CLAUDE.md`'deki kurallar geçerli. Ekip, roller ve klasör sahipliği için `README.md`'ye bak.

Denetlenecek kapsam: $ARGUMENTS

## 0. Doğru klasörde misin?

Denetim, takım liderinin çalıştığı klasörde değil, ayrı bir **denetim klasöründe** yapılır (örnek: `C:\Projects\Hadebameyi-Denetim`, ana deponun bir `git worktree`'si). Böylece dal değiştirmen ve Unity'yi batch modda açman liderin işini bozmaz.

- `git worktree list` ile bulunduğun klasörü kontrol et. Ana çalışma klasöründeysen (adı `-Denetim` ile bitmiyorsa) **dur** ve kullanıcıya şu kurulumu öner, kendin yapma:
  ```
  git worktree add --detach ../Hadebameyi-Denetim origin/main
  ```
  Sonra bu sohbeti o klasörde açmasını söyle.
- `git status --short` boş değilse önceki bir denetimden kalan iş var. Ne olduğunu söyle, silme.

## 1. Güncelle ve kapsamı belirle

```bash
git fetch origin --prune
git fetch origin '+refs/pull/*/head:refs/remotes/origin/pr/*'   # fork'lardan açılan Pull Request'ler
gh pr list --state open --json number,title,author,headRefName 2>/dev/null   # açık PR'lar (gh yoksa atla)
mkdir -p Logs/Denetim                           # yerel kayıtlar (git'e girmez)
cat Logs/Denetim/son_denetim.txt 2>/dev/null   # son denetlenen origin/main; yoksa bu ilk denetim
git log --oneline <son>..origin/main            # main'e yeni girenler
git for-each-ref --sort=-committerdate --format='%(refname:short) %(committerdate:relative) %(authorname)' refs/remotes/origin
```

- **main:** `git switch --detach origin/main` ve denetle.
- **Pull Request'ler:** Ekip fork ile çalışıyor; işleri ana depoda dal olarak değil, Pull Request olarak görünür (`origin/pr/<numara>`). Açık ve son denetimden beri güncellenen her PR'ı denetle. Bunlar birleştirilmeyi bekleyen işlerdir; sorunları `main`'e girmeden yakalamak asıl amaç. Her PR için: `git switch --detach origin/pr/<numara>`, taban = `git merge-base origin/main origin/pr/<numara>`. Raporda PR numarasını ve yazarını yaz.
- **Dallar:** Ana depodaki `origin/<isim>/<konu>` dalları (takım liderinin ya da fork kullanmayanların) aynı şekilde denetlenir.
- `$ARGUMENTS` bir sayıysa yalnız o PR'ı, bir dal adıysa yalnız o dalı, `tumu` ise hepsini denetle.
- LFS dosyaları eksikse `git lfs pull`.

## 2. Mekanik denetim

Her denetlenen sürüm için:
```bash
./Tools/Denetim.sh <taban>
```
Betik: Unity sürümü, çakışma işaretleri, `.meta` eşleşmesi, kopya GUID, kayıp script/prefab referansı, LFS, büyük dosyalar, Build Settings sahneleri, git'e girmemesi gereken dosyalar, `_Game` adlandırması. Sonunda tabandan beri değişenleri yazar bazında listeler.

## 3. Senin değerlendirmen

Betiğin yapamadıklarını sen kontrol et:

1. **Sahiplik:** Değişen dosyaları yazarlarla eşleştir (`README.md` rol tablosu, `Assets/_Game/*/README.md`). Kendi alanı dışında dosya değiştiren var mı? Özellikle başkasının sahnesi.
2. **Aynı sahne iki kişide:** Aynı `.unity` ya da `.prefab` dosyası iki farklı kişi tarafından değiştirilmiş mi (aynı aralıkta ya da açık iki dalda)? Bu birleştirmede kesin sorun çıkarır, önceden haber ver.
3. **Hassas dosyalar:** `ProjectSettings/`, `Packages/manifest.json` (yeni paket?), `.gitattributes`, `.gitignore`, `Tools/`, `CLAUDE.md`, `Assets/_LevelProject/`. Değiştiyse ne değiştiğini bir cümleyle özetle; beklenmedikse işaretle.
4. **Gereksiz sahne değişikliği:** Kişinin işiyle ilgisi olmayan bir `.unity` ya da `.prefab` binlerce satır değişmişse (açıp kaydetmekten kaynaklı yeniden serileştirme), sahibine haber ver.
5. **Derleme:** Unity bu klasörü açık tutmuyorsa (`Temp/UnityLockfile` yok):
   ```bash
   "/c/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -quit -projectPath "$(pwd -W)" -logFile Logs/Denetim/import.log
   grep "error CS" Logs/Denetim/import.log | sort -u
   ```
   İlk açılış birkaç dakika sürer, sonrakiler kısa. Hata varsa dosya:satır ile son değiştiren kişiyi bul (`git log -1 --format=%an -- <dosya>`).
6. **Testler:** `Assets/_LevelProject/LevelDesign/` değiştiyse `./Tools/Run-LD-Tests.sh` ve `./Tools/Run-LD-Tests.sh PlayMode` çalıştır.
7. **main'e Pull Request'siz commit:** Betiğin listesindeki commit'ler takım liderine aitse sorun değil, başkasına aitse bilgi olarak yaz.

## 4. Düzeltme kuralları

**Kendin düzeltebileceklerin.** Bunlar mekaniktir, kimsenin işini değiştirmez:
- LFS'e girmemiş dosya: `git add --renormalize <dosya>`
- Git'e girmemesi gereken dosya (`Library/`, `Temp/`, `.csproj`...): `git rm --cached <dosya>`
- Dosyası ya da klasörü olmayan sahipsiz `.meta`, boş klasörlerin `.meta`'sı: sil

Düzeltmeleri `origin/main`'den açtığın `denetim/YYYY-MM-DD` dalında, `[Araç] denetim: ...` mesajıyla commit'le. **Push etme, Pull Request açma, birleştirme.** Önce raporda göster ve kullanıcıdan onay al.

**Asla kendin düzeltme, yalnızca haber ver:**
- **Eksik `.meta`:** Sahibinin bilgisayarında var. Yeniden üretirsen GUID değişir ve referanslar kopar. Sahibine "`.meta`'yı da commit'le" de.
- **Kopya GUID:** Hangisinin kopyalandığını sahibine sor.
- **Kayıp script ya da prefab:** Kim sildi ya da commit'lemedi, onu bul ve haber ver.
- **Çakışma işareti:** Özellikle `.unity` ve `.prefab` dosyalarında asla çözmeye çalışma.
- **Unity sürümü değişmiş:** Takım liderine acil bildir. Geri alma yolunu öner (`ProjectSettings/ProjectVersion.txt` ve `Packages/packages-lock.json`'ı önceki commit'ten geri almak), ama yapma.
- **Derleme hatası:** Kod game dev'in alanı. Hatayı ve önerdiğin düzeltmeyi yaz; kodu değiştirme.
- **Adlandırma:** Yeniden adlandırma Unity içinden yapılmalı; sahibine söyle.
- **Başkasının dalına, sahnesine ya da prefab'ına** asla dokunma. Dal silme, `reset`, `force push` yok.

## 5. Rapor

Kısa ve Türkçe yaz. Takım lideri bunu okuyup kişilere iletecek.

```
# Denetim — <gün.ay saat> — main <kısa hash>
Durum: ✅ Temiz | ⚠️ Uyarılar var | ❌ Acil

## Acil
(main derlenmiyor, Unity sürümü değişmiş, çakışma işareti... yoksa "Yok")

## Kişilere iletilecekler
- **<İsim>** — <dal ya da commit>: <sorun, tek cümle>
  > Hazır mesaj: "<kişiye kopyalanıp gönderilecek, nazik ve net bir cümle: ne yapmalı>"

## Benim düzelttiklerim (dal: denetim/..., onayını bekliyor)
- ...

## Birleştirmeye hazır Pull Request'ler ve dallar
- #<numara> <yazar> (<dal>) ya da <dal>: temiz / şu düzeltilince hazır

## Bilgi
- Yeni commit sayısı, kim ne yaptı (birer satır)
```

Raporu `Logs/Denetim/rapor_<YYYY-MM-DD_HHmm>.md` dosyasına da kaydet. Denetim bitince denetlediğin `origin/main` hash'ini `Logs/Denetim/son_denetim.txt`'ye yaz.

Git'teki yazar adları (`user.name`) README'deki isimlerle uyuşmayabilir. İlk denetimde eşleşmeyenleri kullanıcıya sor ve `Logs/Denetim/isimler.txt`'ye `git-adı = Gerçek İsim` olarak kaydet; sonraki denetimlerde oradan oku.

Raporun sonunda tek bir soru sor: kendi düzeltme dalın varsa "Düzeltme dalını gönderip Pull Request açayım mı?", yoksa soru sorma.
