using UnityEngine;

namespace Guliston.Combat
{
    /// <summary>Qurol otish turi.</summary>
    public enum WeaponFireMode
    {
        Hitscan = 0,
        Projectile = 1
    }

    /// <summary>Qurol toifasi (GTA uslubida).</summary>
    public enum WeaponCategory
    {
        Melee = 0,
        Pistol = 1,
        Smg = 2,
        AssaultRifle = 3,
        Shotgun = 4,
        Sniper = 5,
        Heavy = 6
    }

    /// <summary>
    /// Qurol konfiguratsiyasi (ScriptableObject).
    /// Unity'da Create -> Guliston -> Weapon orqali yangi qurollar (PM, AK-47, MP5, Shotgun, Snayper, RPG) yaratiladi.
    /// </summary>
    [CreateAssetMenu(fileName = "weapon_new", menuName = "Guliston/Weapon", order = 20)]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Header("Asosiy ma'lumot")]
        public string weaponId = "ak47";
        public string displayName = "AK-47";
        public WeaponCategory category = WeaponCategory.AssaultRifle;
        public WeaponFireMode fireMode = WeaponFireMode.Hitscan;
        public bool automatic = true;

        [Header("Zarar va otish")]
        [Min(0.1f)] public float damage = 24f;
        [Min(0.1f)] public float fireRatePerSecond = 8f;
        [Min(1f)] public float range = 120f;
        [Range(1, 12)] public int pelletsPerShot = 1;
        [Range(0f, 15f)] public float spreadDegrees = 1.6f;

        [Header("O'qdon")]
        [Min(1)] public int magazineSize = 30;
        [Min(0)] public int startingReserveAmmo = 180;
        [Min(0.1f)] public float reloadSeconds = 2.0f;

        [Header("Snaryad / portlash (RPG, tank, samolyot)")]
        [Min(1f)] public float projectileSpeed = 65f;
        [Min(0f)] public float explosionRadius = 0f;
        [Min(0f)] public float explosionForce = 0f;

        [Header("Qidiruv (Wanted) ta'siri")]
        [Range(0f, 1f)] public float noiseLevel = 0.65f;
        [Range(0, 5)] public int wantedCrimeWeight = 1;
    }
}
