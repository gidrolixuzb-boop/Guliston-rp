# Guliston RP — 3 km x 3 km xarita va chunk jadvali

> Bu fayl `Tools/generate_world_layout.py` skripti tomonidan yaratiladi. Qo'lda tahrirlamang; manbani o'zgartirib, skriptni qayta ishga tushiring.

Runtime konfiguratsiya: `Assets/Resources/World/guliston_world.json`.

## Asosiy parametrlar

| Parametr | Qiymat |
|---|---|
| Dunyo o'lchami | 3000 m x 3000 m |
| Chunk o'lchami | 500 m x 500 m |
| To'r | 6 x 6 = 36 chunk |
| Dunyo markazi | (0; 0) |
| Janubi-g'arbiy burchak | (-1500; -1500) |
| Shimoli-sharqiy burchak | (+1500; +1500) |
| O'qlar | X: g'arbdan sharqqa, Z: janubdan shimolga, Y: balandlik |
| Chunk oralig'i | 500 m (Chebyshev masofasi bo'yicha) |
| Standart ko'rinish radiusi | 800 m -> 2 halqa -> 5 x 5 = 25 chunk (chekka yaqinida kamroq) |

Chunk `(gx, gz)` ning boshlang'ich nuqtasi (pivot):

```text
originX = -1500 + gx * 500
originZ = -1500 + gz * 500
centerX = originX + 250
centerZ = originZ + 250
```

## Shimolga yo'naltirilgan 6 x 6 sxema

Yuqori qator — shimol (`gz = 5`), chap ustun — g'arb (`gx = 0`). Katakda chunk ID va uning birinchi diqqatga sazovor joyi yozilgan.

| | gx=0 | gx=1 | gx=2 | gx=3 | gx=4 | gx=5 |
|---|---|---|---|---|---|---|
| **gz=5** | **chunk_0_5**<br>Shimoliy sport majmuasi | **chunk_1_5**<br>Gulistonland madaniyat va istirohat bog'i | **chunk_2_5**<br>O'zbekiston–Xitoy do'stlik bog'i | **chunk_3_5**<br>24-umumta'lim maktabi | **chunk_4_5**<br>Shimoli-sharqiy mahalla | **chunk_5_5**<br>Sharqiy darvoza mahallasi |
| **gz=4** | **chunk_0_4**<br>13-maktab | **chunk_1_4**<br>Guliston davlat universiteti | **chunk_2_4**<br>G'arbiy markaz choyxonasi | **chunk_3_4**<br>Kiyim do'koni 'Guliston Style' | **chunk_4_4**<br>Avtoservis 'Guliston Motors' | **chunk_5_4**<br>Sharqiy avtoservis |
| **gz=3** | **chunk_0_3**<br>G'arbiy mahalla bog'i | **chunk_1_3**<br>Sirdaryo viloyat shifoxonasi | **chunk_2_3**<br>Sirdaryo viloyati hokimligi | **chunk_3_3**<br>Markaziy maydon | **chunk_4_3**<br>Sharqiy savdo markazi | **chunk_5_3**<br>7-maktab |
| **gz=2** | **chunk_0_2**<br>Janubi-g'arbiy choyxona | **chunk_1_2**<br>Ichki ishlar bo'limi (YPX) | **chunk_2_2**<br>Markaziy bozor | **chunk_3_2**<br>Guliston davlat drama teatri | **chunk_4_2**<br>Avtosalon 'Guliston Auto' | **chunk_5_2**<br>Avtoservis 'Usta' |
| **gz=1** | **chunk_0_1**<br>5-maktab | **chunk_1_1**<br>Zapravka №5 (Janubi-g'arb) | **chunk_2_1**<br>Choyxona 'Guliston' | **chunk_3_1**<br>Guliston avtovokzali | **chunk_4_1**<br>Zapravka №6 (Janubi-sharq) | **chunk_5_1**<br>18-maktab |
| **gz=0** | **chunk_0_0**<br>Janubiy kirish mahallasi | **chunk_1_0**<br>Janubi-g'arbiy avtoservis | **chunk_2_0**<br>Janubiy bog' | **chunk_3_0**<br>Zapravka №7 (Janubiy darvoza) | **chunk_4_0**<br>Ishlab chiqarish sexi | **chunk_5_0**<br>Janubi-sharqiy darvoza mahallasi |

## Barcha 36 chunk: koordinatalar va yuklash manbasi

| Chunk | (gx, gz) | Boshlanish (x, z) | Markaz (x, z) | Hudud | `prefabPath` (Resources ichida) | `enabled` |
|---|---|---|---|---|---|---|
| `chunk_0_5` | (0, 5) | (-1500, 1000) | (-1250, 1250) | Shimoli-g'arbiy istirohat zonasi | `World/Chunks/chunk_0_5` | true |
| `chunk_1_5` | (1, 5) | (-1000, 1000) | (-750, 1250) | Gulistonland madaniyat va istirohat bog'i | `World/Chunks/chunk_1_5` | true |
| `chunk_2_5` | (2, 5) | (-500, 1000) | (-250, 1250) | O'zbekiston–Xitoy do'stlik bog'i | `World/Chunks/chunk_2_5` | true |
| `chunk_3_5` | (3, 5) | (0, 1000) | (250, 1250) | Shimoli-sharqiy ta'lim va mahalla zonasi | `World/Chunks/chunk_3_5` | true |
| `chunk_4_5` | (4, 5) | (500, 1000) | (750, 1250) | Shimoli-sharqiy turar-joy dahasi | `World/Chunks/chunk_4_5` | true |
| `chunk_5_5` | (5, 5) | (1000, 1000) | (1250, 1250) | Sharqiy darvoza mahallasi | `World/Chunks/chunk_5_5` | true |
| `chunk_0_4` | (0, 4) | (-1500, 500) | (-1250, 750) | Shimoli-g'arbiy mahalla va maktab | `World/Chunks/chunk_0_4` | true |
| `chunk_1_4` | (1, 4) | (-1000, 500) | (-750, 750) | Universitet kampusi | `World/Chunks/chunk_1_4` | true |
| `chunk_2_4` | (2, 4) | (-500, 500) | (-250, 750) | G'arbiy markaz mahallasi | `World/Chunks/chunk_2_4` | true |
| `chunk_3_4` | (3, 4) | (0, 500) | (250, 750) | Shimoliy markaz va savdo kvartali | `World/Chunks/chunk_3_4` | true |
| `chunk_4_4` | (4, 4) | (500, 500) | (750, 750) | Shimoli-sharqiy servis zonasi | `World/Chunks/chunk_4_4` | true |
| `chunk_5_4` | (5, 4) | (1000, 500) | (1250, 750) | Sharqiy sanoat va servis zonasi | `World/Chunks/chunk_5_4` | true |
| `chunk_0_3` | (0, 3) | (-1500, 0) | (-1250, 250) | G'arbiy mahalla va bog' | `World/Chunks/chunk_0_3` | true |
| `chunk_1_3` | (1, 3) | (-1000, 0) | (-750, 250) | Tibbiyot va jamoat xizmatlari zonasi | `World/Chunks/chunk_1_3` | true |
| `chunk_2_3` | (2, 3) | (-500, 0) | (-250, 250) | Hokimlik va ma'muriy markaz | `World/Chunks/chunk_2_3` | true |
| `chunk_3_3` | (3, 3) | (0, 0) | (250, 250) | Markaziy maydon | `World/Chunks/chunk_3_3` | true |
| `chunk_4_3` | (4, 3) | (500, 0) | (750, 250) | Sharqiy savdo kvartali | `World/Chunks/chunk_4_3` | true |
| `chunk_5_3` | (5, 3) | (1000, 0) | (1250, 250) | Sharqiy mahalla va maktab | `World/Chunks/chunk_5_3` | true |
| `chunk_0_2` | (0, 2) | (-1500, -500) | (-1250, -250) | Janubi-g'arbiy mahalla | `World/Chunks/chunk_0_2` | true |
| `chunk_1_2` | (1, 2) | (-1000, -500) | (-750, -250) | Ichki ishlar va xavfsizlik zonasi | `World/Chunks/chunk_1_2` | true |
| `chunk_2_2` | (2, 2) | (-500, -500) | (-250, -250) | Markaziy bozor | `World/Chunks/chunk_2_2` | true |
| `chunk_3_2` | (3, 2) | (0, -500) | (250, -250) | Madaniyat kvartali | `World/Chunks/chunk_3_2` | true |
| `chunk_4_2` | (4, 2) | (500, -500) | (750, -250) | Avtosalon va servis zonasi | `World/Chunks/chunk_4_2` | true |
| `chunk_5_2` | (5, 2) | (1000, -500) | (1250, -250) | Janubi-sharqiy xizmat zonasi | `World/Chunks/chunk_5_2` | true |
| `chunk_0_1` | (0, 1) | (-1500, -1000) | (-1250, -750) | Janubi-g'arbiy ta'lim va mahalla zonasi | `World/Chunks/chunk_0_1` | true |
| `chunk_1_1` | (1, 1) | (-1000, -1000) | (-750, -750) | Janubi-g'arbiy xizmat ko'rsatish zonasi | `World/Chunks/chunk_1_1` | true |
| `chunk_2_1` | (2, 1) | (-500, -1000) | (-250, -750) | Janubiy markaz mahallasi | `World/Chunks/chunk_2_1` | true |
| `chunk_3_1` | (3, 1) | (0, -1000) | (250, -750) | Avtovokzal va transport tuguni | `World/Chunks/chunk_3_1` | true |
| `chunk_4_1` | (4, 1) | (500, -1000) | (750, -750) | Janubi-sharqiy savdo va xizmat zonasi | `World/Chunks/chunk_4_1` | true |
| `chunk_5_1` | (5, 1) | (1000, -1000) | (1250, -750) | Janubi-sharqiy mahalla va maktab | `World/Chunks/chunk_5_1` | true |
| `chunk_0_0` | (0, 0) | (-1500, -1500) | (-1250, -1250) | Janubiy kirish mahallasi | `World/Chunks/chunk_0_0` | true |
| `chunk_1_0` | (1, 0) | (-1000, -1500) | (-750, -1250) | Janubi-g'arbiy sanoat va servis zonasi | `World/Chunks/chunk_1_0` | true |
| `chunk_2_0` | (2, 0) | (-500, -1500) | (-250, -1250) | Janubiy bog' va istirohat zonasi | `World/Chunks/chunk_2_0` | true |
| `chunk_3_0` | (3, 0) | (0, -1500) | (250, -1250) | Janubiy darvoza va xizmat zonasi | `World/Chunks/chunk_3_0` | true |
| `chunk_4_0` | (4, 0) | (500, -1500) | (750, -1250) | Janubi-sharqiy ishlab chiqarish zonasi | `World/Chunks/chunk_4_0` | true |
| `chunk_5_0` | (5, 0) | (1000, -1500) | (1250, -1250) | Janubi-sharqiy darvoza mahallasi | `World/Chunks/chunk_5_0` | true |

## Chunk tarkibi: prefablar ro'yxati va joylar

`prefabs` — chunk prefabiga yig'iladigan modulli prefablar (manba: `Assets/Prefabs/<nom>.prefab`). `Joylar` — keyingi bosqichlar uchun dunyo koordinatalari (x; z).

### chunk_0_5 — Shimoli-g'arbiy istirohat zonasi

- Koordinata: `(gx=0, gz=5)`, boshlanish `(-1500; 1000)`, markaz `(-1250; 1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_0_5`
- Prefablar:
  - `Residential/mahalla_4qavat_A`
  - `Parks/sport_maydonchasi`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Shimoliy sport majmuasi — `sport` — `(-1250; 1290)`
  - Shimoli-g'arbiy mahalla — `mahalla` — `(-1100; 1120)`
  - Minimarket 24/7 — `minimarket` — `(-1400; 1090)`

### chunk_1_5 — Gulistonland madaniyat va istirohat bog'i

- Koordinata: `(gx=1, gz=5)`, boshlanish `(-1000; 1000)`, markaz `(-750; 1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_1_5`
- Prefablar:
  - `Parks/gulistonland_kirish_darvozasi`
  - `Parks/gulistonland_attraksionlar`
  - `Parks/gulistonland_food_kort`
  - `Residential/mahalla_5qavat_A`
- Joylar:
  - Gulistonland madaniyat va istirohat bog'i — `gulistonland` — `(-750; 1290)`
  - Gulistonland kirish darvozasi — `park_kirish` — `(-780; 1060)`
  - Gulistonland attraksionlar maydoni — `attraksion` — `(-630; 1350)`
  - Gulistonland food-kort — `food_kort` — `(-900; 1390)`

### chunk_2_5 — O'zbekiston–Xitoy do'stlik bog'i

- Koordinata: `(gx=2, gz=5)`, boshlanish `(-500; 1000)`, markaz `(-250; 1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_2_5`
- Prefablar:
  - `Parks/dostlik_bogi_pagoda`
  - `Parks/dostlik_bogi_ko_l`
  - `Parks/choyxona_bog`
  - `Residential/mahalla_4qavat_B`
- Joylar:
  - O'zbekiston–Xitoy do'stlik bog'i — `dostlik_bogi` — `(-250; 1280)`
  - Do'stlik bog'i pagodasi — `pagoda` — `(-130; 1350)`
  - Do'stlik bog'i ko'li — `ko_l` — `(-270; 1400)`
  - Do'stlik bog'i choyxonasi — `choyxona` — `(-390; 1380)`

### chunk_3_5 — Shimoli-sharqiy ta'lim va mahalla zonasi

- Koordinata: `(gx=3, gz=5)`, boshlanish `(0; 1000)`, markaz `(250; 1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_3_5`
- Prefablar:
  - `Residential/mahalla_5qavat_B`
  - `Residential/mahalla_4qavat_C`
  - `Education/maktab_24`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - 24-umumta'lim maktabi — `maktab` — `(250; 1310)`
  - Shimoli-sharqiy mahalla — `mahalla` — `(400; 1120)`
  - Minimarket 24/7 — `minimarket` — `(100; 1110)`

### chunk_4_5 — Shimoli-sharqiy turar-joy dahasi

- Koordinata: `(gx=4, gz=5)`, boshlanish `(500; 1000)`, markaz `(750; 1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_4_5`
- Prefablar:
  - `Residential/mahalla_4qavat_A`
  - `Residential/mahalla_5qavat_A`
  - `Commercial/minimarket_24_7_C`
  - `Service/zapravka_A`
- Joylar:
  - Shimoli-sharqiy mahalla — `mahalla` — `(760; 1190)`
  - Zapravka №1 (Shimoli-sharq) — `zapravka` — `(610; 1090)`
  - Minimarket 24/7 — `minimarket` — `(890; 1360)`

### chunk_5_5 — Sharqiy darvoza mahallasi

- Koordinata: `(gx=5, gz=5)`, boshlanish `(1000; 1000)`, markaz `(1250; 1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_5_5`
- Prefablar:
  - `Residential/mahalla_4qavat_B`
  - `Residential/mahalla_5qavat_C`
  - `Food/choyxona_A`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Sharqiy darvoza mahallasi — `mahalla` — `(1250; 1150)`
  - Sharqiy choyxona — `choyxona` — `(1110; 1370)`
  - Minimarket 24/7 — `minimarket` — `(1400; 1380)`

### chunk_0_4 — Shimoli-g'arbiy mahalla va maktab

- Koordinata: `(gx=0, gz=4)`, boshlanish `(-1500; 500)`, markaz `(-1250; 750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_0_4`
- Prefablar:
  - `Residential/mahalla_5qavat_A`
  - `Residential/mahalla_4qavat_B`
  - `Education/maktab_13`
  - `Service/zapravka_B`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - 13-maktab — `maktab` — `(-1180; 830)`
  - Zapravka №2 (Shimoli-g'arb) — `zapravka` — `(-1100; 600)`
  - Minimarket 24/7 — `minimarket` — `(-1400; 630)`

### chunk_1_4 — Universitet kampusi

- Koordinata: `(gx=1, gz=4)`, boshlanish `(-1000; 500)`, markaz `(-750; 750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_1_4`
- Prefablar:
  - `Education/universitet_asosiy_bino`
  - `Residential/mahalla_4qavat_C`
  - `Food/choyxona_A`
  - `Commercial/minimarket_24_7_C`
- Joylar:
  - Guliston davlat universiteti — `universitet` — `(-780; 790)`
  - Talabalar choyxonasi — `choyxona` — `(-600; 870)`
  - Minimarket 24/7 — `minimarket` — `(-600; 600)`

### chunk_2_4 — G'arbiy markaz mahallasi

- Koordinata: `(gx=2, gz=4)`, boshlanish `(-500; 500)`, markaz `(-250; 750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_2_4`
- Prefablar:
  - `Residential/mahalla_5qavat_B`
  - `Residential/mahalla_4qavat_A`
  - `Commercial/minimarket_24_7_C`
  - `Food/choyxona_B`
- Joylar:
  - G'arbiy markaz choyxonasi — `choyxona` — `(-220; 850)`
  - G'arbiy markaz mahallasi — `mahalla` — `(-390; 610)`
  - Minimarket 24/7 — `minimarket` — `(-90; 630)`

### chunk_3_4 — Shimoliy markaz va savdo kvartali

- Koordinata: `(gx=3, gz=4)`, boshlanish `(0; 500)`, markaz `(250; 750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_3_4`
- Prefablar:
  - `Commercial/kiyim_dokoni`
  - `Commercial/biznes_markaz_A`
  - `Residential/mahalla_4qavat_C`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Kiyim do'koni 'Guliston Style' — `kiyim_dokoni` — `(230; 770)`
  - Shimoliy biznes markazi — `biznes_markaz` — `(400; 870)`
  - Minimarket 24/7 — `minimarket` — `(100; 590)`

### chunk_4_4 — Shimoli-sharqiy servis zonasi

- Koordinata: `(gx=4, gz=4)`, boshlanish `(500; 500)`, markaz `(750; 750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_4_4`
- Prefablar:
  - `Service/avtoservis_ustaxona`
  - `Service/zapravka_C`
  - `Residential/mahalla_5qavat_A`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - Avtoservis 'Guliston Motors' — `avtoservis` — `(730; 730)`
  - Zapravka №3 (Sharqiy) — `zapravka` — `(900; 610)`
  - Minimarket 24/7 — `minimarket` — `(600; 900)`

### chunk_5_4 — Sharqiy sanoat va servis zonasi

- Koordinata: `(gx=5, gz=4)`, boshlanish `(1000; 500)`, markaz `(1250; 750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_5_4`
- Prefablar:
  - `Industrial/ombor_A`
  - `Service/avtoservis_ustaxona`
  - `Residential/mahalla_4qavat_B`
  - `Food/choyxona_B`
- Joylar:
  - Sharqiy avtoservis — `avtoservis` — `(1250; 780)`
  - Sharqiy ombor bazasi — `ombor` — `(1390; 890)`
  - Choyxona 'Sharq' — `choyxona` — `(1110; 610)`

### chunk_0_3 — G'arbiy mahalla va bog'

- Koordinata: `(gx=0, gz=3)`, boshlanish `(-1500; 0)`, markaz `(-1250; 250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_0_3`
- Prefablar:
  - `Residential/mahalla_4qavat_A`
  - `Residential/mahalla_5qavat_B`
  - `Parks/mahalla_bog_i`
  - `Commercial/minimarket_24_7_C`
- Joylar:
  - G'arbiy mahalla bog'i — `mahalla_bog_i` — `(-1230; 280)`
  - G'arbiy mahalla — `mahalla` — `(-1390; 110)`
  - Minimarket 24/7 — `minimarket` — `(-1100; 100)`

### chunk_1_3 — Tibbiyot va jamoat xizmatlari zonasi

- Koordinata: `(gx=1, gz=3)`, boshlanish `(-1000; 0)`, markaz `(-750; 250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_1_3`
- Prefablar:
  - `Healthcare/shifoxona_asosiy_bino`
  - `Healthcare/shifoxona_shoshilinch`
  - `Residential/mahalla_5qavat_A`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Sirdaryo viloyat shifoxonasi — `shifoxona` — `(-740; 290)`
  - Shoshilinch tibbiy yordam bo'limi — `shifoxona` — `(-860; 130)`
  - Minimarket 24/7 — `minimarket` — `(-600; 110)`

### chunk_2_3 — Hokimlik va ma'muriy markaz

- Koordinata: `(gx=2, gz=3)`, boshlanish `(-500; 0)`, markaz `(-250; 250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_2_3`
- Prefablar:
  - `Civic/hokimlik_binosi`
  - `Civic/hokimlik_maydoni`
  - `Residential/mahalla_5qavat_C`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - Sirdaryo viloyati hokimligi — `hokimlik` — `(-250; 280)`
  - Hokimlik maydoni — `maydon` — `(-140; 160)`
  - Minimarket 24/7 — `minimarket` — `(-400; 120)`

### chunk_3_3 — Markaziy maydon

- Koordinata: `(gx=3, gz=3)`, boshlanish `(0; 0)`, markaz `(250; 250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_3_3`
- Prefablar:
  - `Civic/markaziy_maydon`
  - `Civic/markaziy_fontan`
  - `Civic/amir_temur_haykali`
  - `Food/kafe_markaziy`
  - `Residential/mahalla_5qavat_A`
- Joylar:
  - Markaziy maydon — `markaziy_maydon` — `(250; 250)`
  - Markaziy fontan — `fontan` — `(310; 310)`
  - Amir Temur haykali — `haykal` — `(210; 370)`
  - Kafe 'Markaziy' — `kafe` — `(400; 100)`

### chunk_4_3 — Sharqiy savdo kvartali

- Koordinata: `(gx=4, gz=3)`, boshlanish `(500; 0)`, markaz `(750; 250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_4_3`
- Prefablar:
  - `Commercial/savdo_markazi_A`
  - `Residential/mahalla_5qavat_B`
  - `Commercial/minimarket_24_7_C`
  - `Food/choyxona_A`
- Joylar:
  - Sharqiy savdo markazi — `savdo_markazi` — `(750; 280)`
  - Choyxona 'Guliston' — `choyxona` — `(610; 110)`
  - Minimarket 24/7 — `minimarket` — `(890; 400)`

### chunk_5_3 — Sharqiy mahalla va maktab

- Koordinata: `(gx=5, gz=3)`, boshlanish `(1000; 0)`, markaz `(1250; 250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_5_3`
- Prefablar:
  - `Residential/mahalla_4qavat_C`
  - `Residential/mahalla_5qavat_A`
  - `Education/maktab_7`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - 7-maktab — `maktab` — `(1270; 310)`
  - Sharqiy mahalla — `mahalla` — `(1120; 100)`
  - Minimarket 24/7 — `minimarket` — `(1400; 110)`

### chunk_0_2 — Janubi-g'arbiy mahalla

- Koordinata: `(gx=0, gz=2)`, boshlanish `(-1500; -500)`, markaz `(-1250; -250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_0_2`
- Prefablar:
  - `Residential/mahalla_4qavat_A`
  - `Residential/mahalla_5qavat_C`
  - `Food/choyxona_B`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Janubi-g'arbiy choyxona — `choyxona` — `(-1230; -200)`
  - Janubi-g'arbiy mahalla — `mahalla` — `(-1380; -380)`
  - Minimarket 24/7 — `minimarket` — `(-1100; -390)`

### chunk_1_2 — Ichki ishlar va xavfsizlik zonasi

- Koordinata: `(gx=1, gz=2)`, boshlanish `(-1000; -500)`, markaz `(-750; -250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_1_2`
- Prefablar:
  - `Civic/iib_ypx_binosi`
  - `Civic/ypx_avtoturargohi`
  - `Residential/mahalla_5qavat_A`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - Ichki ishlar bo'limi (YPX) — `ypx` — `(-750; -210)`
  - YPX avtoturargohi — `ypx` — `(-620; -230)`
  - Minimarket 24/7 — `minimarket` — `(-890; -400)`

### chunk_2_2 — Markaziy bozor

- Koordinata: `(gx=2, gz=2)`, boshlanish `(-500; -500)`, markaz `(-250; -250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_2_2`
- Prefablar:
  - `Market/bozor_kirish_darvozasi`
  - `Market/bozor_osh_rastasi`
  - `Market/bozor_somsa_rastasi`
  - `Market/bozor_lagmon_rastasi`
  - `Market/bozor_sabzavot_qatori`
  - `Commercial/minimarket_24_7_C`
- Joylar:
  - Markaziy bozor — `bozor` — `(-250; -250)`
  - Osh rastalari — `osh_rastasi` — `(-360; -170)`
  - Somsa rastalari — `somsa_rastasi` — `(-290; -120)`
  - Lag'mon rastalari — `lagmon_rastasi` — `(-150; -150)`
  - Sabzavot qatori — `sabzavot_qatori` — `(-120; -330)`
  - Minimarket 24/7 — `minimarket` — `(-390; -400)`

### chunk_3_2 — Madaniyat kvartali

- Koordinata: `(gx=3, gz=2)`, boshlanish `(0; -500)`, markaz `(250; -250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_3_2`
- Prefablar:
  - `Culture/drama_teatri`
  - `Culture/olkashunoslik_muzeyi`
  - `Culture/markaziy_kutubxona`
  - `Residential/mahalla_4qavat_B`
- Joylar:
  - Guliston davlat drama teatri — `drama_teatri` — `(170; -180)`
  - O'lkashunoslik muzeyi — `muzey` — `(350; -150)`
  - Markaziy kutubxona — `kutubxona` — `(250; -360)`
  - Madaniyat kvartali mahallasi — `mahalla` — `(100; -390)`

### chunk_4_2 — Avtosalon va servis zonasi

- Koordinata: `(gx=4, gz=2)`, boshlanish `(500; -500)`, markaz `(750; -250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_4_2`
- Prefablar:
  - `Commercial/avtosalon_asosiy_bino`
  - `Commercial/avtosalon_ko_rgazma`
  - `Residential/mahalla_4qavat_C`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Avtosalon 'Guliston Auto' — `avtosalon` — `(730; -230)`
  - Avtosalon ko'rgazma maydoni — `avtosalon` — `(880; -230)`
  - Minimarket 24/7 — `minimarket` — `(610; -400)`

### chunk_5_2 — Janubi-sharqiy xizmat zonasi

- Koordinata: `(gx=5, gz=2)`, boshlanish `(1000; -500)`, markaz `(1250; -250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_5_2`
- Prefablar:
  - `Service/avtoservis_ustaxona`
  - `Service/zapravka_C`
  - `Residential/mahalla_4qavat_A`
  - `Food/choyxona_A`
- Joylar:
  - Avtoservis 'Usta' — `avtoservis` — `(1250; -210)`
  - Zapravka №4 (Janubi-sharq) — `zapravka` — `(1110; -120)`
  - Choyxona 'Shod' — `choyxona` — `(1390; -390)`

### chunk_0_1 — Janubi-g'arbiy ta'lim va mahalla zonasi

- Koordinata: `(gx=0, gz=1)`, boshlanish `(-1500; -1000)`, markaz `(-1250; -750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_0_1`
- Prefablar:
  - `Residential/mahalla_5qavat_A`
  - `Residential/mahalla_4qavat_B`
  - `Education/maktab_5`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - 5-maktab — `maktab` — `(-1250; -690)`
  - Janubi-g'arbiy mahalla — `mahalla` — `(-1390; -880)`
  - Minimarket 24/7 — `minimarket` — `(-1110; -890)`

### chunk_1_1 — Janubi-g'arbiy xizmat ko'rsatish zonasi

- Koordinata: `(gx=1, gz=1)`, boshlanish `(-1000; -1000)`, markaz `(-750; -750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_1_1`
- Prefablar:
  - `Service/zapravka_A`
  - `Service/avtoyuvish`
  - `Residential/mahalla_4qavat_C`
  - `Food/choyxona_B`
- Joylar:
  - Zapravka №5 (Janubi-g'arb) — `zapravka` — `(-750; -710)`
  - Avtoyuvish shoxobchasi — `avtoyuvish` — `(-610; -650)`
  - Choyxona 'Mahalla' — `choyxona` — `(-880; -890)`

### chunk_2_1 — Janubiy markaz mahallasi

- Koordinata: `(gx=2, gz=1)`, boshlanish `(-500; -1000)`, markaz `(-250; -750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_2_1`
- Prefablar:
  - `Residential/mahalla_5qavat_C`
  - `Residential/mahalla_4qavat_A`
  - `Food/choyxona_A`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - Choyxona 'Guliston' — `choyxona` — `(-230; -700)`
  - Janubiy markaz mahallasi — `mahalla` — `(-380; -880)`
  - Minimarket 24/7 — `minimarket` — `(-100; -890)`

### chunk_3_1 — Avtovokzal va transport tuguni

- Koordinata: `(gx=3, gz=1)`, boshlanish `(0; -1000)`, markaz `(250; -750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_3_1`
- Prefablar:
  - `Transport/avtovokzal_binosi`
  - `Transport/avtovokzal_perronlari`
  - `Transport/avtovokzal_avtoturargohi`
  - `Commercial/minimarket_24_7_C`
  - `Residential/mahalla_4qavat_B`
- Joylar:
  - Guliston avtovokzali — `avtovokzal` — `(250; -710)`
  - Avtovokzal perronlari — `avtovokzal` — `(380; -730)`
  - Minimarket 24/7 — `minimarket` — `(110; -900)`

### chunk_4_1 — Janubi-sharqiy savdo va xizmat zonasi

- Koordinata: `(gx=4, gz=1)`, boshlanish `(500; -1000)`, markaz `(750; -750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_4_1`
- Prefablar:
  - `Service/zapravka_B`
  - `Commercial/savdo_markazi_B`
  - `Residential/mahalla_5qavat_A`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Zapravka №6 (Janubi-sharq) — `zapravka` — `(620; -620)`
  - Savdo markazi 'Janubiy' — `savdo_markazi` — `(770; -720)`
  - Minimarket 24/7 — `minimarket` — `(890; -890)`

### chunk_5_1 — Janubi-sharqiy mahalla va maktab

- Koordinata: `(gx=5, gz=1)`, boshlanish `(1000; -1000)`, markaz `(1250; -750)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_5_1`
- Prefablar:
  - `Residential/mahalla_4qavat_B`
  - `Residential/mahalla_5qavat_B`
  - `Education/maktab_18`
  - `Commercial/minimarket_24_7_C`
- Joylar:
  - 18-maktab — `maktab` — `(1250; -700)`
  - Janubi-sharqiy mahalla — `mahalla` — `(1110; -880)`
  - Minimarket 24/7 — `minimarket` — `(1390; -890)`

### chunk_0_0 — Janubiy kirish mahallasi

- Koordinata: `(gx=0, gz=0)`, boshlanish `(-1500; -1500)`, markaz `(-1250; -1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_0_0`
- Prefablar:
  - `Residential/mahalla_4qavat_A`
  - `Residential/mahalla_5qavat_C`
  - `Parks/mahalla_bog_i`
  - `Commercial/minimarket_24_7_B`
- Joylar:
  - Janubiy kirish mahallasi — `mahalla` — `(-1250; -1270)`
  - Mahalla bog'i — `mahalla_bog_i` — `(-1120; -1150)`
  - Minimarket 24/7 — `minimarket` — `(-1390; -1110)`

### chunk_1_0 — Janubi-g'arbiy sanoat va servis zonasi

- Koordinata: `(gx=1, gz=0)`, boshlanish `(-1000; -1500)`, markaz `(-750; -1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_1_0`
- Prefablar:
  - `Industrial/ombor_A`
  - `Service/avtoservis_ustaxona`
  - `Residential/mahalla_4qavat_C`
  - `Food/choyxona_B`
- Joylar:
  - Janubi-g'arbiy avtoservis — `avtoservis` — `(-750; -1230)`
  - Janubi-g'arbiy ombor bazasi — `ombor` — `(-610; -1130)`
  - Choyxona 'Janub' — `choyxona` — `(-890; -1390)`

### chunk_2_0 — Janubiy bog' va istirohat zonasi

- Koordinata: `(gx=2, gz=0)`, boshlanish `(-500; -1500)`, markaz `(-250; -1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_2_0`
- Prefablar:
  - `Parks/janubiy_bog_kirish`
  - `Parks/janubiy_bog_sayilgoh`
  - `Residential/mahalla_4qavat_A`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Janubiy bog' — `bog` — `(-250; -1230)`
  - Janubiy bog' sayilgohi — `sayilgoh` — `(-150; -1150)`
  - Minimarket 24/7 — `minimarket` — `(-390; -1400)`

### chunk_3_0 — Janubiy darvoza va xizmat zonasi

- Koordinata: `(gx=3, gz=0)`, boshlanish `(0; -1500)`, markaz `(250; -1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_3_0`
- Prefablar:
  - `Residential/mahalla_5qavat_A`
  - `Residential/mahalla_4qavat_B`
  - `Service/zapravka_B`
  - `Commercial/minimarket_24_7_C`
- Joylar:
  - Zapravka №7 (Janubiy darvoza) — `zapravka` — `(250; -1150)`
  - Janubiy darvoza mahallasi — `mahalla` — `(110; -1350)`
  - Minimarket 24/7 — `minimarket` — `(390; -1390)`

### chunk_4_0 — Janubi-sharqiy ishlab chiqarish zonasi

- Koordinata: `(gx=4, gz=0)`, boshlanish `(500; -1500)`, markaz `(750; -1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_4_0`
- Prefablar:
  - `Industrial/ombor_A`
  - `Industrial/ishlab_chiqarish_sex`
  - `Residential/mahalla_4qavat_A`
  - `Food/choyxona_B`
- Joylar:
  - Ishlab chiqarish sexi — `sanoat` — `(750; -1220)`
  - Janubi-sharqiy ombor bazasi — `ombor` — `(890; -1120)`
  - Choyxona 'Ishchi' — `choyxona` — `(610; -1390)`

### chunk_5_0 — Janubi-sharqiy darvoza mahallasi

- Koordinata: `(gx=5, gz=0)`, boshlanish `(1000; -1500)`, markaz `(1250; -1250)`.
- Chunk prefabi: `Resources/World/Chunks/chunk_5_0`
- Prefablar:
  - `Residential/mahalla_5qavat_C`
  - `Residential/mahalla_4qavat_C`
  - `Parks/mahalla_bog_i`
  - `Commercial/minimarket_24_7_A`
- Joylar:
  - Janubi-sharqiy darvoza mahallasi — `mahalla` — `(1250; -1270)`
  - Mahalla bog'i — `mahalla_bog_i` — `(1380; -1150)`
  - Minimarket 24/7 — `minimarket` — `(1110; -1110)`

## Talab qilingan asosiy joylar

| Joy | Turi | Chunk | Koordinata (x; z) |
|---|---|---|---|
| Markaziy maydon | `markaziy_maydon` | `chunk_3_3` | (250; 250) |
| Hokimlik | `hokimlik` | `chunk_2_3` | (-250; 280) |
| Drama teatri | `drama_teatri` | `chunk_3_2` | (170; -180) |
| Kutubxona | `kutubxona` | `chunk_3_2` | (250; -360) |
| O'lkashunoslik muzeyi | `muzey` | `chunk_3_2` | (350; -150) |
| Gulistonland | `gulistonland` | `chunk_1_5` | (-750; 1290) |
| Markaziy bozor | `bozor` | `chunk_2_2` | (-250; -250) |
| Osh rastalari | `osh_rastasi` | `chunk_2_2` | (-360; -170) |
| Somsa rastalari | `somsa_rastasi` | `chunk_2_2` | (-290; -120) |
| Lag'mon rastalari | `lagmon_rastasi` | `chunk_2_2` | (-150; -150) |
| O'zbekiston–Xitoy do'stlik bog'i | `dostlik_bogi` | `chunk_2_5` | (-250; 1280) |
| Shifoxona | `shifoxona` | `chunk_1_3`, `chunk_1_3` | (-740; 290); (-860; 130) |
| Ichki ishlar bo'limi (YPX) | `ypx` | `chunk_1_2`, `chunk_1_2` | (-750; -210); (-620; -230) |
| Universitet | `universitet` | `chunk_1_4` | (-780; 790) |
| Maktab | `maktab` | `chunk_3_5`, `chunk_0_4`, `chunk_5_3`, `chunk_0_1`, `chunk_5_1` | (250; 1310); (-1180; 830); (1270; 310); (-1250; -690); (1250; -700) |
| Avtovokzal | `avtovokzal` | `chunk_3_1`, `chunk_3_1` | (250; -710); (380; -730) |
| Zapravka | `zapravka` | `chunk_4_5`, `chunk_0_4`, `chunk_4_4`, `chunk_5_2`, `chunk_1_1`, `chunk_4_1`, `chunk_3_0` | (610; 1090); (-1100; 600); (900; 610); (1110; -120); (-750; -710); (620; -620); (250; -1150) |
| Mahalla | `mahalla` | `chunk_0_5`, `chunk_3_5`, `chunk_4_5`, `chunk_5_5`, `chunk_2_4`, `chunk_0_3`, `chunk_5_3`, `chunk_0_2`, `chunk_3_2`, `chunk_0_1`, `chunk_2_1`, `chunk_5_1`, `chunk_0_0`, `chunk_3_0`, `chunk_5_0` | (-1100; 1120); (400; 1120); (760; 1190); (1250; 1150); (-390; 610); (-1390; 110); (1120; 100); (-1380; -380); (100; -390); (-1390; -880); (-380; -880); (1110; -880); (-1250; -1270); (110; -1350); (1250; -1270) |
| Minimarket 24/7 | `minimarket` | `chunk_0_5`, `chunk_3_5`, `chunk_4_5`, `chunk_5_5`, `chunk_0_4`, `chunk_1_4`, `chunk_2_4`, `chunk_3_4`, `chunk_4_4`, `chunk_0_3`, `chunk_1_3`, `chunk_2_3`, `chunk_4_3`, `chunk_5_3`, `chunk_0_2`, `chunk_1_2`, `chunk_2_2`, `chunk_4_2`, `chunk_0_1`, `chunk_2_1`, `chunk_3_1`, `chunk_4_1`, `chunk_5_1`, `chunk_0_0`, `chunk_2_0`, `chunk_3_0`, `chunk_5_0` | (-1400; 1090); (100; 1110); (890; 1360); (1400; 1380); (-1400; 630); (-600; 600); (-90; 630); (100; 590); (600; 900); (-1100; 100); (-600; 110); (-400; 120); (890; 400); (1400; 110); (-1100; -390); (-890; -400); (-390; -400); (610; -400); (-1110; -890); (-100; -890); (110; -900); (890; -890); (1390; -890); (-1390; -1110); (-390; -1400); (390; -1390); (1110; -1110) |
| Avtosalon | `avtosalon` | `chunk_4_2`, `chunk_4_2` | (730; -230); (880; -230) |
| Avtoservis | `avtoservis` | `chunk_4_4`, `chunk_5_4`, `chunk_5_2`, `chunk_1_0` | (730; 730); (1250; 780); (1250; -210); (-750; -1230) |
| Kiyim do'koni | `kiyim_dokoni` | `chunk_3_4` | (230; 770) |
| Choyxona | `choyxona` | `chunk_2_5`, `chunk_5_5`, `chunk_1_4`, `chunk_2_4`, `chunk_5_4`, `chunk_4_3`, `chunk_0_2`, `chunk_5_2`, `chunk_1_1`, `chunk_2_1`, `chunk_1_0`, `chunk_4_0` | (-390; 1380); (1110; 1370); (-600; 870); (-220; 850); (1110; 610); (610; 110); (-1230; -200); (1390; -390); (-880; -890); (-230; -700); (-890; -1390); (610; -1390) |
