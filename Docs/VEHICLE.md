# Guliston RP — 4-bosqich: Car Controller va mashina prefablari

Bu qo'llanma mobil uchun mashina boshqaruvi (`VehicleController`), transport kirishi (`VehicleInputReader`), mashina prefabini yig'ish, yo'lovchi o'rindiqlari va transportni chunk streaming bilan bog'lash (`VehicleStreamingAnchor`) haqida.

> Tekshiruv haqida: bu muhitda Unity Editor yo'q. Barcha **27 ta skript** (7 streaming + 17 3-bosqich + 3 yangi) C# kompilyatorida Unity API stub'lari bilan **0 xato, 0 ogohlantirish** bilan kompilyatsiya qilindi. Stub muhitida 4-bosqich mantiq testlari o'tdi (yoqilg'i, tezlik cheklovi, shikastlanish, moment egri chizig'i, rul chegarasi, `FixedUpdate` haydash rejimlari, transport kirishi, yo'lovchi o'rindiqlari). **Unity Play rejimi va telefonda sensorli sinov o'tkazilmadi** — 9-bo'limdagi ro'yxat bo'yicha tekshiring.

---

## 1. Skriptlar ro'yxati

### Yangi (4-bosqich)

| Skript | Vazifasi |
|---|---|
| `Assets/Scripts/Vehicles/VehicleController.cs` | `MonoBehaviour, IVehicleController`. Rigidbody + WheelCollider fizikasi: old/orqa g'ildiraklar, motor momenti egri chizig'i, rul (tezlikka bog'liq), tormoz, qo'l tormozi, maksimal oldinga/orqaga tezlik, yoqilg'i sarfi va `Refuel`, HP/shikast, `IsOperational`, eventlar |
| `Assets/Scripts/Vehicles/VehicleInputReader.cs` | Mashina kirishi: gaz/tormoz/qo'l tormozi sensorli tugmalari, rul joystick'i, klaviatura zaxirasi (W/S/A/D, Space); transport tugmalari panelini ko'rsatish/yashirish |
| `Assets/Scripts/Vehicles/VehicleStreamingAnchor.cs` | Mashinaning chunkini aniqlash, chunk bo'shatilganda holatni saqlash (yoqilg'i, HP, pozitsiya, rotatsiya) va qayta yuklanganda tiklash; mashinada odam bo'lganda streaming targetini mashinaga almashtirish |

### O'zgartirilgan (4-bosqich)

| Skript | O'zgarish |
|---|---|
| `Assets/Scripts/Vehicles/IVehicleInteractable.cs` | `TryEnterAsPassenger(occupant, out seatAnchor)` qo'shildi; `TryExit` endi haydovchi yoki yo'lovchini chiqaradi |
| `Assets/Scripts/Vehicles/VehicleSeat.cs` | `IsOccupied`, `CanSeat` property'lari qo'shildi; izohlar yangilandi (Driver va Passenger ishlaydi) |
| `Assets/Scripts/Vehicles/VehicleEnterExit.cs` | Yo'lovchi o'rindiqlari ro'yxati, `TryEnterAsPassenger`, `HasAnyOccupant`, `SeatCount`, `FreePassengerSeatCount`, `passengerExitOffset`; haydovchi/yo'lovchi tushish nuqtalari; o'rindiqlarni yig'ishdagi xato tuzatildi (yo'lovchi o'rni endi topiladi) |
| `Assets/Scripts/Player/PlayerController.cs` | `EnterVehicleAsPassenger(vehicle)` va umumiy `EnterVehicleInternal`; faqat haydovchi kirganda kamera mashina rejimiga o'tadi/chiqadi (`_isDriving`) |
| `Assets/Scripts/World/Streaming/ChunkManager.cs` | **Faqat bitta o'qish property si qo'shildi:** `public Transform StreamingTarget { get; }` (hozir kuzatilayotgan transform). Boshqa streaming mantiqi o'zgartirilmadi |

3-bosqichdagi `IVehicleController` interfeysi (`VehicleTransform`, `IsOperational`, `OnDriverEnter`, `OnDriverExit`) o'zgarishsiz qoldi. `VehicleController` shu interfeysni amalga oshiradi; `VehicleEnterExit` uni avvalgidek avtomatik topadi.

---

## 2. Bog'lanish sxemasi

```text
[VehicleInputReader] (Update, -180)          [PlayerInputReader] (kamera uchun, -200)
  Steer, Throttle, Brake, HandbrakeHeld         LookArea, sichqoncha o'ng tugmasi, zoom
              |                                            |
              v                                            v
VehicleController (FixedUpdate: fizika)        ThirdPersonCamera (LateUpdate)
  - WheelCollider: motorTorque, steerAngle,      EnterVehicleMode(CameraAnchor)  <- haydovchi kirganda
    brakeTorque (old/orqa guruh)                 ExitVehicleMode()               <- haydovchi chiqqanda
  - Rigidbody.velocity -> ClampSpeed
  - yoqilg'i, HP, DriveState, eventlar
              ^
              | IVehicleController (OnDriverEnter / OnDriverExit)
VehicleEnterExit (InteractableBehaviour, IVehicleInteractable)
  - DriverSeat + PassengerSeat[] (VehicleSeat)
  - PlayerController.EnterVehicle / EnterVehicleAsPassenger / ExitVehicle

VehicleStreamingAnchor (mashina ildizida)
  - CurrentChunk = ChunkManager.GetChunkAtWorldPosition(transform.position)
  - ChunkUnloaded -> SaveStateNow() + yashirish (o'rin egallanmagan bo'lsa)
  - ChunkLoaded   -> ko'rsatish + tiklash (yoqilg'i, HP, pozitsiya, rotatsiya)
  - o'rin egallanganda ChunkManager.SetPlayer(mashina transformi); chiqishda oldingi target (Player) tiklanadi
```

`VehicleController` `FixedUpdate` da ishlaydi; vizual g'ildiraklar `LateUpdate` da `WheelCollider.GetWorldPose` orqali sinxronlanadi. `Awake` dan keyin `GetComponent`/`Find` chaqirilmaydi (bitta istisno: `VehicleStreamingAnchor` ChunkManager topilmasa, sekundiga bir marta qidiradi).

---

## 3. Mashina prefabini yig'ish (qadam-baqadam)

### 3.1. Root

1. `Assets/Prefabs/Vehicles/` papkasida bo'sh `GameObject` yarating: nomi `Car_Sedan` (yoki o'z nomingiz).
2. Transform: Position `(0, 0, 0)`, Rotation `(0, 0, 0)`, Scale `(1, 1, 1)`. **Mashinaning old tomoni `+Z` bo'lsin.**
3. Tag: ixtiyoriy `Vehicle`. Layer: `Vehicle` yarating (kamera kolleksiyasi va tushish raycast'idan chiqarish uchun qulay).
4. `Rigidbody` qo'shing (yoki `VehicleController` qo'shganda avtomatik qo'shiladi):
   - Mass: `1200` (yengil mashina `1000..1400`, avtobus `3000..6000`);
   - Drag: `0.05`, Angular Drag: `0.5`;
   - Use Gravity: `true`, Is Kinematic: `false`.
   - `VehicleController.Awake` interpolatsiyani `Interpolate`, kolliziyani `ContinuousDynamic` qilib qo'yadi va massa markazini `(0, 0.45, 0)` ga tushiradi (ag'darilishga qarshi; Inspector'dan o'zgartirish mumkin).

### 3.2. Korpus kollayderi

- `BoxCollider` qo'shing: markaz `(0, 0.75, 0)`, o'lcham `(1.8, 0.9, 4.2)` (sedan uchun misol).
- Pastki qirrasi g'ildiraklar o'qidan yuqoriroqda bo'lsin (mashina yerga yopishib qolmasin). Murakkab shakl kerak bo'lsa, bir nechta sodda `BoxCollider` ishlating.
- Kamera `ThirdPersonCamera.Collision Mask` dan `Vehicle` qatlamini chiqarib tashlang (mashina kamerani to'sib qo'ymasin).

### 3.3. G'ildiraklar (WheelCollider + vizual)

Root ostida 4 ta bo'sh obyekt yarating (yoki `Wheels` papkasi ostida):

| Nomi | Mahalliy pozitsiya (misol) | Guruh |
|---|---|---|
| `Wheel_FL` | `(-0.82, 0.45, 1.35)` | Old (front) |
| `Wheel_FR` | `(0.82, 0.45, 1.35)` | Old (front) |
| `Wheel_RL` | `(-0.82, 0.45, -1.35)` | Orqa (rear) |
| `Wheel_RR` | `(0.82, 0.45, -1.35)` | Orqa (rear) |

Har biriga `WheelCollider` qo'shing va taxminiy sozlamalar:

| Maydon | Qiymat (misol) | Izoh |
|---|---|---|
| `Mass` | 25 | G'ildirak massasi |
| `Radius` | 0.36 | Yer bilan balandlik: root + 0.45 - 0.36 ≈ 0.09 m |
| `Wheel Damping Rate` | 0.25 | Aylanish so'nishi |
| `Suspension Distance` | 0.25 | Suspenziya zaxirasi |
| `Center` | `(0, 0, 0)` | Kollayder markazi |
| `Spring` | 35000 | Qattiqlik |
| `Damper` | 4500 | So'ndirish |
| `Target Position` | 0.5 | Tinch holat |
| `Forward Friction Stiffness` | 1.4 | Oldinga tortish |
| `Sideways Friction Stiffness` | 1.4 | Yon ushlash |

Bu qiymatlar boshlang'ich misol; real model va massaga qarab Play rejimida sozlang. G'ildirak kollayderi yerga tegishi uchun `y = radius + suspenziya zaxirasining bir qismi` atrofida bo'lsin. Agar mashina qimirlamasa yoki sakrasa: radius/pozitsiyani, spring/damper ni va korpus kollayderini tekshiring.

**Vizual g'ildiraklar (ixtiyoriy):**
1. Root ostida `Visual_FL`, `Visual_FR`, `Visual_RL`, `Visual_RR` obyektlari yarating (ularni `Wheel_XX` ning bolasi qilmang; alohida tursin).
2. Har biriga g'ildirak meshini qo'ying. Silindr modelining o'qini g'ildirak o'qiga moslang (odatda 90° burab qo'yish kerak bo'ladi).
3. `VehicleController.Wheel Visuals` ro'yxatiga juftliklarni qo'shing: `Wheel` = `Wheel_FL` kollayderi, `Visual` = `Visual_FL` transformi. `LateUpdate` ularni fizik g'ildiraklar pozitsiyasi va aylanishiga qo'yadi. Ro'yxat bo'sh bo'lsa ham mashina ishlaydi.

### 3.4. `VehicleController` (root ustida)

Qo'shing: **Add Component > Guliston > Vehicles > Vehicle Controller**.

- `Body` — root dagi `Rigidbody` (bo'sh qoldirsangiz, `GetComponent` orqali olinadi).
- `Vehicle Input` — sahnadagi `VehicleInputReader` (bo'sh bo'lsa va `Auto Find Input = true` bo'lsa, `Awake` da bir marta topiladi).
- `Front Wheels` — `[Wheel_FL, Wheel_FR]`.
- `Rear Wheels` — `[Wheel_RL, Wheel_RR]`.
- `Drive Front Wheels` — `false`, `Drive Rear Wheels` — `true` (standart: orqa g'ildirak tortadi). Old/tortuvchi yoki 4x4 uchun ikkalasini ham `true` qiling.
- `Wheel Visuals` — ixtiyoriy juftliklar (3.3-bo'lim).
- Qolgan qiymatlar standart holatda qoldiriladi (6.1-bo'lim).

### 3.5. O'rindiqlar (`VehicleSeat`)

```text
Car_Sedan (Rigidbody, BoxCollider, VehicleController, VehicleEnterExit, VehicleStreamingAnchor)
├── Chassis                      (vizual model)
├── Wheels/
│   ├── Wheel_FL (WheelCollider)  ...
│   └── Visual_FL ...
├── Seats/
│   ├── DriverSeat      (VehicleSeat: Seat Type = Driver)
│   │   ├── SeatAnchor  (mahalliy (0, 0.55, 0.15))
│   │   └── ExitPoint   (ixtiyoriy; tushish joyi va yo'nalishi)
│   ├── PassengerSeat_FL (VehicleSeat: Seat Type = Passenger)
│   │   ├── SeatAnchor  (mahalliy (-0.7, 0.55, 0.15))
│   │   └── ExitPoint   (ixtiyoriy)
│   └── PassengerSeat_RL (VehicleSeat: Seat Type = Passenger, ixtiyoriy)
├── CameraAnchor        (mahalliy (0, 1.6, -0.4))
└── MarkerAnchor        (mahalliy (0, 2.1, 0))
```

- Har bir `VehicleSeat` ga `Seat Anchor` (o'yinchi o'tiradigan nuqta) ni bering; bo'sh qolsa, `VehicleSeat` ning o'zi anchor bo'ladi.
- `Exit Point` ixtiyoriy. Berilmasa, haydovchi `exitOffset`, yo'lovchi `passengerExitOffset` bo'yicha yon tomonga tushadi va pastdagi zamin raycast bilan topiladi (`Snap Exit To Ground = true`).
- `VehicleEnterExit.Seats` ni qo'lda to'ldirish mumkin; bo'sh qolsa, bolalar orasidan barcha `VehicleSeat` lar avtomatik topiladi (Driver va Passenger alohida yig'iladi).
- Haydovchi o'rni bitta bo'lsin. Yo'lovchi o'rindiqlari istalgancha bo'lishi mumkin (har biri `Seat Type = Passenger`, `Available = true`).

### 3.6. `VehicleEnterExit` (root ustida)

Qo'shing: **Guliston > Vehicles > Vehicle Enter Exit**.

- `Seats` — bo'sh (avtomatik) yoki o'rindiqlar ro'yxati.
- `Enter Prompt` = `Kirish`.
- `Marker Anchor` = `MarkerAnchor` (tom ustidagi nuqta).
- `Camera Anchor` = `CameraAnchor` (kamera mashina rejimida shu nuqta atrofida aylanadi).
- `Exit Offset` = `(-2, 0, 0)` (haydovchi chap tomonda tushadi).
- `Passenger Exit Offset` = `(2, 0, 0)` (yo'lovchi o'ng tomonda tushadi).
- `Snap Exit To Ground` = `true`; `Exit Ground Mask` — faqat zamin qatlamlari (masalan `Default`/`World`; `Vehicle` va `Player` ni chiqarib tashlang).
- `Exit Ground Probe Height` = `2`, `Exit Ground Probe Distance` = `6`, `Exit Ground Lift` = `0.05`.

`VehicleEnterExit` `IVehicleController` ni o'zida yoki ota-obyektlarida topadi, shuning uchun `VehicleController` aynan shu root yoki uning ota-obyektida turishi kerak.

### 3.7. `VehicleStreamingAnchor` (root ustida)

Qo'shing: **Guliston > Vehicles > Vehicle Streaming Anchor**.

- `Vehicle Id` — **noyob ID** yozing (masalan, `sedan_silver_01` yoki chunk prefabida `chunk_3_3_taxi_1`). Bir xil prefabning har bir nusxasiga har xil ID bering.
  - Bo'sh qoldirsangiz, ID `chunk prefabi nomi + obyekt nomi + mahalliy koordinata` dan yasaladi. Bu bitta prefab uchun barqaror, lekin turli chunklarda bir xil nomli ikki mashina to'qnashishi mumkin — shuning uchun ID yozish tavsiya etiladi.
- `Auto Detach From Chunk Parent` = `true` — mashina chunk prefabi ichida bo'lsa, `Start` da `ChunkManager` transformi ostiga (doimiy ildizga) ko'chadi. Shunda chunk bo'shatilganda mashina o'yinchi ostida o'chib qolmaydi; anchor uning ko'rinishini o'zi boshqaradi.
- `Save State On Disable` = `true`, `Restore Saved State` = `true`.
- `Follow Vehicle When Occupied` = `true` — haydovchi yoki yo'lovchi o'tirganda `ChunkManager` targeti mashina transformiga almashtiriladi.
- `Log Events` = `false` (test paytida `true` qilib chunk yuklanish/bo'shatilish loglarini ko'rish mumkin).

`VehicleStreamingAnchor` va `VehicleEnterExit` **bir root da** bo'lishi kerak (o'yinchi ichkarida ekanini aniqlash uchun).

### 3.8. Kamera

`Main Camera` dagi `ThirdPersonCamera` allaqachon `Player` ni kuzatadi (3-bosqich). Qo'shimcha sozlash shart emas:
- Haydovchi kiradi → `PlayerController` `ThirdPersonCamera.EnterVehicleMode(vehicle.CameraAnchor)` ni chaqiradi; kamera `Vehicle Distance` (7 m) va `Vehicle Pivot Height` (0.6 m) ga o'tadi.
- Haydovchi chiqadi → `ThirdPersonCamera.ExitVehicleMode()` piyoda rejim va oldingi zoom masofasini tiklaydi.
- Yo'lovchi kiradi/chiqadi → kamera rejimi o'zgarmaydi (haydovchi kamerasida qoladi).
- Kamera `Collision Mask` dan `Vehicle` qatlamini chiqarib tashlash tavsiya etiladi (marker kabi `Ignore Raycast` ham). CameraAnchor mashina tomidan yuqorida bo'lsin.

### 3.9. Bo'sh obyekt bilan eski test yo'li

3-bosqichdagi soddalashtirilgan sinov saqlanib qoldi:
- Sahnaga bo'sh `GameObject` qo'yib, faqat `VehicleEnterExit` qo'shsangiz (Rigidbody, g'ildirak, `VehicleController`, `VehicleStreamingAnchor` siz) — minish/tushish, kamera rejimi va prompt avvalgidek ishlaydi.
- `VehicleController` qo'shsangiz, haydash uchun root da `Rigidbody` va `Front/Rear Wheels` bo'lishi shart. G'ildiraklarsiz kontroller xato bermaydi, lekin mashina harakatlanmaydi.

---

## 4. Transport UI va `VehicleInputReader`

### 4.1. Klaviatura (Editor va desktop test)

| Amal | Klaviatura | Sensorli boshqaruv |
|---|---|---|
| Gaz | `W` | `GasButton` (bosib turish) |
| Tormoz / orqaga | `S` | `BrakeButton` (bosib turish; to'xtagach orqaga) |
| Rul | `A` / `D` | `JoystickBackground` (x o'qi; vertikal qismi mashinada ishlatilmaydi) |
| Qo'l tormozi | `Space` | `HandbrakeButton` (ixtiyoriy) |
| Chiqish | `E` yoki "Chiqish" tugmasi | `InteractButton` ("Chiqish") |
| Kamera burish/zoom | Sichqoncha o'ng tugmasi + g'ildirak | `LookArea` (3-bosqich) |

`VehicleInputReader` da sensorli boshqaruv ustun: agar joystick x o'qi yoki tegishli tugma faol bo'lsa, klaviatura e'tiborga olinmaydi.

### 4.2. `VehicleInputReader` ni ulash

1. `VehicleInputReader` komponentini `Player` root ga yoki Canvas yonidagi alohida `VehicleUI` obyektiga qo'shing (sahnada bitta bo'lsin).
2. `PlayerInputReader` dagi `Move Joystick` bilan bir xil `JoystickBackground` ni `VehicleInputReader.Steer Joystick` ga bering.
3. Mashina tugmalari panelini yarating (tavsiya):

```text
Canvas
├── LookArea                (3-bosqich; eng orqada)
├── JoystickBackground      (3-bosqich; piyoda harakat + mashinada rul)
├── PlayerButtons           (Sprint, Jump, Interact — 3-bosqich)
├── VehicleControls         (bo'sh panel; VehicleInputReader hozir boshqaradi)
│   ├── GasButton           (Image + Text "Gaz" + TouchButton)
│   ├── BrakeButton         (Image + Text "Tormoz" + TouchButton)
│   └── HandbrakeButton     (Image + Text "Qo'l tormozi" + TouchButton, ixtiyoriy)
└── InteractButton          ("Kirish"/"Chiqish", 3-bosqich; VehicleControls dan KEYIN tursin)
```

- `VehicleControls` panelini o'ng pastdagi `Sprint`/`Jump` tugmalari ustiga qo'ying (ular mashinada ko'rinmasin yoki bosilmasin). `InteractButton` panelga kirmasin va hierarchy'da undan keyin tursin — mashinadan chiqish doim ishlasin.
- Tugmalarga `TouchButton` qo'shing (3-bosqichdagi kabi: Image `Raycast Target = true`, Text `Raycast Target = false`).
- `VehicleInputReader` maydonlari:
  - `Steer Joystick` = `JoystickBackground`;
  - `Gas Button` = `GasButton` TouchButton;
  - `Brake Button` = `BrakeButton` TouchButton;
  - `Handbrake Button` = `HandbrakeButton` TouchButton yoki bo'sh;
  - `Vehicle Controls Root` = `VehicleControls` panel GameObject;
  - `Hide Controls By Default` = `true` (piyoda rejimda panel yashirin turadi).
- `VehicleController.OnDriverEnter` panelni ko'rsatadi va kirishni tozalaydi; `OnDriverExit` panelni yashiradi, tugmalarni qo'yib yuboradi va joystick'ni markazga qaytaradi.
- Piyoda rejimda `VehicleInputReader` klaviatura/tugmalarni o'qishi mumkin, lekin `VehicleController` da haydovchi yo'qligi uchun ular e'tiborga olinmaydi.
- Agar qo'shimcha panel yaratishni xohlamasangiz: `Vehicle Controls Root` ni bo'sh qoldirib, tugmalarni to'g'ridan-to'g'ri bog'lashingiz mumkin; u holda ular piyoda rejimda ham ko'rinadi (masalan, 3-bosqichdagi `Sprint` ni gaz, `Jump` ni tormoz qilib ishlatsangiz bo'ladi, lekin matnlar mos kelmaydi).

### 4.3. Boshqa tizimlar uchun

- `VehicleController.Input` orqali `VehicleInputReader` ga kirish mumkin.
- HUD keyingi bosqichda `SpeedChanged`, `FuelChanged`, `Damaged`, `HealthChanged`, `EngineStarted`, `EngineStopped` eventlariga obuna bo'ladi yoki `CurrentSpeedKmh`, `CurrentFuel`, `MaxFuel`, `CurrentHealth`, `MaxHealth`, `DriveState` property'larini o'qiydi.

---

## 5. Haydash mantiqiy qoidalari

### 5.1. Dvigatel va tezlik

- **Maksimal oldinga tezlik:** `maxForwardSpeed = 28 m/s` ≈ 100.8 km/h.
- **Maksimal orqaga tezlik:** `maxReverseSpeed = 8 m/s` ≈ 28.8 km/h.
- **Motor momenti:** `maxMotorTorque * gaz * torqueCurve.Evaluate(tezlik / maxForwardSpeed)`. Standart egri chiziq: `(0, 1.0)`, `(0.55, 0.8)`, `(1.0, 0.25)`. Moment barcha tortuvchi g'ildiraklarga teng bo'linadi. Maksimal tezlikka yaqinlashganda moment berilmaydi.
- **Rejimlar (`VehicleDriveState`):** `Neutral` (gaz/tormoz yo'q, erkin siljish), `Forward` (gaz), `Brake` (oldinga ketayotganda tormoz yoki orqaga ketayotganda gaz), `Reverse` (to'xtab turib tormoz → orqaga), `Handbrake` (qo'l tormozi).
- **Tormoz va orqaga:** oldinga tezlik `reverseEngageSpeed` (0.5 m/s) dan yuqori bo'lsa, tormoz tugmasi xizmat tormozini beradi. To'xtagach (yoki sekin orqaga ketayotganda) tormoz tugmasi orqaga harakatlantiradi (moment `reverseTorqueFactor = 0.55`). Oldinga qaytish uchun orqaga ketayotganda gaz avval tormozlaydi, keyin oldinga chiqaradi.
- **Tezlik cheklovi:** har `FixedUpdate` oxirida `ClampSpeed` oldinga/orqaga tezlik komponentini chegaraga qisadi; yon tezlik (drift/sirpanish) saqlanadi.
- **Qo'l tormozi:** orqa g'ildiraklarga `handbrakeTorque` (5000 N·m), motor momenti 0, old g'ildiraklar tormozsiz. Qo'l tormozi bosilganda yoqilg'i sarfi bo'sh ishlash (idle) sifatida hisoblanadi.
- **Haydovchi yo'q:** barcha g'ildiraklarda `parkingBrakeTorque` (3000 N·m), rul 0, motor 0. Mashina to'xtab turadi.
- **Dvigatel ishlamasa (yoqilg'i yoki HP 0):** motor 0; tormoz bosilsa xizmat tormozi, bosilmasa `engineOffBrakeTorque` (400 N·m) bilan sekin to'xtaydi.

### 5.2. Rul

- Maksimal burilish: past tezlikda `maxSteerAngle = 32°`, maksimal tezlikda `highSpeedSteerAngle = 9°`; oraliqda chiziqli kamayadi (`CalculateMaxSteerAngle`).
- Rul burchagi `steeringSpeed = 120°/s` tezlik bilan `Mathf.MoveTowards` orqali silliq o'zgaradi.
- Rul faqat `Front Wheels` ga beriladi; orqa g'ildiraklar `steerAngle = 0`.

### 5.3. Yoqilg'i

Formula (`CalculateFuelConsumption(gaz, tezlik)`):

```
tezlik01 = clamp01(|tezlik| / fuelSpeedReference)                    // 20 m/s
tezlikFaktori = Lerp(fuelStandstillSpeedFactor, 1, tezlik01)         // 0.35 -> 1.0
sarf = Lerp(idleFuelPerSecond, fullThrottleFuelPerSecond * tezlikFaktori, clamp01(gaz))
// idle = 0.03 L/s, to'liq gaz yuqori tezlikda = 0.5 L/s
```

- Standart bak `45` L: bo'sh ishlashda ~25 daqiqa; to'liq gaz va yuqori tezlikda ~90 sekund.
- Yoqilg'i 0 ga tushganda `FuelChanged(0, max)`, `EngineStopped` yuboriladi, `IsOperational = false`, dvigatel o'chadi.
- Yoqilg'i quyish: `vehicleController.Refuel(amount)` — qo'shilgan miqdorni qaytaradi, `FuelChanged` va `Refueled(added, current, max)` eventlarini yuboradi. Bak to'la bo'lsa 0 qaytaradi. Dvigatel o'zi ishga tushmaydi: haydovchi gaz/tormoz bosganda yoki `StartEngine()` chaqirilganda qayta ishga tushadi.
- Hozircha yoqilg'i quyish stansiyasi (zapravka interaksiyasi) yo'q — u 5-bosqichda `InteractableBehaviour` orqali qo'shiladi; test uchun kichik skript yoki `VehicleController.Refuel` ni chaqiring.

### 5.4. Texnik holat (HP) va `IsOperational`

- `ApplyDamage(amount)` — HP dan ayiradi, `Damaged(applied)` va `HealthChanged(current, max)` yuboradi; qo'llanilgan zararni qaytaradi. O'lgan mashinaga qo'shimcha zarar qo'llanilmaydi.
- `Repair(amount)` — HP ni tiklaydi, qo'shilgan HP ni qaytaradi, `HealthChanged` yuboradi.
- `IsOperational` = `HP > 0 && yoqilg'i > 0`. `false` bo'lsa: `VehicleEnterExit.CanInteract` yangi haydovchini mina olmaydi, `StartEngine()` false qaytaradi, dvigatel o'chadi.
- HP 0 bo'lsa dvigatel to'xtaydi; haydovchi ichkarida bo'lsa, "Chiqish" tugmasi bilan tusha oladi. `Repair` yoki `Refuel` dan keyin mashina yana ish holatiga qaytadi.
- `RestoreState(fuel, health)` — saqlangan qiymatlarni o'rnatadi (streaming/save uchun); dvigatelni ishga tushirmaydi.

---

## 6. Inspector maydonlari jadvali

### 6.1. VehicleController

| Maydon | Standart | Izoh |
|---|---|---|
| `Body` | bo'sh (avto) | Root `Rigidbody` |
| `Vehicle Input` | bo'sh (avto) | `VehicleInputReader`; `Auto Find Input` bilan bir marta topiladi |
| `Auto Find Input` | true | `Awake` da sahnadan qidirish |
| `Front Wheels` | bo'sh | Old g'ildiraklar `WheelCollider[]` (rul shu yerga) |
| `Rear Wheels` | bo'sh | Orqa g'ildiraklar `WheelCollider[]` |
| `Drive Front Wheels` | false | Old g'ildiraklar tortadimi? |
| `Drive Rear Wheels` | true | Orqa g'ildiraklar tortadimi? |
| `Wheel Visuals` | bo'sh | `WheelCollider` ↔ vizual `Transform` juftliklari |
| `Max Motor Torque` | 2200 | Umumiy maksimal moment, N·m (tortuvchi g'ildiraklarga bo'linadi) |
| `Torque Curve` | (0,1) (0.55,0.8) (1,0.25) | X = tezlik ulushi, Y = moment koeffitsienti |
| `Reverse Torque Factor` | 0.55 | Orqaga moment koeffitsienti |
| `Max Forward Speed` | 28 | m/s (~100.8 km/h) |
| `Max Reverse Speed` | 8 | m/s (~28.8 km/h) |
| `Reverse Engage Speed` | 0.5 | m/s: tormozdan orqaga o'tish chegarasi |
| `Auto Apply Speed Clamp` | true | Tezlikni har `FixedUpdate` da chegaralash |
| `Max Steer Angle` | 32 | Past tezlikda rul burchagi, daraja |
| `High Speed Steer Angle` | 9 | Maksimal tezlikda rul burchagi, daraja |
| `Steering Speed` | 120 | Rul aylanish tezligi, daraja/s |
| `Steering Speed Reference Ratio` | 1.0 | Rul chegarasi qisqaradigan tezlik ulushi |
| `Max Brake Torque` | 3500 | Har bir g'ildirakdagi xizmat tormozi, N·m |
| `Handbrake Torque` | 5000 | Har bir orqa g'ildirakdagi qo'l tormozi, N·m |
| `Parking Brake Torque` | 3000 | Haydovchisiz to'xtatish tormozi, har g'ildirakda N·m |
| `Engine Off Brake Torque` | 400 | Dvigatel o'chganda yengil tormoz, har g'ildirakda N·m |
| `Max Fuel` | 45 | Bak hajmi |
| `Starting Fuel` | 45 | Boshlang'ich yoqilg'i |
| `Idle Fuel Per Second` | 0.03 | Bo'sh ishlash sarfi, L/s |
| `Full Throttle Fuel Per Second` | 0.5 | To'liq gaz + yuqori tezlik sarfi, L/s |
| `Fuel Speed Reference` | 20 | To'liq sarf hisoblanadigan tezlik, m/s |
| `Fuel Standstill Speed Factor` | 0.35 | To'xtab turib to'liq gazdagi sarf ulushi |
| `Max Health` | 1000 | Maksimal HP |
| `Starting Health` | 1000 | Boshlang'ich HP |
| `Configure Rigidbody On Awake` | true | Interpolatsiya, ContinuousDynamic, massa markazi |
| `Override Center Of Mass` | true | Massa markazini almashtirish |
| `Center Of Mass` | (0, 0.45, 0) | Past massa markazi (barqarorlik) |
| `Start Engine On Driver Enter` | true | Haydovchi kirganda dvigatelni avtomatik ishga tushirish |
| `Speed Event Threshold Kmh` | 0.5 | `SpeedChanged` yuboriladigan eng kichik o'zgarish, km/h |

**Eventlar:**

| Event | Argumentlar | Qachon |
|---|---|---|
| `EngineStarted` | — | Dvigatel ishga tushganda |
| `EngineStopped` | — | Dvigatel to'xtaganda (yoqilg'i/HP tugashi, haydovchi chiqishi) |
| `SpeedChanged` | `float kmh` (ishorasiz) | Tezlik `speedEventThresholdKmh` dan ko'p o'zgarganda |
| `FuelChanged` | `float current, float max` | Yoqilg'i o'zgarganda |
| `Damaged` | `float applied` | Shikastlanganda qo'llanilgan zarar |
| `HealthChanged` | `float current, float max` | HP o'zgarganda |
| `Refueled` | `float added, float current, float max` | `Refuel` muvaffaqiyatli bo'lganda (qo'shilgan miqdor > 0) |

**Metod va property'lar:** `StartEngine()`, `StopEngine()`, `Refuel(amount)`, `ApplyDamage(amount)`, `Repair(amount)`, `RestoreState(fuel, health)`, `CalculateFuelConsumption(gaz, tezlik)`, `EvaluateEngineTorque(gaz, tezlik)`, `CalculateMaxSteerAngle(tezlik)`, `ClampSpeed(velocity, forward, maxForward, maxReverse)`; `IsOperational`, `IsEngineRunning`, `HasDriver`, `CurrentFuel`, `MaxFuel`, `CurrentHealth`, `MaxHealth`, `SignedSpeedMetersPerSecond`, `CurrentSpeedKmh`, `SignedSpeedKmh`, `CurrentSteerAngle`, `DriveState`, `Input`; interfeys: `VehicleTransform`, `OnDriverEnter`, `OnDriverExit`.

### 6.2. VehicleInputReader

| Maydon | Standart | Izoh |
|---|---|---|
| `Steer Joystick` | bo'sh | `VirtualJoystick` (odatda piyoda `MoveJoystick` bilan bir xil); x o'qi ishlatiladi |
| `Gas Button` | bo'sh | `TouchButton` (bosib turish) |
| `Brake Button` | bo'sh | `TouchButton` (tormoz/orqaga, bosib turish) |
| `Handbrake Button` | bo'sh | `TouchButton` (ixtiyoriy) |
| `Vehicle Controls Root` | bo'sh | Faqat mashinada ko'rinadigan tugmalar paneli |
| `Hide Controls By Default` | true | `Awake` da panelni yashirish |
| `Enable Keyboard Fallback` | true | W/S/A/D/Space |
| `Gas Key` | W | Gaz |
| `Brake Key` | S | Tormoz / orqaga |
| `Steer Left Key` | A | Chapga |
| `Steer Right Key` | D | O'ngga |
| `Handbrake Key` | Space | Qo'l tormozi |

Property'lar: `Steer`, `Throttle`, `Brake`, `HandbrakeHeld`, `IsUsingTouchInput`; metodlar: `ResetInput()`, `SetControlsVisible(bool)`.

### 6.3. VehicleStreamingAnchor

| Maydon | Standart | Izoh |
|---|---|---|
| `Vehicle Id` | bo'sh | Noyob ID (bo'sh bo'lsa: chunk prefabi + nom + mahalliy koordinata) |
| `Auto Detach From Chunk Parent` | true | `[Chunks]` ichidan doimiy ildizga `Start` da ko'chirish |
| `Save State On Disable` | true | `OnDisable` da holatni saqlash |
| `Restore Saved State` | true | Saqlangan holatni tiklash |
| `Follow Vehicle When Occupied` | true | O'rindiq band bo'lganda `ChunkManager` targetini mashinaga almashtirish |
| `Log Events` | false | Chunk/restore loglari |

Property'lar: `VehicleId`, `CurrentChunk`, `IsHiddenByStreaming`, `SavedStateCount` (static); metodlar: `SaveStateNow()`, `RestoreStateIfAvailable()`, `SetChunkManager(manager)`, `ClearSavedStates()` (static).

### 6.4. VehicleEnterExit va VehicleSeat (4-bosqich qo'shimchalari)

| Komponent | Maydon | Standart | Izoh |
|---|---|---|---|
| `VehicleEnterExit` | `Seats` | bo'sh | `VehicleSeat[]`; bo'sh bo'lsa bolalardan avtomatik |
| | `Enter Prompt` | "Kirish" | Interaksiya matni |
| | `Marker Anchor` | bo'sh (ildiz) | Marker nuqtasi |
| | `Camera Anchor` | bo'sh (ildiz) | Kamera mashina rejimi nuqtasi |
| | `Exit Offset` | (-2, 0, 0) | Haydovchi tushish siljishi (ExitPoint bo'lmasa) |
| | `Passenger Exit Offset` | (2, 0, 0) | Yo'lovchi tushish siljishi (ExitPoint bo'lmasa) |
| | `Snap Exit To Ground` | true | Tushish nuqtasini zamin raycast bilan tekislash |
| | `Exit Ground Mask` | Everything | Zamin qatlamlari |
| | `Exit Ground Probe Height` | 2.0 | Qidiruv boshlanish balandligi, m |
| | `Exit Ground Probe Distance` | 6.0 | Pastga qo'shimcha qidiruv, m |
| | `Exit Ground Lift` | 0.05 | Zamin ustidan ko'tarish, m |
| `VehicleSeat` | `Seat Type` | Driver | `Driver` yoki `Passenger` |
| | `Seat Anchor` | bo'sh (o'z transformi) | O'tirish nuqtasi |
| | `Exit Point` | bo'sh | Ixtiyoriy tushish nuqtasi |
| | `Available` | true | O'rindiq ochiqmi |

Property'lar: `HasAnyOccupant`, `SeatCount`, `FreePassengerSeatCount` (`VehicleEnterExit`); `IsOccupied`, `CanSeat` (`VehicleSeat`).

---

## 7. Yo'lovchi o'rni

1. **Sozlash:** 3.5-bo'limdagi kabi `VehicleSeat` (Seat Type = `Passenger`) qo'shing, `SeatAnchor` va ixtiyoriy `ExitPoint` bering. Bir nechta yo'lovchi o'rni qo'shsangiz, ularning hammasi ro'yxatga olinadi.
2. **Kirish qoidasi:**
   - Haydovchi o'rni bo'sh bo'lsa, interaksiya haydovchi sifatida kiradi (`PlayerController.EnterVehicle`).
   - Haydovchi allaqachon o'tirgan bo'lsa va bo'sh yo'lovchi o'rni bo'lsa, interaksiya yo'lovchi sifatida kiradi (`PlayerController.EnterVehicleAsPassenger` → `VehicleEnterExit.TryEnterAsPassenger`).
   - Haydovchisiz yo'lovchi o'rni ishlamaydi: `TryEnterAsPassenger` haydovchi yo'qligida `false` qaytaradi. Mashina to'la bo'lsa (haydovchi + barcha yo'lovchi o'rinlari band), `CanInteract` false bo'ladi.
3. **Nima o'zgaradi:**
   - Haydovchi: haydash boshqaruvi (`VehicleController`), kamera mashina rejimi, interaksiya tugmasi "Chiqish", chiqishda dvigatel to'xtaydi, `IVehicleController.OnDriverExit` chaqiriladi.
   - Yo'lovchi: faqat o'rindiqqa joylashadi (CharacterController o'chadi, transform o'rindiqqa ota-ona qilinadi) va "Chiqish"/`E` bilan tushadi. Yo'lovchi `OnDriverEnter/Exit` ni chaqirmaydi, kamera rejimi o'zgarmaydi, boshqaruv haydovchida qoladi.
4. **Cheklov:** bitta `ThirdPersonCamera` bitta haydovchini kuzatadi. Bir xil qurilmada ikki o'yinchi (`PlayerController`) bilan sinash uchun ikkinchi o'yinchiga alohida kamera bering yoki yo'lovchini API orqali (`EnterVehicleAsPassenger`) sinang. Hozircha o'yinda bitta mahalliy o'yinchi bor; yo'lovchi yo'li NPC haydovchi yoki keyingi bosqichlardagi multiplayer uchun tayyor.

---

## 8. Transport va streaming qoidalari

### 8.1. `VehicleStreamingAnchor` qanday ishlaydi

1. **Chunk aniqlash:** `CurrentChunk` = `ChunkManager.GetChunkAtWorldPosition(transform.position).GridPosition`. Mashina qaysi chunkda turgan bo'lsa, o'sha chunk unload/yuklanish hodisalariga qiziqadi.
2. **Saqlash (chunk unload, mashina bo'sh):** `ChunkUnloaded` kelganda, agar mashinada haydovchi/yo'lovchi bo'lmasa va mashina shu chunkda bo'lsa: `SaveStateNow()` — yoqilg'i, HP, dunyo pozitsiyasi, rotatsiyasi `SavedStates[vehicleId]` ga yoziladi; `_hiddenByStreaming = true`; `gameObject.SetActive(false)`.
3. **Tiklash (chunk load):** o'sha chunk `ChunkLoaded` bo'lganda mashina yana faollashtiriladi; keyingi `Update` da holat tiklanadi: `transform.SetPositionAndRotation`, `Rigidbody.velocity/angularVelocity = 0`, `VehicleController.RestoreState(yoqilg'i, HP)`. Yozuv lug'atdan o'chiriladi.
4. **Mashinada odam bo'lsa:** chunk unload mashinani yashirmaydi. `UpdateStreamingTarget()` o'rin egallanganini ko'rib, `ChunkManager.SetPlayer(mashina transformi)` ni chaqiradi — chunklar mashina ortidan yuklanadi. Barcha o'rindiqlar bo'shaganda oldingi target (odatda `Player` transformi) tiklanadi; `previous` bo'lmasa `PlayerController` topiladi.
5. **Chunk prefabi ichidagi mashina:** `Start` da anchor `transform` `[Chunks]` ichida ekanini ko'rib, `ChunkManager.transform` ostiga (doimiy ildizga) ko'chiradi (`Auto Detach From Chunk Parent = true`). Shundan keyin chunk prefabi bo'shatilsa ham mashina o'chmaydi; anchor uni chunk eventlari orqali yashirib/ko'rsatadi. Chunk prefabi qaytadan yaratilib, xuddi shu ID bilan ikkinchi mashina nusxasi paydo bo'lsa, ro'yxatdagi birinchi tirik anchor mashinani boshqarishda davom etadi va yangi nusxa yo'q qilinadi.
6. **Sahnaga to'g'ridan-to'g'ri qo'yilgan mashina:** anchor baribir chunk eventlarini tinglaydi; uning chunk'i bo'shatilganda yashiriladi va qayta yuklanganda tiklanadi.
7. **ChunkManager keyin yaratilsa:** `anchor.SetChunkManager(manager)` chaqiring yoki anchor sekundiga bir marta `ChunkManager` ni qidiradi.
8. **Saqlash doirasi:** holatlar faqat xotirada (`static Dictionary`), domen qayta yuklanishida (`SubsystemRegistration`) va `ClearSavedStates()` da tozalanadi. Diskka saqlash keyingi bosqichdagi save tizimining vazifasi. `VehicleId` noyob bo'lishi shart: bir xil ID ikki xil mashinaga bersangiz, ularning holati to'qnashadi va ikkinchi nusxa o'chiriladi.

### 8.2. ChunkManager ga kiritilgan o'zgarish

Faqat bitta o'qish property si qo'shildi (`Assets/Scripts/World/Streaming/ChunkManager.cs`, `SetPlayer` yonida):

```csharp
/// <summary>Streaming hozir kuzatayotgan transform (odatda Player yoki mashina).</summary>
public Transform StreamingTarget { get { return player; } }
```

Streaming mantiqi, radius, pooling yoki boshqa API o'zgartirilmadi. `VehicleStreamingAnchor` mavjud `ChunkLoaded`, `ChunkUnloaded`, `SetPlayer`, `GetChunkAtWorldPosition` va `transform` (doimiy ildiz) dan foydalanadi. `PlayerController.Start()` avvalgidek `ChunkManager.SetPlayer(playerTransform)` ni chaqiradi; mashinada o'tirganda anchor targetni vaqtincha mashinaga almashtiradi va chiqishda qaytaradi.

### 8.3. E'tibor beriladigan holatlar

- **Haydovchi chiqib ketganda mashina boshqa chunkda qolsa:** anchor mashinani doimiy ildizda saqlaydi; mashina yangi chunkda qoladi. Eski chunk bo'shatilganda mashina yashirilmaydi (u boshqa chunkda). Yangi chunk bo'shatilganda yashiriladi va keyin tiklanadi — pozitsiya yo'qolmaydi.
- **Bir nechta mashina:** har birining `vehicleId` si noyob bo'lsin. Har bir anchor `ChunkLoaded/ChunkUnloaded` ga obuna bo'ladi; 20–30 ta mashinagacha bu yengil.
- **Mashina o'yinchi ostida bo'lsa:** `VehicleEnterExit` va `VehicleStreamingAnchor` bir root da bo'lsin; aks holda anchor bandlikni ko'rmaydi va mashinani yashirib qo'yishi mumkin.
- **Piyoda rejimda mashina spawn bo'lishi:** chunk prefabi ichida mashina bo'lsa, u yuklanganda avtomatik `Start` qiladi va ro'yxatga qo'shiladi; alohida spawner shart emas.

---

## 9. Telefonda sinash bo'yicha qadamlar

1. **Player Settings > Active Input Handling** `Input Manager (Old)` yoki `Both` (yangi Input System paketi ishlatilmaydi).
2. 3-bosqichdagi `Player`, kamera va Canvas sozlamalari ishlayotgan bo'lsin.
3. 3–6-bo'limlar bo'yicha mashina prefabi (`VehicleController`, `VehicleEnterExit`, `VehicleStreamingAnchor`, `Rigidbody`, 4 `WheelCollider`, o'rindiqlar) va `VehicleControls` panelini yig'ing.
4. `ChunkManager.Show Debug Overlay` ni yoqing (chunk holatini ko'rish uchun; sinovdan keyin o'chiring).
5. **Build And Run** (Android yoki Unity Remote) qiling.
6. Ro'yxat:
   - [ ] Piyoda rejimda `VehicleControls` paneli ko'rinmaydi; joystick, sakrash/yugurish/interaksiya avvalgidek ishlaydi.
   - [ ] Mashina yoniga borganda "Kirish" va marker chiqadi; bosilganda `VehicleControls` paneli paydo bo'ladi, interaksiya tugmasi "Chiqish" bo'ladi, kamera mashina orqasiga o'tadi.
   - [ ] Gaz tugmasi (yoki `W`) bosilganda mashina tezlashadi; tezlik ~100 km/h dan oshmaydi.
   - [ ] Joystick chap/o'ng (yoki `A/D`) bilan mashina buriladi; yuqori tezlikda burilish sezilarli kamayadi; to'xtab turganda rul to'liq buriladi.
   - [ ] Tormoz (yoki `S`) mashinani to'xtatadi; to'xtagach yana bosib turilsa orqaga ketadi, tezlik ~29 km/h dan oshmaydi.
   - [ ] Qo'l tormozi (tugma yoki `Space`) orqa g'ildiraklarni ushlaydi, mashina sekin to'xtaydi/sirpanadi; gaz momenti 0.
   - [ ] Gazni qo'yib yuborganda mashina erkin siljiydi (Neutral); dvigatel o'chsa (yoqilg'i 0) mashina sekin to'xtaydi.
   - [ ] Yoqilg'i sarfi: uzoq gaz bilan kamayadi, bo'sh ishlashda sekin kamayadi; 0 bo'lganda dvigatel o'chadi, "Chiqish" ishlaydi. (Test uchun `Refuel` ni skript orqali chaqiring.)
   - [ ] HP: test skriptida `ApplyDamage` chaqirilganda HP kamayadi; 0 bo'lganda dvigatel o'chadi, yangi haydovchi mina olmaydi; `Repair` dan keyin ishlaydi.
   - [ ] Mashinadan "Chiqish" tugmasi (yoki `E`) bilan chiqilganda o'yinchi mashina yonida, yerga tekislangan holatda turadi; kamera piyoda rejimga qaytadi; mashina qo'l tormozida turadi.
   - [ ] Yo'lovchi o'rni: haydovchi o'tirganda ikkinchi o'yinchi (yoki API test) yo'lovchi sifatida kiradi; yo'lovchi kamera rejimini o'zgartirmaydi; yo'lovchi mustaqil tushadi, haydovchi haydashda davom etadi.
   - [ ] Streaming: mashinani chunk chegarasidan o'tkazib haydang — mashina va o'yinchi yo'qolmaydi, debug xarita mashina chunkini ko'rsatadi.
   - [ ] Mashinani bir chunkda qoldirib, piyoda uzoqroqqa boring (chunk bo'shatilsin) — mashina yashirinadi; qaytib kelsangiz o'sha joyda, o'sha yoqilg'i/HP bilan qaytadi.
   - [ ] Kamera mashina atrofida aylanadi, devor orqasiga o'tmaydi; `Vehicle` qatlami kolleksiyadan chiqarilgan.
   - [ ] O'rta darajadagi telefonda kadr tezligi barqaror (maqsad 60 FPS); Profiler'da `VehicleController.FixedUpdate` da ajratish (allocation) yo'q.

### Muammolar va yechimlar

| Alomat | Sabab va yechim |
|---|---|
| Mashina harakatlanmaydi | `Front Wheels`/`Rear Wheels` bo'sh yoki `Drive Front/Rear Wheels` ikkalasi `false`; `Rigidbody` yo'q yoki `Is Kinematic = true`; `VehicleInput` bog'lanmagan; dvigatel ishlamayapti (yoqilg'i/HP 0 yoki `Start Engine On Driver Enter = false` va gaz bosilmagan); g'ildiraklar yerga tegmayapti (radius/pozitsiya); qo'l tormozi bosilib qolgan. |
| Mashina sakraydi, ag'dariladi yoki titraydi | G'ildirak `y`/`radius`/`suspensionDistance` mos emas; spring/damper qattiq; massa markazi baland (`Center Of Mass` ni pastga tushiring); korpus kollayderi g'ildiraklarga tegib turadi; tezlik katta uchun `ContinuousDynamic` yoqilganini tekshiring. |
| Rul teskari yoki noto'g'ri | Mashina root old tomoni `+Z` bo'lsin; vizual model orqaga qarasa `Visual` ni 180° burang; joystick/`Steer Joystick` to'g'ri bog'langanmi; klaviaturada `A/D` joyi. |
| Gaz va tormoz joyi almashgan | `VehicleInputReader` da `Gas Button`/`Brake Button`, `Gas Key`/`Brake Key` havolalarini tekshiring; panel ustidagi boshqa tugmalar to'smayotganini ko'ring. |
| Yoqilg'i juda tez tugaydi | `Idle Fuel Per Second`, `Full Throttle Fuel Per Second`, `Fuel Speed Reference`, `Max Fuel` ni sozlang. |
| Chunk bo'shatilganda mashina yashirinmaydi/tiklanmaydi | Root da `VehicleStreamingAnchor` bormi; `ChunkManager` sahnada bormi (`SetChunkManager` yoki avtomatik qidiruv); mashinada odam yo'qmi; `Log Events` ni yoqib loglarni ko'ring; `Vehicle Id` noyobmi; mashina aynan o'sha chunkdami (`CurrentChunk`). |
| Mashina ikki marta paydo bo'ladi | Bir xil `Vehicle Id` ishlatilgan yoki sahnada qo'lda qo'yilgan mashina bilan chunk prefabidagi mashina bir xil ID da; har biriga noyob ID bering. Registry yangi nusxani o'chiradi, lekin ID to'qnashmasligi kerak. |
| Haydash paytida mashina yo'qoladi | `VehicleStreamingAnchor` va `VehicleEnterExit` turli obyektlarda (bir root da bo'lsin); `Auto Detach From Chunk Parent` o'chirilgan va mashina chunk prefabi bolasi; anchor `VehicleEnterExit.HasAnyOccupant` ni ko'rmayapti. |
| Yoqilg'i/HP tugagach chiqib bo'lmayapti | "Chiqish" tugmasi yoki `E` `PlayerInputReader.Interact Button` bilan bog'langan bo'lsin; chiqish `IsOperational` ni tekshirmaydi, shuning uchun ishlashi kerak. |
| G'ildirak vizuallari noto'g'ri joyda yoki aylanmayapti | `Wheel Visuals` juftliklarida `Wheel` = `WheelCollider`, `Visual` = alohida vizual transform; vizual model o'qini g'ildirak o'qiga moslang; vizualni `WheelCollider` obyektining bolasi qilmang. |
| "Kirish" chiqadi, lekin mashinaga o'tilmaydi | `VehicleController.IsOperational` false (yoqilg'i/HP 0); `VehicleEnterExit` va `VehicleController` bir root/ota-ota zanjirida; `PlayerController` da `VehicleEnterExit` interfeysi topilganini tekshiring. |
| Kameraga mashina qatlami to'sadi | `ThirdPersonCamera.Collision Mask` dan `Vehicle` qatlamini chiqarib tashlang; `CameraAnchor` ni tomdan yuqoriroq qo'ying. |
| `EngineStarted`/`SpeedChanged` eventlari kelmayapti | Obuna haydovchi kirishidan oldin qilingan bo'lsin; `SpeedChanged` 0.5 km/h chegaradan o'tganda yuboriladi (`Speed Event Threshold Kmh`); yoqilg'i quyish eventi `Refueled` deb nomlangan (`Refuel` — metod). |
| Mashinadan chiqqach streaming piyoda o'yinchiga qaytmayapti | Anchor `Update` ishlayotgan bo'lsin (mashina yashirin emas); `Follow Vehicle When Occupied = true`; chiqishdan keyin anchor `PlayerController` yoki oldingi targetni tiklaydi. |

---

## 10. Tekshiruv natijalari

- **Kompilyatsiya:** 27 ta skript (7 streaming + 17 3-bosqich + 3 yangi) .NET 8 / C# 9 kompilyatorida Unity API stub'lari bilan **0 xato, 0 ogohlantirish**. Oldingi 24 ta skript ham xatosiz qoldi.
- **4-bosqich avtomatik testlari (stub muhitida):**
  - `VehicleController` boshlang'ich holati, dvigatelning haydovchi kirganda ishga tushishi, `EngineStarted/Stopped` takrorlanmasligi;
  - yoqilg'i sarfi formulasi (bo'sh 0.03, to'liq gaz + tezlik 0.5, oraliq qiymatlar, tezlikka bog'liqlik, cheklov);
  - `Refuel` (qo'shish, bakdan oshmaslik, to'la bakda 0, `FuelChanged`/`Refueled` eventlari);
  - yoqilg'i tugaganda `UpdateFuel` dvigatelni o'chirishi, `IsOperational = false`, qayta yoqib bo'lmasligi, `Refuel` dan keyin qayta ishga tushishi;
  - `ApplyDamage`/`Repair` (300, 700, 0 HP, cheklangan zarar, `Damaged`/`HealthChanged`, HP 0 da dvigatel o'chishi);
  - moment egri chizig'i (0 tezlikda 2200 N·m, tezlik bilan kamayishi, gaz 0 da 0, ishlamaydigan mashinada 0);
  - rul chegarasi (0 tezlikda 32°, 28 m/s da 9°, oraliqda oraliq) va `ClampSpeed` (oldinga 28, orqaga -8, yon tezlik saqlanishi);
  - `FixedUpdate`: Forward/Brake/Reverse/Handbrake/Neutral rejimlari, old/orqa g'ildirak moment taqsimoti (orqa 2×1100 N·m, old 0), rul old g'ildiraklarda, xizmat tormozi 3500, qo'l tormozi orqada 5000, orqaga moment -605, tezlik cheklovi, haydovchisiz to'xtatish tormozi 3000, dvigatel o'chganda yengil tormoz 400;
  - `VehicleInputReader`: panel boshqaruvi, gaz/tormoz/qo'l tormozi tugmalari, `IsUsingTouchInput`, `ResetInput`;
  - `VehicleEnterExit`: 1 haydovchi + 1 yo'lovchi, haydovchisiz yo'lovchi kira olmasligi, band o'rindiqqa kirishning bloklanishi, to'la mashina, yo'lovchi va haydovchining mustaqil chiqishi, bo'shagach qayta kirish.
- **Oldingi tekshiruvlar:** `WorldGrid`/JSON, `PlayerStats`, `TouchButton`, `TouchLookArea` testlari ham o'tdi ("STAGE3 CHECKS PASSED", "STAGE4 CHECKS PASSED", "ALL CHECKS PASSED").
- **Bajarilmagan:** Unity Editor Play rejimi, haqiqiy `WheelCollider` fizikasi, vizual g'ildiraklar, kamera mashina rejimi, telefonda sensorli boshqaruv, `VehicleStreamingAnchor` ning real chunk yuklash/bo'shatish bilan ishlashi va yo'lovchi o'rni ikkinchi o'yinchi bilan sinalmagan. Bular 9-bo'limdagi ro'yxat bo'yicha Unity'da tekshirilishi kerak.

---

## 11. 5-bosqich (do'kon va UI interaksiya tizimi) uchun nima kerak

1. **Yoqilg'i quyish stansiyasi (zapravka):** `InteractableBehaviour` dan meros oluvchi `RefuelStation` (prompt "Yoqilg'i quyish", `CanInteract` mashina yaqinida/pul yetarli bo'lsa, `Interact` → `VehicleController.Refuel(amount)`), narx va pul tizimi.
2. **HUD:** `VehicleController` eventlariga obuna bo'luvchi spidometr (km/h, `DriveState`), yoqilg'i/HP indikatorlari; `PlayerStats` uchun HP/stamina HUD; uGUI (`Text`/`Image`) yoki keyingi bosqichda tanlangan UI yechimi; mobil xavfsiz zona (Safe Area).
3. **Pul va do'kon ma'lumotlari:** `Assets/Data/Items/`, `Assets/Data/Places/` ostida ScriptableObject katalogi (narxlar, inventar, xizmatlar); o'yinchi pul hamyoni (`PlayerStats` ga yoki alohida `PlayerWallet` ga).
4. **Umumiy UI interaksiya:** do'kon oynasi (ochish/yopish, savat, sotib olish), dialog oynasi; `InteractionPromptView` allaqachon "Gaplashish" kabi matnni qo'llab-quvvatlaydi — NPC yoki peshtaxtalar shunchaki `InteractableBehaviour` dan meros oladi.
5. **Transportdan foydalanish:** `VehicleController.Refuel`, `ApplyDamage`, `Repair`, `DriveState` va eventlar tayyor; HUD va zapravka ularga ulanadi. Yoqilg'i/HP ni diskka saqlash uchun `VehicleStreamingAnchor.SaveStateNow()` va saqlangan `vehicleId` ro'yxatidan foydalaniladi (save tizimi keyingi bosqichda).
