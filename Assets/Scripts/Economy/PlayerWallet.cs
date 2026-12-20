using System;
using System.Text;
using UnityEngine;

namespace Guliston.Economy
{
    /// <summary>
    /// O'yinchi hamyoni (5-bosqich). Pul birligi — so'm (UZS), butun sonlar (long).
    /// Boshlang'ich summa Inspector'da belgilanadi. HUD va do'konlar MoneyChanged eventiga ulanadi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Economy/Player Wallet")]
    public sealed class PlayerWallet : MonoBehaviour
    {
        [Header("Hamyon")]
        [Tooltip("O'yin boshidagi pul (so'm).")]
        [SerializeField, Min(0)] private long startingMoney = 50000;

        /// <summary>Joriy pul (so'm).</summary>
        public long CurrentMoney { get; private set; }

        /// <summary>Inspector'dagi boshlang'ich summa.</summary>
        public long StartingMoney
        {
            get { return startingMoney < 0 ? 0 : startingMoney; }
        }

        /// <summary>Pul o'zgarganda chiqadi (yangi qiymat bilan).</summary>
        public event Action<long> MoneyChanged;

        private void Awake()
        {
            CurrentMoney = StartingMoney;
        }

        /// <summary>Pul yetarlimi? (0 va musbat summalar uchun).</summary>
        public bool CanAfford(long amount)
        {
            return amount >= 0 && CurrentMoney >= amount;
        }

        /// <summary>Pul qo'shadi. Musbat bo'lmagan summa e'tiborsiz qoldiriladi.</summary>
        public void Add(long amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentMoney += amount;
            NotifyChanged();
        }

        /// <summary>Pul sarflaydi. Yetarli bo'lmasa false qaytaradi va pul o'zgarmaydi.</summary>
        public bool TrySpend(long amount)
        {
            if (amount < 0 || CurrentMoney < amount)
            {
                return false;
            }

            CurrentMoney -= amount;
            NotifyChanged();
            return true;
        }

        /// <summary>Pulni to'g'ridan-to'g'ri o'rnatadi (saqlashdan yuklash uchun).</summary>
        public void SetMoney(long amount)
        {
            long clamped = amount < 0 ? 0 : amount;
            if (clamped == CurrentMoney)
            {
                return;
            }

            CurrentMoney = clamped;
            NotifyChanged();
        }

        /// <summary>Hamyonni boshlang'ich summaga qaytaradi (yangi o'yin).</summary>
        public void ResetWallet()
        {
            if (CurrentMoney == StartingMoney)
            {
                NotifyChanged();
                return;
            }

            CurrentMoney = StartingMoney;
            NotifyChanged();
        }

        private void NotifyChanged()
        {
            if (MoneyChanged != null)
            {
                MoneyChanged(CurrentMoney);
            }
        }

        /// <summary>Pulni o'zbekcha ko'rinishda formatlaydi: 50000 -> "50 000 so'm".</summary>
        public static string FormatSom(long amount)
        {
            bool negative = amount < 0;
            long abs = negative ? -amount : amount;
            string digits = abs.ToString();
            StringBuilder builder = new StringBuilder(digits.Length + digits.Length / 3 + 5);

            if (negative)
            {
                builder.Append('-');
            }

            int leading = digits.Length % 3;
            if (leading == 0)
            {
                leading = 3;
            }

            builder.Append(digits, 0, leading);
            for (int i = leading; i < digits.Length; i += 3)
            {
                builder.Append(' ');
                builder.Append(digits, i, 3);
            }

            builder.Append(" so'm");
            return builder.ToString();
        }
    }
}
