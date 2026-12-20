using System.Collections.Generic;
using UnityEngine;

namespace Guliston.World.Streaming
{
    /// <summary>
    /// Chunk ildiz obyektlari uchun object pool.
    /// Har bir prefab (yoki placeholder) o'z kaliti bilan alohida saqlanadi.
    /// Bo'shatilgan chunk yo'q qilinmaydi, o'chirilgan holda poolga qaytariladi.
    /// </summary>
    public sealed class ChunkPool
    {
        private readonly Dictionary<string, Stack<GameObject>> _pools = new Dictionary<string, Stack<GameObject>>();
        private readonly Transform _poolRoot;
        private readonly int _maxPerKey;

        /// <summary>Poolda hozir turgan obyektlar soni.</summary>
        public int TotalPooled { get; private set; }

        /// <summary>Poolda obyekti bor kalitlar soni.</summary>
        public int VariantCount
        {
            get { return _pools.Count; }
        }

        public ChunkPool(Transform poolRoot, int maxPerKey)
        {
            _poolRoot = poolRoot;
            _maxPerKey = Mathf.Max(0, maxPerKey);
        }

        /// <summary>
        /// Kalit bo'yicha tayyor obyektni pooldan oladi. Topilmasa false qaytaradi.
        /// Olingan obyekt parent ga qo'yiladi va faollashtiriladi.
        /// </summary>
        public bool TryRent(string key, Transform parent, out GameObject instance)
        {
            instance = null;

            if (_maxPerKey <= 0 || string.IsNullOrEmpty(key) || parent == null)
            {
                return false;
            }

            Stack<GameObject> stack;
            if (!_pools.TryGetValue(key, out stack))
            {
                return false;
            }

            // Yo'q qilingan (null) obyektlarni tashlab yuboramiz.
            while (stack.Count > 0)
            {
                GameObject candidate = stack.Pop();
                if (candidate != null)
                {
                    instance = candidate;
                    break;
                }
            }

            if (stack.Count == 0)
            {
                _pools.Remove(key);
            }

            if (instance == null)
            {
                return false;
            }

            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            instance.SetActive(true);

            TotalPooled = Mathf.Max(0, TotalPooled - 1);
            return true;
        }

        /// <summary>
        /// Obyektni poolga qaytaradi. Pool to'lgan bo'lsa yoki pooling o'chirilgan bo'lsa, yo'q qiladi.
        /// </summary>
        public void Return(string key, GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            if (_maxPerKey <= 0 || string.IsNullOrEmpty(key))
            {
                UnityEngine.Object.Destroy(instance);
                return;
            }

            Stack<GameObject> stack;
            if (!_pools.TryGetValue(key, out stack))
            {
                stack = new Stack<GameObject>();
                _pools.Add(key, stack);
            }

            if (stack.Count >= _maxPerKey)
            {
                UnityEngine.Object.Destroy(instance);
                return;
            }

            instance.SetActive(false);
            instance.transform.SetParent(_poolRoot, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            stack.Push(instance);
            TotalPooled++;
        }

        /// <summary>Pooldagi barcha obyektlarni yo'q qiladi.</summary>
        public void Clear()
        {
            foreach (KeyValuePair<string, Stack<GameObject>> pair in _pools)
            {
                Stack<GameObject> stack = pair.Value;
                while (stack.Count > 0)
                {
                    GameObject instance = stack.Pop();
                    if (instance != null)
                    {
                        UnityEngine.Object.Destroy(instance);
                    }
                }
            }

            _pools.Clear();
            TotalPooled = 0;
        }
    }
}
