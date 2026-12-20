# Guliston RP — Arxitektura hujjati

## 1. Maqsad va ko'lam

**Guliston RP** — GTA uslubidagi mobil 3D open-world RP o'yini. U O'zbekistonning Sirdaryo viloyati markazi — Guliston shahri atmosferasini aks ettiradi.

Hozirgi bosqichda **1-, 2-, 3-, 4- va 5-bosqich** bajarilgan:

- **1-bosqich:** modulli loyiha tuzilmasi, papka arxitekturasi va hujjatlar.
- **2-bosqich:** 3 km x 3 km dunyoni 500 m x 500 m sektorlarga (36 chunk) bo'lib streaming qilish tizimi.
- **3-bosqich:** uchinchi shaxs player controller, uchinchi shaxs kamera, uGUI mobil boshqaruv, interaksiya tizimi va mashinaga minish/tushish (`Docs/PLAYER_CONTROLLER.md`).
- **4-bosqich:** mashina boshqaruvi (`VehicleController`), transport kirishi (`VehicleInputReader`), yo'lovchi o'rni va transport streaming'i (`VehicleStreamingAnchor`) (`Docs/VEHICLE.md`).
- **5-bosqich:** pul va inventar (`PlayerWallet`, `Inventory`), do'kon va xizmat stansiyalari (`ShopInteractable`, `FuelStationInteractable`, `RepairStationInteractable`, `NpcDialogueInteractable`), HUD/Toast/ShopView, `SaveSystem`, `Assets/Data/Items` va `Assets/Data/Places` kataloglari (`Docs/UI_AND_ECONOMY.md`).

Keyingi bosqich (6-bosqich): chunk prefablari, LOD, Occlusion Culling, Texture Atlas, GPU Instancing va 60 FPS optimizatsiya. Bu modullar uchun papkalar va interfeyslar tayyor.

### Texnik qarorlar

| Mavzu | Qaror |
|---|---|
| Dvigatel | Unity 3D, Universal Render Pipeline (URP) |
| Mo'ljallangan Unity versiyasi | 2022.3.59f1 LTS, URP 14.0.11 (`Packages/manifest.json`) |
| Til | C# (tashqi paketlarsiz, faqat Unity ichki API'lari) |
| Platformalar | Android (API 24+) va iOS |
| Maqsadli kadr tezligi | O'rta darajadagi telefonlarda 60 FPS (keyingi bosqichlarda o'lchanadi va sozlanadi) |
| Dunyo | 3000 m x 3000 m, tekis, markazi (0; 0) |
| Chunk | 500 m x 500 m, 6 x 6 = 36 ta |
| Konfiguratsiya | `Assets/Resources/World/guliston_world.json` (JsonUtility) + `Docs/CHUNK_MAP.md` jadvali |
| Kontent manbasi | `Resources` prefab (async) yoki additive sahna; prefab bo'lmasa — placeholder |
| Pooling | Prefab/placeholder ildizlari uchun `ChunkPool` (Unity `ObjectPool` emas, o'z pooli) |
| Boshqaruv | Eski Input Manager (`UnityEngine.Input`) + uGUI pointer eventlari; yangi Input System paketi ishlatilmaydi |
| UI | uGUI (`com.unity.ugui` 1.0.0), tashqi paketsiz |

> Muhim: ushbu loyiha tayyorlangan muhitda Unity Editor o'rnatilmagan. Skriptlar C# kompilyatorida Unity API stub'lari bilan kompilyatsiya qilingan; grid/JSON mantiqi, `PlayerStats`, `TouchButton`, `TouchLookArea` va 4-bosqich mantiq testlari (yoqilg'i, tezlik, shikastlanish, rul, haydash rejimlari, transport kirishi, yo'lovchi o'rni) test qilingan. Unity'dagi haqiqiy Play rejimi va `WheelCollider` fizikasi sinalmagan; tekshirish ro'yxatlari `Docs/SETUP.md`, `Docs/PLAYER_CONTROLLER.md` va `Docs/VEHICLE.md` da berilgan.

---

## 2. `Assets/` papka daraxti

Har bir papka **nima uchun** kerakligi izohda ko'rsatilgan. Bo'sh papkalar kelajakdagi kontent uchun joy; ular Git'da `.gitkeep` bilan saqlanadi. Unity `.meta` fayllarini loyiha birinchi marta ochilganda o'zi yaratadi.

```text
Assets/
├── Art/                                      # Barcha grafik xom ashyolar (model, tekstura, material, animatsiya)
│   ├── Animations/                           # Animatsiya kliplari va Animator Controller'lar
│   │   ├── Characters/                       # Piyoda, NPC va hayvonlar animatsiyalari
│   │   └── Vehicles/                         # Eshik, g'ildirak, avariya va boshqa transport animatsiyalari
│   ├── Fonts/                                # UI va dunyo uchun shriftlar (lotin/kirill)
│   ├── Materials/                            # URP materiallari
│   │   ├── Buildings/                        # Bino materiallari (atlas teksturalariga bog'langan)
│   │   ├── Environment/                      # Yo'l, tuproq, bog', suv va osmon materiallari
│   │   ├── Props/                            # Kichik obyektlar: skameyka, chiroq, konteyner
│   │   └── Vehicles/                         # Transport materiallari
│   ├── Models/                               # Xom 3D modellar (FBX/glTF manbalari)
│   │   ├── Buildings/                        # Bino modullari, turkumlar bo'yicha
│   │   │   ├── Civic/                        # Hokimlik, markaziy maydon, YPX, haykal, fontan
│   │   │   ├── Commercial/                   # Do'konlar, minimarket, avtosalon, savdo markazi
│   │   │   ├── Culture/                      # Drama teatri, kutubxona, o'lkashunoslik muzeyi
│   │   │   ├── Education/                    # Maktablar, universitet
│   │   │   ├── Healthcare/                   # Shifoxona va shoshilinch yordam binolari
│   │   │   ├── Industrial/                   # Omborlar, ishlab chiqarish sexi
│   │   │   ├── Market/                       # Markaziy bozor rastalari (osh, somsa, lag'mon, sabzavot)
│   │   │   ├── Parks/                        # Gulistonland, do'stlik bog'i, mahalla bog'lari
│   │   │   ├── Residential/                  # 4-5 qavatli mahalla uylari
│   │   │   ├── Service/                      # Zapravka, avtoservis, avtoyuvish
│   │   │   └── Transport/                    # Avtovokzal binosi, perronlari, turargohi
│   │   ├── Characters/                       # O'yinchi va NPC modellari (keyingi bosqich)
│   │   ├── Nature/                           # Daraxt, buta, gul, tosh modellari
│   │   ├── Props/                            # Ko'cha jihozlari, savdo rastalari, reklama taxtalari
│   │   ├── Terrain/                          # Yer usti, yo'l, bordür, ko'prik bo'laklari
│   │   └── Vehicles/                         # Avtomobil, avtobus va boshqa transport modellari
│   ├── Shaders/                              # Maxsus URP shader'lari (masalan, mobil optimallashtirilgan)
│   ├── Textures/                             # Teksturalar
│   │   ├── Atlases/                          # Umumiy atlaslar (bino, prop, transport uchun bitta material)
│   │   ├── Buildings/                        # Alohida bino teksturalari (atlasga qadar)
│   │   ├── Environment/                      # Yo'l, tuproq, o't, osmon teksturalari
│   │   ├── Props/                            # Kichik obyekt teksturalari
│   │   ├── UI/                               # UI uchun tekstura va fonlar
│   │   └── Vehicles/                         # Transport teksturalari
│   └── UI/                                   # UI grafikasi
│       ├── Icons/                            # Minimap, inventar, telefon, do'kon ikonkalari
│       └── Sprites/                          # Tugmalar, panellar, 9-slice elementlar
├── Data/                                     # ScriptableObject/JSON ma'lumotlari (kod emas)
│   ├── Audio/                                # Audio mixer va tovush konfiguratsiyalari
│   ├── Dialogue/                             # NPC dialoglari va missiya matnlari
│   ├── Items/                                # Oziq-ovqat, kiyim, telefon va boshqa buyumlar
│   ├── Missions/                             # Topshiriq va skriptli vaziyatlar ma'lumoti
│   ├── Places/                               # Do'kon, xizmat va boshqa joylar katalogi (keyingi bosqich)
│   ├── Vehicles/                             # Transport parametrlari (tezlik, bak, narx)
│   └── World/                                # Dunyo darajasidagi sozlamalar (masalan, ob-havo, spawn)
├── Prefabs/                                  # Modulli, qayta ishlatiladigan tayyor obyektlar
│   ├── AI/                                   # NPC, haydovchi va yo'lovchi prefablari (keyingi bosqich)
│   ├── Chunks/                               # Chunk tayyorlash shablonlari (bo'sh chunk, yorug'lik rig'i)
│   ├── Civic/                                # Hokimlik, maydon, YPX, haykal prefablari
│   ├── Commercial/                           # Do'kon, minimarket, avtosalon, savdo markazi prefablari
│   ├── Culture/                              # Teatr, kutubxona, muzey prefablari
│   ├── Education/                            # Maktab va universitet prefablari
│   ├── Food/                                 # Choyxona va kafe prefablari
│   ├── Healthcare/                           # Shifoxona prefablari
│   ├── Industrial/                           # Ombor va ishlab chiqarish prefablari
│   ├── Market/                               # Bozor rastalari va darvozasi prefablari
│   ├── Parks/                                # Gulistonland, do'stlik bog'i va boshqa bog' prefablari
│   ├── Player/                               # O'yinchi prefabi (3-bosqich qo'llanmasi bo'yicha yig'iladi)
│   ├── Props/                                # Ko'cha jihozlari va muhit prefablari
│   ├── Residential/                          # Mahalla uylari va hovlilari prefablari
│   ├── Service/                              # Zapravka, avtoservis, avtoyuvish prefablari
│   ├── Transport/                            # Avtovokzal prefablari
│   ├── UI/                                   # HUD, menyu, do'kon oynalari prefablari (keyingi bosqich)
│   ├── VFX/                                  # Chang, tutun, olov, chiroq effektlari
│   └── Vehicles/                             # Transport prefablari
├── Resources/                                # Build vaqtida nomi bo'yicha yuklanadigan resurslar
│   └── World/
│       ├── guliston_world.json               # 36 chunk: koordinata, prefabPath, prefablar, joylar
│       └── Chunks/                           # Runtime yuklanadigan tayyor chunk prefablari: chunk_X_Z.prefab
├── Scenes/                                   # Unity sahnalari
│   ├── Bootstrap/                            # Ilova ishga tushadigan boshlang'ich sahna (keyingi bosqich)
│   ├── Main/                                 # Asosiy menyu/server sahnasi (keyingi bosqich)
│   ├── Streamed/                             # Additive chunk sahnalari (ixtiyoriy streaming rejimi)
│   └── Test/                                 # Streaming va boshqa sinov sahnalari
├── Scripts/                                  # Barcha C# kodlar
│   ├── AI/                                   # NPC, yo'l harakati va politsiya AI (keyingi bosqich)
│   ├── Audio/                                # Radio, muhit va effekt tovushlari boshqaruvi
│   ├── Core/                                 # GameBootstrap, servis reyestri, global hodisalar, sozlamalar
│   ├── Data/                                 # Runtime ma'lumot modellari va yuklagichlar
│   ├── Editor/                               # Faqat Unity Editor'da ishlaydigan vositalar (validator, generatorlar)
│   ├── Interaction/                          # 3-bosqich: IInteractable, InteractionRegistry, InteractableBehaviour
│   ├── Player/                               # 3-bosqich: PlayerController, ThirdPersonCamera, PlayerInputReader, PlayerInteractor, PlayerStats; inventar keyingi bosqichda
│   ├── Save/                                 # Saqlash/yuklash tizimi (keyingi bosqich)
│   ├── UI/                                   # 3-bosqich: InteractionPromptView; HUD, minimap, telefon, do'kon interfeysi keyingi bosqichda
│   │   └── Controls/                         # 3-bosqich: VirtualJoystick, TouchButton, TouchLookArea (uGUI sensor boshqaruvi)
│   ├── Vehicles/                             # 4-bosqich: VehicleController, VehicleInputReader, VehicleStreamingAnchor, VehicleEnterExit, VehicleSeat, interfeyslar
│   ├── World/                                # Dunyo tizimlari
│   │   ├── Locations/                        # Joylar (do'kon, politsiya, shifoxona) xizmatlari
│   │   ├── Spawning/                         # NPC, transport va buyumlar spawner'lari
│   │   └── Streaming/                        # 2-bosqich: chunk streaming tizimi (tayyor)
├── Settings/                                 # URP, sifat va input sozlamalari
│   ├── Input/                                # Input Action asset'lari (keyingi bosqichda kerak bo'lsa)
│   ├── Quality/                              # Sifat darajalari: Low (o'rta telefon), Medium, High
│   └── Rendering/                            # Render pipeline asset'lari va renderer'lar
│       ├── Materials/                        # Render pipeline uchun umumiy materiallar
│       └── Shaders/                          # Render pipeline sozlamalari bilan bog'liq shader'lar
├── Tests/                                    # Avtomatik testlar (keyingi bosqichlarda to'ldiriladi)
│   ├── EditMode/                             # Tahrir rejimi testlari (grid, konfiguratsiya validatsiyasi)
│   └── PlayMode/                             # Play rejimi testlari (streaming, pooling)
└── ThirdParty/                               # Litsenziyali tashqi assetlar va plaginlar (hozir bo'sh)
```

### Hozirgi bosqichda yaratilgan fayllar

```text
Assets/Scripts/World/Streaming/
├── ChunkManager.cs              # Asosiy boshqaruvchi: Inspector, navbat, async yuklash, pool, debug
├── ChunkMapConfig.cs            # JSON modellari, yuklagich va validator
├── ChunkState.cs                # Chunk holatlari ro'yxati (enum)
├── ChunkRuntime.cs              # Bitta chunkning ish vaqti ma'lumoti
├── ChunkPool.cs                 # Prefab/placeholder ildizlari uchun object pool
├── PlaceholderChunkFactory.cs   # Prefab bo'lmaganda oddiy yer usti kubigi
└── WorldGrid.cs                 # 3000 m -> 6x6 to'r matematikasi
Assets/Scripts/Interaction/
├── IInteractable.cs             # Interaktiv obyekt interfeysi
├── InteractionRegistry.cs       # Faol interaktivlar ro'yxati
└── InteractableBehaviour.cs     # IInteractable asosi (OnEnable/OnDisable ro'yxat bilan)
Assets/Scripts/Player/
├── PlayerController.cs          # Harakat, stamina, sakrash, Animator, mashina rejimi, ChunkManager ulanishi
├── ThirdPersonCamera.cs         # Orbital kamera, zoom, SphereCast kolleksiyasi, mashina rejimi
├── PlayerInputReader.cs         # uGUI + klaviatura/sichqoncha kirishi
├── PlayerInteractor.cs          # Eng yaqin interaktiv nishon
├── PlayerStats.cs               # HP, stamina, eventlar
└── PlayerAnimationParameters.cs # Animator parametr nomlari/hash'lari
Assets/Scripts/Vehicles/
├── VehicleController.cs         # Rigidbody + WheelCollider: motor, rul, tormoz, yoqilg'i, HP, eventlar
├── VehicleInputReader.cs        # Transport kirishi: sensorli tugmalar, joystick, klaviatura zaxirasi
├── VehicleStreamingAnchor.cs    # Chunk aniqlash, holatni saqlash/tiklash, streaming targetini almashtirish
├── IVehicleController.cs        # Mashina boshqaruvi va minish/tushish orasidagi interfeys
├── IVehicleInteractable.cs      # Minish/tushish interfeysi (haydovchi + yo'lovchi)
├── VehicleSeat.cs               # O'rindiq (Driver/Passenger)
└── VehicleEnterExit.cs          # Mashinaga minish/tushish komponenti (haydovchi + yo'lovchilar)
Assets/Scripts/UI/
├── InteractionPromptView.cs     # Prompt + dunyo markeri
└── Controls/
    ├── VirtualJoystick.cs       # Virtual joystick
    ├── TouchButton.cs           # Sensorli tugma
    └── TouchLookArea.cs         # Burish + pinch zoom maydoni
Assets/Resources/World/guliston_world.json   # 36 chunk konfiguratsiyasi (generator yaratadi)
Tools/generate_world_layout.py               # JSON va CHUNK_MAP.md generatori
Docs/ARCHITECTURE.md, Docs/SETUP.md, Docs/CHUNK_MAP.md, Docs/PLAYER_CONTROLLER.md, Docs/VEHICLE.md, README.md
Packages/manifest.json, ProjectSettings/ProjectVersion.txt, .gitignore
```

---

## 3. Modul chegaralari va keyingi bosqichlar uchun joy

- **Namespace qoidasi:** `Guliston.Core`, `Guliston.Player`, `Guliston.Vehicles`, `Guliston.Interaction`, `Guliston.World.Streaming`, `Guliston.World.Spawning`, `Guliston.World.Locations`, `Guliston.UI`, `Guliston.UI.Controls`, `Guliston.Data`, `Guliston.Economy`, `Guliston.Save`.
- **Streaming moduli mustaqil:** u Player, Vehicles, UI yoki boshqa modullarga bog'lanmaydi. Faqat `UnityEngine` va `UnityEngine.SceneManagement` ishlatadi.
- **Boshqa modullar streaming'ga bir tomonlama bog'lanadi:** ular `ChunkManager` ning ochiq API'si va hodisalari orqali chunk holatini biladi. Masalan, keyingi bosqichdagi spawner `ChunkLoaded` hodisasini tinglab, shu chunkdagi joylarga NPC yoki transport qo'yishi mumkin.
- **Joylashuv ma'lumoti:** `ChunkRuntime.Config.places` massivida har bir joyning nomi, turi (`type`) va dunyo koordinatasi bor. Bu ma'lumot hozir yuklanadi, lekin hali hech qanday tizim tomonidan ishlatilmaydi — bu keyingi bosqichlar uchun tayyor poydevor.
- **Player va interaksiya moduli (3-bosqich):** batafsil tavsif [`Docs/PLAYER_CONTROLLER.md`](PLAYER_CONTROLLER.md) da. `PlayerController` harakat, stamina va Animator bilan ishlaydi; kamera `ThirdPersonCamera` (`LateUpdate`); kirish `PlayerInputReader` (-200); nishon tanlash `PlayerInteractor` (-150); `VehicleEnterExit` esa `IInteractable` va `IVehicleInteractable` orqali ishlaydi (haydovchi va yo'lovchi o'rinlari) va `IVehicleController` bilan ixtiyoriy bog'lanadi. Streaming moduliga bu modullar faqat `ChunkManager.SetPlayer()` orqali murojaat qiladi.
- **Transport moduli (4-bosqich):** batafsil tavsif [`Docs/VEHICLE.md`](VEHICLE.md) da. `VehicleController` `FixedUpdate` da WheelCollider fizikasini boshqaradi va `IVehicleController` ni amalga oshiradi; `VehicleInputReader` transport tugmalari/joystick va klaviatura zaxirasini o'qiydi; `VehicleStreamingAnchor` mashinaning chunkini aniqlaydi, chunk unload/load da holatni saqlaydi/tiklaydi va mashinada odam bo'lganda streaming targetini mashinaga almashtiradi. Streaming moduliga bu modul `ChunkLoaded`/`ChunkUnloaded`, `SetPlayer()` va `GetChunkAtWorldPosition()` orqali murojaat qiladi; `ChunkManager` ga faqat `StreamingTarget` o'qish property si qo'shilgan.
- **Boshqaruv obyektlari:** `PlayerController.Start()` sahnadagi `ChunkManager` ni topib, `SetPlayer(transform)` ni avtomatik chaqiradi (yoki Inspector'dagi havoladan foydalanadi). Keyingi bosqichlarda `Assets/Scripts/Core/GameBootstrap.cs` kabi skriptlar qo'shilib, saqlash/yuklash va global xizmatlarni boshqaradi.

---

## 4. Streaming arxitekturasi

### 4.1. Koordinata tizimi

- Dunyo markazi — `(0; 0; 0)`. Janubi-g'arbiy burchak — `(-1500; 0; -1500)`, shimoli-sharqiy burchak — `(+1500; 0; +1500)`.
- `gx` — g'arbdan sharqqa `0..5`, `gz` — janubdan shimolga `0..5`.
- Chunk ID: `chunk_<gx>_<gz>` (masalan, `chunk_3_3` — markaziy maydon).
- Chunk burchagi (pivot): `originX = -1500 + gx * 500`, `originZ = -1500 + gz * 500`.
- Chunk markazi: `origin + (250; 0; 250)`.
- Barcha hisob-kitoblar `worldRoot` ning mahalliy fazosida bajariladi. `worldRoot` siljishi yoki Y o'qi atrofida aylanishi mumkin; masshtabi `1` bo'lishi kerak.

`WorldGrid` sinfi quyidagilarni beradi: `WorldSize`, `ChunkSize`, `Width`, `Height`, `ChunkCount`, `Origin`, `Center`, `IsInside`, `ToIndex`, `FromIndex`, `GetChunkOrigin`, `GetChunkCenter`, `WorldToChunk`, `Clamp`, `ChebyshevDistance`.

### 4.2. Komponentlar o'rtasidagi bog'lanish

```text
ChunkManager (MonoBehaviour, Inspector)
   ├── WorldGrid                  -> to'r matematikasi (36 katak)
   ├── ChunkMapConfigLoader       -> Resources/World/guliston_world.json yoki Inspector'dagi TextAsset
   ├── ChunkMapConfigValidator    -> JSON va Inspector qiymatlarini solishtiradi (ogohlantirish)
   ├── List<ChunkRuntime>         -> har bir chunk uchun holat, instance, xato, hisoblagichlar
   ├── Queue<int> _loadQueue      -> yuklash navbati (kadr bo'yicha cheklangan)
   ├── ChunkPool                  -> bo'shatilgan prefab/placeholder ildizlarini saqlaydi
   ├── PlaceholderChunkFactory    -> prefab yo'q bo'lsa ikki rangli yer usti plitasi
   └── [Chunks], [ChunkPool]      -> worldRoot ostidagi ishchi konteynerlar
```

`ChunkMapConfig.cs` tarkibida: `PlaceConfig`, `ChunkConfig`, `ChunkMapConfig`, `ChunkMapConfigLoader`, `ChunkMapConfigValidator`.

### 4.3. Holatlar (state machine)

| Holat | Ma'nosi | Qanday o'tadi |
|---|---|---|
| `Unloaded` | Chunk faol emas; prefab/placeholder poolda yoki umuman yaratilmagan | Yuklash radiusiga kirsa -> `Queued` |
| `Queued` | Navbatda | Navbat kelganda -> `Loading`; radiusdan chiqsa -> `Unloaded` |
| `Loading` | Coroutine yuklamoqda | Muvaffaqiyat -> `Loaded`; xato -> `Failed` |
| `Loaded` | Kontent faol | Saqlash radiusidan chiqsa -> `Unloading` (sahna) yoki darhol `Unloaded` (prefab) |
| `Unloading` | Additive sahna yopilmoqda | `UnloadSceneAsync` tugagach -> `Unloaded` |
| `Failed` | Yuklash xatosi (`LastError` sababi bor) | `ForceRefresh()` yoki qayta urinish -> `Queued` |

### 4.4. Yuklash va bo'shatish qoidalari

1. Har kadrda o'yinchi (yoki kuzatilayotgan transform) joyi `worldRoot` ning mahalliy fazosiga o'tkaziladi va chunk koordinatasi topiladi. O'yinchi xaritadan tashqarida bo'lsa, koordinata eng yaqin chekka chunkka `Clamp` qilinadi.
2. O'yinchi boshqa chunkka o'tganda (yoki `ForceRefresh()` chaqirilganda) kerakli chunklar to'plami qayta hisoblanadi.
3. **Yuklash radiusi (halqalarda):** `ViewRadiusChunks = ceil(viewDistanceMeters / chunkSize)`.
   - 3000 m / 500 m = 6x6.
   - Standart `viewDistanceMeters = 800` -> `ceil(800 / 500) = 2` halqa.
   - Chunk yuklanadi, agar uning joriy chunkdan **Chebyshev masofasi** `<= ViewRadiusChunks` bo'lsa.
4. **Saqlash radiusi:** `UnloadRadiusChunks = ViewRadiusChunks + unloadMarginChunks` (standart `+0`).
   - Yuklangan chunk saqlash radiusidan chiqsa, bo'shatiladi.
   - `unloadMarginChunks > 0` chegara oldida chunklarning tez-tez yuklanib-bo'shatilishini (thrashing) kamaytiradi.
5. Markazda (chunk `3_3`) 2 halqa = **5 x 5 = 25 chunk** yuklanadi. Burchakda (masalan, `0_0`) 2 halqa = **3 x 3 = 9 chunk**. Qolgan chunklar `Unloaded` holatda qoladi.
6. Yuklashlar navbat orqali boradi:
   - Bir kadrda ko'pi bilan `maxLoadsStartedPerFrame` ta yuklash boshlanadi (standart 2).
   - Bir vaqtda ko'pi bilan `maxConcurrentLoads` ta yuklash faol bo'ladi (standart 4).
   - Yuklash davomida o'yinchi uzoqlashib ketsa, chunk `CancelRequested` bilan belgilanadi va yuklash tugagach darhol bo'shatiladi. Agar o'yinchi yuklash tugaguncha radiusga qaytib kelsa, bekor qilish belgisi olib tashlanadi.
7. **Bo'shatish:** prefab yoki placeholder ildizi `ChunkPool` ga qaytariladi (pool to'lsa yo'q qilinadi); additive sahna `UnloadSceneAsync` bilan yopiladi. Prefab chunklar uchun bu amal sinxron, sahna uchun coroutine orqali bo'ladi.
8. Bo'shatilgandan keyin `_needsRefresh` o'rnatiladi: keyingi kadrda chunk qayta kerak bo'lib qolsa (masalan, o'yinchi orqaga qaytsa), u yana navbatga qo'yiladi.

### 4.5. Kontent manbalari (ustuvorlik tartibida)

1. **Additive sahna** — `ChunkConfig.sceneName` bo'sh emas bo'lsa:
   - `Application.CanStreamedLevelBeLoaded(sceneName)` tekshiriladi.
   - `SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive)` bilan yuklanadi.
   - Sahna Build Settings ro'yxatida bo'lishi shart. Sahna obyektlari **absolyut dunyo koordinatasida** joylashgan bo'lishi kerak (chunki ular `[Chunks]` ostiga o'rnatilmaydi).
   - Bo'shatish: `SceneManager.UnloadSceneAsync(scene)`.
   - Sahnalar pool qilinmaydi.
2. **Resources prefab** — `ChunkConfig.prefabPath` bo'sh emas bo'lsa:
   - `prefabPath = "World/Chunks/chunk_3_3"` -> `Assets/Resources/World/Chunks/chunk_3_3.prefab`.
   - `useAsyncLoading = true` bo'lsa `Resources.LoadAsync<GameObject>` ishlatiladi, aks holda `Resources.Load<GameObject>`.
   - Prefab `[Chunks]` ostiga qo'yiladi, `localPosition = chunk origin`, `localRotation = identity`, `localScale = one`.
   - Prefab pivot nuqtasi chunk burchagida bo'lishi shart.
3. **Placeholder** — prefab topilmasa yoki `prefabPath` bo'sh bo'lsa va `generatePlaceholderWhenMissing = true` bo'lsa:
   - 500 m x 500 m o'lchamli, 0.5 m qalinlikdagi plita yaratiladi. Yuqori yuzasi `y = 0` da.
   - Qo'shni chunklar orasida 2 m tirqish qoldiriladi (debug uchun qulay).
   - Ikki rangli (qumli/yashil) umumiy material ishlatiladi; materiallar `PlaceholderChunkFactory` tomonidan bir marta yaratiladi.
   - Placeholder ham pool qilinadi (`PoolKey = "__placeholder_chunk__"`).

Agar `sceneName` band bo'lsa, `prefabPath` e'tiborga olinmaydi (validator buni ogohlantiradi). Sahna yuklanmasa, placeholder **ishlatilmaydi** — chunk `Failed` holatiga o'tadi.

### 4.6. Object pooling

- `ChunkPool` — kalit bo'yicha `Stack<GameObject>` to'plami. Kalit: prefab yo'li yoki placeholder kaliti.
- Pool ildizi — `[ChunkPool]` (worldRoot ostida). Pooldagi obyektlar `SetActive(false)` va masshtab/koordinatasi neytrallangan holda turadi.
- `TryRent(key, parent, out instance)`: mos obyekt bo'lsa, uni `[Chunks]` ostiga olib keladi, faollashtiradi va qaytaradi.
- `Return(key, instance)`: pool to'lgan bo'lsa yoki pooling o'chirilgan bo'lsa, obyektni yo'q qiladi (`Destroy`). Aks holda o'chiradi va stackga qo'yadi.
- `maxPooledPerVariant` (standart 3) — bitta kalit uchun ko'pi bilan saqlanadigan obyektlar soni.
- Pool prefabning ichki tuzilishini o'zgartirmaydi: `PreparePrefabInstance` faqat ildiz transformini joyiga qo'yadi. Shuning uchun bitta prefab qayta ishlatilganda uning ichki holati oldingi chunkdan qolmasligi uchun prefablar "toza holatda" (state'siz) bo'lishi kerak. Dinamik holatli obyektlar (eshiklar, do'konlar) keyingi bosqichda `ChunkLoaded` / `ChunkUnloaded` hodisalari orqali o'z holatini tiklaydi yoki tozalaydi.

### 4.7. JSON konfiguratsiya sxemasi

Fayl: `Assets/Resources/World/guliston_world.json` (generator yozadi, qo'lda tahrirlash tavsiya etilmaydi).

```json
{
  "worldName": "Guliston",
  "version": 1,
  "worldSizeMeters": 3000,
  "chunkSizeMeters": 500,
  "gridWidth": 6,
  "gridHeight": 6,
  "originX": -1500,
  "originZ": -1500,
  "chunks": [
    {
      "id": "chunk_3_3",
      "gridX": 3,
      "gridZ": 3,
      "originX": 0,
      "originZ": 0,
      "centerX": 250,
      "centerZ": 250,
      "district": "Markaziy maydon",
      "enabled": true,
      "prefabPath": "World/Chunks/chunk_3_3",
      "sceneName": "",
      "prefabs": [
        "Civic/markaziy_maydon",
        "Civic/markaziy_fontan",
        "Civic/amir_temur_haykali",
        "Food/kafe_markaziy",
        "Residential/mahalla_5qavat_A"
      ],
      "places": [
        { "name": "Markaziy maydon", "type": "markaziy_maydon", "x": 250, "z": 250 }
      ]
    }
  ]
}
```

- `prefabs` — shu chunk prefabiga yig'iladigan **modulli prefablar ro'yxati**. Modul prefablari `Assets/Prefabs/<Turkum>/<nom>.prefab` da yashaydi. Hozir bu ro'yxat runtime'da yuklanmaydi (chunk prefabi o'zi tayyor bo'ladi); u hujjat, validator va keyingi vositalar (masalan, chunk prefabini avtomatik yig'uvchi editor skripti) uchun xizmat qiladi.
- Chunkni additive sahna orqali yuklash uchun generator ichidagi `SCENE_CHUNKS` lug'atiga `(gx, gz): "sahna_nomi"` qo'shiladi; shunda `sceneName` to'ladi, `prefabPath` bo'shaydi.
- `places` — chunkdagi joylar: nom, tur (`type`) va dunyo koordinatasi `(x; z)`. 115 ta joy generator tomonidan tekshirilgan: har biri o'z chunk chegarasi ichida.
- `enabled`: `false` qilinsa, chunk hech qachon yuklanmaydi (debug xaritasida qora katak bo'lib ko'rinadi).
- JSON o'lchamlari Inspector qiymatlaridan farq qilsa, `ChunkMapConfigValidator` ogohlantiradi; hisob-kitobda **Inspector qiymatlari** ustun turadi. O'lchamni o'zgartirsangiz, JSON generatoridagi `WORLD_SIZE`/`CHUNK_SIZE` ni ham yangilang.

To'liq 36 chunk jadvali, prefablar ro'yxati va joylar koordinatalari: [`Docs/CHUNK_MAP.md`](CHUNK_MAP.md).

### 4.8. Ochiq API (keyingi bosqichlar uchun)

```csharp
// Streaming boshqaruvchisi
IReadOnlyList<ChunkRuntime> Chunks { get; }
WorldGrid Grid { get; }
ChunkMapConfig Config { get; }
bool IsInitialized { get; }
GridPosition CurrentChunk { get; }
ChunkRuntime CurrentChunkRuntime { get; }
int ViewRadiusChunks { get; }
int UnloadRadiusChunks { get; }
int LoadedChunkCount / QueuedChunkCount / LoadingChunkCount / UnloadingChunkCount / FailedChunkCount { get; }
int ActiveLoadCount / PooledChunkCount { get; }

event Action<ChunkRuntime> ChunkLoaded;
event Action<ChunkRuntime> ChunkUnloaded;

Transform StreamingTarget { get; }                      // Hozir kuzatilayotgan transform (Player yoki mashina)
void SetPlayer(Transform newPlayer);                    // O'yinchi prefabi ulanganda / targetni almashtirish
void ForceRefresh();                                    // Holatni qayta hisoblash, xatolarni qayta urinish
bool TryGetChunk(GridPosition position, out ChunkRuntime chunk);
ChunkRuntime GetChunkAtWorldPosition(Vector3 worldPosition);
bool IsWorldPositionLoaded(Vector3 worldPosition);       // Spawn/teleport oldidan tekshirish
```

`ChunkRuntime` maydonlari: `Config`, `GridPosition`, `Index`, `State`, `Instance`, `LoadedScene`, `HasLoadedScene`, `IsFromPool`, `PoolKey`, `SourceLabel`, `LastError`, `CancelRequested`, `LoadCount`, `UnloadCount`, `Enabled`, `IsLoaded`, `IsBusy`.

3-bosqichdagi `PlayerController.Start()` `SetPlayer(transform)` ni avtomatik chaqiradi (yoki Inspector'dagi `Chunk Manager` havolasi orqali). 4-bosqichda `VehicleStreamingAnchor` haydovchi yoki yo'lovchi o'tirganda `ChunkManager.SetPlayer(mashina transformi)` ni chaqiradi (streaming targeti mashina bo'ladi), barcha o'rindiqlar bo'shaganda oldingi targetni (odatda `Player`) tiklaydi. `StreamingTarget` property i aynan shu oldingi targetni eslab qolish uchun qo'shilgan; boshqa streaming o'zgarishi yo'q.

### 4.9. Debug vositalari

- **OnGUI paneli** (`showDebugOverlay = true`): yuqori chap burchakda dunyo parametrlari, joriy chunk, radius, holatlar bo'yicha hisoblagichlar, 6 x 6 mini-xarita va legenda. Mini-xaritada yuqori qator — shimol, chap ustun — g'arb; joriy chunk oq ramka bilan ajratiladi.
- **Gizmos** (`drawDebugGizmos = true`): Scene view'da har bir chunk chegarasi holatiga qarab ranglanadi (yuklangan — yashil, navbatda — to'q sariq, yuklanmoqda — sariq, bo'shatilmoqda — qizil, xato — binafsha, yuklanmagan — kulrang). Joriy chunk oq, yuklash maydoni chegarasi moviy to'rtburchak bilan ko'rsatiladi. Tahrir rejimida to'r oq-kulrang ko'rinadi.
- **Loglar:** `logChunkEvents = true` bo'lsa har bir yuklash/bo'shatish Console'ga yoziladi. Ogohlantirishlar `[ChunkManager]` prefiksi bilan chiqadi.

---

## 5. Optimizatsiya rejasi va hozirgi holati

### 5.1. Hozir amalda bo'lgan narsalar

| Mexanizm | Holat | Izoh |
|---|---|---|
| World Streaming / Chunk loading | Tayyor | 36 sektor, 2 halqa radiusi, kadr bo'yicha cheklangan navbat |
| Async yuklash | Tayyor | `Resources.LoadAsync`, `LoadSceneAsync`, `UnloadSceneAsync` |
| Object Pooling | Tayyor | Prefab/placeholder ildizlari uchun `ChunkPool` |
| LOD | Poydevor tayyor | Papka tuzilmasi va chunk prefabi qoidalari; real modellar bilan keyingi bosqichda sozlanadi |
| Occlusion Culling | Poydevor tayyor | `Assets/Settings/Rendering` va `Scenes/Streamed`; bake real geometriya bilan keyingi bosqichda |
| Texture Atlas | Poydevor tayyor | `Assets/Art/Textures/Atlases`; materiallar atlasga bog'lanadi |
| GPU Instancing | Poydevor tayyor | Umumiy materiallarda "Enable GPU Instancing"; placeholder 2 ta umumiy material ishlatadi |
| Player controller / kamera / mobil UI | Tayyor (kodi) | `Assets/Scripts/Player`, `Assets/Scripts/UI/Controls`, `Assets/Scripts/UI/InteractionPromptView.cs`; haqiqiy qurilmada sinalmagan |
| Interaksiya va mashinaga minish/tushish | Tayyor (kodi) | `Interaction/*`, `VehicleEnterExit`, `VehicleSeat` (haydovchi + yo'lovchilar); qurilmada sinalmagan |
| Mashina boshqaruvi (4-bosqich) | Tayyor (kodi) | `VehicleController`, `VehicleInputReader`; `FixedUpdate` da WheelCollider; haqiqiy fizika sinalmagan |
| Transport streaming'i | Tayyor (kodi) | `VehicleStreamingAnchor`: chunk unload/load da holatni saqlash/tiklash; `ChunkManager.StreamingTarget` qo'shilgan |
| Debug / profiling | Tayyor | OnGUI + Gizmos (streaming); `Profiler` va Frame Debugger bilan o'lchash keyingi bosqichda |

### 5.2. Chunk prefabini tayyorlash qoidalari (3+ bosqich uchun)

1. **Bitta ildiz:** prefabning bitta ildiz obyekti bo'lsin; uning pivoti chunk burchagida (`originX; 0; originZ`) tursin. Barcha bino, yo'l, prop va kollayderlar shu ildiz ostida bo'lsin.
2. **Faqat kontent:** chunk prefabida `Camera`, `AudioListener`, `EventSystem`, `Canvas` yoki global boshqaruvchi bo'lmasin. Ular Bootstrap sahnasida turadi.
3. **Fayl joyi:** runtime yuklanadigan prefab aynan `Assets/Resources/World/Chunks/chunk_<gx>_<gz>.prefab` bo'lishi kerak. `Assets/Prefabs/Chunks/` esa shablonlar va yig'ish jarayoni uchun ishlatiladi.
4. **LOD:** har bir yirik bino uchun `LODGroup` (`LOD0`, `LOD1`, `LOD2`) qo'yilsin. Chunk prefabining o'zida `LODGroup` bo'lishi shart emas; LOD binolar ichida bo'ladi.
5. **Occlusion:** statik binolar `Static` belgilanadi; har bir chunk uchun occlusion ma'lumotini bake qilish yoki chunkni additive sahna sifatida tayyorlash rejalashtiriladi. Prefab rejimida Unity'ning Occlusion Culling ma'lumotlari sahna bilan bog'lanadi, shuning uchun katta statik geometriya uchun `Scenes/Streamed` varianti tavsiya etiladi.
6. **Materiallar va atlas:** bitta turkumdagi binolar bitta atlas tekstura va bitta URP Lit material ishlatishi maqsadga muvofiq. Materialda **GPU Instancing** yoqilsin. Har bir nusxa uchun alohida material yaratilmasin.
7. **Kollayderlar:** faqat kerakli joyda sodda `BoxCollider`/`MeshCollider`; mayda prop detallari uchun murakkab kollayder ishlatilmasin.
8. **Chiroqlar:** real-time chiroqlar soni cheklansin; ko'p manbalar uchun baked/light probe yoki emissiv materiallar ishlatilsin. Bu mobil 60 FPS uchun muhim.
9. **State'siz prefab:** pooling sababli prefab qayta ishlatilganda ichki holat avtomatik tiklanmaydi. Dinamik holat (eshik, kassa, vazifa) `ChunkLoaded` / `ChunkUnloaded` hodisalarida boshqarilsin.

### 5.3. Keyingi optimizatsiya qadamlari (alohida bosqichda)

- Har bir chunk uchun draw call, triangle va texture xotira byudjetini Profiler/Frame Debugger bilan o'lchash.
- `Quality` sozlamalarida Low/Medium/High profillari; past darajada LOD masofalari va shadow masofasi qisqartiriladi.
- `Resources` dan Addressables'ga o'tish (agar kerak bo'lsa): `ChunkManager.LoadChunkRoutine` ichidagi prefab yuklash qismini almashtirish yetarli; qolgan state machine va pool o'zgarishsiz qoladi.
- `Application.targetFrameRate = 60` va `QualitySettings.vSyncCount` ni Bootstrap skriptida sozlash.
- `ChunkManager` Inspector'da `maxLoadsStartedPerFrame` va `maxConcurrentLoads` ni qurilma kuchiga qarab sozlash.

> Eslatma: ushbu hujjatdagi samaradorlik tavsiyalari o'lchov natijasi emas, balki keyingi bosqich uchun reja. Hozircha hech qanday FPS o'lchovi o'tkazilmagan.

---

## 6. Ma'lumot modeli va keyingi bosqichlar bilan aloqasi

JSON'dagi `places[].type` qiymatlari keyingi tizimlar uchun kalit bo'ladi:

| `type` | Joy | Keyingi tizim |
|---|---|---|
| `markaziy_maydon`, `hokimlik`, `drama_teatri`, `kutubxona`, `muzey` | Madaniyat va boshqaruv markazi | Missiyalar, ekskursiya nuqtalari, telefon xaritasi |
| `gulistonland`, `dostlik_bogi`, `park_kirish`, `attraksion`, `food_kort`, `mahalla_bog_i`, `bog`, `sayilgoh` | Bog' va istirohat joylari | Dam olish, mini-o'yinlar, NPC |
| `bozor`, `osh_rastasi`, `somsa_rastasi`, `lagmon_rastasi`, `sabzavot_qatori` | Markaziy bozor | Oziq-ovqat do'konlari, ish topish |
| `shifoxona` | Shifoxona | Davolash, respawn |
| `ypx` | Ichki ishlar / YPX | Politsiya, jarima, qidiruv |
| `universitet`, `maktab` | Ta'lim | Vazifalar, kunlik jadval |
| `avtovokzal` | Avtovokzal | Tez sayohat, ish |
| `zapravka`, `avtoservis`, `avtoyuvish` | Xizmat ko'rsatish | Yoqilg'i, ta'mirlash, avtoyuvish |
| `avtosalon`, `kiyim_dokoni`, `savdo_markazi`, `minimarket`, `kafe`, `choyxona`, `biznes_markaz` | Savdo va xizmatlar | Do'kon/UI tizimi |
| `mahalla`, `ombor`, `sanoat`, `avtoturargoh` | Shahar to'qimasi | Spawnerlar, fon harakati |

- `Assets/Data/Places/` ichida keyingi bosqichda do'konlar katalogi (narxlar, inventar, ish vaqtlari) uchun ScriptableObject'lar saqlanadi.
- Har bir chunk prefabiga joylashgan joylar keyinchalik `ChunkRuntime.Config.places` bilan tekshiriladi.

---

## 7. Tekshiruv holati

- **C# kompilyatsiyasi:** barcha 47 ta skript .NET 8 / C# 9 kompilyatorida Unity API stub'lari bilan xatosiz kompilyatsiya qilindi (0 xato, 0 ogohlantirish). Oldingi 27 ta skript ham xatosiz qoldi.
- **5-bosqich testlari:** `PlayerWallet`, `Inventory` stack, do'kon xaridi (pul yetarli/yetmasligi), yoqilg'i va ta'mirlash narxi, `PlaceInteractableFactory`, `UiModalState`, `SaveSystem` JSON aylanishi, `VehicleStreamingAnchor` save state o'tdi.
- **Mantiq testlari:** `WorldGrid` (6x6, origin, markaz, chegaralar, radius 25/9 chunk) va JSON (36 chunk, koordinatalar, prefabPath, joylar chunk ichida) testlari o'tdi.
- **3-bosqich testlari:** `PlayerStats` (HP/stamina, eventlar, o'lim, reset), `TouchButton` (bosish, `ConsumePress`, pointer exit/up, `SetInteractable`) va `TouchLookArea` (burish deltasi, pinch zoom, ko'p barmoq) stub muhitida o'tdi.
- **4-bosqich testlari:** `VehicleController` (yoqilg'i sarfi va tugashi, `Refuel`/`Refueled`, shikastlanish/ta'mirlash, HP 0 va yoqilg'i 0 da `IsOperational = false`, moment egri chizig'i, rul chegarasi, `ClampSpeed`, `FixedUpdate` Forward/Brake/Reverse/Handbrake/Neutral rejimlari, g'ildirak moment taqsimoti, tormoz/qo'l tormozi qiymatlari), `VehicleInputReader` (panel, gaz/tormoz/qo'l tormozi tugmalari, `ResetInput`) va `VehicleEnterExit` (haydovchi + yo'lovchi o'rni, kirish/chiqish qoidalari) testlari o'tdi.
- **Generator tekshiruvi:** `python3 Tools/generate_world_layout.py` barcha talab qilingan joy turlarini topdi (115 joy, 61 noyob modul prefabi).
- **Unity Play rejimi:** ushbu muhitda Unity yo'qligi sababli **o'tkazilmagan**. `Docs/SETUP.md`, `Docs/PLAYER_CONTROLLER.md` va `Docs/VEHICLE.md` dagi qo'lda tekshirish ro'yxatlari bajarilishi kerak.
