using UnityEngine;

namespace Guliston.Combat
{
    /// <summary>
    /// O'q, portlash yoki zarbadan zarar olishi mumkin bo'lgan har qanday obyekt (o'yinchi, NPC, mashina, tank, samolyot).
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        float CurrentHealth { get; }
        float MaxHealth { get; }
        void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection, GameObject attacker);
    }
}
