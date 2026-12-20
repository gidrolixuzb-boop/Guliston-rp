using UnityEngine;
using Guliston.Economy;
using Guliston.Player;
using Guliston.UI;
using Guliston.Vehicles;

namespace Guliston.Interaction
{
    /// <summary>
    /// Avtoservis (ta'mirlash) stansiyasi interaktivligi (5-bosqich).
    /// O'yinchi mashinada yoki mashina yonida bo'lganda ishlaydi. Ta'mirlash narxi
    /// yetishmayotgan HP foiziga bog'liq (pricePerPercent * yo'qotilgan HP %).
    /// Pul yetarli bo'lsa yechiladi va VehicleController.Repair chaqiriladi; aks holda ToastView xabar.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Interaction/Repair Station Interactable")]
    public sealed class RepairStationInteractable : InteractableBehaviour
    {
        [Header("Ta'mirlash narxi")]
        [Tooltip("Yetishmayotgan har 1% HP uchun narx (so'm). Masalan, 2000 so'm/% => to'liq ta'mirlash 200 000 so'm.")]
        [SerializeField, Min(0f)] private float pricePerPercent = 2000f;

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

        public float PricePerPercent
        {
            get { return pricePerPercent; }
        }

        public VehicleController CachedVehicle
        {
            get { return _cachedVehicle; }
        }

        /// <summary>Runtime/factory uchun sozlash.</summary>
        public void Configure(float pricePerHealthPercent, float searchRange = 6f)
        {
            pricePerPercent = pricePerHealthPercent < 0f ? 0f : pricePerHealthPercent;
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
            return "Ta'mirlash";
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (UiModalState.OpenCount > 0 || _cachedVehicle == null)
            {
                return false;
            }

            return _cachedVehicle.CurrentHealth < _cachedVehicle.MaxHealth - 0.01f;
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

            ServiceResult result = StationLogic.TryRepair(_cachedVehicle, wallet, pricePerPercent);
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
