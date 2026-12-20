using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Guliston.Economy;
using Guliston.Player;
using Guliston.Vehicles;

namespace Guliston.UI
{
    /// <summary>
    /// Asosiy HUD (5-bosqich): pul, o'yinchi HP/stamina, mashina paneli (spidometr, yoqilg'i, HP).
    /// Mashina paneli faqat o'yinchi mashinada bo'lganda ko'rinadi (PlayerController.VehicleEntered/Exited).
    ///
    /// Barcha qiymatlar eventlar orqali yangilanadi (har kadrda Text o'zgartirilmaydi):
    /// PlayerWallet.MoneyChanged, PlayerStats.HealthChanged/StaminaChanged,
    /// VehicleController.SpeedChanged/FuelChanged/HealthChanged.
    ///
    /// Past ko'rsatkichlar uchun ogohlantirishlar ToastView.Show orqali yuboriladi (histerezis bilan,
    /// bir marta pastga tushganda). Ishlatilishi: Assets/Prefabs/UI/HudCanvas prefabiga qarang
    /// (Docs/UI_AND_ECONOMY.md).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/HUD View")]
    public sealed class HudView : MonoBehaviour
    {
        private const float WarningHysteresis = 0.05f;

        [Header("Havolalar")]
        [Tooltip("O'yinchi boshqaruvchisi. Bo'sh bo'lsa, sahnadan avtomatik topiladi.")]
        [SerializeField] private PlayerController playerController;

        [Tooltip("O'yinchi HP/stamina komponenti. Bo'sh bo'lsa, PlayerController.Stats olinadi.")]
        [SerializeField] private PlayerStats playerStats;

        [Tooltip("O'yinchi hamyoni. Bo'sh bo'lsa, avtomatik topiladi.")]
        [SerializeField] private PlayerWallet wallet;

        [Header("O'yinchi paneli")]
        [SerializeField] private Text moneyText;
        [SerializeField] private Text healthText;
        [SerializeField] private Text staminaText;
        [SerializeField] private Image healthFill;
        [SerializeField] private Image staminaFill;

        [Header("Mashina paneli (faqat mashinada)")]
        [Tooltip("Mashina paneli ildizi. Mashinadan tushganda o'chiriladi.")]
        [SerializeField] private GameObject vehiclePanel;
        [SerializeField] private Text speedText;
        [SerializeField] private Text fuelText;
        [SerializeField] private Text vehicleHealthText;
        [SerializeField] private Image fuelFill;
        [SerializeField] private Image vehicleHealthFill;

        [Header("Ogohlantirishlar")]
        [Tooltip("Yoqilg'i shu ulushdan (0..1) kam bo'lsa: 'Yoqilg'i kam!'")]
        [SerializeField, Range(0f, 1f)] private float lowFuelThreshold = 0.15f;

        [Tooltip("O'yinchi HP shu ulushdan kam bo'lsa: 'Salomatligingiz past!'")]
        [SerializeField, Range(0f, 1f)] private float lowPlayerHealthThreshold = 0.25f;

        [Tooltip("Mashina HP shu ulushdan kam bo'lsa: 'Mashina shikastlangan!'")]
        [SerializeField, Range(0f, 1f)] private float lowVehicleHealthThreshold = 0.25f;

        private VehicleController _vehicle;
        private bool _playerBound;
        private bool _lowFuelWarned;
        private bool _lowPlayerHealthWarned;
        private bool _lowVehicleHealthWarned;

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            BindPlayer();
            RefreshAll();
        }

        private void OnDisable()
        {
            UnbindVehicle();
            UnbindPlayer();
        }

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = FindObjectOfType<PlayerController>();
            }

            if (playerStats == null && playerController != null)
            {
                playerStats = playerController.Stats;
            }

            if (playerStats == null)
            {
                playerStats = FindObjectOfType<PlayerStats>();
            }

            if (wallet == null)
            {
                wallet = FindObjectOfType<PlayerWallet>();
            }
        }

        private void BindPlayer()
        {
            if (_playerBound)
            {
                return;
            }

            _playerBound = true;
            if (playerController != null)
            {
                playerController.VehicleEntered += HandleVehicleEntered;
                playerController.VehicleExited += HandleVehicleExited;
            }

            if (playerStats != null)
            {
                playerStats.HealthChanged += HandlePlayerHealthChanged;
                playerStats.StaminaChanged += HandleStaminaChanged;
            }

            if (wallet != null)
            {
                wallet.MoneyChanged += HandleMoneyChanged;
            }
        }

        private void UnbindPlayer()
        {
            if (!_playerBound)
            {
                return;
            }

            _playerBound = false;
            if (playerController != null)
            {
                playerController.VehicleEntered -= HandleVehicleEntered;
                playerController.VehicleExited -= HandleVehicleExited;
            }

            if (playerStats != null)
            {
                playerStats.HealthChanged -= HandlePlayerHealthChanged;
                playerStats.StaminaChanged -= HandleStaminaChanged;
            }

            if (wallet != null)
            {
                wallet.MoneyChanged -= HandleMoneyChanged;
            }
        }

        private void BindVehicle(VehicleController vehicle)
        {
            if (_vehicle == vehicle)
            {
                return;
            }

            UnbindVehicle();
            _vehicle = vehicle;

            if (_vehicle == null)
            {
                return;
            }

            _vehicle.FuelChanged += HandleFuelChanged;
            _vehicle.HealthChanged += HandleVehicleHealthChanged;
            _vehicle.SpeedChanged += HandleSpeedChanged;
            _lowFuelWarned = false;
            _lowVehicleHealthWarned = false;

            if (vehiclePanel != null)
            {
                vehiclePanel.SetActive(true);
            }

            RefreshVehicleHud(true);
        }

        private void UnbindVehicle()
        {
            if (_vehicle != null)
            {
                _vehicle.FuelChanged -= HandleFuelChanged;
                _vehicle.HealthChanged -= HandleVehicleHealthChanged;
                _vehicle.SpeedChanged -= HandleSpeedChanged;
                _vehicle = null;
            }

            if (vehiclePanel != null)
            {
                vehiclePanel.SetActive(false);
            }
        }

        private void RefreshAll()
        {
            if (wallet != null && moneyText != null)
            {
                moneyText.text = PlayerWallet.FormatSom(wallet.CurrentMoney);
            }

            if (playerStats != null)
            {
                ApplyPlayerHealth(playerStats.CurrentHealth, playerStats.MaxHealth, false);
                ApplyPlayerStamina(playerStats.CurrentStamina, playerStats.MaxStamina);
            }

            VehicleController currentVehicle = null;
            if (playerController != null && playerController.IsInVehicle && playerController.CurrentVehicle != null)
            {
                currentVehicle = playerController.CurrentVehicle.VehicleController as VehicleController;
            }

            BindVehicle(currentVehicle);
            if (currentVehicle == null && vehiclePanel != null)
            {
                vehiclePanel.SetActive(false);
            }
        }

        private void RefreshVehicleHud(bool checkWarnings)
        {
            if (_vehicle == null)
            {
                return;
            }

            ApplyFuel(_vehicle.CurrentFuel, _vehicle.MaxFuel, checkWarnings);
            ApplyVehicleHealth(_vehicle.CurrentHealth, _vehicle.MaxHealth, checkWarnings);
            if (speedText != null)
            {
                speedText.text = Mathf.RoundToInt(_vehicle.CurrentSpeedKmh) + " km/h";
            }
        }

        private void HandleVehicleEntered(IVehicleInteractable vehicle)
        {
            BindVehicle(vehicle != null ? vehicle.VehicleController as VehicleController : null);
        }

        private void HandleVehicleExited(IVehicleInteractable vehicle)
        {
            UnbindVehicle();
        }

        private void HandleMoneyChanged(long amount)
        {
            if (moneyText != null)
            {
                moneyText.text = PlayerWallet.FormatSom(amount);
            }
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            ApplyPlayerHealth(current, max, true);
        }

        private void HandleStaminaChanged(float current, float max)
        {
            ApplyPlayerStamina(current, max);
        }

        private void HandleFuelChanged(float current, float max)
        {
            ApplyFuel(current, max, true);
        }

        private void HandleVehicleHealthChanged(float current, float max)
        {
            ApplyVehicleHealth(current, max, true);
        }

        private void HandleSpeedChanged(float kmh)
        {
            if (speedText != null)
            {
                speedText.text = Mathf.RoundToInt(kmh) + " km/h";
            }
        }

        private void ApplyPlayerHealth(float current, float max, bool checkWarnings)
        {
            if (healthText != null)
            {
                healthText.text = "HP " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
            }

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (healthFill != null)
            {
                healthFill.fillAmount = ratio;
            }

            if (!checkWarnings)
            {
                return;
            }

            if (ratio <= lowPlayerHealthThreshold)
            {
                if (!_lowPlayerHealthWarned)
                {
                    _lowPlayerHealthWarned = true;
                    ToastView.Show("Salomatligingiz past! Ehtiyot bo'ling.");
                }
            }
            else if (ratio > lowPlayerHealthThreshold + WarningHysteresis)
            {
                _lowPlayerHealthWarned = false;
            }
        }

        private void ApplyPlayerStamina(float current, float max)
        {
            if (staminaText != null)
            {
                staminaText.text = "Stamina " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
            }

            if (staminaFill != null)
            {
                staminaFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            }
        }

        private void ApplyFuel(float current, float max, bool checkWarnings)
        {
            if (fuelText != null)
            {
                fuelText.text = "Yoqilg'i " + current.ToString("0.0", CultureInfo.InvariantCulture) + " / " +
                                max.ToString("0.0", CultureInfo.InvariantCulture) + " l";
            }

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (fuelFill != null)
            {
                fuelFill.fillAmount = ratio;
            }

            if (!checkWarnings)
            {
                return;
            }

            if (ratio <= lowFuelThreshold)
            {
                if (!_lowFuelWarned)
                {
                    _lowFuelWarned = true;
                    ToastView.Show("Yoqilg'i kam! Zapravkaga boring.");
                }
            }
            else if (ratio > lowFuelThreshold + WarningHysteresis)
            {
                _lowFuelWarned = false;
            }
        }

        private void ApplyVehicleHealth(float current, float max, bool checkWarnings)
        {
            if (vehicleHealthText != null)
            {
                vehicleHealthText.text = "Mashina HP " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
            }

            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (vehicleHealthFill != null)
            {
                vehicleHealthFill.fillAmount = ratio;
            }

            if (!checkWarnings)
            {
                return;
            }

            if (ratio <= lowVehicleHealthThreshold)
            {
                if (!_lowVehicleHealthWarned)
                {
                    _lowVehicleHealthWarned = true;
                    ToastView.Show("Mashina shikastlangan! Avtoservisga boring.");
                }
            }
            else if (ratio > lowVehicleHealthThreshold + WarningHysteresis)
            {
                _lowVehicleHealthWarned = false;
            }
        }
    }
}
