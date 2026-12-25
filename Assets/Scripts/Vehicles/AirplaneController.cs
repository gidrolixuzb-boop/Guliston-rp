using System;
using UnityEngine;
using Guliston.Combat;

namespace Guliston.Vehicles
{
    /// <summary>
    /// GTA 5 uslubidagi samolyot boshqaruvchisi: tortish kuchi (throttle), ko'tarish (lift),
    /// pitch/roll/yaw aerodinamikasi va ixtiyoriy raketa otish.
    /// IVehicleController orqali mavjud VehicleEnterExit bilan mos ishlaydi.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("Guliston/Vehicles/Airplane Controller")]
    public sealed class AirplaneController : MonoBehaviour, IVehicleController, IDamageable
    {
        [Header("Parvoz")]
        [SerializeField, Min(10f)] private float maxSpeed = 85f;
        [SerializeField, Min(5f)] private float takeoffSpeed = 24f;
        [SerializeField, Min(2f)] private float throttleAcceleration = 22f;
        [SerializeField, Min(10f)] private float pitchSpeedDegrees = 48f;
        [SerializeField, Min(10f)] private float rollSpeedDegrees = 72f;
        [SerializeField, Min(5f)] private float yawSpeedDegrees = 32f;
        [SerializeField, Min(0.1f)] private float liftFactor = 0.45f;

        [Header("Qurol (ixtiyoriy)")]
        [SerializeField] private Transform[] missileHardpoints = new Transform[0];
        [SerializeField, Min(0.2f)] private float missileCooldownSeconds = 0.9f;
        [SerializeField, Min(20f)] private float missileSpeed = 140f;
        [SerializeField, Min(10f)] private float missileDamage = 140f;
        [SerializeField, Min(1f)] private float missileExplosionRadius = 8f;

        [Header("Mustahkamlik")]
        [SerializeField, Min(100f)] private float maxHealth = 500f;

        private Rigidbody _rigidbody;
        private float _currentHealth;
        private float _throttle;
        private float _nextMissileTime;
        private int _nextHardpointIndex;
        private bool _hasDriver;

        // UI / mobile override
        private float _uiThrottleDelta;
        private float _uiPitch;
        private float _uiRoll;
        private float _uiYaw;
        private bool _uiFire;

        public Transform VehicleTransform
        {
            get { return transform; }
        }

        public bool IsOperational
        {
            get { return _currentHealth > 0f; }
        }

        public bool IsAlive
        {
            get { return _currentHealth > 0f; }
        }

        public float CurrentHealth
        {
            get { return _currentHealth; }
        }

        public float MaxHealth
        {
            get { return maxHealth; }
        }

        public float ThrottleNormalized
        {
            get { return _throttle; }
        }

        public event Action<Vector3> MissileFired;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.mass = 2800f;
            _rigidbody.drag = 0.35f;
            _rigidbody.angularDrag = 2.0f;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _currentHealth = maxHealth;
        }

        public void OnDriverEnter(GameObject driver)
        {
            _hasDriver = true;
        }

        public void OnDriverExit(GameObject driver)
        {
            _hasDriver = false;
            _uiThrottleDelta = 0f;
            _uiPitch = 0f;
            _uiRoll = 0f;
            _uiYaw = 0f;
            _uiFire = false;
        }

        public void SetMobileInput(float throttleDelta, float pitch, float roll, float yaw, bool fire)
        {
            _uiThrottleDelta = Mathf.Clamp(throttleDelta, -1f, 1f);
            _uiPitch = Mathf.Clamp(pitch, -1f, 1f);
            _uiRoll = Mathf.Clamp(roll, -1f, 1f);
            _uiYaw = Mathf.Clamp(yaw, -1f, 1f);
            _uiFire = fire;
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, GameObject attacker)
        {
            if (amount <= 0f || _currentHealth <= 0f)
            {
                return;
            }

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
        }

        private void FixedUpdate()
        {
            if (!IsOperational)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            float throttleInput = _uiThrottleDelta;
            if (_hasDriver)
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) throttleInput += 1f;
                if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) throttleInput -= 1f;
            }

            if (_hasDriver)
            {
                _throttle = Mathf.Clamp01(_throttle + throttleInput * 0.65f * dt);
            }
            else
            {
                _throttle = Mathf.MoveTowards(_throttle, 0f, 0.3f * dt);
            }

            float forwardSpeed = Vector3.Dot(_rigidbody.velocity, transform.forward);
            float targetSpeed = _throttle * maxSpeed;
            if (forwardSpeed < targetSpeed)
            {
                _rigidbody.AddForce(transform.forward * (throttleAcceleration * _throttle), ForceMode.Acceleration);
            }

            // Aerodinamik ko'tarish (uchish tezligiga yetganda gravitatsiyani kompensatsiya qiladi).
            float liftRatio = Mathf.Clamp01(forwardSpeed / Mathf.Max(1f, takeoffSpeed));
            float liftForce = Physics.gravity.magnitude * liftRatio * (1f + liftFactor * Mathf.Clamp01(_throttle));
            _rigidbody.AddForce(transform.up * liftForce, ForceMode.Acceleration);

            if (_hasDriver)
            {
                float pitch = Mathf.Clamp(_uiPitch + Input.GetAxisRaw("Vertical"), -1f, 1f);
                float roll = Mathf.Clamp(_uiRoll - Input.GetAxisRaw("Horizontal"), -1f, 1f);
                float yaw = _uiYaw;
                if (Input.GetKey(KeyCode.Q)) yaw -= 1f;
                if (Input.GetKey(KeyCode.E)) yaw += 1f;

                Quaternion rotDelta = Quaternion.Euler(
                    pitch * pitchSpeedDegrees * dt,
                    yaw * yawSpeedDegrees * dt,
                    roll * rollSpeedDegrees * dt);
                _rigidbody.MoveRotation(_rigidbody.rotation * rotDelta);
            }
        }

        private void Update()
        {
            if (!_hasDriver || !IsOperational)
            {
                return;
            }

            bool wantFire = _uiFire || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
            if (wantFire && Time.time >= _nextMissileTime)
            {
                FireMissile();
            }
        }

        public void FireMissile()
        {
            if (!IsOperational || Time.time < _nextMissileTime)
            {
                return;
            }

            _nextMissileTime = Time.time + missileCooldownSeconds;
            Transform originTransform = transform;
            if (missileHardpoints != null && missileHardpoints.Length > 0)
            {
                Transform hp = missileHardpoints[_nextHardpointIndex % missileHardpoints.Length];
                _nextHardpointIndex++;
                if (hp != null)
                {
                    originTransform = hp;
                }
            }

            Vector3 origin = originTransform.position + originTransform.forward * 2.0f;
            GameObject missile = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            missile.name = "AirMissile";
            missile.transform.position = origin;
            missile.transform.localScale = new Vector3(0.25f, 0.7f, 0.25f);

            Collider col = missile.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            Projectile projectile = missile.AddComponent<Projectile>();
            projectile.Launch(transform.forward, missileSpeed, missileDamage, missileExplosionRadius, 650f, gameObject);

            if (MissileFired != null)
            {
                MissileFired(origin);
            }
        }
    }
}
