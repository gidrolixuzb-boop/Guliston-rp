# Guliston RP

**Guliston RP** — GTA uslubidagi mobil 3D open-world RP o'yini. O'yin O'zbekistonning Sirdaryo viloyati markazi — Guliston shahri atmosferasini aks ettiradi.

- **Dvigatel:** Unity 3D (URP, Universal Render Pipeline), C#.
- **Platformalar:** Android (API 24+) va iOS.
- **Dunyo:** 3 km x 3 km (3000 m x 3000 m), tekis, 500 m x 500 m o'lchamdagi 6 x 6 = 36 chunk.
- **Hozirgi holat:** 1-bosqich (arxitektura), 2-bosqich (chunk streaming), 3-bosqich (player controller, kamera, mobil UI, minish/tushish), 4-bosqich (Car Controller, mashina prefablari, yo'lovchi o'rni, transport streaming'i) va 5-bosqich (do'kon va UI interaksiya tizimi, pul, inventar, saqlash) bajarilgan. 6-bosqich (optimizatsiya, Unity build vositalari va qo'llanma) kodda tayyorlandi; Unity Play va Android APK sinovi qilinmagan.

> Tekshiruv haqida: bu muhitda Unity Editor yo'q. Barcha 47 ta skript (streaming + 3-, 4- va 5-bosqich) C# kompilyatorida Unity API stub'lari bilan xatosiz (0 xato, 0 ogohlantirish) kompilyatsiya qilindi. Stage3, Stage4 va Stage5 mantiq testlari (pul, inventar stack, do'kon xaridi, yoqilg'i va ta'mirlash narxi, saqlash/yuklash JSON aylanishi) o'tdi. Unity'dagi haqiqiy Play rejimi, `WheelCollider` fizikasi, uGUI tugmalari va telefonda sensorli boshqaruv hali sinalmagan — [`Docs/PLAYER_CONTROLLER.md`](Docs/PLAYER_CONTROLLER.md), [`Docs/VEHICLE.md`](Docs/VEHICLE.md) va [`Docs/UI_AND_ECONOMY.md`](Docs/UI_AND_ECONOMY.md) dagi tekshirish ro'yxatlarini bajarish kerak.

---

## Tez boshlash

1. Loyihani **Unity 2022.3.59f1 LTS** (URP 14.0.11) bilan Unity Hub orqali oching.
2. URP Asset yaratib, **Graphics** va **Quality** sozlamalariga ulang (`Docs/SETUP.md`, 3-bo'lim).
3. `Assets/Scenes/Test/StreamingTest.unity` sahna yaratib, ichiga `Player` (Tag = Player, `(0, 1, 0)`) va `ChunkManager` qo'yilgan `World` obyektini joylashtiring (`Docs/SETUP.md`, 4-bo'lim).
4. **Play** ni bosing: 36 katakli debug xaritasi, Gizmos va 25 ta placeholder chunk paydo bo'ladi.
5. `Player` ni boshqa chunkka suring: yaqin chunklar yuklanadi, uzoqlari bo'shatiladi va poolga qaytadi.
6. 3-bosqich uchun `Player` prefabi, kamera va Canvas (joystick, tugmalar, LookArea, prompt) yig'ilishini [`Docs/PLAYER_CONTROLLER.md`](Docs/PLAYER_CONTROLLER.md) bo'yicha bajaring.
7. 4-bosqich uchun mashina prefabi (`Rigidbody`, 4 `WheelCollider`, `VehicleController`, `VehicleEnterExit`, `VehicleStreamingAnchor`) va transport tugmalarini [`Docs/VEHICLE.md`](Docs/VEHICLE.md) bo'yicha yig'ing.

Chunk prefablarini ulash, additive sahna rejimi, Android/iOS eslatmalari va muammolar jadvali: [`Docs/SETUP.md`](Docs/SETUP.md).

---

## Hujjatlar

| Fayl | Mazmuni |
|---|---|
| [`Docs/ARCHITECTURE.md`](Docs/ARCHITECTURE.md) | `Assets/` papka daraxti (har bir papka izohi bilan), streaming arxitekturasi, holatlar, API, pooling, optimizatsiya rejasi |
| [`Docs/PLAYER_CONTROLLER.md`](Docs/PLAYER_CONTROLLER.md) | 3-bosqich: skriptlar, Player prefabi, kamera va uGUI boshqaruvini yig'ish, mashinaga minish/tushish sinovi, Inspector jadvali, telefonda sinash |
| [`Docs/VEHICLE.md`](Docs/VEHICLE.md) | 4-bosqich: Car Controller skriptlari, mashina prefabini yig'ish, transport UI/kirish, yo'lovchi o'rni, streaming qoidalari, Inspector jadvali, telefonda sinash |
| [`Docs/UI_AND_ECONOMY.md`](Docs/UI_AND_ECONOMY.md) | 5-bosqich: pul/inventar, do'kon va xizmat stansiyalari, HUD/Toast/ShopView, SaveSystem, prefab/Canvas yig'ish, Inspector jadvali, telefonda sinash |
| [`Docs/STAGE6_OPTIMIZATION_AND_BUILD.md`](Docs/STAGE6_OPTIMIZATION_AND_BUILD.md) | 6-bosqich: URP/LOD/Occlusion/Atlas/GPU Instancing, object pooling, Safe Area, Unity ochish va Android APK build qadamlari |
| [`Docs/SETUP.md`](Docs/SETUP.md) | Unity'da sozlash, URP, sinov sahnasi, Inspector maydonlari, prefab/sahna ulash, tekshirish ro'yxati |
| [`Docs/CHUNK_MAP.md`](Docs/CHUNK_MAP.md) | 36 chunk: koordinatalar, prefabPath, prefablar ro'yxati, joylar va ularning koordinatalari |
| [`Assets/Resources/World/guliston_world.json`](Assets/Resources/World/guliston_world.json) | Runtime xarita konfiguratsiyasi (generator yaratadi) |
| [`Tools/generate_world_layout.py`](Tools/generate_world_layout.py) | JSON va CHUNK_MAP.md ni qayta yaratuvchi generator |

---

## Yaratilgan asosiy fayllar

```text
Assets/Scripts/World/Streaming/
├── ChunkManager.cs              # Inspector sozlamalari, navbat, async yuklash, pool, OnGUI/Gizmos debug
├── ChunkMapConfig.cs            # JSON modellari, yuklagich, validator
├── ChunkState.cs                # Unloaded / Queued / Loading / Loaded / Unloading / Failed
├── ChunkRuntime.cs              # Chunkning ish vaqti ma'lumoti (keyingi tizimlar uchun ham)
├── ChunkPool.cs                 # Prefab/placeholder ildizlari uchun object pool
├── PlaceholderChunkFactory.cs   # Prefab bo'lmaganda ikki rangli yer usti plitasi
└── WorldGrid.cs                 # 3000 m -> 6 x 6 to'r matematikasi

Assets/Scripts/Interaction/
├── IInteractable.cs             # Interaktiv obyekt interfeysi (mashina, NPC, do'kon)
├── InteractionRegistry.cs       # Faol interaktivlar ro'yxati
└── InteractableBehaviour.cs     # IInteractable uchun asos (ro'yxatga o'zi qo'shiladi/chiqadi)

Assets/Scripts/Player/
├── PlayerController.cs          # CharacterController harakati, yugurish/stamina, sakrash, mashina rejimi, ChunkManager ulanishi
├── ThirdPersonCamera.cs         # Orbital kamera, zoom, SphereCast kolleksiyasi, mashina rejimi
├── PlayerInputReader.cs         # UI + klaviatura/sichqoncha fallback (WASD, Shift, Space, E)
├── PlayerInteractor.cs          # Eng yaqin interaktiv nishonni topish
├── PlayerStats.cs               # HP, stamina, eventlar (HUD uchun poydevor)
└── PlayerAnimationParameters.cs # Speed, Grounded, Jump, Sprint hash'lari

Assets/Scripts/Vehicles/
├── VehicleController.cs         # Rigidbody + WheelCollider: motor, rul, tormoz, qo'l tormozi, yoqilg'i, HP, eventlar
├── VehicleInputReader.cs        # Gaz/tormoz/qo'l tormozi tugmalari, rul joystick'i, W/S/A/D/Space fallback
├── VehicleStreamingAnchor.cs    # Chunk aniqlash, chunk unload/load da holatni saqlash/tiklash, streaming target
├── IVehicleController.cs        # Mashina boshqaruvi va minish/tushish orasidagi interfeys
├── IVehicleInteractable.cs      # Minish/tushish interfeysi (haydovchi + yo'lovchi)
├── VehicleSeat.cs               # O'rindiq (Driver/Passenger), anchor va exitPoint
└── VehicleEnterExit.cs          # Mashinaga minish/tushish, o'rindiqlar, tushish nuqtasi raycast

Assets/Scripts/UI/
├── InteractionPromptView.cs     # "Kirish"/"Chiqish" prompti va dunyo markeri
└── Controls/
    ├── VirtualJoystick.cs       # uGUI virtual joystick
    ├── TouchButton.cs           # Sakrash/yugurish/interaksiya tugmasi
    └── TouchLookArea.cs         # O'ng maydon: burish + pinch zoom
```

Boshqa muhim fayllar: `Assets/Resources/World/guliston_world.json`, `Tools/generate_world_layout.py`, `Docs/*`, `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt`, `.gitignore`.

Papka daraxti va har bir papkaning vazifasi: [`Docs/ARCHITECTURE.md`](Docs/ARCHITECTURE.md), 2-bo'lim.

---

## Streaming qisqacha

- **To'r:** 3000 m / 500 m = 6 x 6 = 36 chunk. `chunk_<gx>_<gz>`, `gx` — g'arbdan sharqqa, `gz` — janubdan shimolga. Markaz `(0; 0)`, burchaklar `(-1500; -1500)` va `(+1500; +1500)`.
- **Yuklash qoidasi:** joriy chunkdan Chebyshev masofasi `<= ceil(viewDistanceMeters / chunkSizeMeters)` bo'lgan chunklar yuklanadi. Standart `800 m` -> 2 halqa -> markazda 5 x 5 = 25 chunk, chekkada 3 x 3 = 9 chunk.
- **Bo'shatish:** `UnloadRadiusChunks = ViewRadiusChunks + unloadMarginChunks` (standart 0). Radiusdan chiqqan prefab/placeholder poolga qaytadi, additive sahna yopiladi.
- **Kontent manbasi:** `sceneName` (additive sahna, ixtiyoriy) -> `prefabPath` (`Resources/World/Chunks/chunk_X_Z.prefab`, async) -> placeholder (prefab hali yo'q bo'lsa).
- **Pooling:** `ChunkPool` prefab yo'li yoki placeholder kaliti bo'yicha ishlaydi; har bir kalitdan standart 3 tagacha obyekt saqlanadi.
- **Debug:** Play rejimida yuqori chap burchakda OnGUI paneli va 6 x 6 mini-xarita; Scene view'da holatga qarab ranglangan Gizmos.

Hozir **tayyor**: chunk streaming, async yuklash, pooling, placeholder, debug. **Poydevor tayyor, real kontent bilan keyingi bosqichda sozlanadi:** LOD, Occlusion Culling, Texture Atlas, GPU Instancing. Batafsil: [`Docs/ARCHITECTURE.md`](Docs/ARCHITECTURE.md), 5-bo'lim.

---

## 3-bosqich qisqacha

- **O'yinchi:** `CharacterController` asosida tejamkor harakat; yurish 3.2 m/s, yugurish 6 m/s (stamina 14/s sarflaydi, 1 s dan keyin 16/s tiklanadi), sakrash (1.2 m), gravitatsiya. Animator parametrlari: `Speed`, `Grounded`, `Jump`, `Sprint`.
- **Kamera:** o'ng tomondagi surish bilan burilish, pinch/mouse wheel zoom, `SphereCast` kolleksiyasi va `SmoothDamp` silliqlashi. Mashinada alohida rejim (`EnterVehicleMode`/`ExitVehicleMode`).
- **Mobil UI:** chap pastda `VirtualJoystick`, o'ng pastda `Sprint`, `Jump`, `Interact` `TouchButton` lari; o'ng tomon `TouchLookArea` bilan qoplanadi. Klaviatura fallback: WASD, Shift, Space, E, sichqoncha o'ng tugmasi.
- **Interaksiya:** `IInteractable` + `InteractionRegistry` + `PlayerInteractor`; yaqinlashganda `InteractionPromptView` "Kirish" tugmasini va markerni ko'rsatadi. Mashina `VehicleEnterExit : InteractableBehaviour, IVehicleInteractable` orqali ishlaydi, `IVehicleController` ixtiyoriy.
- **Integratsiya:** `PlayerController.Start()` `ChunkManager.SetPlayer(transform)` ni chaqiradi; `PlayerStats` HP/stamina va eventlarni beradi.
- **Hujjat:** [`Docs/PLAYER_CONTROLLER.md`](Docs/PLAYER_CONTROLLER.md).

---

## 4-bosqich qisqacha

- **Mashina boshqaruvi:** `VehicleController : MonoBehaviour, IVehicleController` — `Rigidbody` + 4 `WheelCollider`; old g'ildiraklar buriladi, orqa (yoki 4x4) tortadi; motor momenti egri chizig'i, tormoz, qo'l tormozi, tezlik chegarasi (oldinga 28 m/s ≈ 101 km/h, orqaga 8 m/s ≈ 29 km/h), tezlikka bog'liq rul (32° → 9°), yoqilg'i sarfi, HP va `EngineStarted`, `EngineStopped`, `SpeedChanged`, `FuelChanged`, `Damaged`, `HealthChanged`, `Refueled` eventlari.
- **Transport kirishi:** `VehicleInputReader` — chap joystick (rul), Gaz/Tormoz/Qo'l tormozi tugmalari, klaviatura W/S/A/D/Space; `VehicleControls` paneli faqat mashinada ko'rinadi.
- **Yo'lovchi o'rni:** `VehicleSeat` (Driver/Passenger) va `VehicleEnterExit` bir nechta o'rindiqni qo'llab-quvvatlaydi; haydovchi boshqaradi, yo'lovchi faqat o'tiradi va tushadi.
- **Streaming:** `VehicleStreamingAnchor` mashinaning chunkini aniqlaydi, chunk bo'shatilganda yoqilg'i/HP/pozitsiya/rotatsiyani saqlaydi va qayta yuklanganda tiklaydi; o'yinchi mashinada bo'lganda streaming targeti mashina transformiga o'tadi. `ChunkManager` ga faqat `StreamingTarget` property qo'shildi.
- **Bo'sh obyekt testi:** `VehicleEnterExit`-only bo'sh obyekt bilan eski sinov saqlanib qoldi.
- **Hujjat:** [`Docs/VEHICLE.md`](Docs/VEHICLE.md).

---

## 6-bosqich (60 FPS optimizatsiya) uchun nima kerak

1. **Chunk prefablarini yig'ish:** `Assets/Resources/World/Chunks/chunk_<gx>_<gz>.prefab` (pivot chunk burchagida) va `Assets/Prefabs/Chunks/` shablonlari; JSON'dagi `places[].type` asosida do'kon, YPX, shifoxona, bozor rastalari kabi interaktiv nuqtalar.
2. **LOD/Occlusion/Atlas:** har bir yirik bino uchun `LODGroup` (LOD0/1/2), statik binolarni `Static` qilish va occlusion bake, bitta atlas tekstura va bitta URP Lit material, GPU Instancing yoqish.
3. **Chiroqlar va kollayderlar:** real-time chiroqlar sonini cheklash (baked/light probe), faqat kerakli joyda sodda `BoxCollider`/`MeshCollider`.
4. **Frame byudjeti:** Profiler/Frame Debugger bilan draw call, triangle va texture xotira o'lchash; Low/Medium/High sifat profillari; `Application.targetFrameRate = 60` va `QualitySettings.vSyncCount` ni Bootstrap skriptida sozlash.
5. **Streaming sozlamalari:** `ChunkManager.maxLoadsStartedPerFrame` va `maxConcurrentLoads` ni qurilma kuchiga qarab sozlash; thrashingni kamaytirish uchun `unloadMarginChunks` ni sinash.
6. **Saqlash:** bitta slotdan ko'proq slot, saqlash fayli versiyalash va buzilgan faylni xavfsiz qayta tiklash; `VehicleStreamingAnchor` holatlarini diskka saqlash allaqachon 5-bosqichda `SaveSystem` orqali amalga oshirilgan.

---

## Xaritani yangilash

Xarita ma'lumotini o'zgartirish uchun `Tools/generate_world_layout.py` ichidagi `CHUNKS` lug'atini tahrirlab, loyiha ildizida quyidagini ishga tushiring:

```bash
python3 Tools/generate_world_layout.py
```

Skript JSON va `Docs/CHUNK_MAP.md` ni qayta yozadi hamda 6 x 6 to'liqligini, talab qilingan joy turlarini va koordinatalarni tekshiradi. Batafsil: [`Docs/SETUP.md`](Docs/SETUP.md), 10-bo'lim.
