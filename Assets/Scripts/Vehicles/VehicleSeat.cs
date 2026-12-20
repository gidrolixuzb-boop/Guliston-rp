using UnityEngine;

namespace Guliston.Vehicles
{
    /// <summary>O'rindiq turi: haydovchi boshqaradi, yo'lovchi faqat o'tiradi va tushadi.</summary>
    public enum VehicleSeatType
    {
        Driver = 0,
        Passenger = 1
    }

    /// <summary>
    /// Mashina ichidagi bitta o'rindiq: o'tirish nuqtasi, tushish nuqtasi va bandligi.
    /// Mashina ildizining bolasi sifatida joylashtiriladi.
    /// Mashinada bir nechta VehicleSeat bo'lishi mumkin (1 haydovchi + N yo'lovchi).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Vehicles/Vehicle Seat")]
    public sealed class VehicleSeat : MonoBehaviour
    {
        [Tooltip("Haydovchi yoki yo'lovchi o'rindig'i.")]
        [SerializeField] private VehicleSeatType seatType = VehicleSeatType.Driver;

        [Tooltip("O'yinchi o'tiradigan nuqta. Bo'sh bo'lsa, shu obyektning transformi ishlatiladi.")]
        [SerializeField] private Transform seatAnchor;

        [Tooltip("Tushish nuqtasi (ixtiyoriy). Bo'sh bo'lsa, VehicleEnterExit.exitOffset / passengerExitOffset dan hisoblanadi.")]
        [SerializeField] private Transform exitPoint;

        [Tooltip("O'rindiq ishlatishga ochiqmi? (Masalan, band yoki buzilgan o'rindiq uchun false.)")]
        [SerializeField] private bool available = true;

        /// <summary>O'rindiq turi.</summary>
        public VehicleSeatType SeatType
        {
            get { return seatType; }
        }

        /// <summary>O'rindiq hozir ishlatishga ochiqmi?</summary>
        public bool IsAvailable
        {
            get { return available; }
        }

        /// <summary>O'rindiqda kimdir o'tiribdimi?</summary>
        public bool IsOccupied
        {
            get { return Occupant != null; }
        }

        /// <summary>O'rindiqqa o'tirish mumkinmi? (Ochiq va bo'sh.)</summary>
        public bool CanSeat
        {
            get { return available && Occupant == null; }
        }

        /// <summary>O'yinchi o'tiradigan transform.</summary>
        public Transform SeatAnchor
        {
            get { return seatAnchor != null ? seatAnchor : transform; }
        }

        /// <summary>Maxsus tushish nuqtasi (bo'lmasa null).</summary>
        public Transform ExitPoint
        {
            get { return exitPoint; }
        }

        /// <summary>Hozir shu o'rindiqda o'tirgan obyekt (VehicleEnterExit boshqaradi).</summary>
        public GameObject Occupant { get; internal set; }
    }
}
