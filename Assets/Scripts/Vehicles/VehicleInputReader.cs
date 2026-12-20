using UnityEngine;
using Guliston.UI.Controls;

namespace Guliston.Vehicles
{
    /// <summary>
    /// Mashina boshqaruvi uchun kirish qatlami (uGUI sensor tugmalari + klaviatura zaxirasi).
    ///
    /// Chiqish:
    ///  - Steer (-1..1): chap/o'ng rul (joystick.Value.x yoki A/D).
    ///  - Throttle (0..1): gaz (GasButton yoki W).
    ///  - Brake (0..1): tormoz / orqaga (BrakeButton yoki S).
    ///  - HandbrakeHeld: qo'l tormozi (HandbrakeButton yoki Space).
    ///
    /// Ustuvorlik: tegishli sensorli boshqaruv bosilgan bo'lsa, klaviatura e'tiborga olinmaydi.
    /// VehicleController har kadrda (FixedUpdate ichida) shu property larni o'qiydi.
    /// </summary>
    [DefaultExecutionOrder(-180)]
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Vehicles/Vehicle Input Reader")]
    public sealed class VehicleInputReader : MonoBehaviour
    {
        [Header("Mobil boshqaruv (uGUI)")]
        [Tooltip("Rul uchun joystick (odatda piyoda rejimdagi MoveJoystick bilan bir xil). Faqat x o'qi ishlatiladi.")]
        [SerializeField] private VirtualJoystick steerJoystick;

        [Tooltip("Gaz tugmasi (bosib turish).")] [SerializeField] private TouchButton gasButton;

        [Tooltip("Tormoz / orqaga tugmasi (bosib turish).")] [SerializeField] private TouchButton brakeButton;

        [Tooltip("Qo'l tormozi tugmasi (ixtiyoriy, bosib turish).")] [SerializeField] private TouchButton handbrakeButton;

        [Tooltip("Faqat mashinada ko'rinadigan tugmalar paneli (Gaz/Tormoz/Qo'l tormozi). Bo'sh bo'lishi mumkin.")]
        [SerializeField] private GameObject vehicleControlsRoot;

        [Tooltip("Start paytida transport tugmalari panelini yashirish.")]
        [SerializeField] private bool hideControlsByDefault = true;

        [Header("Klaviatura zaxirasi (test uchun)")]
        [SerializeField] private bool enableKeyboardFallback = true;
        [SerializeField] private KeyCode gasKey = KeyCode.W;
        [SerializeField] private KeyCode brakeKey = KeyCode.S;
        [SerializeField] private KeyCode steerLeftKey = KeyCode.A;
        [SerializeField] private KeyCode steerRightKey = KeyCode.D;
        [SerializeField] private KeyCode handbrakeKey = KeyCode.Space;

        /// <summary>Rul yo'nalishi: -1 = chap, +1 = o'ng.</summary>
        public float Steer { get; private set; }

        /// <summary>Gaz: 0..1.</summary>
        public float Throttle { get; private set; }

        /// <summary>Tormoz / orqaga: 0..1.</summary>
        public float Brake { get; private set; }

        /// <summary>Qo'l tormozi bosilib turibdimi?</summary>
        public bool HandbrakeHeld { get; private set; }

        /// <summary>Shu kadrda sensorli boshqaruv ishlatilmoqdami? (Debug/HUD uchun.)</summary>
        public bool IsUsingTouchInput { get; private set; }

        private void Awake()
        {
            if (hideControlsByDefault && vehicleControlsRoot != null)
            {
                vehicleControlsRoot.SetActive(false);
            }
        }

        private void Update()
        {
            ReadInput();
        }

        private void OnDisable()
        {
            ResetInput();
        }

        /// <summary>Transport tugmalari panelini ko'rsatadi/yashiradi (VehicleController chaqiradi).</summary>
        public void SetControlsVisible(bool visible)
        {
            if (vehicleControlsRoot == null)
            {
                return;
            }

            if (vehicleControlsRoot.activeSelf != visible)
            {
                vehicleControlsRoot.SetActive(visible);
            }
        }

        /// <summary>
        /// Barcha kirishlarni nolga qaytaradi va tugmalarni qo'yib yuboradi.
        /// Haydovchi o'tirganda/chiqqanda VehicleController chaqiradi.
        /// </summary>
        public void ResetInput()
        {
            Steer = 0f;
            Throttle = 0f;
            Brake = 0f;
            HandbrakeHeld = false;
            IsUsingTouchInput = false;

            if (gasButton != null)
            {
                gasButton.ForceRelease();
            }

            if (brakeButton != null)
            {
                brakeButton.ForceRelease();
            }

            if (handbrakeButton != null)
            {
                handbrakeButton.ForceRelease();
            }

            if (steerJoystick != null)
            {
                steerJoystick.ResetJoystick();
            }
        }

        private void ReadInput()
        {
            // --- Rul ---
            float steer = steerJoystick != null ? steerJoystick.Value.x : 0f;
            bool usingTouchSteer = Mathf.Abs(steer) > 0.01f;

            if (!usingTouchSteer && enableKeyboardFallback)
            {
                float left = Input.GetKey(steerLeftKey) ? 1f : 0f;
                float right = Input.GetKey(steerRightKey) ? 1f : 0f;
                steer = right - left;
            }

            steer = Mathf.Clamp(steer, -1f, 1f);

            // --- Gaz va tormoz ---
            bool touchGas = gasButton != null && gasButton.IsHeld;
            bool touchBrake = brakeButton != null && brakeButton.IsHeld;
            float throttle = touchGas ? 1f : 0f;
            float brake = touchBrake ? 1f : 0f;

            if (!touchGas && !touchBrake && enableKeyboardFallback)
            {
                throttle = Input.GetKey(gasKey) ? 1f : 0f;
                brake = Input.GetKey(brakeKey) ? 1f : 0f;
            }

            // --- Qo'l tormozi ---
            bool touchHandbrake = handbrakeButton != null && handbrakeButton.IsHeld;
            bool handbrake = touchHandbrake || (enableKeyboardFallback && Input.GetKey(handbrakeKey));

            Steer = steer;
            Throttle = Mathf.Clamp01(throttle);
            Brake = Mathf.Clamp01(brake);
            HandbrakeHeld = handbrake;
            IsUsingTouchInput = usingTouchSteer || touchGas || touchBrake || touchHandbrake;
        }
    }
}
