using UnityEngine;
using Guliston.UI;
using Guliston.UI.Controls;

namespace Guliston.Player
{
    /// <summary>
    /// Mobil UI (joystick, tugmalar, look maydoni) va klaviatura/sichqoncha zaxirasini bitta joyga yig'adi.
    ///
    /// Ustuvorlik:
    ///  - Joystick harakatlanayotgan bo'lsa, WASD e'tiborga olinmaydi (telefonda UI ustun).
    ///  - Sakrash/yugurish/interaksiya: tegishli tugma va klaviatura (Space/Shift/E) birgalikda ishlaydi;
    ///    telefonda klaviatura bo'lmagani uchun faqat UI ishlaydi.
    ///  - Kamera burilishi: TouchLookArea (o'ng tomonni surish) + sichqoncha o'ng tugmasi bilan surish (test uchun).
    ///  - Zoom: TouchLookArea pinch + sichqoncha g'ildiragi.
    ///
    /// Boshqa skriptlar shu komponentning property va Consume metodlaridan foydalanadi.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Player/Player Input Reader")]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [Header("Mobil boshqaruv (uGUI)")]
        [Tooltip("Chap pastdagi virtual joystick.")]
        [SerializeField] private VirtualJoystick moveJoystick;

        [Tooltip("Ekranning o'ng tomonidagi surish maydoni (kamera burish + pinch zoom).")]
        [SerializeField] private TouchLookArea lookArea;

        [Tooltip("Sakrash tugmasi (qisqa bosish).")]
        [SerializeField] private TouchButton jumpButton;

        [Tooltip("Yugurish tugmasi (bosib turish).")]
        [SerializeField] private TouchButton sprintButton;

        [Tooltip("Interaksiya tugmasi ('Kirish' / 'Gaplashish' / 'Chiqish').")]
        [SerializeField] private TouchButton interactButton;

        [Header("Klaviatura va sichqoncha zaxirasi (test uchun)")]
        [Tooltip("WASD, Shift, Space, E va sichqoncha bilan test qilish.")]
        [SerializeField] private bool enableKeyboardFallback = true;

        [SerializeField] private KeyCode jumpKey = KeyCode.Space;
        [SerializeField] private KeyCode sprintKey = KeyCode.LeftShift;
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        [Tooltip("Sichqonchaning o'ng tugmasini bosib surish orqali kamerani burish.")]
        [SerializeField] private bool enableMouseLookFallback = true;

        [Tooltip("Sichqoncha g'ildiragining bir qadami zoom birligiga ta'siri.")]
        [SerializeField, Min(0.01f)] private float mouseWheelZoomScale = 0.12f;

        private Vector2 _pendingLook;
        private float _pendingZoom;
        private Vector2 _lastMousePosition;
        private bool _mouseLookWasHeld;
        private bool _modalWasOpen;

        /// <summary>Harakat yo'nalishi: x - o'ngga/chapga, y - oldinga/orqaga ([-1, 1]).</summary>
        public Vector2 Move { get; private set; }

        /// <summary>Yugurish tugmasi yoki Shift bosilib turibdimi?</summary>
        public bool SprintHeld { get; private set; }

        /// <summary>Shu kadrda sakrash bosildimi? (Bir marta o'qiladi; keyingi kadrda false.)</summary>
        public bool JumpPressed { get; private set; }

        /// <summary>Shu kadrda interaksiya bosildimi? (Bir marta o'qiladi; keyingi kadrda false.)</summary>
        public bool InteractPressed { get; private set; }

        /// <summary>Harakat hozir joystick orqali boshqarilmoqdami? (Debug uchun.)</summary>
        public bool IsUsingTouchMove { get; private set; }

        /// <summary>Shu kadrda biror sensorli tugma ishlatildimi? (Debug uchun.)</summary>
        public bool IsUsingTouchAction { get; private set; }

        private void Update()
        {
            // 5-bosqich: modal UI oynasi (do'kon, dialog) ochiq bo'lsa, o'yinchi harakati va kamera to'xtaydi.
            if (UiModalState.IsOpen)
            {
                if (!_modalWasOpen)
                {
                    _modalWasOpen = true;
                    ReleaseHeldControls();
                }

                // Oyna ochiq paytda bosilgan sakrash/interaksiya tugmalari keyin ishlamasin.
                if (jumpButton != null)
                {
                    jumpButton.ConsumePress();
                }

                if (interactButton != null)
                {
                    interactButton.ConsumePress();
                }

                ResetInputState();
                return;
            }

            _modalWasOpen = false;
            ReadMove();
            ReadActions();
            ReadLook();
            ReadMouseLook();
        }

        private void OnDisable()
        {
            _modalWasOpen = false;
            ResetInputState();
        }

        private void ReleaseHeldControls()
        {
            if (moveJoystick != null)
            {
                moveJoystick.ResetJoystick();
            }

            if (jumpButton != null)
            {
                jumpButton.ForceRelease();
            }

            if (sprintButton != null)
            {
                sprintButton.ForceRelease();
            }

            if (interactButton != null)
            {
                interactButton.ForceRelease();
            }

            if (lookArea != null)
            {
                lookArea.ResetInput();
            }
        }

        private void ResetInputState()
        {
            Move = Vector2.zero;
            SprintHeld = false;
            JumpPressed = false;
            InteractPressed = false;
            IsUsingTouchMove = false;
            IsUsingTouchAction = false;
            _pendingLook = Vector2.zero;
            _pendingZoom = 0f;
            _mouseLookWasHeld = false;
        }

        /// <summary>
        /// Kamera uchun to'plangan burilish deltasini qaytaradi va tozalaydi.
        /// Birlik: ekran balandligining ulushi (1.0 = butun ekran balandligi bo'ylab surish).
        /// ThirdPersonCamera buni LateUpdate ichida bir marta chaqiradi.
        /// </summary>
        public Vector2 ConsumeLookDelta()
        {
            Vector2 value = _pendingLook;
            _pendingLook = Vector2.zero;
            return value;
        }

        /// <summary>
        /// Kamera uchun to'plangan zoom deltasini qaytaradi va tozalaydi.
        /// Musbat qiymat - yaqinlashish, manfiy - uzoqlashish.
        /// </summary>
        public float ConsumeZoomDelta()
        {
            float value = _pendingZoom;
            _pendingZoom = 0f;
            return value;
        }

        /// <summary>To'plangan kamera kirishini unutadi (masalan, rejim almashganda).</summary>
        public void ClearPendingCameraInput()
        {
            _pendingLook = Vector2.zero;
            _pendingZoom = 0f;
            _mouseLookWasHeld = false;
        }

        private void ReadMove()
        {
            Vector2 value = moveJoystick != null ? moveJoystick.Value : Vector2.zero;
            IsUsingTouchMove = value.sqrMagnitude > 0.0001f;

            // UI ustun: joystick noldan farqli bo'lsa, klaviatura e'tiborsiz qoldiriladi.
            if (!IsUsingTouchMove && enableKeyboardFallback)
            {
                float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
                float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
                value = new Vector2(x, y);
                if (value.sqrMagnitude > 1f)
                {
                    value = value.normalized;
                }
            }

            Move = value;
        }

        private void ReadActions()
        {
            bool touchJump = jumpButton != null && jumpButton.ConsumePress();
            bool touchSprint = sprintButton != null && sprintButton.IsHeld;
            bool touchInteract = interactButton != null && interactButton.ConsumePress();

            JumpPressed = touchJump || (enableKeyboardFallback && Input.GetKeyDown(jumpKey));
            InteractPressed = touchInteract || (enableKeyboardFallback && Input.GetKeyDown(interactKey));
            SprintHeld = touchSprint || (enableKeyboardFallback && Input.GetKey(sprintKey));
            IsUsingTouchAction = touchJump || touchSprint || touchInteract;
        }

        private void ReadLook()
        {
            if (lookArea == null)
            {
                return;
            }

            _pendingLook += lookArea.ConsumeLookDelta();
            _pendingZoom += lookArea.ConsumeZoomDelta();
        }

        private void ReadMouseLook()
        {
            if (!enableMouseLookFallback)
            {
                _mouseLookWasHeld = false;
                return;
            }

            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.0001f)
            {
                _pendingZoom += wheel * mouseWheelZoomScale;
            }

            if (!Input.GetMouseButton(1))
            {
                _mouseLookWasHeld = false;
                return;
            }

            Vector3 mousePosition3D = Input.mousePosition;
            Vector2 mousePosition = new Vector2(mousePosition3D.x, mousePosition3D.y);

            if (!_mouseLookWasHeld)
            {
                _lastMousePosition = mousePosition;
                _mouseLookWasHeld = true;
                return;
            }

            Vector2 delta = mousePosition - _lastMousePosition;
            _lastMousePosition = mousePosition;

            float screenHeight = Screen.height;
            if (screenHeight > 0f)
            {
                _pendingLook += delta / screenHeight;
            }
        }
    }
}
