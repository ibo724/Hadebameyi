# T1 Claude–Unity köprüsü — uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Claude'un açık Unity Editor'ü komut satırından kontrol edebilmesi: derleme, test, Play ve ekran görüntüsü.

**Architecture:** Unity'nin `com.unity.pipeline` paketi Unity CLI (`unity`, 1.1.0) ile projeye kurulur. Editör açılınca paket yerel bir sunucu başlatır (port 7800–7849). Claude bu sunucuya `unity command …` ile bağlanır. Projeye kod yazılmaz; yalnız paket bildirimi ve CLAUDE.md değişir.

**Tech Stack:** Unity 6000.3.11f1, Unity CLI 1.1.0, com.unity.pipeline 1.0.1.

**Spec:** `docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md` (T1, K9, K13)

## Global Constraints

- Dal: `halil/kit-t1-pipeline`. Commit mesajı: `[Araç] …`. Push yok.
- Paket sürümü sabit: `1.0.1`.
- `Packages/manifest.json` ve `packages-lock.json` dışında proje dosyası değişmez. Unity'nin paket kurulumunda kendiliğinden yeniden yazdığı ayar dosyaları commit'e girmez.
- Unity açıkken batch komutu çalıştırılmaz (`Temp/UnityLockfile`).

## Review Focus

- Takım arkadaşının makinesinde Unity CLI yok: paket yalnız sunucu açar, hata vermemeli. Kontrol: batch içe aktarmada paketle ilgili `error` satırı yok.
- Paket derleme hatası verirse bütün ekip etkilenir. Kontrol: batch içe aktarma logunda `error CS` yok.
- İki Unity açıkken (ör. denetleyici worktree'si) komut yanlış editöre gidebilir. CLAUDE.md her komutta `--project-path` kullanılmasını söyler.

---

### Task 1: Paketi kur ve batch'te derle

**Files:**
- Modify: `Packages/manifest.json`, `Packages/packages-lock.json`

- [ ] **Step 1:** `unity pipeline install --project-path "$(pwd -W)" --version 1.0.1 --no-skill`. Beklenen: manifest'te `com.unity.pipeline` satırı.
- [ ] **Step 2:** Unity kapalıyken batch içe aktarma (CLAUDE.md'deki komut, log `Logs/import.log`). Beklenen: çıkış kodu 0, `error CS` yok, `com.unity.pipeline` çözülmüş.
- [ ] **Step 3:** `git status` ile değişen dosyaları gör; yalnız `Packages/` dosyaları ve gerekiyorsa paketin `ProjectSettings` ayar dosyası kalsın.
- [ ] **Step 4:** Commit: `[Araç] Claude–Unity köprüsü: com.unity.pipeline 1.0.1`.

### Task 2: Açık editörde döngüyü kanıtla

- [ ] **Step 1:** Halil Unity'yi açar. `unity status --until-ready --project-path …` ile editörün hazır olduğu görülür.
- [ ] **Step 2:** `unity command console status`, `unity command script recompile` ve `recompile_status` çalışır. Beklenen: `completed` ya da `up_to_date`, hata yok.
- [ ] **Step 3:** `editor set_auto_tick` açılır, `editor.playmode start`, `Time.frameCount` değişimi beklenir, Game görünümü yakalanır, Play kapatılır, auto-tick eski değerine döner. Beklenen: boş olmayan bir ekran görüntüsü. `Assets/Captures/` `.gitignore`'a eklenir.

### Task 3: CLAUDE.md'ye doğrulama bölümü

**Files:**
- Modify: `CLAUDE.md` (Komutlar bölümü)
- Modify: `.gitignore`

- [ ] **Step 1:** "Unity açıkken doğrulama" alt bölümü: hazır olma kontrolü, derleme, test, Play ve yakalama komutları, her komutta `--project-path`, `--caller plugin --skill unity-pipeline` etiketi, Play'i kullanıcı başlattıysa durdurulmaz kuralı.
- [ ] **Step 2:** Commit: `[Belge] CLAUDE.md: Unity açıkken doğrulama`.
