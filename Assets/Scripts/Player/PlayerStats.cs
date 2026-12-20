using System;
using UnityEngine;

namespace Guliston.Player
{
    /// <summary>
    /// O'yinchining asosiy statistikasi: HP va stamina.
    /// Keyingi bosqichlarda ochlik, chanqoqlik, pul va boshqa ko'rsatkichlar shu yerga yoki alohida komponentga qo'shiladi.
    /// HUD hozircha yo'q, lekin barcha qiymatlar va eventlar tayyor.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Player/Player Stats")]
    public sealed class PlayerStats : MonoBehaviour
    {
        [Header("Salomatlik")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        [Header("Stamina")]
        [SerializeField, Min(1f)] private float maxStamina = 100f;

        [Tooltip("Sekundiga tiklanadigan stamina miqdori.")]
        [SerializeField, Min(0f)] private float staminaRegenPerSecond = 16f;

        [Tooltip("Stamina sarflangach, tiklanish boshlanishigacha kutish vaqti (sekund).")]
        [SerializeField, Min(0f)] private float staminaRegenDelay = 1f;

        [Tooltip("Stamina avtomatik tiklanadimi? (Sprint tugagach yoki mashinada o'tirganda foydali.)")]
        [SerializeField] private bool autoRegenerateStamina = true;

        private float _nextStaminaRegenTime;

        public float MaxHealth
        {
            get { return maxHealth; }
        }

        public float CurrentHealth { get; private set; }

        public float MaxStamina
        {
            get { return maxStamina; }
        }

        public float CurrentStamina { get; private set; }

        public bool IsDead { get; private set; }

        /// <summary>Stamina sarflash mumkinmi? (0 dan katta bo'lsa.)</summary>
        public bool HasStamina
        {
            get { return CurrentStamina > 0.001f; }
        }

        /// <summary>HP ning 0..1 oralig'idagi nisbati (HUD progress bar uchun).</summary>
        public float HealthNormalized
        {
            get { return maxHealth > 0f ? Mathf.Clamp01(CurrentHealth / maxHealth) : 0f; }
        }

        /// <summary>Stamina ning 0..1 oralig'idagi nisbati (HUD progress bar uchun).</summary>
        public float StaminaNormalized
        {
            get { return maxStamina > 0f ? Mathf.Clamp01(CurrentStamina / maxStamina) : 0f; }
        }

        /// <summary>HP o'zgarganda: (joriy, maksimal).</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>Stamina o'zgarganda: (joriy, maksimal).</summary>
        public event Action<float, float> StaminaChanged;

        /// <summary>Zarar yetganda: haqiqiy yo'qotilgan HP.</summary>
        public event Action<float> Damaged;

        /// <summary>Davolanishda: qo'shilgan HP.</summary>
        public event Action<float> Healed;

        /// <summary>HP 0 ga tushganda bir marta chaqiriladi.</summary>
        public event Action Died;

        private void Awake()
        {
            ResetStats();
        }

        private void Update()
        {
            if (!autoRegenerateStamina || IsDead)
            {
                return;
            }

            if (CurrentStamina >= maxStamina)
            {
                return;
            }

            if (Time.time < _nextStaminaRegenTime)
            {
                return;
            }

            RestoreStamina(staminaRegenPerSecond * Time.deltaTime);
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            maxStamina = Mathf.Max(1f, maxStamina);
            staminaRegenPerSecond = Mathf.Max(0f, staminaRegenPerSecond);
            staminaRegenDelay = Mathf.Max(0f, staminaRegenDelay);
        }

        /// <summary>HP va staminani to'liq tiklaydi (yangi o'yin yoki respawn uchun).</summary>
        public void ResetStats()
        {
            IsDead = false;
            CurrentHealth = maxHealth;
            CurrentStamina = maxStamina;
            _nextStaminaRegenTime = 0f;

            if (HealthChanged != null)
            {
                HealthChanged(CurrentHealth, maxHealth);
            }

            if (StaminaChanged != null)
            {
                StaminaChanged(CurrentStamina, maxStamina);
            }
        }

        /// <summary>HP dan zarar ayiradi. HP 0 bo'lsa IsDead = true va Died eventi chiqadi.</summary>
        public void TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return;
            }

            float previous = CurrentHealth;
            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

            if (CurrentHealth < previous)
            {
                float applied = previous - CurrentHealth;
                if (Damaged != null)
                {
                    Damaged(applied);
                }

                if (HealthChanged != null)
                {
                    HealthChanged(CurrentHealth, maxHealth);
                }
            }

            if (CurrentHealth <= 0f)
            {
                IsDead = true;
                if (Died != null)
                {
                    Died();
                }
            }
        }

        /// <summary>HP ni tiklaydi. O'lgan o'yinchini bu metod tiriltirmaydi.</summary>
        public void Heal(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return;
            }

            float previous = CurrentHealth;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);

            if (CurrentHealth > previous)
            {
                if (Healed != null)
                {
                    Healed(CurrentHealth - previous);
                }

                if (HealthChanged != null)
                {
                    HealthChanged(CurrentHealth, maxHealth);
                }
            }
        }

        /// <summary>
        /// Stamina sarflaydi (0 dan pastga tushmaydi) va tiklanish kechikishini boshlaydi.
        /// Hech bo'lmaganda bir oz stamina sarflangan bo'lsa true qaytaradi.
        /// </summary>
        public bool ConsumeStamina(float amount)
        {
            if (amount <= 0f || IsDead || CurrentStamina <= 0f)
            {
                return false;
            }

            float previous = CurrentStamina;
            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
            _nextStaminaRegenTime = Time.time + staminaRegenDelay;

            if (CurrentStamina < previous)
            {
                if (StaminaChanged != null)
                {
                    StaminaChanged(CurrentStamina, maxStamina);
                }

                return true;
            }

            return false;
        }

        /// <summary>Stamina ni tiklaydi (maksimaldan oshmaydi).</summary>
        public void RestoreStamina(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return;
            }

            float previous = CurrentStamina;
            CurrentStamina = Mathf.Min(maxStamina, CurrentStamina + amount);

            if (CurrentStamina > previous)
            {
                if (StaminaChanged != null)
                {
                    StaminaChanged(CurrentStamina, maxStamina);
                }
            }
        }

        /// <summary>Stamina ni darhol to'liq tiklaydi.</summary>
        public void RefillStamina()
        {
            if (IsDead)
            {
                return;
            }

            float previous = CurrentStamina;
            CurrentStamina = maxStamina;
            _nextStaminaRegenTime = 0f;

            if (CurrentStamina > previous && StaminaChanged != null)
            {
                StaminaChanged(CurrentStamina, maxStamina);
            }
        }
    }
}
