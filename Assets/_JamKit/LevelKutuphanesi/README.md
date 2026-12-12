# Level Kütüphanesi

Level kurmak için gereken her parça bu klasörde: zemin karosundan düşmana, kapıdan kontrol noktasına.
Project penceresinde bir klasöre girip parçayı sahneye sürükle. **Hızlı Yerleştirme Paleti**'nde de
"Level Kütüphanesi" sekmesi aynı parçaları gösterir (Tools → Hadebameyi → Level → Hızlı Yerleştirme Paleti).

| Klasör | İçinde |
|---|---|
| `00_Level_Kurulumu` | `LVL_Level_Baslangici` (oyuncu girişi, akış, HUD, menü: sahneyi oynanır yapar), oyuncu girişi, kontrol noktası, ölüm / hasar / tetik / müzik / ışık / ses bölgeleri, çatışma (dalga dalga düşman), devriye rotası |
| `01_Zemin` | 4x4 ve 8x8 karo. Geniş alanı 8x8 ile döşe, 4x4'ü kenarlara bırak. |
| `02_Duvar_Sutun` | Duvarlar (düz, kapılı, pencereli, yarım), köşe kolonu, sütunlar |
| `03_Tavan_Cati` | Kiriş, eğimli çatı, tavan ızgarası, havalandırma kanalı |
| `04_Merdiven_Rampa` | Merdivenler (1, 2, 4 m), rampalar, tırmanma merdiveni |
| `05_Platform_Korkuluk` | Korkuluk, köprü, zıplama blokları |
| `06_Siper` | Alçak / yüksek siperler, kum torbası, beton bariyer, kasalar, variller |
| `07_Endustriyel` | Konteyner, forklift, kamyonet, boru, tank, raf, jeneratör |
| `08_Ofis` | Masa, sandalye, bilgisayar, dolap, sunucu |
| `09_Dis_Mekan` | Ağaç, kaya, bank, tel çit, kulübe, kuleler |
| `10_Tema_Korku_BilimKurgu` | Korku ve bilim kurgu dekorları |
| `11_Hazir_Oda` | Hazır odalar ve koridor (8x8, 8x12, 4x8) |
| `12_Etkilesimli` | Çalışan kapılar, şalter, terminal, anahtar kartı, cephane ve ilk yardım, patlayan varil |
| `13_Hareketli_Tuzak` | Asansör, çöken köprü, lazer, pres, kepenk, diken tuzağı |
| `14_Isik` | Sokak lambası, floresan |
| `15_Tabela_Isaret` | Yön okları, sektör, tehlike, mesafe tabelaları, bilgi panoları |
| `16_Detay` | Trafik konisi, yangın tüpü, el arabası, saksı... |
| `17_Poligon` | Atış tezgâhı, hedef manken, düğme kolonu |
| `18_Boss_Avlu` | Boss alanı parçaları |
| `19_Dusmanlar` | Kitin 12 düşmanı |
| `20_Silahlar` | Yerden alınan silahlar: her silah, üstünde kendi modeliyle (`LVL_Silah_Bren` = CZ Bren 2) |

## Bilmen gerekenler

- **Model dosyasını (`.fbx`) sahneye koyma.** Modelde çarpışma (collider) yok: oyuncu zeminden düşer,
  duvardan geçer. Hep bu klasördeki prefab'ı kullan.
- Parçalar kaynak prefab'ların **varyantı**. Kaynak güncellenince bunlar da güncellenir.
  Buradaki bir parçayı değiştirirsen yalnız bu kopya değişir.
- Yeni AssetPack parçası gelince **Tools → Hadebameyi → Level → Level Kütüphanesini kur**. Eksikler eklenir,
  var olanlara dokunulmaz.
