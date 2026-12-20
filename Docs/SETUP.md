# Guliston RP — Sozlash va tekshirish qo'llanmasi

Bu qo'llanma loyihani Unity'da ochish, URP'ni sozlash, streaming tizimini sinash va chunk prefablarini ulash bo'yicha qadam-baqadam yo'riqdir.

> Muhim: ushbu loyiha tayyorlangan muhitda Unity Editor o'rnatilmagan. Quyidagi qadamlar Unity 2022.3 LTS uchun mo'ljallangan, lekin haqiqiy Unity'da hali bajarib ko'rilmagan. Har bir qadam natijasini o'zingizning Unity versiyangizda tekshiring.

---

## 1. Talab qilinadigan muhit

- **Unity Editor:** 2022.3.59f1 LTS (URP 14.0.11 bilan mos). Boshqa 2022.3.x yoki Unity 6 versiyasida ochsangiz, Unity Package Manager URP versiyasini moslashtirishni taklif qilishi mumkin.
- **Platforma modullari (Unity Hub orqali):**
  - Android Build Support + Android SDK & NDK Tools + OpenJDK (Android uchun);
  - iOS Build Support (macOS'da iOS uchun).
- **Git** (ixtiyoriy) va `python3` (faqat xarita generatorini qayta ishga tushirish uchun).

Loyiha ildizidagi asosiy fayllar:

```text
Packages/manifest.json              # URP 14.0.11 va zarur Unity modullari
ProjectSettings/ProjectVersion.txt  # Unity 2022.3.59f1
Assets/                             # Barcha loyiha kontenti
Docs/                               # Arxitektura, sozlash, xarita jadvali
Tools/generate_world_layout.py      # JSON va CHUNK_MAP.md generatori
```

---

## 2. Loyihani ochish

1. Unity Hub'da **Add > Add project from disk** ni tanlang va loyiha ildiz papkasini ko'rsating.
2. Unity kerakli paketlarni (URP va modullarni) yuklab olishini kuting. `Library/` papkasi avtomatik yaratiladi.
3. Console'da kompilyatsiya xatosi bo'lmasligi kerak. Skriptlar `Assets/Scripts/World/Streaming/` da.
4. Birinchi ochilishda `ProjectSettings` ichidagi ba'zi fayllar Unity tomonidan avtomatik yaratiladi — bu normal.

**Eslatma:** loyiha `.meta` fayllarisiz saqlangan; Unity ularni birinchi ochilishda o'zi yaratadi.

---

## 3. URP'ni sozlash

Loyiha manifestida URP bor, lekin render pipeline asset'ini bir marta yaratib, ulash kerak.

1. Project oynasida `Assets/Settings/Rendering` papkasini oching.
2. **Assets > Create > Rendering > URP Asset (with Universal Renderer)** ni tanlang.
   - Asset nomi: `URP_Guliston_Asset` (Renderer avtomatik `URP_Guliston_Asset_Renderer` bo'ladi).
3. **Edit > Project Settings > Graphics** bo'limida **Scriptable Render Pipeline Settings** maydoniga `URP_Guliston_Asset` ni qo'ying.
4. **Edit > Project Settings > Quality** bo'limida mavjud sifat darajalarining har biri (masalan, Low/Medium/High yoki Mobile) uchun **Render Pipeline Asset** maydoniga `URP_Guliston_Asset` ni qo'ying.
5. **Edit > Project Settings > Player > Other Settings** bo'limida **Color Space** ni `Linear` qilib qo'yish tavsiya etiladi.
6. Mobil uchun boshlang'ich tavsiyalar (keyinchalik `Assets/Settings/Quality` da rasmiylashtiriladi):
   - MSAA: 2x yoki 4x;
   - HDR: o'chirilgan (tejamkorlik uchun);
   - Shadows: masofa va sifat keyingi bosqichda sozlanadi.

> Agar bu qadam bajarilmasa, placeholder materiali `Universal Render Pipeline/Lit` shader'ini topa olmay, zaxira shader'ga o'tadi yoki pushti ko'rinishi mumkin. Skriptlar kompilyatsiyasi baribir ishlayveradi.

---

## 4. Sinov sahnasini yaratish

1. **File > New Scene** bilan bo'sh sahna oching (Basic yoki Empty). Saqlash: `Assets/Scenes/Test/StreamingTest.unity`.
2. Sahnada `Main Camera` qolsin (yangi bo'sh sahnada bo'lmasa, `GameObject > Camera` qo'shing). Kamerani taxminiy yuqoridan ko'rinadigan qilib joylashtiring:
   - Position: `(0, 1800, -1600)`;
   - Rotation: `(50, 0, 0)`;
   - Field of View: `65`.
   - Aniq qiymatlar muhim emas; maqsad — placeholder chunklarni ko'rish. `Main Camera` MainCamera tegi bilan qolsin.
3. `GameObject > Create Empty` orqali bo'sh obyekt yarating:
   - Nomi: `Player`;
   - Tag: `Player` (Inspector > Tag > Player);
   - Position: `(0, 1, 0)`.
4. Yana bo'sh obyekt yarating:
   - Nomi: `World`;
   - Position: `(0, 0, 0)`, Rotation: `(0, 0, 0)`, Scale: `(1, 1, 1)`.
   - **Add Component > Guliston > World > Chunk Manager** (yoki `ChunkManager` skriptini sudrab tashlang).
   - `Player` maydoniga yuqoridagi `Player` transformini qo'ying. (Bo'sh qoldirsangiz ham `ChunkManager` `Player` tegi yoki `MainCamera` ni avtomatik topadi.)
   - `World Root` maydonini bo'sh qoldiring — u holda `World` obyektining o'zi dunyo ildizi bo'ladi.
   - Qolgan sozlamalar standart holatda qolsin: `World Size Meters = 3000`, `Chunk Size Meters = 500`, `View Distance Meters = 800`, `Use Async Loading = true`, `Use Object Pooling = true`, `Generate Placeholder When Missing = true`.
5. Sahna kontenti saqlanadi. `Assets/Scenes/Bootstrap` hozircha bo'sh — haqiqiy bootstrap keyingi bosqichda qo'shiladi.

### Sahnadagi ierarxiya (taxminiy)

```text
StreamingTest
├── Main Camera          (MainCamera, yuqoridan ko'rinish)
├── Player               (bo'sh transform, Tag = Player, Position (0, 1, 0))
├── World                (ChunkManager)
├── Directional Light    (URP Lit placeholderlarni yoritish uchun)
└── [Chunks], [ChunkPool]  <- Play rejimida ChunkManager o'zi yaratadi
```

---

## 5. Play rejimida tekshirish

1. **Play** tugmasini bosing.
2. Console'da quyidagiga o'xshash log chiqadi:

   ```text
   [ChunkManager] Player avtomatik topildi ... (agar Player maydoni bo'sh bo'lsa)
   [ChunkManager] Tayyor: Guliston | 3000 m x 3000 m | chunk 500 m | to'r 6 x 6 (36 chunk) | ko'rinish 800 m = 2 halqa.
   ```

3. Yuqori chap burchakda **debug paneli** paydo bo'ladi:
   - `Player chunk: (3, 3) | Holat: Loaded` (Player `(0, 1, 0)` da bo'lsa);
   - `Ko'rinish: 800 m -> 2 halqa | Bo'shatish: 2 halqa`;
   - Bir necha kadrdan keyin `Yuklangan: 25 | Navbatda: 0 | Yuklanmoqda: 0 | Bo'shatilmoqda: 0 | Xato: 0`.
4. Mini-xaritada 5 x 5 = 25 katak yashil (yuklangan), chetdagi 11 katak kulrang (yuklanmagan) bo'ladi. Joriy `(3, 3)` katak oq ramka bilan ajratiladi.
5. Scene view'da Gizmos yoqilgan bo'lsa, chunk chegaralari holatiga qarab ranglanadi; joriy chunk oq, yuklash maydoni chegarasi moviy to'rtburchak bilan ko'rinadi.
6. Natijani tekshirish uchun Play rejimi davomida **Player** obyektini tanlab, Position maydonini o'zgartiring:
   - `(1300, 1, 1300)` -> `Player chunk: (5, 5)`; 5 x 5 o'rniga 3 x 3 = **9 chunk** yuklangan qoladi, qolganlari bo'shatiladi (poolga qaytadi yoki yo'q qilinadi).
   - `(1300, 1, -1300)` -> `Player chunk: (5, 0)`; yangi 9 chunk yuklanadi, eskilari bo'shatiladi.
   - `(0, 1, 0)` ga qaytsangiz, yana 25 chunk yuklanadi.
7. Play rejimidan chiqishdan oldin `[Chunks]` va `[ChunkPool]` ostidagi obyektlar avtomatik tozalanadi. Play rejimida sahnani saqlamang — runtime obyektlar saqlanib qolmasligi kerak.

### Kutilayotgan vizual

- Har bir chunk — yashilroq yoki qumli rangdagi katta plita; orasida 2 m tirqish bor (chunk chegaralarini ko'rish uchun).
- Plitalar `y = 0` da tugaydi, qalinligi 0,5 m.
- `Player` va kamera har qanday balandlikda bo'lishi mumkin; streaming faqat X/Z koordinatasiga qaraydi.

---

## 6. ChunkManager Inspector maydonlari

| Maydon | Turi | Standart | Vazifasi |
|---|---|---|---|
| `World Root` | Transform | bo'sh | Dunyo ildizi. Bo'sh bo'lsa, `ChunkManager` joylashgan obyekt. Masshtab 1 bo'lsin. |
| `World Size Meters` | float | 3000 | Dunyo tomonining uzunligi (metr). |
| `Chunk Size Meters` | float | 500 | Bitta chunk tomoni (metr). 3000 / 500 = 6 x 6. |
| `Map Config Json` | TextAsset | bo'sh | JSON konfiguratsiya. Bo'sh bo'lsa `Resources/World/guliston_world` ishlatiladi. |
| `Player` | Transform | bo'sh | Kuzatiladigan obyekt. Bo'sh bo'lsa `Player` tegi yoki `MainCamera` qidiriladi. |
| `View Distance Meters` | float | 800 | Ko'rinish radiusi (metr). Halqalar soni = `ceil(radius / chunkSize)`. |
| `Unload Margin Chunks` | int | 0 | Qo'shimcha saqlash halqasi; thrashing'ni kamaytiradi. 0 = radiusdan chiqqach darhol bo'shatish. |
| `Use Async Loading` | bool | true | `Resources.LoadAsync` / `LoadSceneAsync` ishlatiladi. O'chirilsa, prefab sinxron yuklanadi. |
| `Max Concurrent Loads` | int | 4 | Bir vaqtda faol bo'lishi mumkin bo'lgan yuklashlar soni (1..8). |
| `Max Loads Started Per Frame` | int | 2 | Bir kadrda navbatdan boshlanadigan yuklashlar soni (1..9). |
| `Use Object Pooling` | bool | true | Bo'shatilgan prefab/placeholder ildizlarini qayta ishlatish. |
| `Max Pooled Per Variant` | int | 3 | Har bir pool kaliti uchun saqlanadigan maksimal obyekt soni (0..16). |
| `Generate Placeholder When Missing` | bool | true | Prefab topilmasa yoki `prefabPath` bo'sh bo'lsa, oddiy plita yaratish. |
| `Log Chunk Events` | bool | false | Har bir yuklash/bo'shatishni Console'ga yozish. |
| `Show Debug Overlay` | bool | true | Play rejimida OnGUI panelini ko'rsatish. |
| `Draw Debug Gizmos` | bool | true | Scene view'da chunk chegaralari va holatlarini ko'rsatish. |
| `Debug Overlay Position` | Vector2 | (12, 12) | Panelning ekrandagi boshlang'ich nuqtasi (piksel). |
| `Debug Cell Size` | int | 18 | Mini-xaritadagi katak o'lchami (8..24 piksel). |

`World Size Meters` va `Chunk Size Meters` ni o'zgartirsangiz, JSON generatoridagi `WORLD_SIZE`/`CHUNK_SIZE` ni ham yangilang va JSON'ni qayta yarating. Aks holda validator ogohlantiradi; hisob-kitobda Inspector qiymatlari ustun turadi.

---

## 7. Haqiqiy chunk prefabini ulash

JSON'da har bir chunk uchun `prefabPath` allaqachon `World/Chunks/chunk_<gx>_<gz>` deb yozilgan. Bu `Resources` ichidagi yo'lni bildiradi:

```text
Assets/Resources/World/Chunks/chunk_3_3.prefab   <- chunk_3_3 (markaziy maydon)
Assets/Resources/World/Chunks/chunk_2_2.prefab   <- chunk_2_2 (markaziy bozor)
...
```

### Qadamlar (masalan, `chunk_3_3`)

1. Sahnada bo'sh `GameObject` yarating, nomini `chunk_3_3` qiling, Position `(0, 0, 0)` ga tushiring.
   - Chunk burchagi (`origin`) `(0; 0)` bo'lgani uchun prefab pivoti sahnaning boshiga to'g'ri keladi.
   - Umumiy qoida: `chunk_<gx>_<gz>` prefabining ildizi **chunk originiga** nisbatan mahalliy `(0, 0, 0)` da turadi.
2. Kontentni ildiz ostiga qo'ying. Sinov uchun bitta `Cube` qo'shing:
   - Parent: `chunk_3_3`;
   - Local Position: `(250, -0.5, 250)` (chunk markazi, plita yarim qalinlikka pastda);
   - Local Scale: `(500, 1, 500)`.
   - Bu 500 m x 500 m plita bo'lib, chunkning `[0..500] x [0..500]` maydonini qoplaydi.
3. `chunk_3_3` ni Project oynasidagi `Assets/Resources/World/Chunks/` papkasiga sudrab tashlang. Prefab yaralgach, sahnadagi nusxani o'chirsangiz bo'ladi.
4. Play rejimini qayta ishga tushiring. `chunk_3_3` placeholder o'rniga sizning prefabingiz bilan yuklanadi; qolgan chunklar hozircha placeholder bo'lib qoladi.
5. Yuklanish manbasini ko'rish uchun `Log Chunk Events` ni yoqing: `[ChunkManager] Yuklandi: chunk_3_3 (Prefab)`.

**Muhim:** prefabning barcha kontenti ildizga nisbatan mahalliy koordinatada `(0..500; 0..500)` oralig'ida bo'lishi kerak. Prefab ichida `Camera`, `AudioListener`, `EventSystem` yoki global boshqaruvchi bo'lmasin. Batafsil qoidalar: [`ARCHITECTURE.md`](ARCHITECTURE.md) 5.2-bo'lim.

`Assets/Prefabs/Chunks/` papkasi esa qayta ishlatiladigan shablonlar uchun (masalan, bo'sh chunk rig'i); runtime yuklaydigan tayyor prefablar `Resources/World/Chunks/` da turadi.

---

## 8. Additive sahna rejimi (ixtiyoriy)

Chunk prefab o'rniga alohida sahna sifatida yuklanishi mumkin. Bu, masalan, katta statik geometriyani Occlusion Culling bilan bake qilish uchun foydali.

1. `Assets/Scenes/Streamed/` ichida sahna yarating, masalan `chunk_3_3.unity`.
2. Sahna kontentini **absolyut dunyo koordinatasida** joylashtiring (`chunk_3_3` uchun X `0..500`, Z `0..500`).
3. Sahnani **File > Build Settings** ro'yxatiga qo'shing (Add Open Scenes).
4. `Tools/generate_world_layout.py` faylidagi `SCENE_CHUNKS` lug'atiga qo'shing:

   ```python
   SCENE_CHUNKS = {(3, 3): "chunk_3_3"}
   ```

5. Loyiha ildizida generatorni qayta ishga tushiring:

   ```bash
   python3 Tools/generate_world_layout.py
   ```

   Endi `chunk_3_3` yozuvida `"sceneName": "chunk_3_3"`, `"prefabPath": ""` bo'ladi.
6. Play rejimida chunk additive sahna sifatida yuklanadi va radiusdan chiqqach `UnloadSceneAsync` bilan yopiladi. Sahna chunklari pool qilinmaydi.

Sahna nomi noyob bo'lsin; bitta sahnani bir nechta chunkda ishlatmang. `sceneName` band bo'lsa, `prefabPath` e'tiborga olinmaydi.

---

## 9. Android va iOS uchun qisqa eslatmalar

### Android

- **File > Build Settings > Android > Switch Platform**.
- **Player Settings:**
  - Package Name: masalan, `com.gulistonrp.game` (o'zingizning domeningiz);
  - Minimum API Level: **24** (Android 7.0) yoki undan yuqori;
  - Target Architectures: **ARM64** (majburiy), kerak bo'lsa ARMv7;
  - Scripting Backend: **IL2CPP**;
  - Texture Compression: **ASTC** (qurilmalar qo'llasa).
- `Application.targetFrameRate = 60` keyingi bosqichdagi Bootstrap skriptida o'rnatiladi (hozircha yo'q).
- Sinovdan o'tgan build hozircha yo'q; birinchi buildni kompyuterda qurilma ulab tekshiring.

### iOS

- macOS va Xcode talab qilinadi; iOS Build Support modulini o'rnating.
- **File > Build Settings > iOS > Switch Platform**, keyin **Build** orqali Xcode loyihasini yarating.
- Kamida iOS 12+ ni nishonga olish tavsiya etiladi (loyihaning haqiqiy minimal talabi keyingi bosqichda belgilanadi).
- `Player` prefabi va boshqa kontent hozircha yo'q; streaming tizimi platformaga bog'liq emas.

### Umumiy

- `Assets/Scenes/Test/StreamingTest.unity` — sinov sahnasi; production Bootstrap sahnasi keyingi bosqichda yaratiladi.
- `ProjectSettings/ProjectVersion.txt` 2022.3.59f1 ni ko'rsatadi. Boshqa versiyada ochsangiz, Unity yangilashni so'rashi mumkin — bu normal.

---

## 10. Xarita konfiguratsiyasini qayta yaratish

Xarita ma'lumoti bitta manbada: `Tools/generate_world_layout.py` ichidagi `CHUNKS` lug'ati. Har bir yozuv:

```python
(gx, gz): (hudud_nomi, [prefablar], [(joy_nomi, joy_turi, dx, dz), ...])
```

- `dx`, `dz` — joyning chunk markazidan siljishi (metr). `|dx|, |dz| <= 210` qilib qo'yilgan; generator kattaroq qiymatni rad etadi.
- Generator quyidagilarni tekshiradi: 6 x 6 to'liq, prefablar bo'sh emas, barcha talab qilingan joy turlari mavjud, prefab kategoriyalari ma'lum ro'yxatdan.
- Skript ikkita faylni qayta yozadi:
  - `Assets/Resources/World/guliston_world.json`
  - `Docs/CHUNK_MAP.md`

Buyruq (loyiha ildizidan):

```bash
python3 Tools/generate_world_layout.py
```

Kutilayotgan chiqish:

```text
Yozildi: Assets/Resources/World/guliston_world.json (36 chunk)
Yozildi: Docs/CHUNK_MAP.md
Joylar: 115 ta; noyob modul prefablari: 61 ta
Talab qilingan turlar yetishmaydi: yo'q
```

JSON'ni qo'lda tahrirlash tavsiya etilmaydi: keyingi generator ishga tushirilganda o'zgarishlar yo'qoladi. Sahna rejimiga o'tkazish uchun `SCENE_CHUNKS` dan foydalaning.

---

## 11. Muammolar va yechimlar

| Alomat | Sabab va yechim |
|---|---|
| `[ChunkManager] Player topilmadi...` | `Player` maydoni bo'sh va `Player` tegi hamda `MainCamera` topilmadi. Transformni `Player` maydoniga qo'ying yoki obyektga `Player` tegi bering. |
| `[ChunkManager] Konfiguratsiya: JSON o'lchamlari ... farq qiladi` | Inspector'dagi `World Size`/`Chunk Size` JSON bilan mos emas. Ikkalasini bir xil qiling yoki JSON'ni generator orqali qayta yarating. |
| `[ChunkManager] Konfiguratsiya: chunk_... origin ... kutilgan ... emas` | JSON koordinatalari noto'g'ri (qo'lda tahrirlangan bo'lishi mumkin). Generatorni qayta ishga tushiring. |
| Chunklar ko'rinmaydi yoki faqat bittasi bor | `View Distance Meters` 0 bo'lishi mumkin (0 => faqat joriy chunk). 800 qilib qo'ying. `Player` to'g'ri transformga bog'langanini tekshiring. |
| Platzlar pushti yoki ko'rinmaydi | URP asset'i Graphics/Quality ga ulanmagan yoki sahnada yorug'lik yo'q. 3-bo'limni bajaring va `Directional Light` qo'shing. |
| Prefab yuklanmayapti, placeholder chiqyapti | Fayl `Assets/Resources/World/Chunks/chunk_<gx>_<gz>.prefab` da emas yoki nomi xato. `Log Chunk Events` ni yoqib tekshiring. Placeholder — kutilgan zaxira. |
| Sahna rejimi ishlamayapti | Sahna Build Settings'da emas, nomi `sceneName` bilan mos emas yoki sahna allaqachon ochiq. `[ChunkManager] chunk_...: Sahna Build Settings ro'yxatida topilmadi` logini tekshiring. |
| `Xato: ...` katak binafsha rangda, qayta yuklanmayapti | `Failed` holatidagi chunk avtomatik qayta urinilmaydi. Sababni tuzatib, Play paytida `ForceRefresh()` ni chaqiring yoki Play'ni qayta boshlang. |
| Gizmos ko'rinmayapti | Scene view'da **Gizmos** tugmasi yoqilganini tekshiring; `Draw Debug Gizmos` yoqilgan bo'lsin. Tahrir rejimida to'r oq-kulrang ko'rinadi, Play rejimida ranglanadi. |
| Debug paneli ko'rinmayapti | `Show Debug Overlay` yoqilganini va sahnada kamera borligini tekshiring. |
| `Pool` soni o'smayapti | Pool faqat bir xil prefab/placeholder qayta ishlatilganda to'ladi; `maxPooledPerVariant` dan oshgan obyektlar yo'q qilinadi. Bu normal. |

---

## 12. Play rejimidagi qo'lda tekshirish ro'yxati

- [ ] Console'da kompilyatsiya xatosi yo'q.
- [ ] `[ChunkManager] Tayyor: Guliston | 3000 m x 3000 m | chunk 500 m | to'r 6 x 6 (36 chunk) | ko'rinish 800 m = 2 halqa.` logi chiqdi.
- [ ] Play boshlanganda `Player` `(0, 1, 0)` da: `Player chunk: (3, 3)`, `Yuklangan: 25`, `Xato: 0`.
- [ ] Mini-xaritada 25 yashil, 11 kulrang katak; joriy katak oq ramka bilan ajratilgan.
- [ ] Placeholder plitalar ko'rinadi, orasida tirqish bor, ranglar almashadi.
- [ ] `Player` ni `(1300, 1, 1300)` ga surganda: `(5, 5)`, `Yuklangan: 9`; ortiqcha chunklar bo'shatiladi.
- [ ] `Player` ni `(1300, 1, -1300)` ga surganda yangi chunklar yuklanadi, eskilari bo'shatiladi; pool hisoblagichi o'zgaradi.
- [ ] `Player` ni `(0, 1, 0)` ga qaytarganda yana 25 chunk yuklanadi va xato bo'lmaydi.
- [ ] `World/Chunks/chunk_3_3.prefab` qo'yilgach, `chunk_3_3` placeholder o'rniga prefab bilan yuklanadi.
- [ ] Play'dan chiqqach sahnada runtime `[Chunks]` / `[ChunkPool]` obyektlari qolmaydi (sahnani Play paytida saqlamang).
