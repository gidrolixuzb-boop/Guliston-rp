using UnityEngine;

namespace Guliston.Optimization
{
    /// <summary>
    /// Pool'dan olingan obyektga qo'shiladi. Release() orqali o'zini poolga qaytaradi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Optimization/Pooled Object")]
    public sealed class PooledObject : MonoBehaviour
    {
        public GameObjectPool Pool;

        /// <summary>Obyektni o'chiradi va uni poolga qaytaradi.</summary>
        public void Release()
        {
            if (Pool != null)
            {
                Pool.Return(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }
}