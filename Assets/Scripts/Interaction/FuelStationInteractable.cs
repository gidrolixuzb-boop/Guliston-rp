using UnityEngine;
using Guliston.Economy;
using Guliston.Player;
using Guliston.UI;
using Guliston.Vehicles;

namespace Guliston.Interaction
{
    /// <summary>
    /// Yoqilg'i stansiyasi (zapravka) interaktivligi (5-bosqich).
    /// O'yinchi mashinada o'tirgan bo'lsa yoki piyoda bo'lib mashina stansiya yaqinida turgan bo'lsa ishlaydi.
    /// Bakni to'liq to'ldiradi: kerakli litrlar * litr narxi hisoblanadi, pul yetarli bo'lsa yechiladi
    /// va VehicleController.Refuel chaqiriladi; pul yetmasa ToastView orqali xabar chiqadi.
    ///
    /// Mashina har 0.25 sekundda qayta qidiriladi (har kadrda emas) — mobil uchun tejamkor.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Interaction/Fuel Station Interactable")]
    public sealed class FuelStationInteractable : InteractableBehaviour
    {
        [Header("Yoqilg'i narxi")]
        [Tooltip("1 litr yoqilg'i narxi (so'm).")]
        [SerializeField, Min(0f)] private float pricePerLiter = 8000f;

        [Tooltip("Piyoda bo'lganda mashina qidiriladigan masofa (metr, stansiya markazidan).")]
        [SerializeField, Min(0f)] private float vehicleSearchRange = 6f;

        [Tooltip("Mashina qidiruvini yangilash oralig'i (sekund).")]
        [SerializeField, Min(0.05f)] private float refreshInterval = 0.25f;

        [Header("Havolalar")]
        [Tooltip("O'yinchi. Bo'sh bo'lsa, avtomatik topiladi.")]
        [SerializeField] private PlayerController player;

        [SerializeField] private Transform interactionAnchor;
        [SerializeField] private Transform markerAnchor;

        private VehicleController _cachedVehicle;
        private float _refreshTimer;

        public override Transform InteractionAnchor
        {
            get { return interactionAnchor != null ? interactionAnchor : transform; }
        }

        public override Transform MarkerAnchor
        {
            get { return markerAnchor != null ? markerAnchor : transform; }
        }

        public float PricePerLiter
        {
            get { return pricePerLiter; }
        }

        public VehicleController CachedVehicle
        {
            get { return _cachedVehicle; }
        }

        /// <summary>Runtime/factory uchun sozlash.</summary>
        public void Configure(float fuelPricePerLiter, float searchRange = 6f)
        {
            pricePerLiter = fuelPricePerLiter < 0f ? 0f : fuelPricePerLiter;
            vehicleSearchRange = searchRange < 0f ? 0f : searchRange;
            _refreshTimer = 0f;
            RefreshVehicle();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _refreshTimer = 0f;
            RefreshVehicle();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _cachedVehicle = null;
        }

        private void Update()
        {
            _refreshTimer -= Time.deltaTime;
            if (_refreshTimer > 0f)
            {
                return;
            }

            _refreshTimer = Mathf.Max(0.05f, refreshInterval);
            RefreshVehicle();
        }

        public override string GetPrompt(GameObject interactor)
        {
            return "Yoqilg'i quyish";
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (UiModalState.OpenCount > 0 || _cachedVehicle == null)
            {
                return false;
            }

            return _cachedVehicle.CurrentFuel < _cachedVehicle.MaxFuel - 0.01f;
        }

        public override void Interact(GameObject interactor)
        {
            RefreshVehicle();
            if (_cachedVehicle == null)
            {
                ToastView.Show("Mashina topilmadi. Mashinaga yaqinlashing yoki ichiga o'tiring.");
                return;
            }

            PlayerWallet wallet = interactor != null ? interactor.GetComponentInParent<PlayerWallet>() : null;
            if (wallet == null && player != null)
            {
                wallet = player.GetComponentInParent<PlayerWallet>();
            }

            if (wallet == null)
            {
                wallet = FindObjectOfType<PlayerWallet>();
            }

            ServiceResult result = StationLogic.TryRefuel(_cachedVehicle, wallet, pricePerLiter);
            ToastView.Show(result.Message);
        }

        private void RefreshVehicle()
        {
            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
            }

            _cachedVehicle = player != null
                ? StationVehicleFinder.FindNearestVehicle(player, transform.position, vehicleSearchRange)
                : null;
        }
    }
}
