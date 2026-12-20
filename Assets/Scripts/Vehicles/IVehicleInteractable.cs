using UnityEngine;
using Guliston.Interaction;

namespace Guliston.Vehicles
{
    /// <summary>
    /// Mashinaga minish/tushish uchun interfeys. PlayerController faqat shu interfeys bilan ishlaydi,
    /// shuning uchun mashina fizikasi (VehicleController) bo'lmasa ham tizim ishlaydi.
    ///
    /// Haydovchi va yo'lovchi o'rinlari:
    ///  - Haydovchi: TryEnterAsDriver / TryExit; kamera va boshqaruv mashina rejimiga o'tadi.
    ///  - Yo'lovchi: TryEnterAsPassenger / TryExit; faqat o'tiradi va tushadi (haydovchi bo'lishi shart).
    /// </summary>
    public interface IVehicleInteractable : IInteractable
    {
        /// <summary>Mashina boshqaruvchisi (bo'lmasa null).</summary>
        IVehicleController VehicleController { get; }

        /// <summary>Haydovchi o'rindig'i (bo'lmasa null; u holda avtomobil ildizi ishlatiladi).</summary>
        VehicleSeat DriverSeat { get; }

        /// <summary>Haydovchi o'rindig'i bandmi?</summary>
        bool HasDriver { get; }

        /// <summary>Hozirgi haydovchi (bo'lmasa null).</summary>
        GameObject Driver { get; }

        /// <summary>Mashina rejimida kamera kuzatadigan nuqta.</summary>
        Transform CameraAnchor { get; }

        /// <summary>
        /// Haydovchi o'rindig'ini band qiladi. Muvaffaqiyatli bo'lsa seatAnchor ni beradi.
        /// </summary>
        bool TryEnterAsDriver(GameObject occupant, out Transform seatAnchor);

        /// <summary>
        /// Yo'lovchi o'rindig'ini band qiladi (haydovchi allaqachon o'tirgan bo'lishi kerak).
        /// Muvaffaqiyatli bo'lsa seatAnchor ni beradi.
        /// </summary>
        bool TryEnterAsPassenger(GameObject occupant, out Transform seatAnchor);

        /// <summary>
        /// O'rindiqni bo'shatadi (haydovchi yoki yo'lovchi) va tushish nuqtasini qaytaradi.
        /// Haydovchi tushsa, IVehicleController.OnDriverExit chaqiriladi.
        /// </summary>
        bool TryExit(GameObject occupant, out Vector3 exitPosition, out Quaternion exitRotation);
    }
}
