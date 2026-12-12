# Sahneler

**Altın kural: bir sahneyi aynı anda yalnızca bir kişi düzenler.** Unity sahneleri iki kişi aynı anda değiştirince birleştirmek çok zordur.

- Gerçek sahneler (menü, level'lar) bu klasörde durur. Her sahnenin bir sahibi var; başkasının sahnesini açıp **kaydetme**.
- Bir şeyi denemek için `Sandbox/` içindeki kendi sahneni kullan.
- Sahneye bir şey eklemek istiyorsan onu prefab yap ve sahibine haber ver; o kendi sahnesine koysun.

## Sahiplik tablosu

Sahne oluşturuldukça bu tabloyu güncelle.

| Sahne | Sahibi | Not |
|---|---|---|
| (örnek) `MainMenu.unity` | Takım lideri | |
| (örnek) `Level01.unity` | Level designer | |
| `BatuhanSahne1.unity` | Batuhan (level designer) | Roguelike levelinin kaynağı |
| `Sandbox/Roguelike_Deneme.unity` | Takım lideri | Üretilir: **Tools → Hadebameyi → Roguelike → Deneme sahnesini Batu'nun levelinden kur**. Batu'nun levelinin önüne Kroki_Us üssü eklenir (giriş, ilk oda); Batu'nun depo binasına ızgara tavan, ışık, raf ve siperler eklenir. Roguelike kuralları (kartlar, elitler, her 3 bölümde patron, bölüm olayları, rütbe): `Documents/Jam/Gelistirme_Raporu_20261212.md`. Elle düzenleme; BatuhanSahne1 ya da Kroki aracı değişince yeniden kur. |
| `Sandbox/Kroki_Us.unity` | Takım lideri | Halil'in krokisinden kurulan level (dere kıyısı bloklar, kuzeyde ambar, ortada heliport, doğuda ocak). Üretilir: **Tools → Hadebameyi → Level → Kroki üssünü kur**. Elle düzenleme; aracı değiştirip yeniden kur. |
