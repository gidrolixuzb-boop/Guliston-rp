#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Guliston.AI;
using Guliston.Combat;
using Guliston.Core;
using Guliston.Economy;
using Guliston.Player;
using Guliston.Save;
using Guliston.UI;
using Guliston.UI.Controls;
using Guliston.Vehicles;
using Guliston.World.Streaming;

namespace Guliston.EditorTools
{
    /// <summary>
    /// 7-bosqich: GTA uslubidagi o'ynalishi mumkin bo'lgan asosiy sahnani (o'yinchi, NPC spawner,
    /// WantedSystem, 6 ta qurol assetlari, mashina, tank, samolyot va uchish-qo'nish yo'lagi) yaratadi.
    /// Real FBX/GLB 3D modellar tayyor bo'lganda placeholder qismlar o'sha prefablar bilan almashtiriladi.
    /// </summary>
    public static class Stage7GtaSceneBuilder
    {
        private const string WeaponsFolder = "Assets/Data/Weapons";
        private const string SceneFolder = "Assets/Scenes/Main";
        private const string ScenePath = "Assets/Scenes/Main/Guliston_Sandbox.unity";

        [MenuItem("Guliston/Tools/Build GTA Sandbox Scene", false, 11)]
        public static void BuildGtaSandbox()
        {
            string path = BuildGtaSandboxSilent();
            EditorUtility.DisplayDialog("Guliston RP",
                "GTA Sandbox sahnasi yaratildi:\n" + path + "\n\nPlay bosib sinab ko'ring!", "OK");
        }

        /// <summary>Headless/batchmode CI uchun dialogsiz GTA Sandbox sahnasini yaratadi.</summary>
        public static string BuildGtaSandboxSilent()
        {
            EnsureFolder("Assets/Data", "Weapons");
            EnsureFolder("Assets/Scenes", "Main");

            List<WeaponDefinition> weapons = CreateDefaultWeaponAssets();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Tizimlar
            GameObject systems = new GameObject("Systems");
            systems.AddComponent<PerformanceBootstrap>();
            systems.AddComponent<ChunkManager>();
            systems.AddComponent<WantedSystem>();
            NpcSpawner spawner = systems.AddComponent<NpcSpawner>();
            PlayerWallet wallet = systems.AddComponent<PlayerWallet>();
            Inventory inventory = systems.AddComponent<Inventory>();
            SaveSystem saveSystem = systems.AddComponent<SaveSystem>();
            SetSerializedObjectReference(saveSystem, "wallet", wallet);
            SetSerializedObjectReference(saveSystem, "inventory", inventory);

            // Yer va uchish-qo'nish yo'lagi
            CreateGround();
            CreateRunway();
            CreateLighting();
            CreateCityPlaceholders();

            // O'yinchi
            GameObject player = CreatePlayer(weapons, out Camera mainCam);
            SetSerializedObjectReference(spawner, "playerTransform", player.transform);

            // Texnika: Mashina, Tank, Samolyot
            CreateShowcaseCar(new Vector3(8f, 0.8f, 10f));
            CreateTank(new Vector3(-12f, 0.9f, 18f));
            CreateAirplane(new Vector3(45f, 1.8f, 40f));

            // Telefon uchun sensorli boshqaruv UI (Joystick, LookArea, Otish, Kirish, Yugurish, Sakrash, Qurol, Reload, Wanted HUD)
            CreateMobileCanvas(player);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return ScenePath;
        }

        private static List<WeaponDefinition> CreateDefaultWeaponAssets()
        {
            List<WeaponDefinition> list = new List<WeaponDefinition>();
            list.Add(CreateOrUpdateWeapon("pm_pistol", "PM Pistolet", WeaponCategory.Pistol, WeaponFireMode.Hitscan, false, 22f, 4.5f, 65f, 1, 1.5f, 12, 96, 1.4f, 65f, 0f, 0f, 1));
            list.Add(CreateOrUpdateWeapon("mp5_smg", "MP5 SMG", WeaponCategory.Smg, WeaponFireMode.Hitscan, true, 16f, 12f, 75f, 1, 2.4f, 30, 180, 1.8f, 65f, 0f, 0f, 1));
            list.Add(CreateOrUpdateWeapon("ak47_rifle", "AK-47", WeaponCategory.AssaultRifle, WeaponFireMode.Hitscan, true, 26f, 8.5f, 140f, 1, 1.6f, 30, 210, 2.1f, 65f, 0f, 0f, 2));
            list.Add(CreateOrUpdateWeapon("shotgun_m4", "Shotgun", WeaponCategory.Shotgun, WeaponFireMode.Hitscan, false, 14f, 1.2f, 28f, 7, 5.5f, 8, 48, 2.4f, 65f, 0f, 0f, 2));
            list.Add(CreateOrUpdateWeapon("svd_sniper", "SVD Snayper", WeaponCategory.Sniper, WeaponFireMode.Hitscan, false, 95f, 1.0f, 320f, 1, 0.25f, 10, 50, 2.7f, 65f, 0f, 0f, 2));
            list.Add(CreateOrUpdateWeapon("rpg7", "RPG-7", WeaponCategory.Heavy, WeaponFireMode.Projectile, false, 220f, 0.45f, 200f, 1, 0.6f, 1, 12, 3.0f, 70f, 10f, 950f, 4));
            return list;
        }

        private static WeaponDefinition CreateOrUpdateWeapon(
            string id,
            string displayName,
            WeaponCategory category,
            WeaponFireMode fireMode,
            bool automatic,
            float damage,
            float fireRate,
            float range,
            int pellets,
            float spread,
            int magSize,
            int reserve,
            float reloadSeconds,
            float projSpeed,
            float explosionRadius,
            float explosionForce,
            int wantedWeight)
        {
            string assetPath = WeaponsFolder + "/weapon_" + id + ".asset";
            WeaponDefinition asset = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponDefinition>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            asset.weaponId = id;
            asset.displayName = displayName;
            asset.category = category;
            asset.fireMode = fireMode;
            asset.automatic = automatic;
            asset.damage = damage;
            asset.fireRatePerSecond = fireRate;
            asset.range = range;
            asset.pelletsPerShot = pellets;
            asset.spreadDegrees = spread;
            asset.magazineSize = magSize;
            asset.startingReserveAmmo = reserve;
            asset.reloadSeconds = reloadSeconds;
            asset.projectileSpeed = projSpeed;
            asset.explosionRadius = explosionRadius;
            asset.explosionForce = explosionForce;
            asset.wantedCrimeWeight = wantedWeight;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreatePlayer(List<WeaponDefinition> weapons, out Camera camera)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.0f, 0f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerDamageAdapter>();
            player.AddComponent<PlayerInputReader>();
            player.AddComponent<PlayerInteractor>();
            player.AddComponent<PlayerController>();

            WeaponController weaponController = player.AddComponent<WeaponController>();
            SerializedObject weaponSo = new SerializedObject(weaponController);
            SerializedProperty listProp = weaponSo.FindProperty("startingWeapons");
            if (listProp != null)
            {
                listProp.arraySize = weapons.Count;
                for (int i = 0; i < weapons.Count; i++)
                {
                    listProp.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
                }
            }

            // Placeholder odam silueti (ko'k kurtka, kulrang xudi, to'q jinsi)
            CreateColoredPrimitive(player.transform, PrimitiveType.Capsule, "Body_Placeholder", new Vector3(0f, 1.0f, 0f), new Vector3(0.48f, 0.55f, 0.32f), new Color(0.11f, 0.16f, 0.27f));
            CreateColoredPrimitive(player.transform, PrimitiveType.Sphere, "Head_Placeholder", new Vector3(0f, 1.62f, 0f), new Vector3(0.28f, 0.30f, 0.28f), new Color(0.86f, 0.72f, 0.60f));
            CreateColoredPrimitive(player.transform, PrimitiveType.Cylinder, "Jeans_Placeholder", new Vector3(0f, 0.38f, 0f), new Vector3(0.38f, 0.38f, 0.28f), new Color(0.10f, 0.13f, 0.20f));

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 3.2f, -6f);
            camera = camObj.AddComponent<Camera>();
            camera.fieldOfView = 62f;
            camera.farClipPlane = 1800f;
            camObj.AddComponent<ThirdPersonCamera>();

            if (weaponSo.FindProperty("aimCamera") != null)
            {
                weaponSo.FindProperty("aimCamera").objectReferenceValue = camera;
            }

            weaponSo.ApplyModifiedPropertiesWithoutUndo();
            return player;
        }

        private static void CreateShowcaseCar(Vector3 position)
        {
            GameObject car = new GameObject("Vehicle_Car");
            car.transform.position = position;
            Rigidbody rb = car.AddComponent<Rigidbody>();
            rb.mass = 1350f;
            BoxCollider col = car.AddComponent<BoxCollider>();
            col.size = new Vector3(2.0f, 1.2f, 4.4f);
            col.center = new Vector3(0f, 0.6f, 0f);
            car.AddComponent<VehicleEnterExit>();

            CreateColoredPrimitive(car.transform, PrimitiveType.Cube, "Chassis", new Vector3(0f, 0.6f, 0f), new Vector3(1.9f, 0.7f, 4.3f), new Color(0.82f, 0.15f, 0.15f));
            CreateColoredPrimitive(car.transform, PrimitiveType.Cube, "Cabin", new Vector3(0f, 1.15f, -0.2f), new Vector3(1.65f, 0.55f, 2.2f), new Color(0.15f, 0.18f, 0.24f));
        }

        private static void CreateTank(Vector3 position)
        {
            GameObject tank = new GameObject("Vehicle_Tank");
            tank.transform.position = position;
            Rigidbody rb = tank.AddComponent<Rigidbody>();
            rb.mass = 12000f;
            BoxCollider col = tank.AddComponent<BoxCollider>();
            col.size = new Vector3(3.4f, 1.8f, 6.2f);
            col.center = new Vector3(0f, 0.9f, 0f);

            CreateColoredPrimitive(tank.transform, PrimitiveType.Cube, "Hull", new Vector3(0f, 0.75f, 0f), new Vector3(3.3f, 1.1f, 6.0f), new Color(0.26f, 0.33f, 0.22f));

            GameObject turret = new GameObject("Turret");
            turret.transform.SetParent(tank.transform, false);
            turret.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            CreateColoredPrimitive(turret.transform, PrimitiveType.Cube, "TurretMesh", Vector3.zero, new Vector3(2.1f, 0.85f, 2.6f), new Color(0.22f, 0.29f, 0.18f));

            GameObject barrelPivot = new GameObject("Barrel");
            barrelPivot.transform.SetParent(turret.transform, false);
            barrelPivot.transform.localPosition = new Vector3(0f, 0.1f, 1.2f);
            CreateColoredPrimitive(barrelPivot.transform, PrimitiveType.Cylinder, "BarrelMesh", new Vector3(0f, 0f, 1.8f), new Vector3(0.24f, 1.8f, 0.24f), new Color(0.18f, 0.22f, 0.15f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            GameObject muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(barrelPivot.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0f, 3.6f);

            TankController tc = tank.AddComponent<TankController>();
            SetSerializedObjectReference(tc, "turret", turret.transform);
            SetSerializedObjectReference(tc, "barrel", barrelPivot.transform);
            SetSerializedObjectReference(tc, "muzzlePoint", muzzle.transform);
            tank.AddComponent<VehicleEnterExit>();
        }

        private static void CreateAirplane(Vector3 position)
        {
            GameObject plane = new GameObject("Vehicle_Airplane");
            plane.transform.position = position;
            Rigidbody rb = plane.AddComponent<Rigidbody>();
            rb.mass = 2800f;
            BoxCollider col = plane.AddComponent<BoxCollider>();
            col.size = new Vector3(11.0f, 2.6f, 9.0f);
            col.center = new Vector3(0f, 0.8f, 0f);

            CreateColoredPrimitive(plane.transform, PrimitiveType.Capsule, "Fuselage", new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 4.6f, 1.5f), new Color(0.86f, 0.88f, 0.90f))
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            CreateColoredPrimitive(plane.transform, PrimitiveType.Cube, "Wings", new Vector3(0f, 0.9f, 0.2f), new Vector3(11.5f, 0.25f, 2.1f), new Color(0.20f, 0.35f, 0.65f));
            CreateColoredPrimitive(plane.transform, PrimitiveType.Cube, "TailFin", new Vector3(0f, 1.9f, -3.9f), new Vector3(0.25f, 2.1f, 1.6f), new Color(0.20f, 0.35f, 0.65f));

            plane.AddComponent<AirplaneController>();
            plane.AddComponent<VehicleEnterExit>();
        }

        private static void CreateGround()
        {
            GameObject ground = CreateColoredPrimitive(null, PrimitiveType.Plane, "Ground", Vector3.zero, new Vector3(300f, 1f, 300f), new Color(0.32f, 0.40f, 0.28f));
            ground.isStatic = true;
        }

        private static void CreateRunway()
        {
            GameObject runway = CreateColoredPrimitive(null, PrimitiveType.Cube, "Airstrip_Runway", new Vector3(45f, 0.05f, 160f), new Vector3(24f, 0.1f, 320f), new Color(0.22f, 0.22f, 0.24f));
            runway.isStatic = true;
        }

        private static void CreateLighting()
        {
            GameObject lightObj = new GameObject("Directional Light");
            lightObj.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            light.shadows = LightShadows.Soft;
        }

        private static void CreateCityPlaceholders()
        {
            GameObject city = new GameObject("Guliston_City_Placeholders");
            CreateColoredPrimitive(city.transform, PrimitiveType.Cube, "Markaziy_Bozor", new Vector3(0f, 4f, 75f), new Vector3(50f, 8f, 32f), new Color(0.78f, 0.62f, 0.32f));
            CreateColoredPrimitive(city.transform, PrimitiveType.Cube, "Hokimiyat", new Vector3(-85f, 11f, 65f), new Vector3(42f, 22f, 28f), new Color(0.75f, 0.77f, 0.80f));
            CreateColoredPrimitive(city.transform, PrimitiveType.Cube, "Avtosalon", new Vector3(28f, 5f, -45f), new Vector3(34f, 10f, 24f), new Color(0.20f, 0.42f, 0.85f));
            CreateColoredPrimitive(city.transform, PrimitiveType.Cube, "Shifoxona", new Vector3(-70f, 8f, -65f), new Vector3(40f, 16f, 28f), new Color(0.92f, 0.92f, 0.95f));
        }

        private static GameObject CreateColoredPrimitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            if (parent != null)
            {
                obj.transform.SetParent(parent, false);
                obj.transform.localPosition = pos;
            }
            else
            {
                obj.transform.position = pos;
            }

            obj.transform.localScale = scale;
            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader != null)
                {
                    Material mat = new Material(shader);
                    mat.color = color;
                    renderer.sharedMaterial = mat;
                }
            }

            return obj;
        }

        private static void CreateMobileCanvas(GameObject player)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            GameObject canvasGo = new GameObject("MobileHUD_Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject safeGo = new GameObject("SafeArea", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform safeRect = safeGo.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeGo.AddComponent<SafeAreaFitter>();

            // O'ng tomon kamera surish maydoni (boshqa tugmalar ostida).
            GameObject lookGo = new GameObject("TouchLookArea", typeof(RectTransform), typeof(Image));
            lookGo.transform.SetParent(safeGo.transform, false);
            RectTransform lookRect = lookGo.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(0.45f, 0f);
            lookRect.anchorMax = Vector2.one;
            lookRect.offsetMin = Vector2.zero;
            lookRect.offsetMax = Vector2.zero;
            Image lookImg = lookGo.GetComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0f);
            lookImg.raycastTarget = true;
            TouchLookArea lookArea = lookGo.AddComponent<TouchLookArea>();

            // Chap pastki Virtual Joystick.
            GameObject joyBg = new GameObject("MoveJoystick", typeof(RectTransform), typeof(Image));
            joyBg.transform.SetParent(safeGo.transform, false);
            RectTransform joyRect = joyBg.GetComponent<RectTransform>();
            joyRect.anchorMin = Vector2.zero;
            joyRect.anchorMax = Vector2.zero;
            joyRect.pivot = new Vector2(0.5f, 0.5f);
            joyRect.anchoredPosition = new Vector2(150f, 150f);
            joyRect.sizeDelta = new Vector2(190f, 190f);
            joyBg.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.22f);

            GameObject joyHandle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            joyHandle.transform.SetParent(joyBg.transform, false);
            RectTransform handleRect = joyHandle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(78f, 78f);
            joyHandle.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.65f);

            VirtualJoystick joystick = joyBg.AddComponent<VirtualJoystick>();
            SetSerializedObjectReference(joystick, "background", joyRect);
            SetSerializedObjectReference(joystick, "handle", handleRect);

            // O'ng pastki tugmalar.
            TouchButton fireBtn = CreateTouchButton(safeGo.transform, "Btn_Fire", "OTISH", new Vector2(-140f, 145f), new Vector2(128f, 128f), new Color(0.88f, 0.22f, 0.20f, 0.85f));
            TouchButton jumpBtn = CreateTouchButton(safeGo.transform, "Btn_Jump", "SAKRASH", new Vector2(-290f, 110f), new Vector2(96f, 96f), new Color(0.18f, 0.45f, 0.88f, 0.82f));
            TouchButton sprintBtn = CreateTouchButton(safeGo.transform, "Btn_Sprint", "YUGUR", new Vector2(-280f, 225f), new Vector2(92f, 68f), new Color(0.16f, 0.62f, 0.42f, 0.82f));
            TouchButton interactBtn = CreateTouchButton(safeGo.transform, "Btn_Interact", "KIRISH", new Vector2(-135f, 290f), new Vector2(108f, 68f), new Color(0.92f, 0.68f, 0.14f, 0.88f));
            TouchButton switchBtn = CreateTouchButton(safeGo.transform, "Btn_Weapon", "QUROL+", new Vector2(-275f, 320f), new Vector2(100f, 58f), new Color(0.28f, 0.28f, 0.36f, 0.85f));
            TouchButton reloadBtn = CreateTouchButton(safeGo.transform, "Btn_Reload", "R/-", new Vector2(-390f, 110f), new Vector2(82f, 62f), new Color(0.28f, 0.28f, 0.36f, 0.85f));

            // PlayerInputReader ga ulash.
            PlayerInputReader inputReader = player.GetComponent<PlayerInputReader>();
            if (inputReader != null)
            {
                SetSerializedObjectReference(inputReader, "moveJoystick", joystick);
                SetSerializedObjectReference(inputReader, "lookArea", lookArea);
                SetSerializedObjectReference(inputReader, "jumpButton", jumpBtn);
                SetSerializedObjectReference(inputReader, "sprintButton", sprintBtn);
                SetSerializedObjectReference(inputReader, "interactButton", interactBtn);
            }

            // CombatTouchBridge (qurol, tank, samolyot boshqaruvi).
            CombatTouchBridge bridge = canvasGo.AddComponent<CombatTouchBridge>();
            SetSerializedObjectReference(bridge, "weaponController", player.GetComponent<WeaponController>());
            SetSerializedObjectReference(bridge, "playerController", player.GetComponent<PlayerController>());
            SetSerializedObjectReference(bridge, "moveJoystick", joystick);
            SetSerializedObjectReference(bridge, "fireButton", fireBtn);
            SetSerializedObjectReference(bridge, "reloadButton", reloadBtn);
            SetSerializedObjectReference(bridge, "switchWeaponButton", switchBtn);

            // Yuqori o'ng HUD: Wanted yulduzlar va Qurol/O'q.
            Text wantedText = CreateHudText(safeGo.transform, "WantedText", "", new Vector2(-28f, -26f), new Vector2(260f, 44f), 32, new Color(1f, 0.82f, 0.15f, 1f), TextAnchor.UpperRight);
            Text weaponText = CreateHudText(safeGo.transform, "WeaponText", "PM Pistolet  12/96", new Vector2(-28f, -72f), new Vector2(300f, 38f), 22, Color.white, TextAnchor.UpperRight);
            CombatWantedHudView hud = canvasGo.AddComponent<CombatWantedHudView>();
            SetSerializedObjectReference(hud, "wantedText", wantedText);
            SetSerializedObjectReference(hud, "weaponText", weaponText);
            SetSerializedObjectReference(hud, "weaponController", player.GetComponent<WeaponController>());
        }

        private static TouchButton CreateTouchButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, Color bgColor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = bgColor;

            GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(go.transform, false);
            RectTransform trt = textGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text text = textGo.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = label;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.fontSize = 18;
            text.raycastTarget = false;

            return go.AddComponent<TouchButton>();
        }

        private static Text CreateHudText(Transform parent, string name, string initialText, Vector2 anchoredPos, Vector2 size, int fontSize, Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = initialText;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static void SetSerializedObjectReference(Object target, string propertyName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
