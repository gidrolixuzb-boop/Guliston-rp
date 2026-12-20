# Guliston RP — 6-bosqich: Optimizatsiya va Unity build

Bu hujjat 6-bosqichda qo'shilgan optimizatsiya kodlari va Unity'da ochish/build qilish qadamlarini tushuntiradi.

## 1. Kodda tayyorlangan optimizatsiya vositalari

- `Assets/Scripts/Core/PerformanceBootstrap.cs` — ishga tushishda `Application.targetFrameRate = 60`, vSync va soya masofasini qo'llaydi.
- `Assets/Scripts/Optimization/GameObjectPool.cs` va `PooledObject.cs` — mashina, NPC va effektlar uchun object pooling.
- `Assets/Scripts/Optimization/MaterialInstancingUtility.cs` — material va renderer hierarxiyasi uchun GPU Instancing ni yoqish.
- `Assets/Scripts/Editor/Stage6EditorTools.cs` — Unity Editor menyu vositalari:
  - `Guliston/Tools/Build Test Scene` — sinov sahnasini bir tugma bilan yaratadi.
  - `Guliston/Optimization/Mark Selected Static` — tanlangan obyektlarni static qiladi.
  - `Guliston/Optimization/Setup LOD Groups (Selected)` — LODGroup qo'shadi.
  - `Guliston/Optimization/Enable GPU Instancing (Selected)` — materiallarda GPU Instancing yoqadi.

## 2. URP sozlamalari (Unity Editor'da)

1. `Assets/Settings/Rendering` ichida URP asset yarating yoki mavjudini oching.
2. Renderer asset'da `SRP Batcher` yoqilsin.
3. URP asset'da:
   - `Render Scale`: 0.85 - 1.0 (o'rta telefonlar uchun 0.85).
   - `MSAA`: Off yoki 2x.
   - `Shadow Distance`: 30 - 50 m.
   - `Cascade Count`: 1.
   - `Max Additional Lights`: 0 yoki 2.
   - `HDR`: o'chirilgan.
4. Quality (Edit -> Project Settings -> Quality) da Low/Medium/High profillari yarating.
5. `PerformanceBootstrap` komponentini Bootstrap obyektiga qo'shing va `Target Frame Rate = 60`.

## 3. LOD, Occlusion va Texture Atlas

1. Har bir yirik bino uchun `LODGroup` qo'shing (`LOD0`, `LOD1`, `LOD2`).
2. Statik binolarni `Static` qiling (`Mark Selected Static` yoki Inspector'da).
3. Window -> Rendering -> Occlusion Culling ochib, `Bake` qiling.
4. Bitta turkumdagi binolar uchun bitta atlas tekstura va bitta URP Lit material ishlating.
5. Materiallarda `Enable GPU Instancing` yoqilsin.
6. Real-time chiroqlar sonini cheklang; baked light yoki light probe ishlating.

## 4. Object Pooling ishlatish

1. Sahna ichida `GameObjectPool` komponentini qo'shing.
2. `Prefab` maydoniga pool qilinadigan prefabni torting.
3. `Initial Size` ni taxminiy ehtiyojga qarab sozlang.
4. Kodda:
   - Olish: `pool.Rent(position, rotation, parent)`
   - Qaytarish: `pooledObject.Release()` yoki `pool.Return(instance)`
5. Mashina va NPC spawner'lari pool'dan foydalansin; `Destroy` o'rniga `Release` chaqirilsin.

## 5. Safe Area va mobil ekran

1. Canvas uchun `CanvasScaler`:
   - UI Scale Mode = Scale With Screen Size
   - Reference Resolution = 1920 x 1080
   - Match = 0.5
2. `SafeArea` paneliga `SafeAreaFitter` qo'shing.
3. HUD, Toast, ShopView va DialogueView shu panel ichida tursin.
4. Notch va status bar ostida elementlar ko'rinmasligini telefonda tekshiring.

## 6. Unity'da ochish va Play

1. Unity Hub orqali loyihani Unity 2022.3.59f1 LTS bilan oching.
2. `Packages/manifest.json` dagi paketlar (URP 14.0.11, uGUI) o'rnatilishini kuting.
3. `Guliston/Tools/Build Test Scene` menyu buyrug'ini bosing.
4. Yaratilgan `Assets/Scenes/Test/Guliston_Test.unity` sahnasini oching.
5. `Player` va `ChunkManager` qo'shing yoki mavjud test prefablarni ulang.
6. Play bosib, harakat, kamera, streaming va UI ni tekshiring.

## 7. Android APK yig'ish

1. File -> Build Settings -> Platform = Android -> Switch Platform.
2. Player Settings:
   - Company Name va Product Name ni to'ldiring.
   - Minimum API Level = Android 7.0 (API 24).
   - Target API Level = Automatic (eng yangi).
   - Scripting Backend = IL2CPP.
   - Target Architectures = ARM64 (ARMv7 ixtiyoriy).
   - Managed Stripping Level = Medium.
3. Quality Settings'da Low profilni Android uchun tanlang.
4. `Application.targetFrameRate = 60` (PerformanceBootstrap orqali).
5. Build Settings -> Build (yoki Build And Run).
6. APK faylini qurilmaga o'rnating va 60 FPS, xotira va batareya sarfini tekshiring.

## 8. Tekshiruv holati

- Kod kompilyatsiyasi va Stage3/Stage4/Stage5 testlari o'tdi.
- Unity Play rejimi va Android qurilmada sinov bu muhitda o'tkazilmadi. Yuqoridagi qadamlarni Unity Editor va real qurilmada bajarish kerak.