using System.Collections.Generic;
using UnityEngine;
using Guliston.Interaction;
using Guliston.Player;
using Guliston.Vehicles;

namespace Guliston.Economy
{
    /// <summary>
    /// Xizmat stansiyalari uchun mashinani topish yordamchisi (5-bosqich).
    ///  - O'yinchi mashinada bo'lsa, o'sha mashina qaytariladi.
    ///  - Piyoda bo'lsa, InteractionRegistry ichidagi mashinalardan stansiya yaqinidagi eng yaqini olinadi.
    /// Har kadrda chaqirilmasin: stansiyalar natijani 0.25 sekundda bir marta yangilaydi.
    /// </summary>
    public static class StationVehicleFinder
    {
        /// <summary>O'yinchi hozir o'tirgan mashina (bo'lmasa null).</summary>
        public static VehicleController GetPlayerVehicle(PlayerController player)
        {
            if (player == null || !player.IsInVehicle || player.CurrentVehicle == null)
            {
                return null;
            }

            return player.CurrentVehicle.VehicleController as VehicleController;
        }

        /// <summary>
        /// Mashinani topadi: avval o'yinchi o'tirgan mashina; bo'lmasa stationPosition atrofida range ichidagi eng yaqin mashina.
        /// </summary>
        public static VehicleController FindNearestVehicle(PlayerController player, Vector3 stationPosition, float range)
        {
            VehicleController current = GetPlayerVehicle(player);
            if (current != null)
            {
                return current;
            }

            if (range <= 0f)
            {
                return null;
            }

            IReadOnlyList<IInteractable> items = InteractionRegistry.Items;
            VehicleController best = null;
            float bestSqr = range * range;

            for (int i = 0; i < items.Count; i++)
            {
                VehicleEnterExit enterExit = items[i] as VehicleEnterExit;
                if (enterExit == null)
                {
                    continue;
                }

                VehicleController controller = enterExit.VehicleController as VehicleController;
                if (controller == null)
                {
                    continue;
                }

                Vector3 delta = controller.transform.position - stationPosition;
                float sqr = delta.sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = controller;
                }
            }

            return best;
        }
    }
}
