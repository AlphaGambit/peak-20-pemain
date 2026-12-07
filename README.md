# PEAK 20 Pemain

Installer untuk PEAK versi Steam di Windows. Kapasitas lobi online menjadi **20 pemain termasuk host**. Installer memerlukan internet untuk mengunduh PEAK Unlimited dan BepInEx dari Thunderstore.

## Cara memasang dan bermain

1. Unduh [PEAK-20-Pemain.zip](https://github.com/AlphaGambit/peak-20-pemain/releases/latest/download/PEAK-20-Pemain.zip), lalu klik kanan dan pilih **Extract All** atau **Ekstrak Semua**. Gunakan folder mana saja, misalnya Downloads atau Desktop.
2. Tutup PEAK jika sedang terbuka, lalu klik ganda **Pasang PEAK 20 Pemain.exe** dari hasil ekstrak. Jika installer meminta lokasi game, pilih `PEAK.exe`. Untuk menemukan lokasinya, buka Steam, klik kanan **PEAK**, lalu pilih **Manage → Browse local files**.
3. Setelah muncul konfirmasi pemasangan, buka PEAK dari Steam. Buat lobi online baru dan undang teman lewat Steam. Tekan **F2** di menu utama jika ingin memeriksa pengaturan **Max Players**.

Cukup host yang perlu memasang mod. Pada lobi lebih dari 8 orang, teman juga bisa memasangnya untuk mendapatkan perbaikan tampilan nama pemain dan pengaturan volume. [Dokumentasi PEAK Unlimited](https://thunderstore.io/c/peak/p/glarmer/PEAK_Unlimited/)

## Cara menghapus mod

Tutup PEAK. Dari folder game, hapus `BepInEx/plugins/PEAKUnlimited/PEAKUnlimited.dll`. BepInEx bisa tetap dipakai untuk mod lain. Jika PEAK Unlimited sudah terpasang sebelum menjalankan installer ini, file DLL akan berada di lokasi pemasangan sebelumnya di dalam `BepInEx/plugins`.

## Kredit

Installer memakai [PEAK Unlimited 4.0.2 oleh glarmer](https://thunderstore.io/c/peak/p/glarmer/PEAK_Unlimited/v/4.0.2/) dan [BepInExPack PEAK](https://thunderstore.io/c/peak/p/BepInEx/BepInExPack_PEAK/). Sumber installer ada di `Installer.cs`.
