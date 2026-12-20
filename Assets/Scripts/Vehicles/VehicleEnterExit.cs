using System.Collections.Generic;
using UnityEngine;
using Guliston.Interaction;
using Guliston.Player;

namespace Guliston.Vehicles
{
    /// <summary>
    /// Mashinaga minish/tushish komponenti. Mashina ildiziga qo'yiladi.
    ///
    /// Xususiyatlari:
    ///  - Bir nechta VehicleSeat ni qo'llab-quvvatlaydi: 1 haydovchi + N yo'lovchi.
    ///  - Haydovchi qo'yilganda boshqaruv va kamera mashina rejimiga o'tadi (PlayerController).
    ///  - Yo'lovchi faqat o'tiradi va tushadi; haydovchi o'rni band bo'lishi kerak.
    ///  - IVehicleController bo'lmasa ham ishlaydi (bo'sh GameObject da sinash mumkin).
    ///  - InteractableBehaviour orqali InteractionRegistry ga avtomatik qo'shiladi.
    ///  - Mashina prefabi hali yo'q bo'lsa, transformning o'zi haydovchi o'rni va kamera nuqtasi bo'ladi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Vehicles/Vehicle Enter Exit")]
    public sealed class VehicleEnterExit : InteractableBehaviour, IVehicleInteractable
    {
        [Header("O'rindiqlar")]
        [Tooltip("Haydovchi va yo'lovchi o'rindiqlari. Bo'sh bo'lsa, bolalar orasidan avtomatik qidiriladi.")]
        [SerializeField] private VehicleSeat[] seats = new VehicleSeat[0];

        [Header("Interaksiya")]
        [Tooltip("Interaksiya tugmasida chiqadigan matn.")]
        [SerializeField] private string enterPrompt = "Kirish";

        [Tooltip("Dunyo markeri qalqib turadigan nuqta (odatda tom ustida). Bo'sh bo'lsa, avtomobil ildizi ishlatiladi.")]
        [SerializeField] private Transform markerAnchor;

        [Tooltip("Mashina rejimida kamera kuzatadigan nuqta. Bo'sh bo'lsa, avtomobil ildizi ishlatiladi.")]
        [SerializeField] private Transform cameraAnchor;

        [Header("Tushish nuqtasi")]
        [Tooltip("Haydovchi o'rindig'ida ExitPoint bo'lmasa, avtomobilning shu mahalliy siljishida tushadi.")]
        [SerializeField] private Vector3 exitOffset = new Vector3(-2f, 0f, 0f);

        [Tooltip("Yo'lovchi o'rindig'ida ExitPoint bo'lmasa, avtomobilning shu mahalliy siljishida tushadi.")]
        [SerializeField] private Vector3 passengerExitOffset = new Vector3(2f, 0f, 0f);

        [Tooltip("Tushish nuqtasini pastga raycast qilib yerga tekislash.")]
        [SerializeField] private bool snapExitToGround = true;

        [Tooltip("Tushish nuqtasi ostidagi zamin qatlamlari.")]
        [SerializeField] private LayerMask exitGroundMask = ~0;

        [Tooltip("Zamin tekshiruvi boshlanadigan balandlik (metr).")]
        [SerializeField] private float exitGroundProbeHeight = 2f;

        [Tooltip("Zamin tekshiruvi pastga qarab qo'shimcha masofa (metr).")]
        [SerializeField] private float exitGroundProbeDistance = 6f;

        [Tooltip("Zamin topilganda o'yinchi qancha yuqoriga ko'tarilib qo'yiladi (metr).")]
        [SerializeField] private float exitGroundLift = 0.05f;

        private readonly List<VehicleSeat> _passengerSeats = new List<VehicleSeat>();
        private VehicleSeat _driverSeat;
        private GameObject _driver;
        private IVehicleController _vehicleController;

        public IVehicleController VehicleController
        {
            get { return _vehicleController; }
        }

        public VehicleSeat DriverSeat
        {
            get { return _driverSeat; }
        }

        public bool HasDriver
        {
            get { return _driver != null; }
        }

        public GameObject Driver
        {
            get { return _driver; }
        }

        /// <summary>Haydovchi yoki yo'lovchi o'rindiqda o'tiribdimi?</summary>
        public bool HasAnyOccupant
        {
            get
            {
                if (_driver != null)
                {
                    return true;
                }

                for (int i = 0; i < _passengerSeats.Count; i++)
                {
                    VehicleSeat seat = _passengerSeats[i];
                    if (seat != null && seat.Occupant != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Ro'yxatdagi barcha o'rindiqlar soni.</summary>
        public int SeatCount
        {
            get { return seats != null ? seats.Length : 0; }
        }

        /// <summary>Bo'sh yo'lovchi o'rindiqlari soni.</summary>
        public int FreePassengerSeatCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _passengerSeats.Count; i++)
                {
                    VehicleSeat seat = _passengerSeats[i];
                    if (seat != null && seat.CanSeat)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public Transform CameraAnchor
        {
            get { return cameraAnchor != null ? cameraAnchor : transform; }
        }

        public override Transform InteractionAnchor
        {
            get { return transform; }
        }

        public override Transform MarkerAnchor
        {
            get { return markerAnchor != null ? markerAnchor : transform; }
        }

        private void Awake()
        {
            RefreshSetup();
        }

        /// <summary>
        /// O'rindiqlar va IVehicleController ni qayta qidiradi.
        /// Komponentlar runtime'da qo'shilsa, qo'lda chaqirish mumkin.
        /// </summary>
        public void RefreshSetup()
        {
            if (seats == null || seats.Length == 0)
            {
                seats = GetComponentsInChildren<VehicleSeat>(true);
            }

            _driverSeat = null;
            VehicleSeat firstDriverSeat = null;
            _passengerSeats.Clear();

            if (seats != null)
            {
                for (int i = 0; i < seats.Length; i++)
                {
                    VehicleSeat seat = seats[i];
                    if (seat == null)
                    {
                        continue;
                    }

                    if (seat.SeatType == VehicleSeatType.Passenger)
                    {
                        if (seat.IsAvailable)
                        {
                            _passengerSeats.Add(seat);
                        }

                        continue;
                    }

                    if (seat.SeatType != VehicleSeatType.Driver)
                    {
                        continue;
                    }

                    if (firstDriverSeat == null)
                    {
                        firstDriverSeat = seat;
                    }

                    // Birinchi ochiq haydovchi o'rni tanlanadi, lekin ro'yxat oxirigacha
                    // davom etamiz: yo'lovchi o'rindiqlari ham yig'ilishi kerak.
                    if (_driverSeat == null && seat.IsAvailable)
                    {
                        _driverSeat = seat;
                    }
                }
            }

            if (_driverSeat == null)
            {
                _driverSeat = firstDriverSeat;
            }

            _vehicleController = FindVehicleController();
        }

        public override string GetPrompt(GameObject interactor)
        {
            return enterPrompt;
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (interactor == null)
            {
                return false;
            }

            if (IsOccupantSeated(interactor))
            {
                return false;
            }

            if (_vehicleController != null && !_vehicleController.IsOperational)
            {
                return false;
            }

            // Haydovchi o'rni bo'sh bo'lsa — haydovchi sifatida kirish mumkin.
            if (_driver == null)
            {
                return _driverSeat == null || _driverSeat.IsAvailable;
            }

            // Haydovchi o'tirgan bo'lsa — bo'sh yo'lovchi o'rni bo'lsagina kirish mumkin.
            return FindFreePassengerSeat() != null;
        }

        public override void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                return;
            }

            PlayerController player = interactor.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                return;
            }

            if (_driver == null)
            {
                player.EnterVehicle(this);
            }
            else
            {
                player.EnterVehicleAsPassenger(this);
            }
        }

        public bool TryEnterAsDriver(GameObject occupant, out Transform seatAnchor)
        {
            seatAnchor = null;

            if (occupant == null || _driver != null || IsOccupantSeated(occupant))
            {
                return false;
            }

            if (_driverSeat != null && !_driverSeat.IsAvailable)
            {
                return false;
            }

            if (_vehicleController != null && !_vehicleController.IsOperational)
            {
                return false;
            }

            seatAnchor = _driverSeat != null ? _driverSeat.SeatAnchor : transform;
            if (seatAnchor == null)
            {
                seatAnchor = transform;
            }

            _driver = occupant;
            if (_driverSeat != null)
            {
                _driverSeat.Occupant = occupant;
            }

            if (_vehicleController != null)
            {
                _vehicleController.OnDriverEnter(occupant);
            }

            return true;
        }

        public bool TryEnterAsPassenger(GameObject occupant, out Transform seatAnchor)
        {
            seatAnchor = null;

            if (occupant == null || _driver == null || IsOccupantSeated(occupant))
            {
                return false;
            }

            if (_vehicleController != null && !_vehicleController.IsOperational)
            {
                return false;
            }

            VehicleSeat seat = FindFreePassengerSeat();
            if (seat == null)
            {
                return false;
            }

            seat.Occupant = occupant;
            seatAnchor = seat.SeatAnchor;
            if (seatAnchor == null)
            {
                seatAnchor = transform;
            }

            return true;
        }

        public bool TryExit(GameObject occupant, out Vector3 exitPosition, out Quaternion exitRotation)
        {
            exitPosition = transform.position;
            exitRotation = transform.rotation;

            if (occupant == null)
            {
                return false;
            }

            // Haydovchi chiqishi: dvigatel to'xtaydi, IVehicleController xabardor qilinadi.
            if (_driver == occupant)
            {
                GetExitPose(_driverSeat, exitOffset, out exitPosition, out exitRotation);

                _driver = null;
                if (_driverSeat != null)
                {
                    _driverSeat.Occupant = null;
                }

                if (_vehicleController != null)
                {
                    _vehicleController.OnDriverExit(occupant);
                }

                return true;
            }

            // Yo'lovchi chiqishi: faqat o'z o'rindig'ini bo'shatadi, boshqaruvga tegmaydi.
            for (int i = 0; i < _passengerSeats.Count; i++)
            {
                VehicleSeat seat = _passengerSeats[i];
                if (seat == null || seat.Occupant != occupant)
                {
                    continue;
                }

                GetExitPose(seat, passengerExitOffset, out exitPosition, out exitRotation);
                seat.Occupant = null;
                return true;
            }

            return false;
        }

        private bool IsOccupantSeated(GameObject occupant)
        {
            if (occupant == null)
            {
                return false;
            }

            if (_driver == occupant)
            {
                return true;
            }

            for (int i = 0; i < _passengerSeats.Count; i++)
            {
                VehicleSeat seat = _passengerSeats[i];
                if (seat != null && seat.Occupant == occupant)
                {
                    return true;
                }
            }

            return false;
        }

        private VehicleSeat FindFreePassengerSeat()
        {
            for (int i = 0; i < _passengerSeats.Count; i++)
            {
                VehicleSeat seat = _passengerSeats[i];
                if (seat != null && seat.CanSeat)
                {
                    return seat;
                }
            }

            return null;
        }

        private IVehicleController FindVehicleController()
        {
            // Interfeysni to'g'ridan-to'g'ri GetComponent bilan izlash barcha Unity versiyalarida
            // bir xil ishlamasligi mumkin, shuning uchun MonoBehaviour lar orasidan qidiramiz.
            MonoBehaviour[] behaviours = GetComponentsInParent<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                IVehicleController controller = behaviours[i] as IVehicleController;
                if (controller != null)
                {
                    return controller;
                }
            }

            return null;
        }

        private void GetExitPose(VehicleSeat seat, Vector3 fallbackOffset, out Vector3 exitPosition, out Quaternion exitRotation)
        {
            Transform explicitExit = seat != null ? seat.ExitPoint : null;

            if (explicitExit != null)
            {
                // Tayyor tushish nuqtasi: usta tomonidan belgilangan joy va yo'nalish.
                exitPosition = explicitExit.position;
                exitRotation = explicitExit.rotation;
                return;
            }

            // Zaxira usul: avtomobilning yon tomonidagi nuqta.
            exitPosition = transform.TransformPoint(fallbackOffset);
            exitRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            if (!snapExitToGround)
            {
                return;
            }

            Vector3 probeOrigin = exitPosition + Vector3.up * exitGroundProbeHeight;
            float probeDistance = exitGroundProbeHeight + exitGroundProbeDistance;
            RaycastHit hit;

            if (Physics.Raycast(probeOrigin, Vector3.down, out hit, probeDistance, exitGroundMask.value, QueryTriggerInteraction.Ignore))
            {
                exitPosition = hit.point + Vector3.up * exitGroundLift;
            }
            else
            {
                exitPosition += Vector3.up * exitGroundLift;
            }
        }
    }
}
