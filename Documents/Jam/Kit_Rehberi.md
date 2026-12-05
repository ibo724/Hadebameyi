# Jam Kiti rehberi

Jam'den önce hazırlanan kit `Assets/_JamKit` klasöründe durur. Sahibi takım lideri. Jam sırasında kitte yalnız hata düzeltilir; oyuna özel kod `Assets/_Game` altına yazılır ve kiti otomatik görür.

Planın tamamı: `docs/superpowers/specs/2026-12-05-jam-hazirlik-design.md`.

## Hızlı başlangıç

1. **Tools → Hadebameyi → Vitrin → Vitrin sahnesini aç.** Her modülün bir odası var. Play'e bas, koridor boyunca yürü.
2. Kendi sahnende bir boş nesneye **Oyun Döngüsü** (`Hadebameyi/Akış/Oyun Döngüsü`), bir başkasına **Oyuncu Doğma Noktası** (`Hadebameyi/Oyuncu/Oyuncu Doğma Noktası`) ekle. Play'e basınca oyuncu doğar.
3. Sahnede LD kitinin `ScaleRef` kapsülü varsa kit onu doğma noktası olarak kullanır; ikinci bir oyuncu doğmaz.

## Kontroller

| Eylem | Klavye / fare | Gamepad |
|---|---|---|
| Yürü / bak | WASD, oklar / fare | sol çubuk / sağ çubuk |
| Koş | Sol Shift | sol çubuğa bas |
| Zıpla | Space | A |
| Çömel | C ya da Sol Ctrl | B |
| Kullan (etkileşim) | E | Y |
| Ateş / nişan | Sol / sağ fare | sağ / sol tetik |
| Şarjör | R | X |
| Yakın dövüş | V | sağ çubuğa bas |
| Özel kullanım / fener | Q / F | yön sağ / yön yukarı |
| Silah seç | 1–4, tekerlek | omuz tuşları |
| Duraklat | Esc | Start |

Tuşlar `Assets/_JamKit/Settings/JamKit_Input.inputactions` dosyasında. Kod girdiyi yalnız `GameInput` sınıfından okur; eski `Input.GetKey` projede çalışmaz.

## Modüller

### Kurulum (T2)
- **Tools → Hadebameyi → Kurulum → Proje ayarlarını uygula:** katmanları, URP varlıklarını, kalite ayarlarını, oyuncu ayarlarını ve girdiyi yeniden uygular. İstediğin kadar çalıştırabilirsin.
- Katmanlar (12–19): Player, Enemy, Interactable, Pickup, Projectile, Viewmodel, Ragdoll, Trigger. Kodda `GameLayers.Player` gibi kullanılır. Villa'nın 8–11 katmanları olduğu gibi duruyor.
- Görüntü: `JamKit_URP` (Forward+, SSAO, MSAA 4x, Decal). WebGL için `JamKit_URP_Web` (SSAO yok).
- **Kullanma:** `Tools → Villa FPS → Prepare game scene`. Build Settings'i siler.

### Oyun döngüsü ve sinyaller (T4)
- **Oyun Döngüsü** bileşeni durumu tutar: Hazır → Oynanıyor → Duraklatıldı / Kazanıldı / Kaybedildi. Esc duraklatır.
- Olaylar: `onStarted`, `onPaused`, `onResumed`, `onWon`, `onLost`. Başka bir nesneden `GameLoop.Current.Win()` ya da `Lose()` çağrılabilir.
- **Sinyal** (`Create → Hadebameyi → Sinyal`): adı olan bir olay dosyası. Bir UnityEvent'ten `Raise` çağırırsın; **Sinyal Dinleyici** bileşeni o sinyal gelince kendi olayını çalıştırır. Kod yazmadan "şalter → kapı" bağlantısı böyle kurulur. Oyun Döngüsü'ne kazanma ya da kaybetme sinyali de verilebilir.
- Zaman ölçeğini doğrudan değiştirme; `GameTime.SetFactor(sahip, oran)` kullan (duraklatma, hit-stop ve ağır çekim böylece çakışmaz).

### Oyuncu (T5)
- Prefab: `Assets/_JamKit/Prefabs/Player/Player_FPS.prefab`. Ayarlar: `Assets/_JamKit/Settings/PlayerData_Varsayilan.asset` (Play'deyken de değiştirilebilir).
- Varsayılan ölçüler: boy 1,8 m, çömelik 1,0 m, zıplama 1,1 m (kütüphanedeki 1 m blokların üstüne çıkar), yürüme 3,5, koşma 6 m/sn, basamak 0,3 m, eğim 45°.
- Kodla kullanım: `PlayerMotor.Current`, `Teleport`, `SetSpawn` (kontrol noktası), `AddImpulse` (itme, zıplama pedi), `AddLookKick` (geri tepme), `SetSpeedMultiplier`, `ExternalControl` (ara sahne).

### Can ve hasar (T6)
- **Can** bileşeni: en yüksek can, dokunulmazlık süresi, yenilenme, hasar türüne göre çarpan, ölünce yok olma.
- **Vuruş Bölgesi** (Hitbox): kafa gibi parçalara konur; çarpan (kafa ×2) ve zayıf nokta işareti.
- Koddan: `Damage.Apply(collider, info)`, alan hasarı için `Damage.Radial(merkez, yarıçap, hasar, tür, kaynak)`.
- Oyuncunun canı bitince oyun "Kaybedildi" olur. 12 m/sn'den hızlı düşüş (yaklaşık 3,3 m) hasar verir.

### Etkileşim (T7)
- **Etkileşimli Nesne** bileşeni: istem yazısı, basılı tutma süresi, kilit, tek kullanım. Ne olacağı `onInteract` olayına bağlanır.
- Bileşen, oyuncunun bakacağı **bütün** collider'ların üstündeki nesnede olmalı. Gövdesi ve kapağı ayrı olan bir sandıkta bileşen ikisinin ortak üst nesnesine konur.
- Kilitli nesne: `Unlock()` başka bir nesnenin olayından çağrılır (Vitrin'deki şalter ve panel örneği).

## Claude ile çalışma

Unity açıkken Claude derleme, test ve Play denemesini kendisi yapar (CLAUDE.md → "Unity açıkken doğrulama"). Yeni bir mekanik isterken kitteki bileşen adlarını söylemen yeterli; Claude bu rehberi ve kit kodunu okur.
