# Guliston RP — 3-bosqich: Player Controller va mashinaga minish/tushish

Bu qo'llanma uchinchi shaxs o'yinchi boshqaruvi, mobil UI (uGUI), uchinchi shaxs kamerasi va mashinaga minish/tushish tizimini Unity'da yig'ish va sinash uchun.

> Tekshiruv haqida: bu muhitda Unity Editor yo'q. Barcha skriptlar (streaming + 3-bosqich) C# kompilyatorida Unity API stub'lari bilan **0 xato, 0 ogohlantirish** bilan kompilyatsiya qilindi. `PlayerStats`, `TouchButton` va `TouchLookArea` mantiqi avtomatik testlardan o'tdi. Unity'dagi haqiqiy Play rejimi va telefonda sinov **o'tkazilmagan** — quyidagi ro'yxat bo'yicha tekshirish kerak.

---

## 1. Skriptlar ro'yxati

### Interaction (`Assets/Scripts/Interaction/`)

| Skript | Vazifasi |
|---|---|
| `IInteractable.cs` | Har qanday interaktiv obyekt (mashina, NPC, do'kon) uchun umumiy interfeys: anchor, prompt, `CanInteract`, `Interact` |
| `InteractionRegistry.cs` | Faol interaktiv obyektlar ro'yxati; `PlayerInteractor` har kadrda shu ro'yxatni ko'radi |
| `InteractableBehaviour.cs` | `IInteractable` uchun asos; `OnEnable`/`OnDisable` da ro'yxatga qo'shadi/olib tashlaydi |

### Player (`Assets/Scripts/Player/`)

| Skript | Vazifasi |
|---|---|
| `PlayerController.cs` | CharacterController asosidagi harakat, yugurish (stamina), sakrash, gravitatsiya, Animator, mashinaga kirish/chiqish, `ChunkManager.SetPlayer` integratsiyasi |
| `ThirdPersonCamera.cs` | Orbital kamera: yaw/pitch, zoom, SphereCast kolleksiyasi, silliqlash, mashina rejimi |
| `PlayerInputReader.cs` | UI va klaviatura/sichqoncha kirishini birlashtiradi; harakat, sakrash, yugurish, interaksiya, kamera deltalari |
| `PlayerInteractor.cs` | Atrofdagi eng yaqin interaktiv obyektni topadi (`Current`), `TryInteractWithCurrent()` bajaradi |
| `PlayerStats.cs` | HP va stamina, tiklish, eventlar (keyingi bosqichlarda HUD uchun) |
| `PlayerAnimationParameters.cs` | Animator parametr nomlari va hash'lari: `Speed`, `Grounded`, `Jump`, `Sprint` |

### Vehicles (`Assets/Scripts/Vehicles/`)

| Skript | Vazifasi |
|---|---|
| `IVehicleController.cs` | Mashina boshqaruvi bilan oddiy ko'prik: `IsOperational`, `OnDriverEnter`, `OnDriverExit`; 4-bosqichda `VehicleController` amalga oshiradi (`Docs/VEHICLE.md`) |
| `IVehicleInteractable.cs` | Mashinaga minish/tushish interfeysi: o'rindiq anchori, kamera anchori, `TryEnterAsDriver`, `TryEnterAsPassenger`, `TryExit` |
| `VehicleSeat.cs` | Bitta o'rindiq: turi (`Driver`/`Passenger`), o'tirish/tushish nuqtasi, bandligi (`IsOccupied`, `CanSeat`) |
| `VehicleEnterExit.cs` | Mashinaga minish/tushish komponenti; `IInteractable` va `IVehicleInteractable`; bir nechta o'rindiq (haydovchi + yo'lovchilar) |

### UI (`Assets/Scripts/UI/`)

| Skript | Vazifasi |
|---|---|
| `Controls/VirtualJoystick.cs` | Chap pastdagi virtual joystick (uGUI pointer eventlari, dead zone) |
| `Controls/TouchButton.cs` | Sensorli tugma: `IsHeld` (yugurish) va `ConsumePress()` (sakrash/interaksiya) |
| `Controls/TouchLookArea.cs` | O'ng tomondagi surish maydoni: bir barmoq bilan burish, ikki barmoq bilan pinch zoom |
| `InteractionPromptView.cs` | Interaksiya tugmasi/prompt matni va dunyo markerini ko'rsatadi/yashiradi ("Kirish", "Chiqish") |

Mavjud streaming skriptlariga (`Assets/Scripts/World/Streaming/`) o'zgartirish kiritilmagan. Yangi skriptlar `ChunkManager.SetPlayer(transform)` ochiq API'sidan foydalanadi.

---

## 2. Bog'lanish sxemasi

```text
[VirtualJoystick] [TouchLookArea] [TouchButton x3]   [WASD / Shift / Space / E / sichqoncha]
          \               |               /                          |
           +--------------+--------------+---------------------------+
                                          v
                              PlayerInputReader (Update, -200)
                              Move, SprintHeld, JumpPressed, InteractPressed,
                              ConsumeLookDelta(), ConsumeZoomDelta()
                                 |                               |
                                 v                               v
          PlayerController (Update, -100)               ThirdPersonCamera (LateUpdate)
          - CharacterController.Move                    - yaw/pitch, zoom
          - stamina (PlayerStats)                       - SmoothDamp pivot/distance
          - Animator: Speed/Grounded/Jump/Sprint        - SphereCast kolleksiya
          - interactor.TryInteractWithCurrent()         - EnterVehicleMode / ExitVehicleMode
          - EnterVehicle / ExitVehicle
                                 |
        +------------------------+---------------------------+
        v                                                    v
PlayerInteractor (Update, -150)                      IVehicleInteractable
  -> InteractionRegistry.Items                           ^
  -> IInteractable.CanInteract / Interact          VehicleEnterExit
                                                         |
                                             VehicleSeat[] + IVehicleController (ixtiyoriy)

PlayerController.Start() -> ChunkManager.SetPlayer(transform)   (chunklar o'yinchi orqasidan yuklanadi)
PlayerStats -> HealthChanged / StaminaChanged / Damaged / Healed / Died eventlari
```

Skriptlar bajarilish tartibi `[DefaultExecutionOrder]` bilan belgilangan: `PlayerInputReader` (-200), `PlayerInteractor` (-150), `PlayerController` (-100). Kamera `LateUpdate` da ishlaydi. Qo'lda Script Execution Order sozlash shart emas.

---

## 3. O'yinchi prefabini yig'ish

### 3.1. Prefab ildizi

1. `Assets/Prefabs/Player/` papkasida bo'sh `GameObject` yarating, nomi `Player`.
2. Transform: Position `(0, 0, 0)`, Rotation `(0, 0, 0)`, Scale `(1, 1, 1)`.
3. **Tag:** `Player`. (ChunkManager avtomatik topishi va boshqa tizimlar uchun.)
4. **Layer:** ixtiyoriy `Player` layer yarating (kamera kolleksiyasidan istisno qilish uchun qulay).
5. `CharacterController` qo'shing (yoki `PlayerController` qo'shganda avtomatik qo'shiladi):
   - Center: `(0, 0.9, 0)`
   - Height: `1.8`
   - Radius: `0.3`
   - Slope Limit: `45`
   - Step Offset: `0.3`
   - Skin Width: `0.05` (standart `0.08` ham bo'ladi)
   - Root pivoti oyoq ostida (`y = 0`) turadi; shuning uchun `Center.y = Height / 2`.

### 3.2. Komponentlar

`Player` ildiziga quyidagilarni qo'shing:

| Komponent | Majburiy? | Izoh |
|---|---|---|
| `CharacterController` | Ha | Harakat va yer bilan to'qnashuv |
| `PlayerController` | Ha | Asosiy harakat va mashina rejimi |
| `PlayerInputReader` | Ha | Kirishni o'qish (bo'lmasa harakat ishlamaydi) |
| `PlayerStats` | Tavsiya | HP/stamina; bo'lmasa yugurish cheksiz ishlaydi |
| `PlayerInteractor` | Mashina uchun ha | Atrofdagi `IInteractable` larni topadi |
| `Animator` | Ixtiyoriy | `Speed`, `Grounded`, `Jump`, `Sprint` parametrlari bilan |

`PlayerController` maydonlari:
- `Character Controller`, `Input`, `Stats`, `Interactor` — bo'sh qoldirsangiz, shu obyektdan avtomatik olinadi.
- `Animator` — model Animator'i (bola obyektda bo'lsa ham, havolani bering).
- `Third Person Camera` — `Main Camera` dagi `ThirdPersonCamera` (bo'sh qoldirsangiz, sahnadan topiladi).
- `Chunk Manager` — `World` dagi `ChunkManager` (bo'sh qoldirsangiz, `Start` da topiladi va `SetPlayer(transform)` chaqiriladi).
- `Auto Bind Chunk Manager` — `true` bo'lsa, avtomatik ulash yoqilgan.

### 3.3. Model va Animator (ixtiyoriy)

1. `Player` ostiga `Model` nomli bola obyekt qo'shing (masalan, capsule yoki inson modeli). Uning pivoti oyoq ostida bo'lsin.
2. `Animator` ni `Model` ga yoki `Player` ga qo'shing; `PlayerController.Animator` maydoniga havolani bering.
3. Animator Controller yarating va quyidagi parametrlarni qo'shing:

| Parametr | Turi | Qachon o'zgaradi | Qiymat |
|---|---|---|---|
| `Speed` | Float | Har kadr `UpdateMovement` oxirida | Gorizontal tezlik, m/s: 0 = turibdi, ~3.2 = yurish, ~6 = yugurish |
| `Grounded` | Bool | Harakatdan keyin va mashinada | Oyoqlari yerdami? |
| `Jump` | Trigger | Sakrash boshlanganda | Bir marta `SetTrigger` |
| `Sprint` | Bool | Harakat paytida | Yugurib bormoqdami? |

Skript `Animator` parametrlari mavjudligini `Awake` da tekshiradi: controller'da yo'q parametr bo'lsa, unga yozmaydi (Console'da ogohlantirish chiqmaydi). Animator umuman bo'lmasa ham hammasi ishlaydi. Runtime'da controller almashtirsangiz, `PlayerController.RefreshAnimatorParameters()` ni chaqiring. Animatsiya kliplari bu bosqichda kiritilmagan.

### 3.4. Chunk streaming bilan ulash

- `PlayerController.Start()` da `ChunkManager.SetPlayer(transform)` chaqiriladi. Chunklar o'yinchi turgan joyga qarab yuklanadi.
- `ChunkManager` keyinroq (runtime'da) yaratilsa: `playerController.SetChunkManager(manager)` ni chaqiring.
- Mashinada o'tirganda o'yinchi transformi o'rindiq ostida bo'ladi va mashina bilan birga harakatlanadi; shuning uchun streaming avtomatik ravishda mashina orqasidan davom etadi.

---

## 4. Kamera va UI ni yig'ish

### 4.1. ThirdPersonCamera

1. `Main Camera` ni tanlang (Tag: `MainCamera`). Kamera `Player` ning bolasi bo'lmasin — u alohida obyekt bo'lib, `LateUpdate` da nishon orqasiga joylashadi.
2. **Add Component > Guliston > Player > Third Person Camera**.
3. Maydonlar:
   - `Target` = `Player` transformi;
   - `Input` = `PlayerInputReader` (bo'sh qolsa, `Target`/`PlayerController` dan olinadi);
   - `Collision Mask` — tavsiya: `Player` va transport qatlamlarini olib tashlang (masalan, faqat `Default`, `World`). Standart `Everything` ham ko'p hollarda ishlaydi, lekin o'z kapsulangiz yoki mashina kollayderiga tegib qolmasligi uchun qatlam sozlash yaxshiroq;
   - qolgan qiymatlar standart holatda qoldirilishi mumkin.
4. `PlayerController.CameraController` maydoniga shu kamerani bering (yoki bo'sh qoldiring — `Awake` da topiladi).

Kamera boshqaruvi:
- **Burish:** o'ng tomondagi `LookArea` ni bir barmoq bilan surish (yoki test uchun sichqoncha o'ng tugmasini bosib surish). Gorizontal surish yaw ni, vertikal surish pitch ni o'zgartiradi. Standart sozlamada barmoq yuqoriga surilsa, kamera yuqoriga qaraydi; `Invert Y` bilan teskarisiga aylantiriladi.
- **Zoom:** `LookArea` da ikki barmoq pinch (barmoqlarni yozish — yaqinlashish, yig'ish — uzoqlashish) yoki sichqoncha g'ildiragi. Masofa `Min Distance..Max Distance` oralig'ida silliq o'zgaradi.
- **Kolleksiya:** pivotdan kameragacha `Physics.SphereCast`. To'siq bo'lsa, masofa qisqaradi (`Collision Smooth Time` bilan), to'siq yo'qolsa, silliq qaytadi. Kamera hech qachon `Minimum Collision Distance` dan yaqinroq bo'lmaydi.
- **Mashina rejimi:** `PlayerController.EnterVehicle` → `EnterVehicleMode(vehicleCameraAnchor)`; kamera `Vehicle Distance` (7 m) ga o'tadi, `Vehicle Pivot Height` / `Vehicle Shoulder Offset` ishlatiladi. Chiqishda oldingi piyoda zoom masofasi tiklanadi. `Yaw`/`pitch` saqlanadi (kamera keskin sakramaydi, `SmoothDamp` bilan ko'chadi).

### 4.2. Canvas va EventSystem

1. **GameObject > UI > Canvas** qo'shing:
   - Render Mode: `Screen Space - Overlay`;
   - Canvas Scaler: `Scale With Screen Size`, Reference Resolution `1920 x 1080`, Match `0.5` (o'zingizning dizaynga qarab `0.4..0.6`).
2. **EventSystem** sahnada bo'lishi shart (`GameObject > UI > Event System`). U `StandaloneInputModule` bilan keladi (eski Input Manager). Yangi Input System paketi o'rnatilmagan; `Player Settings > Active Input Handling` `Input Manager (Old)` yoki `Both` bo'lsin, aks holda `UnityEngine.Input` xato beradi.
3. Canvas ostidagi tartib (yuqoridan pastga = oldindan orqaga):
   1. `LookArea` (eng orqada, birinchi bola);
   2. `Joystick` (chap past);
   3. `Sprint`, `Jump`, `Interact` tugmalari (o'ng past, `LookArea` dan keyin — ular ustida).

### 4.3. LookArea (o'ng tomonni surish)

1. Canvas ostida UI > Image yarating: nomi `LookArea`.
2. Anchor: `Min (0.45, 0)`, `Max (1, 1)` — ekranning o'ng qismi (yoki butun ekran; tugmalar ustida bo'lgani uchun ular baribir o'z eventlarini oladi).
3. Image: Color = qora, Alpha = `0` (ko'rinmas), **Raycast Target = true**.
4. **Add Component > Guliston > UI > Touch Look Area**.
5. `LookArea` ni Canvas ning birinchi bolasi qiling (joystick va tugmalardan oldin), shunda tugmalar bosilganda ularning eventlari LookArea ga yetib bormaydi.

### 4.4. Virtual Joystick (chap past)

1. Canvas ostida `JoystickBackground` Image yarating:
   - Anchor: Bottom-Left, Pivot `(0.5, 0.5)`;
   - Size: `180 x 180` (1920x1080 reference uchun);
   - Anchored Position: `(150, 150)`;
   - Color: yarim shaffof oq/kulrang; **Raycast Target = true**.
2. Uning bolasi sifatida `Handle` Image yarating:
   - Anchor: Center `(0.5, 0.5)`, Pivot `(0.5, 0.5)`;
   - Size: `80 x 80`; Anchored Position: `(0, 0)`;
   - **Raycast Target = false** (tutqich eventni to'smasin).
3. `JoystickBackground` ga **Guliston > UI > Virtual Joystick** qo'shing:
   - `Background` = `JoystickBackground` RectTransform;
   - `Handle` = `Handle` RectTransform;
   - `Handle Range` = `0.8`, `Dead Zone` = `0.12` (standart).
4. `PlayerInputReader.Move Joystick` maydoniga shu komponentni bering.

### 4.5. Tugmalar (o'ng past)

Har bir tugma — Image (Raycast Target = true) + bola Text (matn) + `TouchButton` komponenti. Joylashuvga misol (1920x1080 reference, Anchor = Bottom-Right, Pivot = Center):

| Tugma | Anchored Position | Size | Matn | Izoh |
|---|---|---|---|---|
| `SprintButton` | `(-140, 130)` | `150 x 150` | `Yugurish` | Bosib turish (`IsHeld`) |
| `JumpButton` | `(-300, 260)` | `130 x 130` | `Sakrash` | Qisqa bosish (`ConsumePress`) |
| `InteractButton` | `(-320, 90)` | `180 x 90` | `Kirish` | `InteractionPromptView` boshqaradi; nishon bo'lmasa yashirinadi |

- Har biriga `TouchButton` qo'shing (`Interactable = true`, `Release On Pointer Exit = true`).
- `InteractButton` — bu `InteractionPromptView.Prompt Root` bo'ladi (quyida). U `Prompt Root` sifatida o'chirilgan bo'lsa, uning ustidagi `TouchButton` event olmaydi; shuning uchun "Kirish" tugmasi faqat kerak bo'lganda paydo bo'ladi.
- Bolalardagi `Text` larning **Raycast Target = false** qilib qo'ying (tugma Image o'zi event oladi).
- `PlayerInputReader` maydonlari: `Jump Button`, `Sprint Button`, `Interact Button` — mos `TouchButton` komponentlariga havola.

### 4.6. InteractionPromptView va marker

1. Canvas ostida bo'sh `InteractionUI` obyekt yarating (yoki komponentni to'g'ridan-to'g'ri Canvas ga qo'shing).
2. **Guliston > UI > Interaction Prompt View** qo'shing:
   - `Player` — `PlayerController` (bo'sh qolsa, topiladi);
   - `Interactor` — bo'sh qoldirsangiz, `Player.Interactor` olinadi;
   - `Prompt Root` — `InteractButton` GameObject;
   - `Prompt Label` — `InteractButton` ichidagi `Text`;
   - `Exit Prompt` = `Chiqish`;
   - `Hide Prompt When No Target` = `true` (tavsiya); `Default Prompt` = `Kirish / Gaplashish` (bu faqat `false` bo'lganda ko'rinadi);
   - `Marker` — ixtiyoriy 3D marker;
   - `Marker Offset` = `(0, 2.2, 0)`, `Marker Float Amplitude` = `0.08`, `Marker Float Speed` = `2.5`, `Billboard Marker` = `true`, `Marker Camera` = `Main Camera` (bo'sh qolsa `Camera.main`).

Natijada:
- Mashina yoniga borganingizda `InteractButton` paydo bo'ladi, matni **"Kirish"** bo'ladi va marker mashina ustida qalqib turadi;
- `InteractButton` yoki `E` bosilsa — o'yinchi o'rindiqqa o'tadi, kamera mashina rejimiga o'tadi, tugma matni **"Chiqish"** bo'lib qoladi;
- yana bosilsa — o'yinchi tushadi va hammasi piyoda rejimga qaytadi.

Marker uchun:
- Alohida `Marker` obyekti yarating (masalan, kichik sariq kub yoki unlit materialli quad), uni sahnada o'chirib qo'ying (script o'zi yoqadi/o'chiradi);
- Layerini `Ignore Raycast` qiling, shunda kamera kolleksiyasiga to'sqinlik qilmaydi;
- `Marker` ni `InteractionPromptView.Marker` maydoniga bering. Marker bo'lmasa ham prompt ishlaydi, faqat dunyo markeri ko'rinmaydi.

### 4.7. Yakuniy tekshiruv (Editor)

- `PlayerInputReader` havolalari to'ldirilganmi?
- `PlayerController.CameraController` = `Main Camera` dagi `ThirdPersonCamera`mi?
- `PlayerController.Interactor` = `Player` dagi `PlayerInteractor`mi (yoki bo'sh — avtomatik)?
- Sahnada `EventSystem` bormi?
- `Canvas` ichida `LookArea` eng oldinmi?

---

## 5. Mashinaga minish/tushish

### 5.1. Eng oddiy test: bo'sh obyekt

Mashina prefabi bo'lmasa ham sinash mumkin:

1. Sahnaga bo'sh `GameObject` qo'shing: nomi `TestVehicle`, Position `(5, 0, 0)`, Rotation `(0, 0, 0)`.
2. **Guliston > Vehicles > Vehicle Enter Exit** qo'shing.
   - `Seats` bo'sh qolsin — u holda avtomobil ildizining o'zi haydovchi o'rni bo'ladi;
   - `Marker Anchor` va `Camera Anchor` bo'sh qolsa, ildiz ishlatiladi;
   - `Exit Offset` = `(-2, 0, 0)` (standart) — o'yinchi mashinaning chap tomonida tushadi;
   - `Snap Exit To Ground` = `true` — tushish nuqtasi ostidan zamin qidiriladi.
3. `Player` ni `(3, 0.1, 0)` ga qo'ying (mashinadan ~2 m uzoqda, `PlayerInteractor.interactionRange = 3` ichida).
4. **Play**:
   - `InteractButton` paydo bo'ladi, matni "Kirish";
   - tugma yoki `E` bosiladi → `Player` `TestVehicle` ning bolasiga aylanadi (`CharacterController` o'chadi), `PlayerController.IsInVehicle = true`, kamera `TestVehicle` atrofida 7 m masofada turadi;
   - `WASD`/joystick, sakrash, yugurish endi harakatlantirmaydi; `InteractButton` matni "Chiqish";
   - yana tugma yoki `E` → `Player` `TestVehicle` dan 2 m chapda, yerga tekislangan holda turadi, `CharacterController` yoqiladi, kamera piyoda rejimga qaytadi.
5. Bo'sh obyektda collider yo'q — bu normal. Zamin (placeholder chunk yoki Plane) bo'lsa, tushish nuqtasi raycast bilan topiladi; bo'lmasa, o'yinchi `exitOffset` nuqtasidan `0.05 m` yuqorida qo'yiladi va gravitatsiya bilan pastga tushadi.

### 5.2. O'rindiqlar bilan mashina prefabi (4-bosqichda to'liq yig'iladi)

```text
TestVehicle (VehicleEnterExit, ixtiyoriy: IVehicleController komponenti)
├── Seats/
│   ├── DriverSeat      (VehicleSeat: Seat Type = Driver, Available = true)
│   │   ├── SeatAnchor  (o'yinchi o'tiradigan joy; mahalliy (0, 0.6, 0))
│   │   └── ExitPoint   (ixtiyoriy; tushish joyi va yo'nalishi)
│   └── PassengerSeat   (VehicleSeat: Seat Type = Passenger)   <- 4-bosqichda ishlaydi
├── MarkerAnchor        (ixtiyoriy; tom ustida, masalan (0, 2, 0))
└── CameraAnchor        (ixtiyoriy; masalan (0, 1.8, 0))
```

- `VehicleEnterExit.Seats` bo'sh bo'lsa, bolalar orasidan `VehicleSeat` lar avtomatik topiladi. Qo'lda ham to'ldirish mumkin.
- Haydovchi sifatida birinchi `Available = true` bo'lgan `Driver` o'rni tanlanadi.
- `SeatAnchor` berilmasa, `VehicleSeat` ning o'zi anchor bo'ladi.
- `ExitPoint` berilsa, tushish aynan shu nuqta va yo'nalishda bo'ladi (zamin raycast qilinmaydi). Berilmasa, `exitOffset` ishlatiladi.
- `CameraAnchor` berilmasa, avtomobil ildizi ishlatiladi. Kamera anchorini tom/ustiga qo'ysangiz, mashina rejimida kamera undan `Vehicle Pivot Height` yuqorida turadi.
- `MarkerAnchor` berilmasa, marker avtomobil ildizidan `markerOffset` (2.2 m) yuqorida qalqib turadi; tom anchorini bersangiz, ofsetni kichraytiring (masalan, `(0, 0.4, 0)`).
- **Yo'lovchi o'rindiqlari (4-bosqich):** `Passenger` turi endi ishlaydi. Haydovchi o'rni bo'sh bo'lsa, interaksiya haydovchi sifatida kiradi; haydovchi o'tirgan bo'lsa va bo'sh yo'lovchi o'rni bo'lsa, interaksiya yo'lovchi sifatida kiradi (`PlayerController.EnterVehicleAsPassenger` → `TryEnterAsPassenger`). Yo'lovchi faqat o'tiradi va tushadi; kamera va boshqaruv haydovchida qoladi. Haydovchisiz yo'lovchi kira olmaydi. To'liq tafsilot: [`Docs/VEHICLE.md`](VEHICLE.md), 7-bo'lim.

### 5.3. `IVehicleController` bilan bog'lanish (4-bosqich)

`VehicleEnterExit` mashina ildizi yoki uning ota-obyektlaridan `IVehicleController` ni avtomatik qidiradi (interfeysni amalga oshiruvchi `MonoBehaviour`). Topilsa:
- `TryEnterAsDriver` muvaffaqiyatli bo'lgach `OnDriverEnter(driver)` chaqiriladi;
- Haydovchi `TryExit` qilganda `OnDriverExit(driver)` chaqiriladi (yo'lovchi chiqishida chaqirilmaydi);
- `IsOperational == false` bo'lsa, `CanInteract` false qaytaradi (yangi haydovchi/yo'lovchi mina olmaydi).

Komponent bo'lmasa (masalan, bo'sh obyekt testi), hech qanday xato bo'lmaydi: minish/tushish, kamera va prompt avvalgidek ishlaydi. 4-bosqichda `VehicleController : MonoBehaviour, IVehicleController` yozildi va shu ildizga qo'yiladi (g'ildirak fizikasi, yoqilg'i, HP, transport kirishi va streaming bilan birga — [`Docs/VEHICLE.md`](VEHICLE.md)).

> Eslatma: o'yinchi mashinada o'tirganda uning transformi o'rindiq ostida bo'ladi. 4-bosqichda `VehicleStreamingAnchor` haydovchi yoki yo'lovchi o'tirganda `ChunkManager` targetini mashina transformiga almashtiradi va chiqishda `Player` ga qaytaradi; mashina chunk prefabi ichida bo'lsa, u chunk unload paytida holatni saqlab yashirinadi va chunk qayta yuklanganda tiklanadi ([`Docs/VEHICLE.md`](VEHICLE.md), 8-bo'lim).

---

## 6. Inspector sozlamalari

### 6.1. PlayerController

| Maydon | Standart | Izoh |
|---|---|---|
| `Character Controller` | bo'sh (avto) | `CharacterController` havolasi |
| `Animator` | bo'sh | Ixtiyoriy Animator |
| `Input` | bo'sh (avto) | `PlayerInputReader` |
| `Stats` | bo'sh (avto) | `PlayerStats` |
| `Interactor` | bo'sh (avto) | `PlayerInteractor` |
| `Third Person Camera` | bo'sh (avto) | Sahnadan topiladi |
| `Chunk Manager` | bo'sh (avto) | Sahnadan topiladi; `SetPlayer(transform)` chaqiriladi |
| `Walk Speed` | 3.2 | Yurish tezligi, m/s |
| `Sprint Speed` | 6.0 | Yugurish tezligi, m/s |
| `Acceleration` | 20 | Tezlanish, m/s² |
| `Deceleration` | 24 | Sekinlashish, m/s² |
| `Sprint Stamina Per Second` | 14 | Yugurishda sekundiga sarflanadigan stamina |
| `Air Control` | 0.35 | Havoda boshqaruv ulushi (0..1) |
| `Rotation Sharpness` | 12 | Harakat yo'nalishiga burilish tezligi |
| `Jump Height` | 1.2 | Sakrash balandligi, m |
| `Gravity` | -22 | Gravitatsiya tezlanishi |
| `Grounded Stick Velocity` | -2 | Yerga yopishish uchun pastga tezlik |
| `Auto Bind Chunk Manager` | true | `Start` da ChunkManager ni avtomatik topish |

Ochiq API: `EnterVehicle(vehicle)`, `ExitVehicle()`, `SetChunkManager(manager)`, `RefreshAnimatorParameters()`; property lar: `IsInVehicle`, `CurrentVehicle`, `IsGrounded`, `CurrentSpeed`, `IsSprinting`, `Stats`, `Input`, `Interactor`, `CameraController`; eventlar: `VehicleEntered`, `VehicleExited`.

### 6.2. ThirdPersonCamera

| Maydon | Standart | Izoh |
|---|---|---|
| `Target` | bo'sh (avto) | Piyoda rejimda kuzatiladigan transform |
| `Input` | bo'sh (avto) | `PlayerInputReader` |
| `Pivot Height` | 1.5 | Nishon ustidagi yelka balandligi, m |
| `Shoulder Offset` | 0.35 | Kamerani o'ngga siljitish, m |
| `Follow Smooth Time` | 0.06 | Pivot silliqlik vaqti, s |
| `Align Yaw With Target On Start` | true | Startda yaw ni o'yinchi yo'nalishiga tenglash |
| `Start Pitch` | 16 | Boshlang'ich vertikal burchak |
| `Min Pitch` / `Max Pitch` | -25 / 65 | Vertikal burchak chegaralari |
| `Invert Y` | false | Vertikal surishni teskarisiga aylantirish |
| `Look Sensitivity` | 190 | To'liq ekran balandligi bo'ylab gorizontal surish (daraja) |
| `Vertical Sensitivity` | 150 | To'liq ekran balandligi bo'ylab vertikal surish (daraja) |
| `Start Distance` | 4.2 | Boshlang'ich masofa, m |
| `Min Distance` / `Max Distance` | 2.4 / 9 | Zoom chegaralari, m |
| `Zoom Sensitivity` | 8 | To'liq ekran balandligi pinch uchun masofa o'zgarishi, m |
| `Zoom Smooth Time` | 0.12 | Zoom silliqlik vaqti, s |
| `Collision Mask` | Everything (`~0`) | Kamera to'qnashadigan qatlamlar |
| `Collision Radius` | 0.28 | Kolleksiya sferasi radiusi, m |
| `Collision Padding` | 0.03 | To'siqdan xavfsiz masofa, m |
| `Minimum Collision Distance` | 0.3 | To'siqda eng kichik masofa, m |
| `Collision Smooth Time` | 0.035 | To'siqda yaqinlashish silliqligi, s |
| `Vehicle Distance` | 7.0 | Mashina rejimi masofasi, m |
| `Vehicle Pivot Height` | 0.6 | Mashina anchoridan yuqoriga siljish, m |
| `Vehicle Shoulder Offset` | 0 | Mashina rejimida yon siljish, m |

Ochiq API: `EnterVehicleMode(anchor)`, `ExitVehicleMode()`, `SetTarget(transform, snap)`, `SnapToTarget()`; `IsInVehicleMode`, `ActiveTarget`, `CurrentDistance`.

### 6.3. PlayerInputReader

| Maydon | Standart | Izoh |
|---|---|---|
| `Move Joystick` | bo'sh | `VirtualJoystick` |
| `Look Area` | bo'sh | `TouchLookArea` |
| `Jump Button` | bo'sh | `TouchButton` (qisqa bosish) |
| `Sprint Button` | bo'sh | `TouchButton` (bosib turish) |
| `Interact Button` | bo'sh | `TouchButton` (qisqa bosish) |
| `Enable Keyboard Fallback` | true | WASD, Shift, Space, E, sichqoncha |
| `Jump Key` | Space | Sakrash kaliti |
| `Sprint Key` | Left Shift | Yugurish kaliti |
| `Interact Key` | E | Interaksiya kaliti |
| `Enable Mouse Look Fallback` | true | Sichqoncha o'ng tugmasi bilan burish + g'ildirak zoom |
| `Mouse Wheel Zoom Scale` | 0.12 | G'ildirak qadamining zoom birligi |

Ustuvorlik: joystick noldan farqli bo'lsa, WASD e'tiborga olinmaydi. Klaviatura zaxirasi telefonda zarar qilmaydi (klaviatura yo'q). Sof mobil qurilmada `Enable Keyboard Fallback` ni o'chirib qo'yish ham mumkin.

### 6.4. PlayerStats

| Maydon | Standart | Izoh |
|---|---|---|
| `Max Health` | 100 | Maksimal HP |
| `Max Stamina` | 100 | Maksimal stamina |
| `Stamina Regen Per Second` | 16 | Sekundiga tiklanadigan stamina |
| `Stamina Regen Delay` | 1.0 | Sarflashdan keyin tiklanishgacha kutish, s |
| `Auto Regenerate Stamina` | true | Avtomatik tiklash |

Eventlar: `HealthChanged(current, max)`, `StaminaChanged(current, max)`, `Damaged(amount)`, `Healed(amount)`, `Died`.
Metodlar: `TakeDamage`, `Heal`, `ConsumeStamina`, `RestoreStamina`, `RefillStamina`, `ResetStats`.
Property lar: `CurrentHealth`, `MaxHealth`, `CurrentStamina`, `MaxStamina`, `IsDead`, `HasStamina`, `HealthNormalized`, `StaminaNormalized`.

Hozircha HUD yo'q; keyingi bosqichda HUD shu eventlarga obuna bo'ladi.

### 6.5. PlayerInteractor

| Maydon | Standart | Izoh |
|---|---|---|
| `Interaction Range` | 3.0 | `InteractionAnchor` gacha 3D masofa, m |
| `Range Origin` | bo'sh (o'z transformi) | Masofa o'lchanadigan nuqta |
| `Player` | bo'sh (avto) | `PlayerController` |

### 6.6. UI boshqaruvlari

| Komponent | Maydon | Standart | Izoh |
|---|---|---|---|
| `VirtualJoystick` | `Background` | bo'sh (o'z RectTransform) | Joystick foni |
| | `Handle` | bo'sh | Harakatlanuvchi tutqich |
| | `Handle Range` | 0.8 | Tutqich foni radiusining qancha qismi |
| | `Dead Zone` | 0.12 | Nol zonasi |
| `TouchButton` | `Interactable` | true | Tugma yoqilganmi |
| | `Release On Pointer Exit` | true | Barmoq chiqib ketsa, ushlash to'xtaydi |
| `TouchLookArea` | `Sensitivity Scale` | 1.0 | Surish sezgirligi koeffitsienti (0.25..2) |
| `InteractionPromptView` | `Player`, `Interactor` | bo'sh (avto) | Havolalar |
| | `Prompt Root` | bo'sh | Ko'rsatiladigan/yashiriladigan UI (odatda `InteractButton`) |
| | `Prompt Label` | bo'sh | uGUI `Text` |
| | `Exit Prompt` | "Chiqish" | Mashinada o'tirganda matn |
| | `Hide Prompt When No Target` | true | Nishonsiz tugmani yashirish |
| | `Default Prompt` | "Kirish / Gaplashish" | Faqat `hide = false` bo'lganda |
| | `Marker` | bo'sh | Dunyo markeri |
| | `Marker Offset` | (0, 2.2, 0) | Marker anchoridan siljish |
| | `Marker Float Amplitude` / `Speed` | 0.08 / 2.5 | Qalqish amplitudasi (m) va tezligi |
| | `Billboard Marker` | true | Markerni kameraga qaratish |
| | `Marker Camera` | bo'sh (`Camera.main`) | Billboard kamerasi |

### 6.7. VehicleEnterExit va VehicleSeat

| Komponent | Maydon | Standart | Izoh |
|---|---|---|---|
| `VehicleEnterExit` | `Seats` | bo'sh | `VehicleSeat` lar; bo'sh bo'lsa bolalardan topiladi |
| | `Enter Prompt` | "Kirish" | Interaksiya matni |
| | `Marker Anchor` | bo'sh (ildiz) | Marker qalqib turadigan nuqta |
| | `Camera Anchor` | bo'sh (ildiz) | Mashina kamera rejimi nuqtasi |
| | `Exit Offset` | (-2, 0, 0) | Haydovchi: ExitPoint bo'lmasa, mahalliy tushish siljishi |
| | `Passenger Exit Offset` | (2, 0, 0) | Yo'lovchi: ExitPoint bo'lmasa, mahalliy tushish siljishi |
| | `Snap Exit To Ground` | true | Tushish nuqtasini yerga tekislash |
| | `Exit Ground Mask` | Everything | Zamin qatlamlari |
| | `Exit Ground Probe Height` | 2.0 | Zamin tekshiruvi boshlanish balandligi, m |
| | `Exit Ground Probe Distance` | 6.0 | Pastga qo'shimcha qidiruv masofasi, m |
| | `Exit Ground Lift` | 0.05 | Zamin ustidan ko'tarish, m |
| `VehicleSeat` | `Seat Type` | Driver | `Driver` yoki `Passenger` |
| | `Seat Anchor` | bo'sh (o'z transformi) | O'tirish nuqtasi |
| | `Exit Point` | bo'sh | Ixtiyoriy tushish nuqtasi |
| | `Available` | true | O'rindiq ochiqmi |

---

## 7. Animatsiya va keyingi tizimlar uchun eslatmalar

- **Animator:** faqat 4 ta parametr nomi ishlatiladi (3.3-bo'limga qarang): `Speed`, `Grounded`, `Jump`, `Sprint`. Animatsiya fayllari yo'q; controller qo'shilganda skript avtomatik ishlaydi.
- **PlayerStats eventlari:** HUD, jarima, respawn tizimlari keyingi bosqichda `HealthChanged`, `StaminaChanged`, `Died` ga obuna bo'ladi.
- **Interaksiya kengaytmasi:** NPC yoki do'kon peshtaxtasi yaratish uchun `InteractableBehaviour` dan meros olib, `InteractionAnchor`, `MarkerAnchor`, `GetPrompt`, `CanInteract`, `Interact` ni yozish kifoya. `PlayerInteractor` va `InteractionPromptView` avtomatik ishlaydi (masalan, prompt "Gaplashish" bo'ladi).
- **Mashina boshqaruvi (4-bosqich):** `VehicleController : IVehicleController` qo'shildi; `VehicleEnterExit` unga haydovchi kirgan/chiqqanini xabar qiladi. `PlayerController` mashina rejimida harakatni boshqarmaydi, lekin `InteractPressed` ni kuzatib chiqishni boshqaradi (haydovchi va yo'lovchi uchun). Haydash, yoqilg'i, HP va streaming tafsilotlari: [`Docs/VEHICLE.md`](VEHICLE.md).
- **Kamera kolleksiya qatlamlari:** kamera to'qnashmasligi kerak bo'lgan obyektlarni (Player, transport, marker) `Collision Mask` dan chiqarib tashlash tavsiya etiladi.

---

## 8. Telefonda sinash bo'yicha qadamlar

1. **Player Settings > Active Input Handling** `Input Manager (Old)` yoki `Both` ekanini tekshiring (yangi Input System paketi ishlatilmaydi).
2. **Canvas** sozlamalarini tekshiring: Screen Space - Overlay, Canvas Scaler = Scale With Screen Size, 1920x1080, Match 0.5. Turli ekranlarda tugmalar joyini ko'ring; notchli telefonlar uchun keyingi bosqichda SafeArea konteyner qo'shiladi.
3. Sahnada `ChunkManager.Show Debug Overlay` ni o'chiring (telefonda debug paneli kontentni to'smasin), `Log Chunk Events` ni o'chirib qo'yishingiz mumkin.
4. **Build Settings > Android > Switch Platform**, `Player` prefabidagi kabi sinov sahnasini Build Settings ga qo'shing, **Build And Run** qiling (yoki Unity Remote bilan tez sinang).
5. Qurilmada tekshiring:
   - [ ] Chap pastdagi joystick bilan yurish; barmoqni qo'yib yuborganda to'xtash.
   - [ ] Joystickni yuqoriga to'liq surish — yurish; `Sprint` ni bosib turish — tezlashish, stamina tugagach yana yurishga qaytish.
   - [ ] Stamina tugagach `Sprint` ishlamaydi; bir oz kutgach tiklanadi.
   - [ ] `Sakrash` — faqat yerda ishlaydi; havoda ikkinchi bosish sakrash bermaydi.
   - [ ] O'ng tomondagi maydonni bir barmoq bilan surish — kamera aylanadi; barmoq qo'yilganda kamera sakramaydi.
   - [ ] O'ng tomonda ikki barmoq pinch — zoom yaqinlashadi/uzoqlashadi; pinch paytida kamera aylanmaydi.
   - [ ] Bir vaqtda joystick + kamera (ikki barmoq), shuningdek yugurish + sakrash + kamera (uch barmoq) ishlaydi.
   - [ ] Mashina yoniga borganda "Kirish" tugmasi va marker paydo bo'ladi; boshqa joyda yashirin.
   - [ ] "Kirish" bosilganda o'yinchi mashinaga o'tadi, kamera mashina rejimiga o'tadi, harakat tugmalari o'yinchini qimirlatmaydi.
   - [ ] "Chiqish" bosilganda o'yinchi yerga tushadi, kamera qaytadi, harakat yana ishlaydi.
   - [ ] Kamera devor orqasiga o'tmaydi (sinov uchun sahnaga baland kub qo'yib tekshiring).
   - [ ] Chunklar o'yinchi (va mashina) harakati bilan yuklanadi/bo'shatiladi.

### Muammolar va yechimlar

| Alomat | Sabab va yechim |
|---|---|
| Joystick harakatlantirmaydi | `JoystickBackground` da Image + Raycast Target = true bormi? Sahnada `EventSystem` bormi? `PlayerInputReader.Move Joystick` havolasi to'ldirilganmi? `PlayerController` da `Input` bormi? |
| Kamera o'ng tomonda aylanmaydi | `LookArea` da Image, Alpha 0, Raycast Target = true bormi? U tugmalardan oldin (orqada) turibdimi? `PlayerInputReader.Look Area` havolasi bormi? `ThirdPersonCamera.Input` bormi? |
| "Kirish" tugmasi ko'rinmaydi | `InteractionPromptView.Prompt Root` = `InteractButton` mi? `Player` va `Interactor` topilganmi? Mashina `PlayerInteractor.Interaction Range` ichidami? `VehicleEnterExit` komponenti yoqilganmi (OnEnable ro'yxatga qo'shadi)? |
| "Kirish" bosilsa ham mashinaga o'tilmaydi | `Player` da `PlayerController` va `PlayerInteractor` bormi? `InteractButton` dagi `TouchButton` `PlayerInputReader.Interact Button` ga bog'langanmi (yoki klaviaturada `E` ishlaydimi)? |
| Mashinadan chiqib bo'lmayapti | Mashinada o'tirganda `InteractButton` ko'rinadimi (matni "Chiqish")? `PlayerInputReader.Interact Button` to'g'ri havolami? Klaviaturada `E` ishlaydimi? |
| Kamera mashina rejimiga o'tmaydi | `PlayerController.CameraController` to'ldirilganmi yoki sahnada bitta `ThirdPersonCamera` bormi? |
| Kamera juda yaqin yoki devorga kirmayapti | `Collision Mask` dan Player/transport qatlamlarini chiqaring; `Collision Radius` va `Minimum Collision Distance` ni sozlang. |
| O'yinchi tushganda yerga tushib ketadi | Sahnada zamin collider'i bormi? `Snap Exit To Ground = true` qilib, `Exit Ground Mask` ga zamin qatlamini kiriting yoki `ExitPoint` bering. |
| `InvalidOperationException: You are trying to read Input using the UnityEngine.Input class...` | Player Settings > Active Input Handling ni `Input Manager (Old)` yoki `Both` qiling. |
| Animator parametrlari ishlamayapti | Parametr nomlari aynan `Speed`, `Grounded`, `Jump`, `Sprint` ekanini tekshiring; controller runtime'da almashtirilgan bo'lsa, `RefreshAnimatorParameters()` chaqiring. |

---

## 9. Tekshiruv natijalari

- **Kompilyatsiya:** 3-bosqich yakunida barcha 24 ta skript (7 streaming + 17 yangi) .NET 8 / C# 9 kompilyatorida Unity API stub'lari bilan xatosiz kompilyatsiya qilindi (0 xato, 0 ogohlantirish). 4-bosqichdan keyin jami 27 ta skript xatosiz kompilyatsiya qilinadi.
- **Avtomatik testlar (stub muhitida):**
  - `PlayerStats`: boshlang'ich qiymatlar, zarar/davolash, stamina sarflash/tiklash, o'lim va `ResetStats` eventlari;
  - `TouchButton`: bosish, `ConsumePress` bir marta, pointer exit/up, `SetInteractable`, `ForceRelease`;
  - `TouchLookArea`: bir barmoq deltasi, ikki barmoq pinch zoom, pinch paytida kamera aylanmasligi, qolgan barmoq bilan davom etish;
  - oldingi bosqich: `WorldGrid` 6x6, 25/9 chunk qoidasi va JSON konfiguratsiya tekshiruvlari.
- **Bajarilmagan:** Unity Play rejimi, haqiqiy klaviatura/sichqoncha, telefonda sensorli boshqaruv, kamera kolleksiyasi va mashinaga kirish/chiqish amalda sinalmagan. Bular yuqoridagi ro'yxat bo'yicha Unity'da tekshirilishi kerak.

---

## 10. 4-bosqich holati

4-bosqich bajarildi: `VehicleController`, `VehicleInputReader`, `VehicleStreamingAnchor`, yo'lovchi o'rni va mashina prefabini yig'ish qoidalari [`Docs/VEHICLE.md`](VEHICLE.md) da. 5-bosqich (do'kon va UI interaksiya tizimi) uchun nima kerakligi ham shu hujjatning 11-bo'limida yozilgan.
