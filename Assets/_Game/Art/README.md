# Görseller

| Alt klasör | İçerik |
|---|---|
| `Models/` | 3D modeller (`.fbx`) |
| `Textures/` | Doku dosyaları (`.png`, `.jpg`) |
| `Materials/` | Malzemeler (`.mat`) |

- Ad formatı: `SM_Ad` (model), `T_Ad_Albedo` (doku), `M_Ad` (malzeme).
- Büyük dosyalar Git LFS ile saklanır.
- Projede URP kullanılıyor; yeni malzemeler "Universal Render Pipeline/Lit" shader'ı ile oluşturulmalı (pembe görünüyorsa shader yanlıştır).
