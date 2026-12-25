using UnityEngine;
using UnityEngine.UI;
using Guliston.Combat;
using Guliston.Player;
using Guliston.Vehicles;
using Guliston.UI.Controls;

namespace Guliston.UI
{
    /// <summary>
    /// Telefondagi sensorli tugmalarni qurol (otish, qayta o'qlash, almashtirish)
    /// hamda tank/samolyot boshqaruviga ulovchi yengil ko'prik komponent.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Combat Touch Bridge")]
    public sealed class CombatTouchBridge : MonoBehaviour
    {
        [Header("Ulanishlar")]
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private VirtualJoystick moveJoystick;
        [SerializeField] private TouchButton fireButton;
        [SerializeField] private TouchButton reloadButton;
        [SerializeField] private TouchButton switchWeaponButton;

        private bool _prevReloadHeld;
        private bool _prevSwitchHeld;

        private void Awake()
        {
            if (weaponController == null)
            {
                weaponController = FindObjectOfType<WeaponController>();
            }

            if (playerController == null)
            {
                playerController = FindObjectOfType<PlayerController>();
            }
        }

        private void Update()
        {
            bool fireHeld = fireButton != null && fireButton.IsHeld;
            bool reloadHeld = reloadButton != null && reloadButton.IsHeld;
            bool switchHeld = switchWeaponButton != null && switchWeaponButton.IsHeld;

            bool reloadPressed = reloadHeld && !_prevReloadHeld;
            bool switchPressed = switchHeld && !_prevSwitchHeld;
            _prevReloadHeld = reloadHeld;
            _prevSwitchHeld = switchHeld;

            bool inVehicle = playerController != null && playerController.IsInVehicle;
            if (!inVehicle && weaponController != null)
            {
                weaponController.SetFireButtonHeld(fireHeld);
                if (reloadPressed)
                {
                    weaponController.StartReload();
                }

                if (switchPressed)
                {
                    weaponController.CycleNextWeapon();
                }
            }
            else if (inVehicle && weaponController != null)
            {
                weaponController.SetFireButtonHeld(false);
            }

            // Agar o'yinchi tank yoki samolyotda bo'lsa, chap joystick + OTISH tugmasini ulaymiz.
            if (inVehicle && playerController != null && playerController.CurrentVehicle != null && playerController.CurrentVehicle.VehicleController != null)
            {
                Vector2 move = moveJoystick != null ? moveJoystick.Value : Vector2.zero;
                IVehicleController vc = playerController.CurrentVehicle.VehicleController;

                TankController tank = vc as TankController;
                if (tank != null)
                {
                    tank.SetMobileInput(move.y, move.x, reloadHeld ? -1f : (switchHeld ? 1f : 0f), fireHeld);
                }

                AirplaneController plane = vc as AirplaneController;
                if (plane != null)
                {
                    plane.SetMobileInput(reloadHeld ? -1f : (switchHeld ? 1f : 0f), move.y, -move.x, 0f, fireHeld);
                }
            }
        }
    }
}
