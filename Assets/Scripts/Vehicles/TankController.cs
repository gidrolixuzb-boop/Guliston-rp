using System;
using UnityEngine;
using Guliston.Combat;

namespace Guliston.Vehicles
{
    /// <summary>
    /// GTA 5 (Rhino) uslubidagi tank boshqaruvchisi: og'ir gusenitsa harakati, joyida burilish,
    /// aylanuvchi bashnya (turret), ko'tariluvchi stvol va portlovchi snaryad otish.
    /// IVehicleController orqali mavjud VehicleEnterExit bilan avtomatik ishlaydi.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    [AddComponentMenu("Guliston/Vehicles/Tank Controller")]
    public sealed class TankController : MonoBehaviour, IVehicleController, IDamageable
    {
        [Header("Harakat")]
        [SerializeField, Min(1f)] private float maxForwardSpeed = 14f;
        [SerializeField, Min(1f)] private float maxReverseSpeed = 7f;
        [SerializeField, Min(5f)] private float acceleration = 10f;
        [SerializeField, Min(5f)] private float turnSpeedDegrees = 55f;

        [Header("Bashnya va qurol")]
        [SerializeField] private Transform turret;
        [SerializeField] private Transform barrel;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField, Min(10f)] private float turretTurnSpeedDegrees = 70f;
        [SerializeField, Min(1f)] private float maxBarrelElevation = 22f;
        [SerializeField, Min(1f)] private float maxBarrelDepression = 8f;
        [SerializeField, Min(0.3f)] private float reloadSeconds = 2.2f;
        [SerializeField, Min(10f)] private float shellSpeed = 95f;
        [SerializeField, Min(10f)] private float shellDamage = 180f;
        [SerializeField, Min(1f)] private float shellExplosionRadius = 9f;
        [SerializeField, Min(0f)] private float shellExplosionForce = 900f;

        [Header("Zirh")]
        [SerializeField, Min(100f)] private float maxHealth = 1200f;

        private Rigidbody _rigidbody;
        private float _currentHealth;
        private float _currentSpeed;
        private float _nextFireTime;
        private float _barrelPitch;
        private bool _hasDriver;
        private GameObject _driver;

        // UI / mobile override
        private float _uiThrottle;
        private float _uiSteer;
        private float _uiTurretYaw;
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

        public event Action<Vector3> ShellFired;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.mass = 12000f;
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            _rigidbody.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _currentHealth = maxHealth;
        }

        public void OnDriverEnter(GameObject driver)
        {
            _driver = driver;
            _hasDriver = true;
        }

        public void OnDriverExit(GameObject driver)
        {
            _driver = null;
            _hasDriver = false;
            _uiThrottle = 0f;
            _uiSteer = 0f;
            _uiTurretYaw = 0f;
            _uiFire = false;
        }

        public void SetMobileInput(float throttle, float steer, float turretYaw, bool fire)
        {
            _uiThrottle = Mathf.Clamp(throttle, -1f, 1f);
            _uiSteer = Mathf.Clamp(steer, -1f, 1f);
            _uiTurretYaw = Mathf.Clamp(turretYaw, -1f, 1f);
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
            if (!_hasDriver || !IsOperational)
            {
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, acceleration * Time.fixedDeltaTime);
                return;
            }

            float throttle = Mathf.Clamp(_uiThrottle + Input.GetAxisRaw("Vertical"), -1f, 1f);
            float steer = Mathf.Clamp(_uiSteer + Input.GetAxisRaw("Horizontal"), -1f, 1f);

            float targetSpeed = throttle >= 0f ? throttle * maxForwardSpeed : throttle * maxReverseSpeed;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, acceleration * Time.fixedDeltaTime);

            Vector3 move = transform.forward * (_currentSpeed * Time.fixedDeltaTime);
            _rigidbody.MovePosition(_rigidbody.position + move);

            if (Mathf.Abs(steer) > 0.01f)
            {
                float yawDelta = steer * turnSpeedDegrees * Time.fixedDeltaTime;
                _rigidbody.MoveRotation(_rigidbody.rotation * Quaternion.Euler(0f, yawDelta, 0f));
            }
        }

        private void Update()
        {
            if (!_hasDriver || !IsOperational)
            {
                return;
            }

            float turretInput = _uiTurretYaw;
            if (Input.GetKey(KeyCode.Q)) turretInput -= 1f;
            if (Input.GetKey(KeyCode.E)) turretInput += 1f;

            if (turret != null && Mathf.Abs(turretInput) > 0.01f)
            {
                turret.Rotate(0f, turretInput * turretTurnSpeedDegrees * Time.deltaTime, 0f, Space.Self);
            }

            if (barrel != null)
            {
                float elev = 0f;
                if (Input.GetKey(KeyCode.UpArrow)) elev += 1f;
                if (Input.GetKey(KeyCode.DownArrow)) elev -= 1f;
                _barrelPitch = Mathf.Clamp(_barrelPitch - elev * 25f * Time.deltaTime, -maxBarrelElevation, maxBarrelDepression);
                barrel.localRotation = Quaternion.Euler(_barrelPitch, 0f, 0f);
            }

            bool wantFire = _uiFire || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
            if (wantFire && Time.time >= _nextFireTime)
            {
                FireCannon();
            }
        }

        public void FireCannon()
        {
            if (!IsOperational || Time.time < _nextFireTime)
            {
                return;
            }

            _nextFireTime = Time.time + reloadSeconds;
            Transform originTransform = muzzlePoint != null ? muzzlePoint : (barrel != null ? barrel : transform);
            Vector3 origin = originTransform.position + originTransform.forward * 1.4f;
            Vector3 dir = originTransform.forward;

            GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shell.name = "TankShell";
            shell.transform.position = origin;
            shell.transform.localScale = Vector3.one * 0.45f;

            Collider col = shell.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            Projectile projectile = shell.AddComponent<Projectile>();
            projectile.Launch(dir, shellSpeed, shellDamage, shellExplosionRadius, shellExplosionForce, gameObject);

            if (ShellFired != null)
            {
                ShellFired(origin);
            }
        }
    }
}
