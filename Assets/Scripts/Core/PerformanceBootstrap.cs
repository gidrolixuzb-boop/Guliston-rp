using System;
using System.Reflection;
using UnityEngine;

namespace Guliston.Core
{
    /// <summary>
    /// Mobil 60 FPS uchun ishga tushishda asosiy ishlash sozlamalarini qo'llaydi (6-bosqich).
    /// URP asset, sifat profillari va LOD masofalari Unity Editor'da alohida sozlanadi
    /// (Docs/STAGE6_OPTIMIZATION_AND_BUILD.md). Bu komponent xavfsiz, editor va qurilmada ishlaydi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Core/Performance Bootstrap")]
    public sealed class PerformanceBootstrap : MonoBehaviour
    {
        [Header("Kadr tezligi")]
        [Tooltip("Maqsadli kadr tezligi (mobil uchun 60).")]
        [SerializeField, Min(30)] private int targetFrameRate = 60;

        [Tooltip("VSync: 0 = o'chirilgan (targetFrameRate ishlaydi), 1 = yoqilgan.")]
        [SerializeField, Range(0, 1)] private int vSyncCount = 0;

        [Header("Soya (ixtiyoriy)")]
        [Tooltip("Maksimal soya masofasi (metr). 0 bo'lsa o'zgartirilmaydi.")]
        [SerializeField, Min(0f)] private float shadowDistance = 40f;

        private void Awake()
        {
            Apply();
        }

        /// <summary>Sozlamalarni qo'llaydi. Sahna boshida yoki testda chaqirish mumkin.</summary>
        public void Apply()
        {
            if (targetFrameRate > 0)
            {
                TrySetApplicationInt("targetFrameRate", targetFrameRate);
            }

            TrySetQualityInt("vSyncCount", vSyncCount);
            if (shadowDistance > 0f)
            {
                TrySetQualityFloat("shadowDistance", shadowDistance);
            }

            Debug.Log("[PerformanceBootstrap] targetFrameRate=" + targetFrameRate +
                      ", vSync=" + vSyncCount + ", shadowDistance=" + shadowDistance);
        }

        private static void TrySetApplicationInt(string propertyName, int value)
        {
            try
            {
                Type applicationType = typeof(Application);
                PropertyInfo property = applicationType.GetProperty(propertyName);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(null, value);
                }
            }
            catch (Exception)
            {
                // Stub muhitida xususiyat bo'lmasa, jim o'tamiz.
            }
        }

        private static void TrySetQualityInt(string propertyName, int value)
        {
            try
            {
                Type qualityType = Type.GetType("UnityEngine.QualitySettings, UnityEngine.CoreModule");
                if (qualityType == null)
                {
                    return;
                }

                PropertyInfo property = qualityType.GetProperty(propertyName);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(null, value);
                }
            }
            catch (Exception)
            {
                // Stub yoki qurilmada xususiyat bo'lmasa, jim o'tamiz.
            }
        }

        private static void TrySetQualityFloat(string propertyName, float value)
        {
            try
            {
                Type qualityType = Type.GetType("UnityEngine.QualitySettings, UnityEngine.CoreModule");
                if (qualityType == null)
                {
                    return;
                }

                PropertyInfo property = qualityType.GetProperty(propertyName);
                if (property != null && property.CanWrite)
                {
                    property.SetValue(null, value);
                }
            }
            catch (Exception)
            {
                // Stub yoki qurilmada xususiyat bo'lmasa, jim o'tamiz.
            }
        }
    }
}