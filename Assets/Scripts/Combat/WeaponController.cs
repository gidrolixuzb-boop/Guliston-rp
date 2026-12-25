using System;
using System.Collections.Generic;
using UnityEngine;
using Guliston.Player;

namespace Guliston.Combat
{
    /// <summary>Har bir qurolning o'qdon holati.</summary>
    [Serializable]
    public sealed class WeaponSlotState
    {
        public WeaponDefinition definition;
        public int ammoInMagazine;
        public int reserveAmmo;
    }

    /// <summary>
    /// GTA uslubidagi qurol tizimi: qurollar orasida almashish, otish (hitscan va raketa),
    /// qayta o'qlash (reload), mobil tugmalar + klaviatura fallback (Left Click, R, 1..6).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Combat/Weapon Controller")]
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("Ulanishlar")]
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("Boshlang'ich qurollar")]
        [SerializeField] private List<WeaponDefinition> startingWeapons = new List<WeaponDefinition>();
        [SerializeField] private bool readKeyboardFallback = true;

        private readonly List<WeaponSlotState> _slots = new List<WeaponSlotState>();
        private int _activeIndex = -1;
        private float _nextFireTime;
        private float _reloadEndTime;
        private bool _isReloading;
        private bool _fireHeldUi;
        private bool _firePressedUi;

        public WeaponSlotState ActiveSlot
        {
            get { return _activeIndex >= 0 && _activeIndex < _slots.Count ? _slots[_activeIndex] : null; }
        }

        public int ActiveIndex
        {
            get { return _activeIndex; }
        }

        public int WeaponCount
        {
            get { return _slots.Count; }
        }

        public bool IsReloading
        {
            get { return _isReloading; }
        }

        /// <summary>Qurol o'zgarganda (yoki o'qlar yangilanganda): (nom, magazindagi o'q, zaxira o'q).</summary>
        public event Action<string, int, int> AmmoChanged;

        /// <summary>O'q uzilganda: (weapon, origin, hitPoint).</summary>
        public event Action<WeaponDefinition, Vector3, Vector3> WeaponFired;

        /// <summary>Jinoyat/shovqin sodir bo'lganda WantedSystem tinglaydi: (wantedWeight, position).</summary>
        public static event Action<int, Vector3> ShotReported;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<PlayerController>();
            }

            if (aimCamera == null)
            {
                aimCamera = Camera.main;
            }

            for (int i = 0; i < startingWeapons.Count; i++)
            {
                AddWeapon(startingWeapons[i], true);
            }

            if (_slots.Count > 0 && _activeIndex < 0)
            {
                SelectWeapon(0);
            }
        }

        private void Update()
        {
            if (playerController != null && playerController.IsInVehicle)
            {
                _firePressedUi = false;
                return;
            }

            if (_isReloading && Time.time >= _reloadEndTime)
            {
                CompleteReload();
            }

            if (readKeyboardFallback)
            {
                HandleKeyboardSwitch();
                if (Input.GetKeyDown(KeyCode.R))
                {
                    StartReload();
                }
            }

            WeaponSlotState slot = ActiveSlot;
            if (slot != null && slot.definition != null)
            {
                bool fireKeyboard = readKeyboardFallback &&
                    (slot.definition.automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0));
                bool wantFire = slot.definition.automatic
                    ? (_fireHeldUi || fireKeyboard)
                    : (_firePressedUi || fireKeyboard);

                if (wantFire)
                {
                    TryFire();
                }
            }

            _firePressedUi = false;
        }

        /// <summary>Mobil "OTISH" tugmasi uchun.</summary>
        public void SetFireButtonHeld(bool held)
        {
            if (held && !_fireHeldUi)
            {
                _firePressedUi = true;
            }

            _fireHeldUi = held;
        }

        /// <summary>Inventarga qurol qo'shadi (mavjud bo'lsa zaxira o'qlarini to'ldiradi).</summary>
        public void AddWeapon(WeaponDefinition definition, bool autoSelectIfEmpty)
        {
            if (definition == null)
            {
                return;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].definition == definition || _slots[i].definition.weaponId == definition.weaponId)
                {
                    _slots[i].reserveAmmo += definition.startingReserveAmmo;
                    if (i == _activeIndex)
                    {
                        NotifyAmmo();
                    }

                    return;
                }
            }

            WeaponSlotState slot = new WeaponSlotState
            {
                definition = definition,
                ammoInMagazine = definition.magazineSize,
                reserveAmmo = definition.startingReserveAmmo
            };
            _slots.Add(slot);

            if (autoSelectIfEmpty && _activeIndex < 0)
            {
                SelectWeapon(_slots.Count - 1);
            }
        }

        /// <summary>Indeks bo'yicha qurolni tanlaydi.</summary>
        public void SelectWeapon(int index)
        {
            if (index < 0 || index >= _slots.Count)
            {
                return;
            }

            _activeIndex = index;
            _isReloading = false;
            NotifyAmmo();
        }

        /// <summary>Keyingi qurolga o'tadi (mobil tugma uchun).</summary>
        public void CycleNextWeapon()
        {
            if (_slots.Count == 0)
            {
                return;
            }

            SelectWeapon((_activeIndex + 1) % _slots.Count);
        }

        /// <summary>Qayta o'qlashni boshlaydi.</summary>
        public void StartReload()
        {
            WeaponSlotState slot = ActiveSlot;
            if (slot == null || slot.definition == null || _isReloading)
            {
                return;
            }

            if (slot.ammoInMagazine >= slot.definition.magazineSize || slot.reserveAmmo <= 0)
            {
                return;
            }

            _isReloading = true;
            _reloadEndTime = Time.time + slot.definition.reloadSeconds;
        }

        /// <summary>Faol quroldan o'q uzishga harakat qiladi.</summary>
        public bool TryFire()
        {
            WeaponSlotState slot = ActiveSlot;
            if (slot == null || slot.definition == null || _isReloading)
            {
                return false;
            }

            if (Time.time < _nextFireTime)
            {
                return false;
            }

            if (slot.ammoInMagazine <= 0)
            {
                StartReload();
                return false;
            }

            WeaponDefinition def = slot.definition;
            slot.ammoInMagazine--;
            _nextFireTime = Time.time + 1f / Mathf.Max(0.1f, def.fireRatePerSecond);

            Vector3 origin = GetAimOrigin();
            Vector3 baseDir = GetAimDirection();
            Vector3 lastHitPoint = origin + baseDir * def.range;

            if (def.fireMode == WeaponFireMode.Projectile)
            {
                SpawnProjectile(def, origin, ApplySpread(baseDir, def.spreadDegrees));
            }
            else
            {
                for (int i = 0; i < def.pelletsPerShot; i++)
                {
                    Vector3 dir = ApplySpread(baseDir, def.spreadDegrees);
                    lastHitPoint = FireHitscanRay(def, origin, dir);
                }
            }

            if (WeaponFired != null)
            {
                WeaponFired(def, origin, lastHitPoint);
            }

            if (def.wantedCrimeWeight > 0 && ShotReported != null)
            {
                ShotReported(def.wantedCrimeWeight, origin);
            }

            NotifyAmmo();

            if (slot.ammoInMagazine <= 0 && slot.reserveAmmo > 0)
            {
                StartReload();
            }

            return true;
        }

        private Vector3 FireHitscanRay(WeaponDefinition def, Vector3 origin, Vector3 direction)
        {
            RaycastHit hit;
            if (Physics.Raycast(origin, direction, out hit, def.range, hitMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider != null && !hit.collider.transform.IsChildOf(transform))
                {
                    IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                    if (damageable != null && damageable.IsAlive)
                    {
                        damageable.ApplyDamage(def.damage, hit.point, direction, gameObject);
                    }
                }

                return hit.point;
            }

            return origin + direction * def.range;
        }

        private void SpawnProjectile(WeaponDefinition def, Vector3 origin, Vector3 direction)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile_" + def.weaponId;
            go.transform.position = origin + direction * 0.6f;
            go.transform.localScale = Vector3.one * 0.25f;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            Projectile projectile = go.AddComponent<Projectile>();
            projectile.Launch(direction, def.projectileSpeed, def.damage, def.explosionRadius, def.explosionForce, gameObject);
        }

        private void CompleteReload()
        {
            _isReloading = false;
            WeaponSlotState slot = ActiveSlot;
            if (slot == null || slot.definition == null)
            {
                return;
            }

            int needed = slot.definition.magazineSize - slot.ammoInMagazine;
            int taken = Mathf.Min(needed, slot.reserveAmmo);
            slot.ammoInMagazine += taken;
            slot.reserveAmmo -= taken;
            NotifyAmmo();
        }

        private Vector3 GetAimOrigin()
        {
            if (muzzlePoint != null)
            {
                return muzzlePoint.position;
            }

            if (aimCamera != null)
            {
                return aimCamera.transform.position + aimCamera.transform.forward * 0.8f;
            }

            return transform.position + Vector3.up * 1.4f;
        }

        private Vector3 GetAimDirection()
        {
            if (aimCamera != null)
            {
                return aimCamera.transform.forward;
            }

            return transform.forward;
        }

        private static Vector3 ApplySpread(Vector3 dir, float spreadDegrees)
        {
            if (spreadDegrees <= 0.01f)
            {
                return dir.normalized;
            }

            float yaw = UnityEngine.Random.Range(-spreadDegrees, spreadDegrees);
            float pitch = UnityEngine.Random.Range(-spreadDegrees, spreadDegrees);
            return (Quaternion.Euler(pitch, yaw, 0f) * dir).normalized;
        }

        private void HandleKeyboardSwitch()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectWeapon(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectWeapon(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectWeapon(2);
            else if (Input.GetKeyDown(KeyCode.Alpha4)) SelectWeapon(3);
            else if (Input.GetKeyDown(KeyCode.Alpha5)) SelectWeapon(4);
            else if (Input.GetKeyDown(KeyCode.Alpha6)) SelectWeapon(5);
        }

        private void NotifyAmmo()
        {
            WeaponSlotState slot = ActiveSlot;
            if (AmmoChanged != null && slot != null && slot.definition != null)
            {
                AmmoChanged(slot.definition.displayName, slot.ammoInMagazine, slot.reserveAmmo);
            }
        }
    }
}
