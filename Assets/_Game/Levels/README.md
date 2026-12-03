# Level'lar

Sahibi: **level designer**.

- Level'ı önce greybox (gri kutular) olarak kur, oynanışı test et, sonra süsle.
- Hazır parçalar:
  - **Tools → Level Design → Prefab Kütüphanesi**: 13 kategoride hazır parça (duvar, kapı, siper, merdiven, platform...). Katalog sahnesi: `_LevelProject/PrefabKutuphanesi/Sahneler/LVL_Katalog.unity`.
  - **Tools → Level Design → Parça Kiti**: doğru ölçüde tek tık parçalar.
  - **Tools → Level Design → Sahneyi Denetle**: siper aralığı, kapı ölçüsü, NavMesh, düşman rotası kontrolleri.
- Level'ın bölümlerini prefab olarak buraya koy (`Level01_Giris`, `Level01_Arena`...). Böylece sahne dosyası küçük kalır ve başkası bir bölüm üzerinde ayrı çalışabilir.
