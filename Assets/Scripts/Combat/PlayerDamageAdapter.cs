using UnityEngine;
using Guliston.Player;

namespace Guliston.Combat
{
    /// <summary>PlayerStats komponentini IDamageable interfeysiga ulaydi.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStats))]
    [AddComponentMenu("Guliston/Combat/Player Damage Adapter")]
    public sealed class PlayerDamageAdapter : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerStats stats;

        public bool IsAlive
        {
            get { return stats != null && !stats.IsDead; }
        }

        public float CurrentHealth
        {
            get { return stats != null ? stats.CurrentHealth : 0f; }
        }

        public float MaxHealth
        {
            get { return stats != null ? stats.MaxHealth : 0f; }
        }

        private void Awake()
        {
            if (stats == null)
            {
                stats = GetComponent<PlayerStats>();
            }
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, GameObject attacker)
        {
            if (stats != null)
            {
                stats.TakeDamage(amount);
            }
        }
    }
}
