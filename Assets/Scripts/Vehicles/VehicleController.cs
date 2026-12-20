using System;
using UnityEngine;

namespace Guliston.Vehicles
{
    /// <summary>Mashinaning joriy haydash rejimi (HUD/animatsiya uchun).</summary>
    public enum VehicleDriveState
    {
        Neutral = 0,   // Bo'sh: gaz va tormoz yo'q (erkin siljish)
        Forward = 1,   // Oldinga gaz
        Brake = 2,     // Tormoz (yoki orqaga ketayotganda gaz)
        Reverse = 3,   // Orqaga harakat
        Handbrake = 4  // Qo'l tormozi
    }

    /// <summary>WheelCollider va uning vizual g'ildiragi orasidagi juftlik (ixtiyoriy).</summary>
    [Serializable]
    public sealed class VehicleWheelVisual
    {
        public WheelCollider wheel;
        public Transform visual;
    }

    /// <summary>
    /// Rigidbody + WheelCollider asosidagi mashina boshqaruvi (4-bosqich).
    ///
    /// Xususiyatlari:
    ///  - Old/orqa g'ildiraklar guruhi: rul old g'ildiraklarda, motor old/orqa guruhda (Inspector'da),
    ///    tormoz barcha g'ildiraklarda, qo'l tormozi orqa g'ildiraklarda.
    ///  - Dvigatel: tezlashish egri chizig'i (AnimationCurve), bo'sh/gaz/tormoz/orqaga rejimlari.
    ///  - Rul: tezlik oshgani sari burilish chegarasi kamayadi, silliq buriladi.
    ///  - Yoqilg'i: sarf gaz va tezlikka bog'liq; tugaganda dvigatel o'chadi.
    ///  - Texnik holat (HP): shikastlanish; HP 0 yoki yoqilg'i 0 bo'lsa IsOperational = false.
    ///  - Kirish: VehicleInputReader (sensorli tugmalar + klaviatura zaxirasi).
    ///  - IVehicleController: VehicleEnterExit haydovchi kirgan/chiqqanini shu interfeys orqali xabar qiladi.
    ///
    /// Tejamkorlik: komponentlar va g'ildiraklar Awake da olinadi; FixedUpdate da faqat keshli
    /// havolalar ishlatiladi, GetComponent/Find chaqirilmaydi; WheelCollider sozlamalari (suspension,
    /// friction) Inspector'da qoladi va har kadrda o'zgartirilmaydi.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("Guliston/Vehicles/Vehicle Controller")]
    public sealed class VehicleController : MonoBehaviour, IVehicleController
    {
        [Header("Komponentlar")]
        [Tooltip("Mashina Rigidbody si. Bo'sh bo'lsa, shu obyektdan olinadi.")]
        [SerializeField] private Rigidbody body;

        [Tooltip("VehicleInputReader (sahnada bitta bo'lsa, bo'sh qoldirib avtomatik topish mumkin).")]
        [SerializeField] private VehicleInputReader vehicleInput;

        [Tooltip("Awake da sahnadan VehicleInputReader ni avtomatik topish.")]
        [SerializeField] private bool autoFindInput = true;

        [Header("G'ildiraklar")]
        [Tooltip("Old g'ildiraklar (WheelCollider). Rul shu g'ildiraklarga beriladi.")]
        [SerializeField] private WheelCollider[] frontWheels = new WheelCollider[0];

        [Tooltip("Orqa g'ildiraklar (WheelCollider). Standart motordan tortadi.")]
        [SerializeField] private WheelCollider[] rearWheels = new WheelCollider[0];

        [Tooltip("Old g'ildiraklar motordan tortadimi? (Old/tortuvchi/4x4 uchun.)")]
        [SerializeField] private bool driveFrontWheels = false;

        [Tooltip("Orqa g'ildiraklar motordan tortadimi?")]
        [SerializeField] private bool driveRearWheels = true;

        [Tooltip("Ixtiyoriy: vizual g'ildiraklarni WheelCollider pozitsiyasi/aylanishi bilan sinxronlash.")]
        [SerializeField] private VehicleWheelVisual[] wheelVisuals = new VehicleWheelVisual[0];

        [Header("Dvigatel va tezlik")]
        [Tooltip("Maksimal umumiy motor momenti (N*m), barcha tortuvchi g'ildiraklarga bo'linadi.")]
        [SerializeField, Min(0f)] private float maxMotorTorque = 2200f;

        [Tooltip("Tezlashish egri chizig'i: X = tezlik ulushi (0..1), Y = moment koeffitsienti (0..1).")]
        [SerializeField] private AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.55f, 0.8f),
            new Keyframe(1f, 0.25f));

        [Tooltip("Orqaga harakat momenti koeffitsienti (maksimal momentga nisbatan).")]
        [SerializeField, Range(0.1f, 1f)] private float reverseTorqueFactor = 0.55f;

        [Tooltip("Maksimal oldinga tezlik (m/s). 28 m/s = 100.8 km/h.")]
        [SerializeField, Min(0.1f)] private float maxForwardSpeed = 28f;

        [Tooltip("Maksimal orqaga tezlik (m/s). 8 m/s = 28.8 km/h.")]
        [SerializeField, Min(0.1f)] private float maxReverseSpeed = 8f;

        [Tooltip("Teskari rejimga o'tish chegarasi (m/s): oldinga tezlik bundan kichik bo'lsa, tormoz tugmasi orqaga harakatlantiradi.")]
        [SerializeField, Min(0f)] private float reverseEngageSpeed = 0.5f;

        [Tooltip("FixedUpdate oxirida tezlikni maksimal qiymatlarga qisish (tezlik cheklovi).")]
        [SerializeField] private bool autoApplySpeedClamp = true;

        [Header("Rul")]
        [Tooltip("Past tezlikda maksimal burilish burchagi (daraja).")]
        [SerializeField, Range(1f, 60f)] private float maxSteerAngle = 32f;

        [Tooltip("Maksimal tezlikda burilish burchagi (daraja). Yuqori tezlikda kamroq buriladi.")]
        [SerializeField, Range(0f, 60f)] private float highSpeedSteerAngle = 9f;

        [Tooltip("Rul burchagining o'zgarish tezligi (daraja/sekund).")]
        [SerializeField, Min(1f)] private float steeringSpeed = 120f;

        [Tooltip("Rul chegarasi to'liq qisqaradigan tezlik ulushi (maksimal tezlikka nisbatan).")]
        [SerializeField, Range(0.1f, 1f)] private float steeringSpeedReferenceRatio = 1f;

        [Header("Tormoz")]
        [Tooltip("Xizmat tormozining har bir g'ildirakdagi momenti (N*m).")]
        [SerializeField, Min(0f)] private float maxBrakeTorque = 3500f;

        [Tooltip("Qo'l tormozining har bir orqa g'ildirakdagi momenti (N*m).")]
        [SerializeField, Min(0f)] private float handbrakeTorque = 5000f;

        [Tooltip("Haydovchi bo'lmaganda (to'xtab turgan mashina) har bir g'ildirakdagi to'xtatish momenti (N*m).")]
        [SerializeField, Min(0f)] private float parkingBrakeTorque = 3000f;

        [Tooltip("Dvigatel o'chgan (yoqilg'i/HP tugagan) paytda har bir g'ildirakdagi yengil tormoz (N*m).")]
        [SerializeField, Min(0f)] private float engineOffBrakeTorque = 400f;

        [Header("Yoqilg'i")]
        [Tooltip("Bak hajmi (litr yoki shartli birlik).")]
        [SerializeField, Min(1f)] private float maxFuel = 45f;

        [Tooltip("O'yin boshlanganda bakdagi yoqilg'i.")]
        [SerializeField, Min(0f)] private float startingFuel = 45f;

        [Tooltip("Dvigatel ishlab, gaz berilmasa sekundiga sarf (litr/s).")]
        [SerializeField, Min(0f)] private float idleFuelPerSecond = 0.03f;

        [Tooltip("To'liq gaz va yuqori tezlikda sekundiga sarf (litr/s).")]
        [SerializeField, Min(0f)] private float fullThrottleFuelPerSecond = 0.5f;

        [Tooltip("To'liq sarf hisoblanadigan tezlik (m/s).")]
        [SerializeField, Min(0.1f)] private float fuelSpeedReference = 20f;

        [Tooltip("To'xtab turib to'liq gaz berilganda sarfning maksimalga nisbatan ulushi.")]
        [SerializeField, Range(0f, 1f)] private float fuelStandstillSpeedFactor = 0.35f;

        [Header("Texnik holat (HP)")]
        [SerializeField, Min(1f)] private float maxHealth = 1000f;

        [Tooltip("O'yin boshlanganda texnik holat.")]
        [SerializeField, Min(0f)] private float startingHealth = 1000f;

        [Header("Rigidbody sozlamalari")]
        [Tooltip("Awake da interpolatsiya, kolliziya rejimi va massa markazini sozlash.")]
        [SerializeField] private bool configureRigidbodyOnAwake = true;

        [Tooltip("Massa markazini pastga tushirish (ag'darilishga qarshi barqarorlik).")]
        [SerializeField] private bool overrideCenterOfMass = true;

        [SerializeField] private Vector3 centerOfMass = new Vector3(0f, 0.45f, 0f);

        [Header("Xatti-harakat")]
        [Tooltip("Haydovchi o'tirganda dvigatelni avtomatik ishga tushirish.")]
        [SerializeField] private bool startEngineOnDriverEnter = true;

        [Tooltip("SpeedChanged eventi yuboriladigan eng kichik o'zgarish (km/h).")]
        [SerializeField, Min(0.01f)] private float speedEventThresholdKmh = 0.5f;

        private bool _hasDriver;
        private bool _engineRunning;
        private float _fuel;
        private float _health;
        private float _currentSteerAngle;
        private float _forwardSpeed;
        private VehicleDriveState _driveState = VehicleDriveState.Neutral;
        private float _reportedSpeedKmh;
        private bool _hasReportedSpeed;

        // ---------------------------------------------------------------------
        // Ochiq API
        // ---------------------------------------------------------------------

        public Transform VehicleTransform
        {
            get { return transform; }
        }

        /// <summary>Mashina ish holatidami? HP > 0 va yoqilg'i > 0 bo'lsa true.</summary>
        public bool IsOperational
        {
            get { return _health > 0f && _fuel > 0f; }
        }

        public bool IsEngineRunning
        {
            get { return _engineRunning; }
        }

        public bool HasDriver
        {
            get { return _hasDriver; }
        }

        public float CurrentFuel
        {
            get { return _fuel; }
        }

        public float MaxFuel
        {
            get { return maxFuel; }
        }

        public float CurrentHealth
        {
            get { return _health; }
        }

        public float MaxHealth
        {
            get { return maxHealth; }
        }

        /// <summary>Oldinga tezlik (m/s), manfiy = orqaga.</summary>
        public float SignedSpeedMetersPerSecond
        {
            get { return _forwardSpeed; }
        }

        /// <summary>Tezlik km/h (ishorasiz, spidometr uchun).</summary>
        public float CurrentSpeedKmh
        {
            get { return Mathf.Abs(_forwardSpeed) * 3.6f; }
        }

        /// <summary>Tezlik km/h, manfiy = orqaga.</summary>
        public float SignedSpeedKmh
        {
            get { return _forwardSpeed * 3.6f; }
        }

        public float CurrentSteerAngle
        {
            get { return _currentSteerAngle; }
        }

        public VehicleDriveState DriveState
        {
            get { return _driveState; }
        }

        public VehicleInputReader Input
        {
            get { return vehicleInput; }
        }

        /// <summary>Dvigatel ishga tushdi (ovoz effektlari uchun).</summary>
        public event Action EngineStarted;

        /// <summary>Dvigatel to'xtadi (yoqilg'i/HP tugashi yoki haydovchi chiqishi).</summary>
        public event Action EngineStopped;

        /// <summary>Tezlik sezilarli o'zgarganda: argument — km/h (ishorasiz).</summary>
        public event Action<float> SpeedChanged;

        /// <summary>Yoqilg'i o'zgarganda: (currentFuel, maxFuel).</summary>
        public event Action<float, float> FuelChanged;

        /// <summary>Shikastlanganda: argument — qo'llanilgan zarar miqdori.</summary>
        public event Action<float> Damaged;

        /// <summary>Texnik holat o'zgarganda: (currentHealth, maxHealth).</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>Yoqilg'i quyilganda: (added, currentFuel, maxFuel).</summary>
        public event Action<float, float, float> Refueled;

        // ---------------------------------------------------------------------
        // Unity hayotiy sikli
        // ---------------------------------------------------------------------

        private void Awake()
        {
            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            if (vehicleInput == null && autoFindInput)
            {
                vehicleInput = FindObjectOfType<VehicleInputReader>();
            }

            _fuel = Mathf.Clamp(startingFuel, 0f, maxFuel);
            _health = Mathf.Clamp(startingHealth, 0f, maxHealth);
            _engineRunning = false;
            _hasDriver = false;
            _driveState = VehicleDriveState.Neutral;

            if (body != null && configureRigidbodyOnAwake)
            {
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

                if (overrideCenterOfMass)
                {
                    body.centerOfMass = centerOfMass;
                }
            }
        }

        private void FixedUpdate()
        {
            if (body == null)
            {
                return;
            }

            float deltaTime = Time.fixedDeltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 flatForward = GetFlatForward();
            _forwardSpeed = Vector3.Dot(body.velocity, flatForward);

            // Haydovchi yo'q: to'xtab turgan mashina qo'l tormozi bilan ushlanadi.
            if (!_hasDriver)
            {
                _driveState = VehicleDriveState.Neutral;
                _currentSteerAngle = 0f;
                ApplyWheelOutputs(0f, parkingBrakeTorque, parkingBrakeTorque, 0f);
                ReportSpeedIfChanged();
                return;
            }

            // --- Kirish ---
            float steerInput = 0f;
            float throttleInput = 0f;
            float brakeInput = 0f;
            bool handbrakeHeld = false;

            if (vehicleInput != null)
            {
                steerInput = Mathf.Clamp(vehicleInput.Steer, -1f, 1f);
                throttleInput = Mathf.Clamp01(vehicleInput.Throttle);
                brakeInput = Mathf.Clamp01(vehicleInput.Brake);
                handbrakeHeld = vehicleInput.HandbrakeHeld;
            }

            // Yoqilg'i yoki HP tiklangan bo'lsa, gaz/tormoz bilan dvigatel qayta ishga tushadi.
            if (!_engineRunning && IsOperational && (throttleInput > 0.05f || brakeInput > 0.05f))
            {
                StartEngine();
            }

            if (_engineRunning)
            {
                // Qo'l tormozi bosilganda dvigatel bo'sh ishlaydi (gaz sarfi hisobga olinmaydi).
                UpdateFuel(handbrakeHeld ? 0f : throttleInput, _forwardSpeed, deltaTime);
            }

            bool engineUsable = _engineRunning && IsOperational;
            float speedAbs = Mathf.Abs(_forwardSpeed);

            // --- Rul: tezlikka bog'liq chegara + silliq burilish ---
            float targetSteerAngle = steerInput * CalculateMaxSteerAngle(speedAbs);
            _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, targetSteerAngle, Mathf.Max(0f, steeringSpeed) * deltaTime);

            // --- Haydash rejimi, motor va tormoz momentlari ---
            float totalMotorTorque = 0f;
            float serviceBrake = 0f;
            float rearHandbrake = 0f;

            if (handbrakeHeld)
            {
                _driveState = VehicleDriveState.Handbrake;
                rearHandbrake = handbrakeTorque;
            }
            else if (!engineUsable)
            {
                totalMotorTorque = 0f;

                if (brakeInput > 0.05f)
                {
                    _driveState = VehicleDriveState.Brake;
                    serviceBrake = maxBrakeTorque * brakeInput;
                }
                else
                {
                    // Dvigatel o'chgan: haydovchi ichkarida bo'lsa, mashina sekin to'xtaydi.
                    _driveState = VehicleDriveState.Neutral;
                    serviceBrake = engineOffBrakeTorque;
                }
            }
            else if (throttleInput > 0.05f)
            {
                if (_forwardSpeed < -reverseEngageSpeed)
                {
                    // Orqaga ketayotganda gaz bosilsa: avval to'xtatib, keyin oldinga chiqaradi.
                    _driveState = VehicleDriveState.Brake;
                    serviceBrake = maxBrakeTorque * throttleInput;
                }
                else
                {
                    _driveState = VehicleDriveState.Forward;

                    if (_forwardSpeed < maxForwardSpeed - 0.05f)
                    {
                        totalMotorTorque = EvaluateEngineTorque(throttleInput, _forwardSpeed);
                    }
                }
            }
            else if (brakeInput > 0.05f)
            {
                if (_forwardSpeed > reverseEngageSpeed)
                {
                    // Oldinga ketayotganda tormoz: xizmat tormozi.
                    _driveState = VehicleDriveState.Brake;
                    serviceBrake = maxBrakeTorque * brakeInput;
                }
                else
                {
                    // To'xtab turib (yoki sekin orqaga) tormoz: orqaga harakat.
                    _driveState = VehicleDriveState.Reverse;

                    if (-_forwardSpeed < maxReverseSpeed - 0.05f)
                    {
                        float reverseFraction = Mathf.Clamp01(speedAbs / Mathf.Max(0.01f, maxReverseSpeed));
                        totalMotorTorque = -Mathf.Max(0f, maxMotorTorque) * brakeInput * EvaluateTorqueFactor(reverseFraction) * Mathf.Clamp01(reverseTorqueFactor);
                    }
                }
            }
            else
            {
                _driveState = VehicleDriveState.Neutral;
            }

            ApplyWheelOutputs(totalMotorTorque, serviceBrake, serviceBrake + rearHandbrake, _currentSteerAngle);

            // --- Tezlik cheklovi ---
            if (autoApplySpeedClamp)
            {
                body.velocity = ClampSpeed(body.velocity, flatForward, maxForwardSpeed, maxReverseSpeed);
                _forwardSpeed = Vector3.Dot(body.velocity, flatForward);
            }

            ReportSpeedIfChanged();
        }

        private void LateUpdate()
        {
            // Vizual g'ildiraklarni fizik g'ildiraklar bilan sinxronlash (ixtiyoriy).
            if (wheelVisuals == null || wheelVisuals.Length == 0)
            {
                return;
            }

            for (int i = 0; i < wheelVisuals.Length; i++)
            {
                VehicleWheelVisual pair = wheelVisuals[i];
                if (pair == null || pair.wheel == null || pair.visual == null)
                {
                    continue;
                }

                Vector3 position;
                Quaternion rotation;
                pair.wheel.GetWorldPose(out position, out rotation);
                pair.visual.SetPositionAndRotation(position, rotation);
            }
        }

        private void OnValidate()
        {
            maxMotorTorque = Mathf.Max(0f, maxMotorTorque);
            maxForwardSpeed = Mathf.Max(0.1f, maxForwardSpeed);
            maxReverseSpeed = Mathf.Max(0.1f, maxReverseSpeed);
            reverseEngageSpeed = Mathf.Max(0f, reverseEngageSpeed);
            maxSteerAngle = Mathf.Clamp(maxSteerAngle, 1f, 60f);
            highSpeedSteerAngle = Mathf.Clamp(highSpeedSteerAngle, 0f, maxSteerAngle);
            steeringSpeed = Mathf.Max(1f, steeringSpeed);
            maxFuel = Mathf.Max(1f, maxFuel);
            startingFuel = Mathf.Clamp(startingFuel, 0f, maxFuel);
            maxHealth = Mathf.Max(1f, maxHealth);
            startingHealth = Mathf.Clamp(startingHealth, 0f, maxHealth);
            maxBrakeTorque = Mathf.Max(0f, maxBrakeTorque);
            handbrakeTorque = Mathf.Max(0f, handbrakeTorque);
            parkingBrakeTorque = Mathf.Max(0f, parkingBrakeTorque);
            engineOffBrakeTorque = Mathf.Max(0f, engineOffBrakeTorque);
            idleFuelPerSecond = Mathf.Max(0f, idleFuelPerSecond);
            fullThrottleFuelPerSecond = Mathf.Max(0f, fullThrottleFuelPerSecond);
            fuelSpeedReference = Mathf.Max(0.1f, fuelSpeedReference);
            fuelStandstillSpeedFactor = Mathf.Clamp01(fuelStandstillSpeedFactor);
            speedEventThresholdKmh = Mathf.Max(0.01f, speedEventThresholdKmh);
        }

        // ---------------------------------------------------------------------
        // IVehicleController (VehicleEnterExit chaqiradi)
        // ---------------------------------------------------------------------

        public void OnDriverEnter(GameObject driver)
        {
            _hasDriver = true;

            if (vehicleInput != null)
            {
                vehicleInput.ResetInput();
                vehicleInput.SetControlsVisible(true);
            }

            if (startEngineOnDriverEnter && IsOperational)
            {
                StartEngine();
            }
        }

        public void OnDriverExit(GameObject driver)
        {
            _hasDriver = false;

            if (vehicleInput != null)
            {
                vehicleInput.ResetInput();
                vehicleInput.SetControlsVisible(false);
            }

            StopEngine();
            _driveState = VehicleDriveState.Neutral;
            _currentSteerAngle = 0f;
            ApplyWheelOutputs(0f, parkingBrakeTorque, parkingBrakeTorque, 0f);
        }

        // ---------------------------------------------------------------------
        // Dvigatel, yoqilg'i, HP
        // ---------------------------------------------------------------------

        /// <summary>Dvigatelni ishga tushirishga urinadi. Yoqilg'i/HP yetarli bo'lmasa false.</summary>
        public bool StartEngine()
        {
            if (_engineRunning || !IsOperational)
            {
                return false;
            }

            _engineRunning = true;
            if (EngineStarted != null)
            {
                EngineStarted();
            }

            return true;
        }

        /// <summary>Dvigatelni to'xtatadi (ishlamayotgan bo'lsa hech narsa qilmaydi).</summary>
        public void StopEngine()
        {
            if (!_engineRunning)
            {
                return;
            }

            _engineRunning = false;
            if (EngineStopped != null)
            {
                EngineStopped();
            }
        }

        /// <summary>
        /// 1 soniyada sarflanadigan yoqilg'i miqdori. Gaz va tezlikka bog'liq:
        /// gaz 0 -> idleFuelPerSecond; gaz 1 va tezlik >= fuelSpeedReference -> fullThrottleFuelPerSecond.
        /// </summary>
        public float CalculateFuelConsumption(float throttle, float speedMetersPerSecond)
        {
            float speed01 = Mathf.Clamp01(Mathf.Abs(speedMetersPerSecond) / Mathf.Max(0.1f, fuelSpeedReference));
            float speedFactor = Mathf.Lerp(Mathf.Clamp01(fuelStandstillSpeedFactor), 1f, speed01);
            return Mathf.Lerp(Mathf.Max(0f, idleFuelPerSecond), Mathf.Max(0f, fullThrottleFuelPerSecond) * speedFactor, Mathf.Clamp01(throttle));
        }

        /// <summary>
        /// Yoqilg'i quyish. Ochiq metod: zapravka/do'kon tizimi chaqiradi.
        /// Qo'shilgan miqdorni qaytaradi (bak to'la bo'lsa 0).
        /// </summary>
        public float Refuel(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }

            float before = _fuel;
            float after = Mathf.Clamp(before + amount, 0f, maxFuel);
            float added = after - before;

            if (added <= 0f)
            {
                return 0f;
            }

            _fuel = after;

            if (FuelChanged != null)
            {
                FuelChanged(_fuel, maxFuel);
            }

            if (Refueled != null)
            {
                Refueled(added, _fuel, maxFuel);
            }

            return added;
        }

        /// <summary>Shikast yetkazish (o'q, avariya). Qo'llanilgan zararni qaytaradi.</summary>
        public float ApplyDamage(float amount)
        {
            if (amount <= 0f || _health <= 0f)
            {
                return 0f;
            }

            float applied = Mathf.Min(amount, _health);
            _health -= applied;

            if (_health < 0f)
            {
                _health = 0f;
            }

            if (Damaged != null)
            {
                Damaged(applied);
            }

            if (HealthChanged != null)
            {
                HealthChanged(_health, maxHealth);
            }

            if (_health <= 0f)
            {
                StopEngine();
            }

            return applied;
        }

        /// <summary>Ta'mirlash. Qo'shilgan HP ni qaytaradi.</summary>
        public float Repair(float amount)
        {
            if (amount <= 0f || _health >= maxHealth)
            {
                return 0f;
            }

            float before = _health;
            _health = Mathf.Clamp(before + amount, 0f, maxHealth);
            float added = _health - before;

            if (added > 0f && HealthChanged != null)
            {
                HealthChanged(_health, maxHealth);
            }

            return added;
        }

        /// <summary>
        /// Saqlangan holatni tiklash (VehicleStreamingAnchor va save tizimi uchun).
        /// Dvigatelni ishga tushirmaydi; yoqilg'i/HP yetarli bo'lmasa dvigatel o'chiriladi.
        /// </summary>
        public void RestoreState(float fuel, float health)
        {
            float newFuel = Mathf.Clamp(fuel, 0f, maxFuel);
            float newHealth = Mathf.Clamp(health, 0f, maxHealth);
            bool fuelChanged = !Mathf.Approximately(newFuel, _fuel);
            bool healthChanged = !Mathf.Approximately(newHealth, _health);

            _fuel = newFuel;
            _health = newHealth;

            if (!IsOperational)
            {
                StopEngine();
            }

            if (fuelChanged && FuelChanged != null)
            {
                FuelChanged(_fuel, maxFuel);
            }

            if (healthChanged && HealthChanged != null)
            {
                HealthChanged(_health, maxHealth);
            }
        }

        // ---------------------------------------------------------------------
        // Sof hisob-kitoblar (test va boshqa tizimlar uchun ham ochiq)
        // ---------------------------------------------------------------------

        /// <summary>
        /// Berilgan gaz va tezlikda umumiy motor momenti (N*m). Gaz 0 yoki mashina ishlamasa 0.
        /// Tezlik oshgani sari egri chiziq bo'yicha moment kamayadi.
        /// </summary>
        public float EvaluateEngineTorque(float throttle, float speedMetersPerSecond)
        {
            if (!IsOperational)
            {
                return 0f;
            }

            float speedFraction = Mathf.Clamp01(Mathf.Abs(speedMetersPerSecond) / Mathf.Max(0.01f, maxForwardSpeed));
            return Mathf.Max(0f, maxMotorTorque) * Mathf.Clamp01(throttle) * EvaluateTorqueFactor(speedFraction);
        }

        /// <summary>Tezlikka bog'liq maksimal rul burchagi (daraja).</summary>
        public float CalculateMaxSteerAngle(float speedMetersPerSecond)
        {
            float reference = Mathf.Max(0.1f, maxForwardSpeed) * Mathf.Clamp(steeringSpeedReferenceRatio, 0.1f, 1f);
            float speedFraction = Mathf.Clamp01(Mathf.Abs(speedMetersPerSecond) / reference);
            float low = Mathf.Clamp(maxSteerAngle, 1f, 60f);
            float high = Mathf.Clamp(highSpeedSteerAngle, 0f, low);
            return Mathf.Lerp(low, high, speedFraction);
        }

        /// <summary>
        /// Tezlikni oldinga/orqaga chegaralarga qisadi; yon yo'nalishdagi tezlik saqlanadi.
        /// </summary>
        public static Vector3 ClampSpeed(Vector3 worldVelocity, Vector3 forward, float maxForwardSpeed, float maxReverseSpeed)
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.0001f)
            {
                return worldVelocity;
            }

            flatForward = flatForward.normalized;
            float forwardSpeed = Vector3.Dot(worldVelocity, flatForward);
            float clamped = Mathf.Clamp(forwardSpeed, -Mathf.Max(0f, maxReverseSpeed), Mathf.Max(0f, maxForwardSpeed));

            if (Mathf.Abs(clamped - forwardSpeed) < 0.0001f)
            {
                return worldVelocity;
            }

            Vector3 lateral = worldVelocity - flatForward * forwardSpeed;
            return lateral + flatForward * clamped;
        }

        // ---------------------------------------------------------------------
        // Ichki yordamchilar
        // ---------------------------------------------------------------------

        private Vector3 GetFlatForward()
        {
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            if (flatForward.sqrMagnitude < 0.0001f)
            {
                return Vector3.forward;
            }

            return flatForward.normalized;
        }

        private float EvaluateTorqueFactor(float speedFraction)
        {
            speedFraction = Mathf.Clamp01(speedFraction);

            if (torqueCurve != null && torqueCurve.length > 0)
            {
                return Mathf.Max(0f, torqueCurve.Evaluate(speedFraction));
            }

            // Egri chiziq bo'sh bo'lsa: oddiy chiziqli pasayish (1.0 -> 0.25).
            return Mathf.Lerp(1f, 0.25f, speedFraction);
        }

        private void UpdateFuel(float throttleInput, float forwardSpeed, float deltaTime)
        {
            if (!_engineRunning || deltaTime <= 0f)
            {
                return;
            }

            float rate = CalculateFuelConsumption(throttleInput, forwardSpeed);
            float newFuel = Mathf.Max(0f, _fuel - rate * deltaTime);

            if (newFuel <= 0.0001f)
            {
                newFuel = 0f;
            }

            SetFuel(newFuel);

            if (_fuel <= 0f)
            {
                StopEngine();
            }
        }

        private void SetFuel(float value)
        {
            value = Mathf.Clamp(value, 0f, maxFuel);

            if (Mathf.Approximately(value, _fuel))
            {
                return;
            }

            _fuel = value;
            if (FuelChanged != null)
            {
                FuelChanged(_fuel, maxFuel);
            }
        }

        private void ReportSpeedIfChanged()
        {
            float kmh = Mathf.Abs(_forwardSpeed) * 3.6f;

            if (_hasReportedSpeed && Mathf.Abs(kmh - _reportedSpeedKmh) < speedEventThresholdKmh)
            {
                return;
            }

            _hasReportedSpeed = true;
            _reportedSpeedKmh = kmh;

            if (SpeedChanged != null)
            {
                SpeedChanged(kmh);
            }
        }

        private int CountDrivenWheels()
        {
            int count = 0;

            if (driveFrontWheels && frontWheels != null)
            {
                for (int i = 0; i < frontWheels.Length; i++)
                {
                    if (frontWheels[i] != null)
                    {
                        count++;
                    }
                }
            }

            if (driveRearWheels && rearWheels != null)
            {
                for (int i = 0; i < rearWheels.Length; i++)
                {
                    if (rearWheels[i] != null)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private void ApplyWheelOutputs(float totalMotorTorque, float frontBrakeTorque, float rearBrakeTorque, float steerAngle)
        {
            int drivenCount = CountDrivenWheels();
            float torquePerWheel = drivenCount > 0 ? totalMotorTorque / drivenCount : 0f;

            if (frontWheels != null)
            {
                for (int i = 0; i < frontWheels.Length; i++)
                {
                    WheelCollider wheel = frontWheels[i];
                    if (wheel == null)
                    {
                        continue;
                    }

                    wheel.motorTorque = driveFrontWheels ? torquePerWheel : 0f;
                    wheel.brakeTorque = Mathf.Max(0f, frontBrakeTorque);
                    wheel.steerAngle = steerAngle;
                }
            }

            if (rearWheels != null)
            {
                for (int i = 0; i < rearWheels.Length; i++)
                {
                    WheelCollider wheel = rearWheels[i];
                    if (wheel == null)
                    {
                        continue;
                    }

                    wheel.motorTorque = driveRearWheels ? torquePerWheel : 0f;
                    wheel.brakeTorque = Mathf.Max(0f, rearBrakeTorque);
                    wheel.steerAngle = 0f;
                }
            }
        }
    }
}
