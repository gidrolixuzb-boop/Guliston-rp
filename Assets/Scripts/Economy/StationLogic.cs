using System;
using System.Globalization;
using Guliston.Vehicles;

namespace Guliston.Economy
{
    /// <summary>
    /// Yoqilg'i quyish va ta'mirlash qoidalari (5-bosqich).
    /// Narxlar butun so'mga yaxlitlanadi (yuqoriga).
    /// </summary>
    public static class StationLogic
    {
        /// <summary>Yoqilg'i narxi: litr * litr narxi, butun so'mga yuqoriga yaxlitlanadi.</summary>
        public static long CalculateFuelCost(float liters, float pricePerLiter)
        {
            if (liters <= 0f || pricePerLiter <= 0f)
            {
                return 0;
            }

            // Kichik epsilon: 45.0 * 8000 kabi aniq ko'paytmalar ortiqcha yaxlitlanmasin.
            return (long)Math.Ceiling((double)liters * pricePerLiter - 1e-6);
        }

        /// <summary>Ta'mirlash narxi: yetishmayotgan HP foizi * 1% uchun narx, yuqoriga yaxlitlanadi.</summary>
        public static long CalculateRepairCost(VehicleController vehicle, float pricePerPercent)
        {
            if (vehicle == null || pricePerPercent <= 0f)
            {
                return 0;
            }

            float missingPercent = GetMissingHealthPercent(vehicle);
            if (missingPercent <= 0.001f)
            {
                return 0;
            }

            return (long)Math.Ceiling((double)missingPercent * pricePerPercent - 1e-6);
        }

        public static float GetMissingFuel(VehicleController vehicle)
        {
            if (vehicle == null)
            {
                return 0f;
            }

            float missing = vehicle.MaxFuel - vehicle.CurrentFuel;
            return missing > 0f ? missing : 0f;
        }

        /// <summary>Yetishmayotgan HP foizi (0..100).</summary>
        public static float GetMissingHealthPercent(VehicleController vehicle)
        {
            if (vehicle == null || vehicle.MaxHealth <= 0f)
            {
                return 0f;
            }

            float missing = vehicle.MaxHealth - vehicle.CurrentHealth;
            if (missing <= 0f)
            {
                return 0f;
            }

            float percent = missing / vehicle.MaxHealth * 100f;
            return percent > 100f ? 100f : percent;
        }

        /// <summary>
        /// Bakni to'liq to'ldiradi: kerakli litrlar narxi hisoblanadi, pul yetarli bo'lsa
        /// yechiladi va VehicleController.Refuel chaqiriladi. Pul yetmasa hech narsa o'zgarmaydi.
        /// </summary>
        public static ServiceResult TryRefuel(VehicleController vehicle, PlayerWallet wallet, float pricePerLiter)
        {
            ServiceResult result = new ServiceResult();
            if (vehicle == null)
            {
                result.Message = "Mashina topilmadi. Mashinaga yaqinlashing yoki ichiga o'tiring.";
                return result;
            }

            if (wallet == null)
            {
                result.Message = "Hamyon topilmadi.";
                return result;
            }

            if (pricePerLiter < 0f)
            {
                result.Message = "Yoqilg'i narxi noto'g'ri belgilangan.";
                return result;
            }

            float missing = GetMissingFuel(vehicle);
            if (missing <= 0.001f)
            {
                result.Message = "Bak to'la.";
                return result;
            }

            long cost = CalculateFuelCost(missing, pricePerLiter);
            result.Cost = cost;

            if (!wallet.CanAfford(cost))
            {
                result.Message = "Pul yetarli emas! Kerak: " + PlayerWallet.FormatSom(cost) +
                                 ", sizda: " + PlayerWallet.FormatSom(wallet.CurrentMoney);
                return result;
            }

            if (cost > 0 && !wallet.TrySpend(cost))
            {
                result.Message = "Pul yetarli emas! Kerak: " + PlayerWallet.FormatSom(cost);
                return result;
            }

            float added = vehicle.Refuel(missing);
            result.Amount = added;

            if (added <= 0.001f)
            {
                if (cost > 0)
                {
                    wallet.Add(cost);
                }

                result.Cost = 0;
                result.Message = "Yoqilg'i quyilmadi.";
                return result;
            }

            result.Success = true;
            result.Message = "Yoqilg'i quyildi: " + added.ToString("0.0", CultureInfo.InvariantCulture) + " l, " +
                             PlayerWallet.FormatSom(cost);
            return result;
        }

        /// <summary>
        /// Mashinani to'liq ta'mirlaydi: narx yetishmayotgan HP foiziga bog'liq.
        /// Pul yetarli bo'lmasa yoki mashina shikastlanmagan bo'lsa hech narsa o'zgarmaydi.
        /// </summary>
        public static ServiceResult TryRepair(VehicleController vehicle, PlayerWallet wallet, float pricePerPercent)
        {
            ServiceResult result = new ServiceResult();
            if (vehicle == null)
            {
                result.Message = "Mashina topilmadi. Mashinaga yaqinlashing yoki ichiga o'tiring.";
                return result;
            }

            if (wallet == null)
            {
                result.Message = "Hamyon topilmadi.";
                return result;
            }

            if (pricePerPercent < 0f)
            {
                result.Message = "Ta'mirlash narxi noto'g'ri belgilangan.";
                return result;
            }

            float missingHealth = vehicle.MaxHealth - vehicle.CurrentHealth;
            if (missingHealth <= 0.001f)
            {
                result.Message = "Mashina ta'mirlashga muhtoj emas.";
                return result;
            }

            long cost = CalculateRepairCost(vehicle, pricePerPercent);
            result.Cost = cost;

            if (!wallet.CanAfford(cost))
            {
                result.Message = "Pul yetarli emas! Kerak: " + PlayerWallet.FormatSom(cost) +
                                 ", sizda: " + PlayerWallet.FormatSom(wallet.CurrentMoney);
                return result;
            }

            if (cost > 0 && !wallet.TrySpend(cost))
            {
                result.Message = "Pul yetarli emas! Kerak: " + PlayerWallet.FormatSom(cost);
                return result;
            }

            float repaired = vehicle.Repair(missingHealth);
            result.Amount = repaired;

            if (repaired <= 0.001f)
            {
                if (cost > 0)
                {
                    wallet.Add(cost);
                }

                result.Cost = 0;
                result.Message = "Ta'mirlash bajarilmadi.";
                return result;
            }

            result.Success = true;
            result.Message = "Mashina ta'mirlandi: +" + ((int)Math.Ceiling(repaired)).ToString(CultureInfo.InvariantCulture) +
                             " HP, " + PlayerWallet.FormatSom(cost);
            return result;
        }
    }
}
