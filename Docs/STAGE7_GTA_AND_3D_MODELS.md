# 7-bosqich: GTA tizimlari va fotorealistik 3D modellar qo‘llanmasi

## 1. Qo‘shilgan yangi tizimlar (C#)

- **Qurol va jang (`Assets/Scripts/Combat/`):**
  - `IDamageable` — o‘yinchi, NPC, tank va samolyot uchun yagona zarar interfeysi.
  - `WeaponDefinition` — ScriptableObject (PM Pistolet, MP5 SMG, AK-47, Shotgun, SVD Snayper, RPG-7).
  - `WeaponController` — qurol almashish, otish (hitscan va snaryad), qayta o‘qlash (reload), mobil tugma (`SetFireButtonHeld`) va klaviatura fallback (`1..6`, `Left Click`, `R`).
  - `Projectile` — ballistik/portlovchi snaryad (RPG, tank snaryadi, samolyot raketasi).
  - `PlayerDamageAdapter` — `PlayerStats.TakeDamage` bilan ulanish.
- **NPC va Qidiruv (`Assets/Scripts/AI/`):**
  - `NpcHealth` — NPC salomatligi va o‘lim hodisasi.
  - `NpcController` — fuqaro (sayr / o‘qdan qochish), politsiya va dushman (quvish / otish).
  - `WantedSystem` — 0..5 yulduzli qidiruv tizimi.
  - `NpcSpawner` — o‘yinchi atrofida fuqarolar va yulduz soniga qarab politsiya NPC larini yaratadi.
- **Og‘ir texnika va aviatsiya (`Assets/Scripts/Vehicles/`):**
  - `TankController` — gusenitsali harakat, aylanuvchi bashnya (`Q`/`E`), ko‘tariluvchi stvol (`↑`/`↓`), portlovchi snaryad (`Space`/tugma).
  - `AirplaneController` — tortish kuchi (`Shift`/`Ctrl`), ko‘tarish (lift), pitch/roll/yaw boshqaruvi va raketa otish.
- **Sahna generatori (`Assets/Scripts/Editor/Stage7GtaSceneBuilder.cs`):**
  - Unity Editor menyusi: **`Guliston → Tools → Build GTA Sandbox Scene`** — o‘yinchi, 6 ta qurol, NPC spawner, WantedSystem, mashina, tank, samolyot va uchish-qo‘nish yo‘lagi bilan `Assets/Scenes/Main/Guliston_Sandbox.unity` sahnasini yaratadi.
- **HUD (`Assets/Scripts/UI/CombatWantedHudView.cs`):** qidiruv yulduzlari (`★`) va faol qurol/o‘q hisoblagichi.

---

## 2. Rasmdagidek fotorealistik 3D odam va mashina modellarini ulash

> Muhim: Fotorealistik 3D personaj (yuz, soch, kiyim burmalari, PBR teksturalar, skelet) va AAA mashina modellarini faqat C# kod bilan chizib bo‘lmaydi — buning uchun `.fbx` / `.glb` 3D modellar import qilinadi.

### Odam (Player / NPC) — rasmdagi uslubda
1. **Rasm → 3D model:** Referens rasmingizni (A-pose, tekis fon) quyidagi xizmatlardan biriga yuklab `.fbx` yoki `.glb` eksport qiling:
   - [Tripo3D](https://www.tripo3d.ai/) yoki [Meshy](https://www.meshy.ai/) (Image-to-3D, PBR tekstura bilan).
   - Yoki **Character Creator / Ready Player Me / MetaHuman (Blender eksport)**.
2. **Skelet va animatsiya (Rigging):**
   - Modelni [Mixamo](https://www.mixamo.com/) ga yuklab, Auto-Rig qiling va `Idle`, `Walk`, `Run`, `Jump` animatsiyalarini **FBX for Unity** formatida yuklab oling.
3. **Unity’ga import:**
   - Fayllarni `Assets/Art/Models/Characters/` papkasiga tashlang.
   - Rig turini **Humanoid** qilib qo‘ying (`Model Import Settings → Rig → Animation Type: Humanoid`).
   - Materialni **Universal Render Pipeline/Lit** ga o‘tkazing (Albedo, Normal, Metallic/Smoothness xaritalarini ulang).
   - `Animator Controller` da `Speed` (Float), `Grounded` (Bool), `Jump` (Trigger), `Sprint` (Bool) parametrlarini sozlang.
   - Tayyor prefabni `Player` ichidagi `Body_Placeholder` / `Head_Placeholder` / `Jeans_Placeholder` o‘rniga qo‘ying va `NpcSpawner` ning `Civilian Prefabs` / `Police Prefabs` ro‘yxatiga ulang.

### Mashina, Tank, Samolyot (realistik grafika)
1. **Unity Asset Store / Sketchfab (CC/bepul/pullik)** dan `.fbx`/`.glb` PBR modellarni oling va `Assets/Art/Models/Vehicles/` papkasiga joylashtiring.
2. Har bir model uchun **URP/Lit** material, Metallic/Smoothness va **LODGroup** sozlang (`Guliston → Optimization → Setup LOD Groups`).
3. Mashina prefabiga `VehicleController` + `VehicleEnterExit`, tankka `TankController` + `VehicleEnterExit`, samolyotga `AirplaneController` + `VehicleEnterExit` qo‘shing.

---

## 3. GitHub Actions orqali Android APK olish

Workflow ([`.github/workflows/build-apk.yml`](../.github/workflows/build-apk.yml)) tuzatilgan Unity **2022.3.62f3** versiyasiga o‘tkazildi va bo‘sh sahna bo‘lsa avtomatik `Stage7GtaSceneBuilder.BuildGtaSandboxSilent()` ni chaqiradi.

APK yig‘ilishi uchun GitHub repo **Settings → Secrets and variables → Actions** bo‘limida:
- `UNITY_EMAIL` — to‘g‘ri Unity akkaunt emailingiz;
- `UNITY_PASSWORD` — to‘g‘ri parolingiz (**eslatma:** akkauntda 2FA yoqilgan bo‘lsa, parol bilan ULF aktivatsiya `401 Invalid Credential` beradi — 2FA o‘chirilgan alohida CI akkaunt yoki qo‘lda olingan `.ulf` litsenziyadan foydalaning).

Secretlar to‘g‘rilangach: **Actions → Build Guliston RP APK → Run workflow**.
