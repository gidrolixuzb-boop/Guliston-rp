using UnityEngine;

namespace Guliston.Vehicles
{
    /// <summary>
    /// Mashina boshqaruvi (dvigatel, g'ildirak fizikasi, yoqilg'i) bilan minish/tushish tizimi orasidagi oddiy ko'prik.
    /// 4-bosqichda yoziladigan VehicleController shu interfeysni amalga oshiradi.
    /// VehicleEnterExit uni avtomatik topadi; komponent bo'lmasa ham minish/tushish ishlayveradi.
    /// </summary>
    public interface IVehicleController
    {
        /// <summary>Mashinaning ildiz transformi.</summary>
        Transform VehicleTransform { get; }

        /// <summary>Mashina ish holatidami? false bo'lsa, o'yinchi mina olmaydi (masalan, dvigatel buzilgan).</summary>
        bool IsOperational { get; }

        /// <summary>Haydovchi o'rindiqqa o'tirdi. Shu yerda dvigatel, kamera yoki boshqaruv tayyorlanishi mumkin.</summary>
        void OnDriverEnter(GameObject driver);

        /// <summary>Haydovchi o'rindiqdan tushdi. Shu yerda boshqaruv to'xtatiladi.</summary>
        void OnDriverExit(GameObject driver);
    }
}
