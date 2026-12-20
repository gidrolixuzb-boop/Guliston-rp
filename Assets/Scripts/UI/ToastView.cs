using System;
using UnityEngine;
using UnityEngine.UI;

namespace Guliston.UI
{
    /// <summary>
    /// Qisqa xabarlar (toast) ko'rsatkichi (5-bosqich): "Yoqilg'i kam!", "Pul yetarli emas!" va h.k.
    /// Boshqa skriptlar ToastView.Show("matn") orqali xabar yuboradi; ToastView static Requested eventiga
    /// obuna bo'lib, ekranda qisqa vaqt ko'rsatadi. Vaqt unscaledTime bilan hisoblanadi, shuning uchun
    /// Time.timeScale o'zgarsa ham ishlaydi.
    ///
    /// O'yin sahnasida bitta ToastView bo'lishi kerak. toastRoot — alohida bola panel (ToastView ning o'zi
    /// turgan obyektni o'chirmang); u Awake'da yashiriladi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Toast View")]
    public sealed class ToastView : MonoBehaviour
    {
        [Header("Ko'rinish")]
        [Tooltip("Xabar ko'rinadigan panel (bola obyekt). Bo'sh bo'lsa, xabar matni o'zi ishlatiladi.")]
        [SerializeField] private GameObject toastRoot;

        [Tooltip("Xabar matni (katta, o'qiladigan shrift).")]
        [SerializeField] private Text messageText;

        [Tooltip("Xabar necha sekund ko'rinadi.")]
        [SerializeField, Min(0.5f)] private float displayDuration = 2.5f;

        private float _hideAt;
        private bool _hasMessage;
        private static ToastView _instance;

        /// <summary>Xabar yuborilganda chiqadi (ToastView shu eventga obuna bo'ladi).</summary>
        public static event Action<string> Requested;

        /// <summary>Qisqa xabar ko'rsatadi. Sahnada ToastView bo'lmasa xabar tashlab yuboriladi.</summary>
        public static void Show(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            if (Requested != null)
            {
                Requested(message);
            }
        }

        public bool IsVisible
        {
            get { return _hasMessage; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            _instance = null;
            Requested = null;
        }

        private void Awake()
        {
            _instance = this;
            if (toastRoot != null && toastRoot != gameObject)
            {
                toastRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            _instance = this;
            Requested -= HandleRequested;
            Requested += HandleRequested;
        }

        private void OnDisable()
        {
            Requested -= HandleRequested;
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private void Update()
        {
            if (!_hasMessage)
            {
                return;
            }

            if (Time.unscaledTime >= _hideAt)
            {
                Hide();
            }
        }

        private void HandleRequested(string message)
        {
            if (messageText != null)
            {
                messageText.text = message;
            }

            _hasMessage = true;
            _hideAt = Time.unscaledTime + displayDuration;

            if (toastRoot != null)
            {
                toastRoot.SetActive(true);
            }
        }

        private void Hide()
        {
            _hasMessage = false;
            if (toastRoot != null)
            {
                toastRoot.SetActive(false);
            }
        }
    }
}
