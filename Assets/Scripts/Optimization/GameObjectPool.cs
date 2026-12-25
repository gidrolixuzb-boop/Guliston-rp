using System.Collections.Generic;
using UnityEngine;

namespace Guliston.Optimization
{
    /// <summary>
    /// MonoBehaviour obyektlar (mashinalar, NPC, effektlar) uchun umumiy object pool (6-bosqich).
    /// Prefab asosida ishlaydi: Rent() faol obyekt beradi, Return() uni o'chirib poolga qaytaradi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Optimization/Game Object Pool")]
    public sealed class GameObjectPool : MonoBehaviour
    {
        [Header("Pool")]
        [Tooltip("Pool asosidagi prefab.")]
        [SerializeField] private GameObject prefab;

        [Tooltip("Boshlang'ich zaxira soni.")]
        [SerializeField, Min(0)] private int initialSize = 8;

        [Tooltip("Zaxira tugaganda yangi obyekt yaratilsinmi?")]
        [SerializeField] private bool expandWhenEmpty = true;

        [Tooltip("Bitta obyekt ikki marta qaytarilishini tekshirish (debug).")]
        [SerializeField] private bool collectionCheck = true;

        private readonly Stack<GameObject> _available = new Stack<GameObject>();
        private readonly HashSet<GameObject> _rented = new HashSet<GameObject>();

        public GameObject Prefab
        {
            get { return prefab; }
        }

        public int AvailableCount
        {
            get { return _available.Count; }
        }

        public int RentedCount
        {
            get { return _rented.Count; }
        }

        private void Awake()
        {
            if (prefab == null)
            {
                return;
            }

            for (int i = 0; i < initialSize; i++)
            {
                CreateInstance(false);
            }
        }

        /// <summary>Faol obyekt qaytaradi (pool bo'sh bo'lsa yaratadi).</summary>
        public GameObject Rent(Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
            {
                return null;
            }

            GameObject instance = null;
            while (_available.Count > 0 && instance == null)
            {
                instance = _available.Pop();
            }

            if (instance == null)
            {
                if (!expandWhenEmpty)
                {
                    return null;
                }

                instance = CreateInstance(false, false);
                if (instance == null)
                {
                    return null;
                }
            }

            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);

            PooledObject pooled = instance.GetComponent<PooledObject>();
            if (pooled != null)
            {
                pooled.Pool = this;
            }

            if (collectionCheck)
            {
                _rented.Add(instance);
            }

            return instance;
        }

        /// <summary>Obyektni o'chiradi va poolga qaytaradi.</summary>
        public void Return(GameObject instance)
        {
            if (instance == null || prefab == null)
            {
                return;
            }

            if (collectionCheck && !_rented.Contains(instance))
            {
                // Allaqachon qaytarilgan yoki bu poolga tegishli emas.
                instance.SetActive(false);
                return;
            }

            if (collectionCheck)
            {
                _rented.Remove(instance);
            }

            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            _available.Push(instance);
        }

        /// <summary>Poolni tozalaydi (sahna almashtirishda).</summary>
        public void Clear()
        {
            while (_available.Count > 0)
            {
                GameObject instance = _available.Pop();
                if (instance != null)
                {
                    Destroy(instance);
                }
            }

            foreach (GameObject instance in _rented)
            {
                if (instance != null)
                {
                    Destroy(instance);
                }
            }

            _rented.Clear();
        }

        private GameObject CreateInstance(bool active, bool pushToAvailable = true)
        {
            GameObject instance = Instantiate(prefab, transform, false);
            instance.SetActive(active);
            PooledObject pooled = instance.GetComponent<PooledObject>();
            if (pooled == null)
            {
                pooled = instance.AddComponent<PooledObject>();
            }

            pooled.Pool = this;
            if (!active && pushToAvailable)
            {
                _available.Push(instance);
            }

            return instance;
        }
    }
}