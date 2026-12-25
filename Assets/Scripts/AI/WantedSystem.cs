using System;
using UnityEngine;
using Guliston.Combat;

namespace Guliston.AI
{
    /// <summary>
    /// GTA 5 uslubidagi 0..5 yulduzli qidiruv (Wanted) tizimi.
    /// O'q uzish va NPC o'ldirish hodisalarini tinglaydi, vaqt o'tishi bilan pasayadi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/AI/Wanted System")]
    public sealed class WantedSystem : MonoBehaviour
    {
        public static WantedSystem Instance { get; private set; }

        [Header("Sozlamalar")]
        [SerializeField, Range(1, 5)] private int maxStars = 5;
        [SerializeField, Min(1f)] private float pointsPerStar = 25f;
        [SerializeField, Min(5f)] private float decayDelaySeconds = 20f;
        [SerializeField, Min(0.5f)] private float decayPointsPerSecond = 3.5f;

        private float _heatPoints;
        private int _stars;
        private float _lastCrimeTime;

        public int Stars
        {
            get { return _stars; }
        }

        public int MaxStars
        {
            get { return maxStars; }
        }

        /// <summary>Yulduzlar soni o'zgarganda: (yangi yulduzlar soni).</summary>
        public event Action<int> WantedLevelChanged;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnEnable()
        {
            WeaponController.ShotReported += OnShotReported;
            NpcHealth.AnyNpcDied += OnNpcDied;
        }

        private void OnDisable()
        {
            WeaponController.ShotReported -= OnShotReported;
            NpcHealth.AnyNpcDied -= OnNpcDied;
        }

        private void Update()
        {
            if (_heatPoints <= 0f)
            {
                return;
            }

            if (Time.time - _lastCrimeTime < decayDelaySeconds)
            {
                return;
            }

            _heatPoints = Mathf.Max(0f, _heatPoints - decayPointsPerSecond * Time.deltaTime);
            RecalculateStars();
        }

        /// <summary>Jinoyat ballini qo'shadi (masalan: o'q uzish, mashina o'g'irlash, YPX ga hujum).</summary>
        public void ReportCrime(float heatAmount)
        {
            if (heatAmount <= 0f)
            {
                return;
            }

            float maxHeat = maxStars * pointsPerStar;
            _heatPoints = Mathf.Min(maxHeat, _heatPoints + heatAmount);
            _lastCrimeTime = Time.time;
            RecalculateStars();
        }

        /// <summary>Qidiruvni to'liq tozalaydi (masalan, qamoq yoki kasalxonada respawn).</summary>
        public void ClearWanted()
        {
            _heatPoints = 0f;
            RecalculateStars();
        }

        private void OnShotReported(int crimeWeight, Vector3 position)
        {
            ReportCrime(crimeWeight * 6f);
        }

        private void OnNpcDied(NpcHealth npc, GameObject attacker)
        {
            if (npc == null || attacker == null)
            {
                return;
            }

            ReportCrime(npc.IsPolice ? 35f : 22f);
        }

        private void RecalculateStars()
        {
            int nextStars = _heatPoints <= 0.01f
                ? 0
                : Mathf.Clamp(Mathf.CeilToInt(_heatPoints / pointsPerStar), 1, maxStars);

            if (nextStars != _stars)
            {
                _stars = nextStars;
                if (WantedLevelChanged != null)
                {
                    WantedLevelChanged(_stars);
                }
            }
        }
    }
}
