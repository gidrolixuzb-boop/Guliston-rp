using System;
using UnityEngine;
using Guliston.Vehicles;
using Guliston.World.Streaming;

namespace Guliston.Player
{
    /// <summary>
    /// Uchinchi shaxs o'yinchisi uchun tejamkor CharacterController boshqaruvi.
    ///
    /// Vazifalari:
    ///  - Kamera yo'nalishiga nisbatan yurish/yugurish, stamina sarflash, sakrash, yerga tushish.
    ///  - Animator parametrlarini boshqarish: Speed, Grounded, Jump, Sprint (animator ixtiyoriy).
    ///  - Mashinaga minish/tushish: IVehicleInteractable orqali; kamera mashina rejimiga o'tadi.
    ///  - ChunkManager ga o'yinchi transformini ulash (chunklar o'yinchi orqasidan yuklanadi).
    ///
    /// Mashina fizikasi bu yerda yo'q; u 4-bosqichda IVehicleController orqali qo'shiladi.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    [AddComponentMenu("Guliston/Player/Player Controller")]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Komponentlar")]
        [Tooltip("Bo'sh bo'lsa, shu obyektdan avtomatik olinadi.")]
        [SerializeField] private CharacterController characterController;

        [Tooltip("Ixtiyoriy. Animator parametrlari: Speed, Grounded, Jump, Sprint.")]
        [SerializeField] private Animator animator;

        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerStats stats;
        [SerializeField] private PlayerInteractor interactor;

        [Tooltip("Uchinchi shaxs kamerasi. Bo'sh bo'lsa, sahnadan avtomatik topiladi.")]
        [SerializeField] private ThirdPersonCamera thirdPersonCamera;

        [Tooltip("Chunk streaming boshqaruvchisi. Bo'sh bo'lsa, sahnadan avtomatik topiladi.")]
        [SerializeField] private ChunkManager chunkManager;

        [Header("Harakat")]
        [SerializeField, Min(0f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(0f)] private float sprintSpeed = 6f;
        [SerializeField, Min(0.1f)] private float acceleration = 20f;
        [SerializeField, Min(0.1f)] private float deceleration = 24f;

        [Tooltip("Yugurish sekundiga sarflaydigan stamina.")]
        [SerializeField, Min(0f)] private float sprintStaminaPerSecond = 14f;

        [Tooltip("Havoda harakatni boshqarish darajasi (0 = boshqaruv yo'q, 1 = yerdagidek).")]
        [SerializeField, Range(0f, 1f)] private float airControl = 0.35f;

        [Tooltip("Harakat yo'nalishiga burilish tezligi (kattaroq = tezroq).")]
        [SerializeField, Min(0f)] private float rotationSharpness = 12f;

        [Header("Sakrash va gravitatsiya")]
        [Tooltip("Sakrash balandligi (metr).")]
        [SerializeField, Min(0f)] private float jumpHeight = 1.2f;

        [Tooltip("Gravitatsiya tezlanishi (manfiy).")]
        [SerializeField] private float gravity = -22f;

        [Tooltip("Yerga yopishib turish uchun kichik pastga tezlik.")]
        [SerializeField] private float groundedStickVelocity = -2f;

        [Header("Integratsiya")]
        [Tooltip("Start paytida ChunkManager.SetPlayer(transform) ni avtomatik chaqirish.")]
        [SerializeField] private bool autoBindChunkManager = true;

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private bool _isGrounded;
        private bool _isSprinting;
        private IVehicleInteractable _currentVehicle;
        private bool _isDriving;

        private bool _hasSpeedParam;
        private bool _hasGroundedParam;
        private bool _hasJumpParam;
        private bool _hasSprintParam;

        public PlayerStats Stats
        {
            get { return stats; }
        }

        public PlayerInputReader Input
        {
            get { return input; }
        }

        public PlayerInteractor Interactor
        {
            get { return interactor; }
        }

        public ThirdPersonCamera CameraController
        {
            get { return thirdPersonCamera; }
        }

        /// <summary>O'yinchi hozir mashinada o'tiribdimi?</summary>
        public bool IsInVehicle
        {
            get { return _currentVehicle != null; }
        }

        /// <summary>O'yinchi o'tirgan mashina (bo'lmasa null).</summary>
        public IVehicleInteractable CurrentVehicle
        {
            get { return _currentVehicle; }
        }

        public bool IsGrounded
        {
            get { return _isGrounded; }
        }

        public float CurrentSpeed
        {
            get { return _horizontalVelocity.magnitude; }
        }

        public bool IsSprinting
        {
            get { return _isSprinting; }
        }

        /// <summary>O'yinchi mashinaga o'tirganda chaqiriladi.</summary>
        public event Action<IVehicleInteractable> VehicleEntered;

        /// <summary>O'yinchi mashinadan tushganda chaqiriladi.</summary>
        public event Action<IVehicleInteractable> VehicleExited;

        private void Awake()
        {
            if (characterController == null)
            {
                characterController = GetComponent<CharacterController>();
            }

            if (input == null)
            {
                input = GetComponent<PlayerInputReader>();
            }

            if (stats == null)
            {
                stats = GetComponent<PlayerStats>();
            }

            if (interactor == null)
            {
                interactor = GetComponent<PlayerInteractor>();
            }

            if (thirdPersonCamera == null)
            {
                thirdPersonCamera = FindObjectOfType<ThirdPersonCamera>();
            }

            if (autoBindChunkManager && chunkManager == null)
            {
                chunkManager = FindObjectOfType<ChunkManager>();
            }

            CacheAnimatorParameters();
        }

        private void Start()
        {
            // World obyekti Player'dan keyin yaratilgan bo'lsa ham bir marta qidiramiz.
            if (autoBindChunkManager && chunkManager == null)
            {
                chunkManager = FindObjectOfType<ChunkManager>();
            }

            if (chunkManager != null)
            {
                chunkManager.SetPlayer(transform);
            }
        }

        private void Update()
        {
            if (input == null)
            {
                return;
            }

            if (_currentVehicle != null)
            {
                // Mashina rejimi: harakat yo'q; interaksiya tugmasi mashinadan tushadi.
                if (input.InteractPressed)
                {
                    ExitVehicle();
                }

                UpdateAnimatorInVehicle();
                return;
            }

            // Piyoda rejim: interaksiya (mashinaga kirish, kelajakda NPC bilan gaplashish).
            if (input.InteractPressed && interactor != null)
            {
                interactor.TryInteractWithCurrent();
            }

            // Interaksiya natijasida mashinaga o'tilgan bo'lishi mumkin.
            if (_currentVehicle != null)
            {
                UpdateAnimatorInVehicle();
                return;
            }

            UpdateMovement();
        }

        /// <summary>
        /// ChunkManager havolasini o'rnatadi va darhol o'yinchi transformini ulaydi.
        /// Bootstrap skripti ChunkManager ni runtime'da yaratsa, shu metodni chaqiradi.
        /// </summary>
        public void SetChunkManager(ChunkManager manager)
        {
            chunkManager = manager;
            if (chunkManager != null)
            {
                chunkManager.SetPlayer(transform);
            }
        }

        /// <summary>
        /// Mashinaga haydovchi sifatida o'tiradi. Odatda VehicleEnterExit.Interact() orqali chaqiriladi.
        /// Muvaffaqiyatli bo'lsa CharacterController o'chiriladi, o'yinchi o'rindiqqa ota-ona qilinadi
        /// va kamera mashina rejimiga o'tadi.
        /// </summary>
        public bool EnterVehicle(IVehicleInteractable vehicle)
        {
            return EnterVehicleInternal(vehicle, true);
        }

        /// <summary>
        /// Mashinaga yo'lovchi sifatida o'tiradi (haydovchi o'rni band bo'lishi kerak).
        /// Boshqaruv va kamera haydovchida qoladi; yo'lovchi faqat o'tiradi va tushadi.
        /// </summary>
        public bool EnterVehicleAsPassenger(IVehicleInteractable vehicle)
        {
            return EnterVehicleInternal(vehicle, false);
        }

        private bool EnterVehicleInternal(IVehicleInteractable vehicle, bool asDriver)
        {
            if (vehicle == null || _currentVehicle != null)
            {
                return false;
            }

            Transform seatAnchor;
            bool entered = asDriver
                ? vehicle.TryEnterAsDriver(gameObject, out seatAnchor)
                : vehicle.TryEnterAsPassenger(gameObject, out seatAnchor);

            if (!entered)
            {
                return false;
            }

            // Interfeys noto'g'ri implementatsiya qilingan bo'lsa, o'rindiqni bo'shatib qaytamiz.
            if (seatAnchor == null)
            {
                Vector3 ignoredPosition;
                Quaternion ignoredRotation;
                vehicle.TryExit(gameObject, out ignoredPosition, out ignoredRotation);
                return false;
            }

            _currentVehicle = vehicle;
            _isDriving = asDriver;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _isGrounded = false;
            _isSprinting = false;

            if (characterController != null)
            {
                characterController.enabled = false;
            }

            transform.SetParent(seatAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;

            if (interactor != null)
            {
                interactor.ClearFocus();
            }

            if (thirdPersonCamera != null && asDriver)
            {
                // Kamera rejimi faqat haydovchida o'zgaradi; yo'lovchi o'z kamerasida qoladi.
                Transform cameraAnchor = vehicle.CameraAnchor != null ? vehicle.CameraAnchor : seatAnchor;
                thirdPersonCamera.EnterVehicleMode(cameraAnchor);
            }

            UpdateAnimatorInVehicle();

            if (VehicleEntered != null)
            {
                VehicleEntered(vehicle);
            }

            return true;
        }

        /// <summary>
        /// Mashinadan tushadi. O'yinchi tushish nuqtasiga qo'yiladi, CharacterController yoqiladi
        /// va kamera piyoda rejimiga qaytadi.
        /// </summary>
        public bool ExitVehicle()
        {
            if (_currentVehicle == null)
            {
                return false;
            }

            IVehicleInteractable vehicle = _currentVehicle;
            Vector3 exitPosition;
            Quaternion exitRotation;
            bool released = vehicle.TryExit(gameObject, out exitPosition, out exitRotation);

            _currentVehicle = null;
            bool wasDriving = _isDriving;
            _isDriving = false;

            if (!released)
            {
                // Mashina o'rindiqni bo'shatmagan bo'lsa ham o'yinchi tashqarida qolishi kerak.
                exitPosition = transform.position;
                exitRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            }

            transform.SetParent(null, true);
            transform.SetPositionAndRotation(exitPosition, exitRotation);

            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = groundedStickVelocity;
            _isGrounded = true;
            _isSprinting = false;

            if (characterController != null)
            {
                characterController.enabled = true;
            }

            if (thirdPersonCamera != null && wasDriving)
            {
                thirdPersonCamera.ExitVehicleMode();
            }

            UpdateAnimatorOnFootIdle();

            if (interactor != null)
            {
                interactor.RefreshFocus();
            }

            if (VehicleExited != null)
            {
                VehicleExited(vehicle);
            }

            return true;
        }

        /// <summary>Animator parametrlarini qayta o'qiydi (Animator runtime'da almashtirilganda foydali).</summary>
        public void RefreshAnimatorParameters()
        {
            CacheAnimatorParameters();
        }

        private void UpdateMovement()
        {
            if (characterController == null || !characterController.enabled)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            bool canControl = stats == null || !stats.IsDead;
            Vector2 moveInput = canControl ? input.Move : Vector2.zero;
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput = moveInput.normalized;
            }

            bool wantsMove = moveInput.sqrMagnitude > 0.0001f;

            // Kamera yo'nalishiga nisbatan harakat.
            Vector3 cameraForward;
            Vector3 cameraRight;
            GetCameraDirections(out cameraForward, out cameraRight);
            Vector3 desiredDirection = cameraForward * moveInput.y + cameraRight * moveInput.x;
            if (desiredDirection.sqrMagnitude > 1f)
            {
                desiredDirection = desiredDirection.normalized;
            }

            // Yerga tegib turganini CharacterController dan olamiz.
            _isGrounded = characterController.isGrounded;

            // Yugurish: faqat yerdada, harakatlanayotganda va stamina bo'lsa.
            bool sprinting = canControl && wantsMove && input.SprintHeld && _isGrounded;
            if (sprinting && stats != null)
            {
                if (!stats.HasStamina)
                {
                    sprinting = false;
                }
                else
                {
                    stats.ConsumeStamina(sprintStaminaPerSecond * deltaTime);
                    if (!stats.HasStamina)
                    {
                        sprinting = false;
                    }
                }
            }

            _isSprinting = sprinting;

            float targetSpeed = sprinting ? sprintSpeed : walkSpeed;
            Vector3 targetVelocity = desiredDirection * targetSpeed;

            float accelerationRate;
            if (_isGrounded)
            {
                accelerationRate = wantsMove ? acceleration : deceleration;
            }
            else
            {
                accelerationRate = acceleration * airControl;
            }

            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, accelerationRate * deltaTime);

            // Sakrash.
            if (canControl && input.JumpPressed && _isGrounded)
            {
                _verticalVelocity = Mathf.Sqrt(Mathf.Max(0.01f, jumpHeight * -2f * gravity));
                _isGrounded = false;

                if (animator != null && _hasJumpParam)
                {
                    animator.SetTrigger(PlayerAnimationParameters.Jump);
                }
            }

            // Yerga yopishib turish va gravitatsiya.
            if (_isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickVelocity;
            }

            _verticalVelocity += gravity * deltaTime;

            Vector3 motion = _horizontalVelocity + Vector3.up * _verticalVelocity;
            CollisionFlags flags = characterController.Move(motion * deltaTime);

            // Yerga tushgandan keyin holatni yangilaymiz.
            _isGrounded = (flags & CollisionFlags.Below) != 0 || characterController.isGrounded;

            // Harakat yo'nalishiga silliq burilish.
            if (wantsMove && desiredDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                float rotationStep = 1f - Mathf.Exp(-Mathf.Max(0f, rotationSharpness) * deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationStep);
            }

            // Animator parametrlari.
            if (animator != null)
            {
                if (_hasSpeedParam)
                {
                    animator.SetFloat(PlayerAnimationParameters.Speed, _horizontalVelocity.magnitude);
                }

                if (_hasGroundedParam)
                {
                    animator.SetBool(PlayerAnimationParameters.Grounded, _isGrounded);
                }

                if (_hasSprintParam)
                {
                    animator.SetBool(PlayerAnimationParameters.Sprint, _isSprinting && wantsMove);
                }
            }
        }

        private void GetCameraDirections(out Vector3 forward, out Vector3 right)
        {
            Transform cameraTransform = thirdPersonCamera != null ? thirdPersonCamera.transform : null;

            if (cameraTransform == null)
            {
                Camera mainCamera = Camera.main;
                if (mainCamera != null)
                {
                    cameraTransform = mainCamera.transform;
                }
            }

            if (cameraTransform != null)
            {
                forward = cameraTransform.forward;
                right = cameraTransform.right;
            }
            else
            {
                forward = Vector3.forward;
                right = Vector3.right;
            }

            forward.y = 0f;
            right.y = 0f;

            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.forward;
            }
            else
            {
                forward = forward.normalized;
            }

            if (right.sqrMagnitude < 0.0001f)
            {
                right = Vector3.right;
            }
            else
            {
                right = right.normalized;
            }
        }

        private void UpdateAnimatorInVehicle()
        {
            if (animator == null)
            {
                return;
            }

            if (_hasSpeedParam)
            {
                animator.SetFloat(PlayerAnimationParameters.Speed, 0f);
            }

            if (_hasGroundedParam)
            {
                animator.SetBool(PlayerAnimationParameters.Grounded, false);
            }

            if (_hasSprintParam)
            {
                animator.SetBool(PlayerAnimationParameters.Sprint, false);
            }
        }

        private void UpdateAnimatorOnFootIdle()
        {
            if (animator == null)
            {
                return;
            }

            if (_hasSpeedParam)
            {
                animator.SetFloat(PlayerAnimationParameters.Speed, 0f);
            }

            if (_hasGroundedParam)
            {
                animator.SetBool(PlayerAnimationParameters.Grounded, true);
            }

            if (_hasSprintParam)
            {
                animator.SetBool(PlayerAnimationParameters.Sprint, false);
            }
        }

        private void CacheAnimatorParameters()
        {
            _hasSpeedParam = false;
            _hasGroundedParam = false;
            _hasJumpParam = false;
            _hasSprintParam = false;

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                int nameHash = parameters[i].nameHash;

                if (nameHash == PlayerAnimationParameters.Speed)
                {
                    _hasSpeedParam = true;
                }
                else if (nameHash == PlayerAnimationParameters.Grounded)
                {
                    _hasGroundedParam = true;
                }
                else if (nameHash == PlayerAnimationParameters.Jump)
                {
                    _hasJumpParam = true;
                }
                else if (nameHash == PlayerAnimationParameters.Sprint)
                {
                    _hasSprintParam = true;
                }
            }
        }
    }
}
