# CLAUDE.md

## Bağlam

- Proje adı **Hadebameyi** (GitHub: `ibo724/Hadebameyi`, Unity Product Name aynı). 6 kişilik bir **game jam** projesi. Kullanıcı (Halil, GitHub `ibo724`) takım lideri. Ekip ve kurallar: `README.md`.
- Takım lideri depoyu yerelde `C:\Projects\Hadebameyi` klasöründe tutuyor; diğer üyelerde klasör yolu farklı olabilir. Komutlarda sabit yol değil, depo köküne göre göreli yol kullan.
- Kullanıcıyla ve ekip belgelerinde **Türkçe** konuş. Kod tanımlayıcıları ve kod yorumları İngilizce, oyuncuya / editörde kullanıcıya görünen metinler Türkçe.
- Temel: F.E.A.R. tarzı yapay zekâlı bir FPS prototipi ve level design öğrenme araçları. Jam içeriği `Assets/_Game` altında yazılır.

## Teknoloji

- Unity **6000.3.11f1** (`ProjectSettings/ProjectVersion.txt`). URP 17.3, Input System 1.19, ProBuilder 6.0.9, AI Navigation 2.0.11, Test Framework 1.6.
- Asset serileştirme Force Text. `.gitattributes`: Unity YAML dosyaları `merge=unityyamlmerge`, ses / görsel / model dosyaları Git LFS.
- Ekip Windows kullanıyor. Kabuk komutları Git Bash ya da PowerShell 5.1.

## Klasörler

| Yol | İçerik | Not |
|---|---|---|
| `Assets/_Game/` | Jam oyunu: `Scenes`, `Scenes/Sandbox`, `Scripts/{Player,Enemies,Systems,Editor}`, `Prefabs`, `Levels`, `Art`, `Audio`, `UI` | Yeni iş buraya. Her alt klasörde sahibini ve kurallarını anlatan README var. |
| `Assets/_JamKit/` | Jam'den önce hazırlanan kit: `Runtime` (asmdef `JamKit`), `Editor` (`JamKit.Editor`), `Tests` (`JamKit.Tests`), `Art`, `Audio`, `Prefabs`, `Settings` (kitin URP varlıkları), `Vitrin` | Plan: `docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md`. Sahibi takım lideri. Katmanlar 12–19 `GameLayers`'ta; proje ayarları **Tools → Hadebameyi → Kurulum → Proje ayarlarını uygula** ile yeniden uygulanır. |
| `Assets/_LevelProject/FPS/` | Villa FPS prototipi (`Villa*` scriptleri: silah, muhafız, HUD, can, görev, denge profili) | `Villa_Operation.unity`, `Editor/VillaSceneBuilder.cs` tarafından üretilir. **Tools → Villa FPS → Prepare game scene** elle yapılan düzenlemelerin üzerine yazar (yedek: `Logs/VillaFPS/SceneBackups`). |
| `Assets/_LevelProject/LevelDesign/` | Level design öğrenme aracı: roller (`LDRole`), kural motoru, dersler, kit, analiz, test düşmanı (`LDTestEnemy`, runtime) | Asmdef'ler: `LevelDesign`, `LevelDesign.Editor`, `LevelDesign.Tests`, `LevelDesign.PlayTests`. Tasarım: `docs/superpowers/`. |
| `Assets/_LevelProject/PrefabKutuphanesi/` | Prefab kütüphanesi üreticisi (`Editor/SeviyeKutuphanesi.*`) ve katalog sahnesi | Prefab'lar üretilir; menü: **Tools → Level Design → Prefab Kütüphanesi**. |
| `Assets/_LevelProject/Scripts/` | `LevelDoor`, `LevelPlaytestBootstrap`, `LevelPlaytestController` | Sahnede `VillaMission` yoksa Play'de oyuncu `ScaleRef` adlı nesnenin yerinde doğar. |
| `Assets/` kökündeki `GardenTextures`, `Material`, `Prefabs`, `Scenes`, `New Terrain.asset` | Eski prototip dosyaları | Editör scriptleri bazı yolları metin olarak kullanıyor; taşımadan önce `grep` ile yol referanslarını ara. |
| `Documents/` | Ekip ve araç rehberleri, `Documents/Jam/Hata_Listesi.md` | |
| `Tools/` | `Setup-Git.ps1` (ekip kurulumu), `Denetim.sh` (depo sağlık denetimi), `Run-LD-Tests.sh`, `Build-Villa.ps1` | |
| `.claude/commands/denetle.md` | `/denetle` komutu: ekip gönderimlerinin denetimi | Denetleyici sohbet `../Hadebameyi-Denetim` worktree'sinde çalışır. Ayrıntı: `Documents/Jam/Denetleyici.md`. |

## Komutlar

Unity açıkken batch komutları çalışmaz. Önce `Temp/UnityLockfile` var mı bak; varsa kullanıcıdan Unity'yi kapatmasını iste ya da editörden yapmasını söyle.

```bash
./Tools/Denetim.sh [taban-commit]    # depo sağlık denetimi (.meta, GUID, LFS, çakışma, adlandırma...); Unity açıkken de çalışır
./Tools/Run-LD-Tests.sh              # EditMode testleri (LevelDesign.Tests)
./Tools/Run-LD-Tests.sh PlayMode     # PlayMode testleri (LevelDesign.PlayTests)
"/c/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -quit -projectPath "$(pwd -W)" -logFile Logs/import.log   # depo kökünden: içe aktar, .meta üret; derleme hatası için log'da "error CS" ara
powershell -NoProfile -File .\Tools\Build-Villa.ps1   # prototip build'i
```

### Unity açıkken doğrulama (com.unity.pipeline)

Proje açıkken batch yerine açık editörü `unity` CLI ile sür (paket `com.unity.pipeline` 1.0.1). Her komutta `--project-path "$(pwd -W)" --caller plugin --skill unity-pipeline` kullan; denetleyici worktree'si de açıksa komut yanlış editöre gidebilir. Komut adları paket sürümüne göre değişebilir: emin değilsen `unity command --query <kelime>`.

```bash
unity status --until-ready --project-path "$(pwd -W)"      # editör hazır mı
unity command editor status                                 # playMode: stopped değilse oturum kullanıcınındır, Play'i başlatma/durdurma
unity command console status                                # derleme hatası ve hata sayısı; dönen cursor'ı sakla
unity command script recompile && unity command script recompile_status   # "completed" ya da "up_to_date"
unity command test run -- --mode editor --filter <Fixture> --filter-type testName
```

Play'de deneme sırası: `editor set_auto_tick` → `editor.playmode set_run_in_background` → `editor.playmode start` → `unity status --until-ready` → `job wait -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10` (kare ilerliyor mu) → `capture game_view -- --source camera --output-path Logs/Captures/<ad>.png` → `console get -- --since <cursor> --level error` → `editor.playmode stop` → `set_run_in_background -- --enabled false` ve `set_auto_tick -- --enabled false`. Durumu `script eval` ile oku, koda log ekleme. Ekran görüntüleri `Logs/Captures/` altına (git'e girmez). `console clear` kullanma: kullanıcının Console'unu da siler.

## Kurallar

- **Ekip sahipliği:** Başkasına ait sahneyi ya da klasörü (README'deki tablo, `Assets/_Game/Scenes/README.md`) değiştirmeden önce kullanıcıya sor. Yeni deneme sahneleri `Assets/_Game/Scenes/Sandbox/` altına.
- **Unity dosyaları:** Oluşturulan her asset'in `.meta` dosyası olmalı ve ikisi birlikte commit'lenir. `.meta`'yı elle yazma; Unity'yi batch modda açıp üret. `.unity` / `.prefab` YAML'ını elle düzenlemek yerine editör scripti ya da Unity API kullan.
- **Adlandırma:** Yeni dosya ve klasör adlarında Türkçe karakter ve boşluk yok. Ön ekler: `SFX_`, `MUS_`, `SM_`, `T_`, `M_`, `UI_`; prefab'lar `Tur_Ad`.
- **Kod stili:** Mevcut kodla aynı: global namespace, `sealed` sınıflar, editör pencereleri IMGUI, 4 boşluk girinti (`.editorconfig`). Yorum yoğunluğu çevredeki kodla aynı olsun.
- **Git:** Ekip fork ile çalışır: herkes kendi fork'unda (`origin`) `isim/konu` dalı açar, ana depo `upstream`'dir ve `main`'e Pull Request ile girilir. Takım lideri ana depoda `halil/konu` dallarında çalışır. `main`'e doğrudan commit atılmaz. Commit mesajı `[Alan] ne yapıldı` (Alan: Kod, Level, Ses, UI, Art, Araç, Belge). Kullanıcı istemeden push, merge ya da GitHub'da işlem yapma.
- **Test:** `LevelDesign` aracına dokunursan iki test takımını da çalıştır ve sonucu raporla. Jam kodu için test zorunlu değil; davranışı Play'de denemek gerekir ve bu kullanıcıya düşer.
