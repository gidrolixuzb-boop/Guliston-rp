using UnityEngine;

namespace Guliston.Player
{
    /// <summary>
    /// Uchinchi shaxs orbital kamerasi.
    ///
    /// Xususiyatlari:
    ///  - O'ng tomondagi surish (TouchLookArea) yoki sichqoncha o'ng tugmasi bilan yaw/pitch burilish.
    ///  - Pinch yoki sichqoncha g'ildiragi bilan zoom; masofa silliq o'zgaradi.
    ///  - SphereCast orqali devor ichiga kirmaslik; to'siq bo'lsa kamera yaqinlashadi.
    ///  - Pivot va masofa SmoothDamp bilan silliqlanadi; har kadrda qimmat qidiruv yo'q.
    ///  - Mashina rejimi: EnterVehicleMode(anchor) / ExitVehicleMode() orqali boshqa nuqtaga o'tadi.
    ///
    /// Kamera o'yinchi transformining bolasi bo'lmasligi kerak (u alohida Main Camera obyektida turadi).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Player/Third Person Camera")]
    public sealed class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Kuzatish")]
        [Tooltip("Piyoda rejimda kuzatiladigan transform (odatda Player ildizi). Bo'sh bo'lsa, PlayerController topiladi.")]
        [SerializeField] private Transform target;

        [Tooltip("Kamera kirishini o'qiydigan komponent. Bo'sh bo'lsa, PlayerController dan olinadi.")]
        [SerializeField] private PlayerInputReader input;

        [Tooltip("Nishon markazidan yuqoriga siljish (yelka balandligi, metr).")]
        [SerializeField, Min(0f)] private float pivotHeight = 1.5f;

        [Tooltip("Kamerani o'ngga siljitish; qahramon ekranning chaprog'ida turadi.")]
        [SerializeField] private float shoulderOffset = 0.35f;

        [Tooltip("Pivot kuzatishining silliqlik vaqti (sekund). Kichikroq = qat'iyroq.")]
        [SerializeField, Min(0f)] private float followSmoothTime = 0.06f;

        [Tooltip("Start paytida yaw ni o'yinchi yo'nalishiga tenglashtirish.")]
        [SerializeField] private bool alignYawWithTargetOnStart = true;

        [Header("Orbit")]
        [Tooltip("Boshlang'ich vertikal burchak (musbat = kamera tepada, pastga qaraydi).")]
        [SerializeField, Range(-89f, 89f)] private float startPitch = 16f;

        [SerializeField, Range(-89f, 89f)] private float minPitch = -25f;
        [SerializeField, Range(-89f, 89f)] private float maxPitch = 65f;

        [Tooltip("Vertikal burilishni teskarisiga aylantirish.")]
        [SerializeField] private bool invertY = false;

        [Tooltip("To'liq ekran balandligi bo'ylab gorizontal surish uchun burilish (daraja).")]
        [SerializeField, Min(1f)] private float lookSensitivity = 190f;

        [Tooltip("To'liq ekran balandligi bo'ylab vertikal surish uchun burilish (daraja).")]
        [SerializeField, Min(1f)] private float verticalSensitivity = 150f;

        [Header("Zoom")]
        [SerializeField, Min(0.5f)] private float startDistance = 4.2f;
        [SerializeField, Min(0.5f)] private float minDistance = 2.4f;
        [SerializeField, Min(0.5f)] private float maxDistance = 9f;

        [Tooltip("To'liq ekran balandligi bo'ylab pinch uchun masofa o'zgarishi (metr).")]
        [SerializeField, Min(0.1f)] private float zoomSensitivity = 8f;

        [SerializeField, Min(0.01f)] private float zoomSmoothTime = 0.12f;

        [Header("Kolleksiya (devor bilan to'qnashuv)")]
        [Tooltip("Kamera to'qnashadigan qatlamlar. O'yinchi va mashina kollayderlarini istisno qilish tavsiya etiladi.")]
        [SerializeField] private LayerMask collisionMask = ~0;

        [Tooltip("Kamera kolleksiya sferasi radiusi (metr).")]
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.28f;

        [Tooltip("To'siqdan xavfsiz masofa (metr).")]
        [SerializeField, Min(0f)] private float collisionPadding = 0.03f;

        [Tooltip("To'siq bo'lganda kamera yaqinlasha oladigan eng kichik masofa.")]
        [SerializeField, Min(0.05f)] private float minimumCollisionDistance = 0.3f;

        [Tooltip("To'siq paydo bo'lganda yaqinlashish silliqlik vaqti (juda kichik bo'lsin).")]
        [SerializeField, Min(0.001f)] private float collisionSmoothTime = 0.035f;

        [Header("Mashina rejimi")]
        [Tooltip("Mashinadagi standart masofa (metr).")]
        [SerializeField, Min(0.5f)] private float vehicleDistance = 7f;

        [Tooltip("Mashina kamera nuqtasidan yuqoriga siljish (metr).")]
        [SerializeField, Min(0f)] private float vehiclePivotHeight = 0.6f;

        [Tooltip("Mashina rejimida kameraning yon siljishi.")]
        [SerializeField] private float vehicleShoulderOffset = 0f;

        private float _yaw;
        private float _pitch;
        private float _targetDistance;
        private float _currentDistance;
        private float _playerTargetDistance;
        private Vector3 _smoothedBasePivot;
        private Vector3 _pivotVelocity;
        private float _distanceVelocity;
        private bool _hasPivot;
        private bool _vehicleMode;
        private Transform _vehicleAnchor;
        private bool _warnedNoTarget;

        public bool IsInVehicleMode
        {
            get { return _vehicleMode; }
        }

        public Transform ActiveTarget
        {
            get { return _vehicleMode && _vehicleAnchor != null ? _vehicleAnchor : target; }
        }

        public float CurrentDistance
        {
            get { return _currentDistance; }
        }

        private void Start()
        {
            ResolveReferences();

            minDistance = Mathf.Max(0.5f, minDistance);
            maxDistance = Mathf.Max(minDistance, maxDistance);
            startDistance = Mathf.Clamp(startDistance, minDistance, maxDistance);
            vehicleDistance = Mathf.Clamp(vehicleDistance, minDistance, maxDistance);

            if (maxPitch < minPitch)
            {
                maxPitch = minPitch;
            }

            _pitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
            _playerTargetDistance = startDistance;
            _targetDistance = _vehicleMode ? vehicleDistance : _playerTargetDistance;
            _currentDistance = _targetDistance;

            if (target != null && alignYawWithTargetOnStart && !_vehicleMode)
            {
                _yaw = target.eulerAngles.y;
            }

            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                if (!_warnedNoTarget)
                {
                    _warnedNoTarget = true;
                    Debug.LogWarning("[ThirdPersonCamera] Target topilmadi. Inspector'da Target maydoniga Player transformini bering yoki PlayerController qo'shing.");
                }

                return;
            }

            HandleInput();

            Transform anchor = _vehicleMode && _vehicleAnchor != null ? _vehicleAnchor : target;
            if (anchor == null)
            {
                return;
            }

            float height = _vehicleMode ? vehiclePivotHeight : pivotHeight;
            float shoulder = _vehicleMode ? vehicleShoulderOffset : shoulderOffset;

            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 rawBasePivot = anchor.position + Vector3.up * height;

            if (!_hasPivot)
            {
                _smoothedBasePivot = rawBasePivot;
                _pivotVelocity = Vector3.zero;
                _currentDistance = _targetDistance;
                _distanceVelocity = 0f;
                _hasPivot = true;
            }
            else
            {
                _smoothedBasePivot = Vector3.SmoothDamp(
                    _smoothedBasePivot,
                    rawBasePivot,
                    ref _pivotVelocity,
                    Mathf.Max(0.0001f, followSmoothTime));
            }

            Vector3 pivot = _smoothedBasePivot + rotation * Vector3.right * shoulder;
            Vector3 back = rotation * Vector3.back;

            // Devor ichiga kirmaslik uchun pivotdan kameragacha SphereCast.
            float allowedDistance = _targetDistance;
            RaycastHit hit;
            if (Physics.SphereCast(
                    pivot,
                    collisionRadius,
                    back,
                    out hit,
                    _targetDistance,
                    collisionMask.value,
                    QueryTriggerInteraction.Ignore))
            {
                allowedDistance = Mathf.Max(minimumCollisionDistance, hit.distance - collisionPadding);
            }

            float smoothTime = allowedDistance < _currentDistance ? collisionSmoothTime : zoomSmoothTime;
            _currentDistance = Mathf.SmoothDamp(
                _currentDistance,
                allowedDistance,
                ref _distanceVelocity,
                Mathf.Max(0.001f, smoothTime));

            transform.position = pivot + back * _currentDistance;
            transform.rotation = rotation;
        }

        private void HandleInput()
        {
            if (input == null)
            {
                return;
            }

            Vector2 look = input.ConsumeLookDelta();
            float zoom = input.ConsumeZoomDelta();

            _yaw = Mathf.Repeat(_yaw + look.x * lookSensitivity, 360f);

            float pitchDelta = look.y * verticalSensitivity;
            _pitch += invertY ? pitchDelta : -pitchDelta;
            _pitch = Mathf.Clamp(_pitch, minPitch, maxPitch);

            if (Mathf.Abs(zoom) > 0.00001f)
            {
                _targetDistance = Mathf.Clamp(_targetDistance - zoom * zoomSensitivity, minDistance, maxDistance);
                if (!_vehicleMode)
                {
                    _playerTargetDistance = _targetDistance;
                }
            }
        }

        private void ResolveReferences()
        {
            PlayerController controller = target != null ? target.GetComponent<PlayerController>() : null;
            if (controller == null)
            {
                controller = FindObjectOfType<PlayerController>();
            }

            if (controller != null)
            {
                if (target == null)
                {
                    target = controller.transform;
                }

                if (input == null)
                {
                    input = controller.Input;
                }
            }

            if (input == null && target != null)
            {
                input = target.GetComponent<PlayerInputReader>();
            }
        }

        /// <summary>Kuzatiladigan transformni almashtiradi. snap = true bo'lsa, darhol yangi joyga o'tadi.</summary>
        public void SetTarget(Transform newTarget, bool snap = true)
        {
            target = newTarget;

            if (input == null && target != null)
            {
                PlayerController controller = target.GetComponent<PlayerController>();
                if (controller != null)
                {
                    input = controller.Input;
                }

                if (input == null)
                {
                    input = target.GetComponent<PlayerInputReader>();
                }
            }

            _warnedNoTarget = false;
            if (snap)
            {
                SnapToTarget();
            }
        }

        /// <summary>Keyingi LateUpdate da kamerani silliqlashsiz nishon orqasiga qo'yadi (teleport/respawn uchun).</summary>
        public void SnapToTarget()
        {
            _hasPivot = false;
        }

        /// <summary>Mashina rejimiga o'tadi: kamera mashina anchoriga kuzatadi va masofani o'zgartiradi.</summary>
        public void EnterVehicleMode(Transform vehicleCameraAnchor)
        {
            _vehicleMode = true;
            _vehicleAnchor = vehicleCameraAnchor;
            _targetDistance = Mathf.Clamp(vehicleDistance, minDistance, maxDistance);
        }

        /// <summary>Piyoda rejimiga qaytadi va oldingi zoom masofasini tiklaydi.</summary>
        public void ExitVehicleMode()
        {
            _vehicleMode = false;
            _vehicleAnchor = null;
            _targetDistance = Mathf.Clamp(_playerTargetDistance, minDistance, maxDistance);
        }

        private void OnValidate()
        {
            minDistance = Mathf.Max(0.5f, minDistance);
            maxDistance = Mathf.Max(minDistance, maxDistance);
            startDistance = Mathf.Clamp(startDistance, minDistance, maxDistance);
            vehicleDistance = Mathf.Clamp(vehicleDistance, minDistance, maxDistance);
            pivotHeight = Mathf.Max(0f, pivotHeight);
            followSmoothTime = Mathf.Max(0f, followSmoothTime);
            collisionRadius = Mathf.Max(0.01f, collisionRadius);
            collisionPadding = Mathf.Max(0f, collisionPadding);
            minimumCollisionDistance = Mathf.Max(0.05f, minimumCollisionDistance);
            collisionSmoothTime = Mathf.Max(0.001f, collisionSmoothTime);
            zoomSmoothTime = Mathf.Max(0.01f, zoomSmoothTime);
            lookSensitivity = Mathf.Max(1f, lookSensitivity);
            verticalSensitivity = Mathf.Max(1f, verticalSensitivity);
            zoomSensitivity = Mathf.Max(0.1f, zoomSensitivity);
        }
    }
}
