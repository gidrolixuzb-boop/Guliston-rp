# Guliston RP — 5-bosqich: Do'kon va UI interaksiya tizimi

Bu hujjat 5-bosqichda qo'shilgan pul, inventar, do'kon/xizmat stansiyalari, HUD, Toast, ShopView, NPC dialog va `SaveSystem` tizimlarini yig'ish va sozlash bo'yicha qo'llanma. Skriptlar `Assets/Scripts/` ostida, ma'lumot kataloglari `Assets/Data/Items/` va `Assets/Data/Places/` ostida. Tashqi paketlar ishlatilmaydi; faqat uGUI (`UnityEngine.UI`).

## 1. Skriptlar ro'yxati

### Ma'lumot (Data)
- `Assets/Scripts/Data/ItemDefinition.cs` — tovar (ScriptableObject): `id`, `displayName`, `description`, `category`, `price`, `icon`, `maxStack`. `CreateAssetMenu: Guliston/Data/Item Definition`.
- `Assets/Scripts/Data/ShopDefinition.cs` — do'kon (ScriptableObject): `id`, `displayName`, `shopType`, `promptText`, `greetingText`, `offers` (`ShopOffer`: `item` + `priceOverride`). `CreateAssetMenu: Guliston/Data/Shop Definition`.

### Pul va inventar (Economy)
- `Assets/Scripts/Economy/PlayerWallet.cs` — joriy pul (So'm, `long`), `Add`, `TrySpend`, `SetMoney`, `ResetWallet`, `CanAfford`, `MoneyChanged(long)`, `FormatSom(long)`.
- `Assets/Scripts/Economy/Inventory.cs` — uyumlar (stack) bilan inventar: `Add`, `Remove`, `TryRemove`, `GetCount`, `Has`, `CanAdd`, `Clear`, `InventoryChanged`, `ItemAdded`, `ItemRemoved`.
- `Assets/Scripts/Economy/ShopLogic.cs` — sof savdo qoidalari: `TryBuy`, `TryBuyOffer`, `PurchaseResult`.
- `Assets/Scripts/Economy/StationLogic.cs` — yoqilg'i va ta'mirlash qoidalari: `CalculateFuelCost`, `CalculateRepairCost`, `TryRefuel`, `TryRepair`, `ServiceResult`.
- `Assets/Scripts/Economy/StationVehicleFinder.cs` — mashinani topish (o'yinchi mashinada yoki stansiya yaqinida).

### Interaksiya (Interaction)
- `Assets/Scripts/Interaction/ShopInteractable.cs` — `InteractableBehaviour`; "Sotib olish"/"Gaplashish" taklifi, `ShopView` ni ochadi.
- `Assets/Scripts/Interaction/FuelStationInteractable.cs` — zapravka: bakni to'liq to'ldiradi, litri narxi va to'lov.
- `Assets/Scripts/Interaction/RepairStationInteractable.cs` — avtoservis: HP foiziga bog'liq narx.
- `Assets/Scripts/Interaction/NpcDialogueInteractable.cs` — matnlar ro'yxati, keyingi/chiqish; `DialogueStarted`/`DialogueEnded`, virtual `OnDialogueStarted`/`OnDialogueFinished`.
- `Assets/Scripts/World/Locations/PlaceInteractableFactory.cs` — `places[].type` ni interaktiv turiga/do'kon turiga aylantiradi (`ResolveKind`, `ResolveShopType`, `AttachTo`).

### UI
- `Assets/Scripts/UI/UiModalState.cs` — modal oynalar hisoblagichi (`Push`/`Pop`/`IsOpen`).
- `Assets/Scripts/UI/SafeAreaFitter.cs` — notch/status bar uchun RectTransform anchor moslash.
- `Assets/Scripts/UI/ToastView.cs` — qisqa xabarlar (`Show` static).
- `Assets/Scripts/UI/ShopItemRow.cs` — do'kon qatori (nom, narx, "Sotib olish").
- `Assets/Scripts/UI/ShopView.cs` — do'kon oynasi (ro'yxat, narx, sotib olish, yopish, modal bloklash).
- `Assets/Scripts/UI/DialogueView.cs` — NPC dialog oynasi (matn, "Keyingi"/"Yopish", modal bloklash).
- `Assets/Scripts/UI/HudView.cs` — pul, HP/stamina, spidometr, yoqilg'i/HP, mashina paneli, past ko'rsatkich ogohlantirishlari.

### Saqlash (Save)
- `Assets/Scripts/Save/SaveSystem.cs` — JSON saqlash/yuklash, avtosaqlash, bitta slot, `Save()`/`Load()`/`DeleteSaveFile()`.

### O'zgartirilgan mavjud skriptlar
- `Assets/Scripts/Player/PlayerInputReader.cs` — modal UI ochiq bo'lsa harakat, sakrash, interaksiya va kamera kirishini to'xtatadi.
- `Assets/Scripts/Vehicles/VehicleStreamingAnchor.cs` — `VehicleSaveState`, `SaveAllActive()`, `ExportStates()`, `ImportStates()` (5-bosqich `SaveSystem` bilan bog'lash uchun).

## 2. Ma'lumot kataloglari

`Assets/Data/Items/` ostida 10 ta namuna tovar (`suv`, `non`, `somsa`, `osh`, `choy`, `dori`, `benzin_kanistri`, `telefon`, `futbolka`, `batareya`). `Assets/Data/Places/` ostida 6 ta do'kon (`shop_minimarket`, `shop_choyxona`, `shop_avtosalon`, `shop_avtoservis`, `shop_kiyim_dokoni`, `shop_zapravka`). Har bir `.asset` fayl Unity'da ochilganda import bo'ladi. Ikonkalar hozir bo'sh (`icon: {fileID: 0}`); keyinroq rasm biriktiriladi.

Do'kon turlari (`ShopType` enum, tartibni o'zgartirmang):
`Minimarket=0`, `Choyxona=1`, `Avtosalon=2`, `Avtoservis=3`, `KiyimDokoni=4`, `Zapravka=5`, `Boshqa=6`.

Tovar kategoriyalari (`ItemCategory`): `Food=0`, `Drink=1`, `Medicine=2`, `Fuel=3`, `Electronics=4`, `Clothing=5`, `Other=6`.

## 3. Prefab/Canvas yig'ish qadamlari

### 3.1. Canvas va Safe Area
1. Sahna ichida `Canvas` (Screen Space - Overlay) yarating: `CanvasScaler` (UI Scale Mode = Scale With Screen Size, Reference Resolution = 1920 x 1080, Match = 0.5), `GraphicRaycaster`.
2. `Canvas` ichida `SafeArea` (RectTransform) yarating va unga `SafeAreaFitter` komponentini qo'shing (target — o'sha RectTransform). HUD va modal oynalar shu panel ichida tursin (notch uchun).
3. `EventSystem` (Standalone Input Module) sahnada bo'lishi shart.

### 3.2. HUD
1. `SafeArea` ichida `HudRoot` (RectTransform) yarating.
2. `HudView` komponentini `HudRoot` ga qo'shing.
3. `HudView` maydonlariga Text/Image elementlarini ulang: `moneyText`, `healthText`, `staminaText`, `healthFill`, `staminaFill`, `vehiclePanel`, `speedText`, `fuelText`, `vehicleHealthText`, `fuelFill`, `vehicleHealthFill`.
4. `HudView` havolalari: `playerController`, `playerStats`, `wallet` (bo'sh qoldirilsa `FindObjectOfType` orqali avtomatik topiladi).
5. `vehiclePanel` — mashina paneli ildizi; mashinadan tushganda `HudView` uni o'chiradi.

### 3.3. Toast
1. `SafeArea` ichida `ToastPanel` (bola obyekt) yarating: markazda katta Text va fon (Image).
2. `ToastView` komponentini `Canvas` yoki doimiy ildizga qo'shing; `toastRoot` = `ToastPanel`, `messageText` = Text.
3. `ToastPanel` Awake'da yashiriladi (`SetActive(false)`); `ToastView.Show("matn")` orqali ko'rsatiladi.

### 3.4. ShopView
1. `SafeArea` ichida `ShopPanel` (bola obyekt) yarating: sarlavha Text, pul Text, salomlashuv Text, `ScrollView` (content RectTransform), yopish Button.
2. `ShopView` komponentini `Canvas` yoki doimiy ildizga qo'shing; `panelRoot` = `ShopPanel`, `titleText`, `moneyText`, `greetingText`, `contentRoot`, `rowPrefab`, `closeButton`.
3. `ShopPanel` Awake'da yashiriladi.
4. `ShopItemRow` prefabini yarating: ildizda `ShopItemRow`, bolalarida `nameText` (Text), `priceText` (Text), `buyButton` (Button). Prefabni `ShopView.rowPrefab` ga biriktiring. Vertical Layout Group tavsiya etiladi.

### 3.5. DialogueView
1. `SafeArea` ichida `DialoguePanel` (bola obyekt): ma'ruzachi ismi Text, matn Text, "Keyingi" Button, "Yopish" Button.
2. `DialogueView` komponentini doimiy ildizga qo'shing; maydonlarni ulang. `nextButtonText` ixtiyoriy (oxirgi matnda "Yopish" ko'rsatadi).

### 3.6. Interaktivlar
- Do'kon oldiga bo'sh GameObject yarating, unga `ShopInteractable` qo'shing va `Shop` maydoniga `Assets/Data/Places/shop_*.asset` ni torting. `ShopView` avtomatik topiladi (yoki `SetShopView` orqali ulang).
- Zapravka oldiga `FuelStationInteractable` (narx: `pricePerLiter`, masalan 8000 so'm/litr).
- Avtoservis oldiga `RepairStationInteractable` (`pricePerPercent`, masalan 2000 so'm/%).
- NPC oldiga `NpcDialogueInteractable` va `lines` massivini to'ldiring.
- `PlaceInteractableFactory.ResolveKind(placeType)` va `AttachTo(host, placeType, shop)` orqali chunk prefablarida joy turi bo'yicha avtomatik qo'shish mumkin; chunk prefablari hali yo'q bo'lsa, qo'lda qo'yish ham mumkin.

### 3.7. SaveSystem
1. Sahna ichida `SaveSystem` komponentini qo'shing (masalan, `Bootstrap` obyektida).
2. `wallet`, `inventory`, `playerTransform` (yoki `playerController`) ulang.
3. `itemDefinitions` ga `Assets/Data/Items/` ostidagi barcha 10 ta item assetini torting (ID bo'yicha inventar tiklash uchun).
4. `fileName` = `guliston_save.json`, `autoSaveEnabled` = true, `autoSaveIntervalSeconds` = 60, `loadOnStart` = true.
5. Saqlash yo'li: `Application.persistentDataPath` (mobil qurilmada). Test/debug uchun `saveDirectoryOverride` maydoni ishlatiladi.

## 4. Inspector maydonlari jadvali

| Komponent | Maydon | Turi | Vazifa |
|---|---|---|---|
| `PlayerWallet` | `startingMoney` | long | Boshlang'ich pul (so'm) |
| `Inventory` | `maxSlots` | int | Maksimal uyumlar (slotlar) soni |
| `ItemDefinition` | `id`, `displayName`, `category`, `price`, `icon`, `maxStack` | mixed | Tovar katalogi |
| `ShopDefinition` | `id`, `displayName`, `shopType`, `promptText`, `greetingText`, `offers` | mixed | Do'kon katalogi |
| `ShopInteractable` | `shop`, `shopView`, `promptOverride`, `interactionAnchor`, `markerAnchor` | mixed | Do'kon interaktivligi |
| `FuelStationInteractable` | `pricePerLiter`, `vehicleSearchRange`, `refreshInterval`, `player` | mixed | Zapravka |
| `RepairStationInteractable` | `pricePerPercent`, `vehicleSearchRange`, `refreshInterval`, `player` | mixed | Avtoservis |
| `NpcDialogueInteractable` | `npcName`, `promptText`, `lines`, `loopLines`, `dialogueView` | mixed | NPC dialog |
| `HudView` | `playerController`, `playerStats`, `wallet`, `moneyText`, `healthText`, `staminaText`, `healthFill`, `staminaFill`, `vehiclePanel`, `speedText`, `fuelText`, `vehicleHealthText`, `fuelFill`, `vehicleHealthFill`, `lowFuelThreshold`, `lowPlayerHealthThreshold`, `lowVehicleHealthThreshold` | mixed | HUD |
| `SafeAreaFitter` | `target` | RectTransform | Notch uchun |
| `ToastView` | `toastRoot`, `messageText`, `displayDuration` | mixed | Qisqa xabarlar |
| `ShopView` | `panelRoot`, `titleText`, `moneyText`, `greetingText`, `contentRoot`, `rowPrefab`, `closeButton` | mixed | Do'kon oynasi |
| `DialogueView` | `panelRoot`, `speakerText`, `bodyText`, `nextButtonText`, `nextButton`, `closeButton`, `nextLabel`, `closeLabel` | mixed | Dialog oynasi |
| `ShopItemRow` | `nameText`, `priceText`, `buyButton` | mixed | Do'kon qatori |
| `SaveSystem` | `wallet`, `inventory`, `playerTransform`, `playerController`, `itemDefinitions`, `fileName`, `saveDirectoryOverride`, `autoSaveEnabled`, `autoSaveIntervalSeconds`, `loadOnStart`, `logEvents` | mixed | Saqlash |

## 5. O'zbekcha matnlar misoli

- Pul: `PlayerWallet.FormatSom(1234567)` → `"1 234 567 so'm"`.
- Do'kon: sarlavha `"Minimarket 24/7"`, taklif matni `"Sotib olish"`, salomlashuv `"Xush kelibsiz!"`.
- Xarid: `"Sotib olindi: Suv (0,5 l) (3 000 so'm)"`, `"Pul yetarli emas! Kerak: 3 000 so'm, sizda: 1 000 so'm"`, `"Inventar to'la!"`.
- Yoqilg'i: `"Yoqilg'i quyildi: 35.0 l, 280 000 so'm"`, `"Bak to'la."`, `"Pul yetarli emas! Kerak: 280 000 so'm, sizda: 100 000 so'm"`.
- Ta'mirlash: `"Mashina ta'mirlandi: +500 HP, 100 000 so'm"`, `"Mashina ta'mirlashga muhtoj emas."`.
- Ogohlantirishlar: `"Yoqilg'i kam! Zapravkaga boring."`, `"Salomatligingiz past! Ehtiyot bo'ling."`, `"Mashina shikastlangan! Avtoservisga boring."`.
- Dialog: tugmalar `"Keyingi"` va `"Yopish"`.

## 6. Muammolar jadvali

| Muammo | Sabab | Yechim |
|---|---|---|
| `ScriptableObject` asset ochilmaydi | Unity birinchi ochilishda `.meta` yaratadi; asset qo'lda yaratilgan bo'lsa GUID noto'g'ri bo'lishi mumkin | Unity Editor'da `Assets -> Create -> Guliston -> Data -> ...` orqali qayta yarating yoki `.asset` faylni qayta import qiling |
| `ShopView` ochilmaydi | `panelRoot` doimiy ildizga emas, o'zi turgan obyektga bog'langan | `panelRoot` ni alohida bola panel qiling; `ShopView` doimiy ildizda tursin |
| Modal oynada o'yinchi yuradi | `UiModalState.Push/Pop` juft emas yoki `PlayerInputReader` yangilanmagan | Har bir `Open` da `Push`, har bir `Close` da `Pop` chaqirilganini tekshiring; `PlayerInputReader` da `using Guliston.UI;` borligini tekshiring |
| Kamera modal paytida buriladi | `TouchLookArea` pending deltasi tozalanmagan | `PlayerInputReader` modal kirishda `lookArea.ResetInput()` chaqiradi; `lookArea` havolasi ulanganini tekshiring |
| Inventar yuklanmaydi | `SaveSystem.itemDefinitions` bo'sh | Barcha 10 ta item assetni `itemDefinitions` ga torting |
| Mashina holati saqlanmaydi | `VehicleStreamingAnchor` ro'yxatga olinmagan yoki `SaveAllActive()` chaqirilmagan | `SaveSystem.Save()` `VehicleStreamingAnchor.SaveAllActive()` ni o'zi chaqiradi; anchorlarning `Awake` ishlaganini (prefabda komponent borligini) tekshiring |
| Yoqilg'i to'lovi noto'g'ri | `pricePerLiter` 0 yoki manfiy | Inspector'da musbat qiymat (masalan 8000) qo'ying |
| Ta'mirlash narxi 0 | `pricePerPercent` 0 | Musbat qiymat (masalan 2000) qo'ying |
| `FindObjectOfType` null | Komponent sahnada yo'q | HUD/Toast/Shop/Dialogue komponentlarini doimiy ildizga qo'shing |
| Safe Area ishlamaydi | `SafeAreaFitter.target` null | `target` ni `SafeArea` RectTransform ga ulang yoki komponentni shu RectTransform ga qo'ying |

## 7. Telefonda sinash ro'yxati (Unity Play rejimi bu muhitda o'tkazilmagan)

- [ ] 1920x1080 mos yozuvda HUD o'qiladi; katta shriftlar.
- [ ] Notch va status bar ostida elementlar ko'rinmaydi (`SafeAreaFitter`).
- [ ] Pul, HP, stamina eventlar orqali yangilanadi (har kadrda emas).
- [ ] Mashina paneli faqat mashinada ko'rinadi; chiqishda yashiriladi.
- [ ] Yoqilg'i kam bo'lganda Toast ko'rinadi (bir marta, histerezis bilan).
- [ ] HP kam bo'lganda Toast ko'rinadi.
- [ ] Do'kon ochilganda o'yinchi harakati va kamera to'xtaydi; yopilganda qayta ishlaydi.
- [ ] Do'kon ro'yxatidan sotib olish ishlaydi; pul yetmasa Toast chiqadi.
- [ ] Inventar to'lganda xarid rad etiladi.
- [ ] Zapravkada bak to'liq to'ldiriladi; pul yechiladi; pul yetmasa xabar.
- [ ] Avtoservisda HP foiziga bog'liq narx to'g'ri; pul yetmasa xabar.
- [ ] NPC dialogda "Keyingi"/"Yopish" ishlaydi.
- [ ] Saqlash: o'yinni yopib qayta ochganda pul, inventar, pozitsiya va mashina holati tiklanadi.
- [ ] Avtosaqlash 60 sekundda bir marta ishlaydi; ilova fonda qolganda saqlanadi.
- [ ] `PlaceInteractableFactory` joy turlarini to'g'ri aniqlaydi (zapravka, avtoservis, minimarket va h.k.).
- [ ] Eski 27 ta skript va streaming tizimi buzilmagan (regressiya).

## 8. Tekshiruv holati (bu muhitda)

- **C# kompilyatsiyasi:** barcha 47 ta skript .NET 8 / C# 9 kompilyatorida Unity API stub'lari bilan xatosiz kompilyatsiya qilindi (0 xato, 0 ogohlantirish). Oldingi 27 ta skript ham xatosiz qoldi.
- **Mantiq testlari (stub muhitida):** `PlayerWallet` (Add/TrySpend/MoneyChanged, FormatSom), `Inventory` (stack limit, qo'shish/olib tashlash, son so'rovi), `ShopLogic` (muvaffaqiyat va pul yetmasligi, inventar to'la, priceOverride), `StationLogic` (yoqilg'i to'lovi, ta'mirlash narxi HP foiziga), `PlaceInteractableFactory` (joy turi → interaktiv turi/do'kon turi), `UiModalState` (push/pop), `SaveSystem` (JSON roundtrip: pul, inventar, pozitsiya, yaw, mashina holati), `VehicleStreamingAnchor` (SaveStateNow/Import/Export) o'tdi.
- **Unity Play rejimi:** ushbu muhitda Unity yo'qligi sababli **o'tkazilmagan**. uGUI tugmalari, CanvasScaler, Safe Area, `WheelCollider` fizikasi, sensorli boshqaruv va real qurilmada FPS o'lchovi sinovdan o'tmagan. Yuqoridagi ro'yxatni Unity Editor va real qurilmada bajarish kerak.
- **Sinalmagan:** do'kon oynasi animatsiyasi, ro'yxat scrolli, telefon klaviaturasi, saqlash fayli buzilishi (corrupt JSON) holati, ko'p slotli saqlash.