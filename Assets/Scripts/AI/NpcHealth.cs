using System;
using UnityEngine;
using Guliston.Combat;

namespace Guliston.AI
{
    /// <summary>NPC salomatligi (IDamageable). O'limda WantedSystem ga xabar yuboradi.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/AI/NPC Health")]
    public sealed class NpcHealth : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private bool isPolice = false;
        [SerializeField, Min(0f)] private float despawnDelaySeconds = 8f;

        private bool _isDead;
        private float _currentHealth;

        public bool IsAlive
        {
            get { return !_isDead; }
        }

        public bool IsPolice
        {
            get { return isPolice; }
            set { isPolice = value; }
        }

        public float CurrentHealth
        {
            get { return _currentHealth; }
        }

        public float MaxHealth
        {
            get { return maxHealth; }
        }

        public event Action<float> Damaged;
        public event Action<NpcHealth, GameObject> Died;

        /// <summary>Global hodisa: (npc, attacker). WantedSystem tinglaydi.</summary>
        public static event Action<NpcHealth, GameObject> AnyNpcDied;

        private void Awake()
        {
            _currentHealth = maxHealth;
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, GameObject attacker)
        {
            if (_isDead || amount <= 0f)
            {
                return;
            }

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            if (Damaged != null)
            {
                Damaged(amount);
            }

            if (_currentHealth <= 0f)
            {
                _isDead = true;
                if (Died != null)
                {
                    Died(this, attacker);
                }

                if (AnyNpcDied != null)
                {
                    AnyNpcDied(this, attacker);
                }

                Collider[] cols = GetComponentsInChildren<Collider>();
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] != null)
                    {
                        cols[i].enabled = false;
                    }
                }

                // O'lgan NPC ni yerda yotgan holatga tushiramiz (ragdoll yo'q bo'lganda fallback).
                transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
                if (despawnDelaySeconds > 0f)
                {
                    Destroy(gameObject, despawnDelaySeconds);
                }
            }
        }
    }
}
