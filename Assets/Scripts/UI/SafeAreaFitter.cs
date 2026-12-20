using UnityEngine;

namespace Guliston.UI
{
    /// <summary>
    /// uGUI RectTransform ni ekranning xavfsiz hududiga (notch, status bar, pastki chiziq)
    /// moslashtiradi (5-bosqich). Canvas ostidagi asosiy "SafeArea" paneliga qo'yiladi;
    /// HUD elementlari shu panel ichida turadi.
    ///
    /// Qiymat faqat ekran o'lchami yoki safeArea o'zgarganda qayta hisoblanadi (har kadrda emas).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Safe Area Fitter")]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        [Tooltip("Moslashtiriladigan RectTransform. Bo'sh bo'lsa, shu komponent turgan RectTransform olinadi.")]
        [SerializeField] private RectTransform target;

        private Rect _lastSafeArea;
        private int _lastWidth;
        private int _lastHeight;
        private bool _hasApplied;

        private void Awake()
        {
            if (target == null)
            {
                target = transform as RectTransform;
            }
        }

        private void OnEnable()
        {
            Apply(true);
        }

        private void Update()
        {
            if (target == null)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            if (!_hasApplied ||
                Screen.width != _lastWidth ||
                Screen.height != _lastHeight ||
                safe.x != _lastSafeArea.x ||
                safe.y != _lastSafeArea.y ||
                safe.width != _lastSafeArea.width ||
                safe.height != _lastSafeArea.height)
            {
                Apply(true);
            }
        }

        /// <summary>Safe Area ni RectTransform anchorlariga qo'llaydi.</summary>
        public void Apply(bool force)
        {
            if (target == null)
            {
                target = transform as RectTransform;
            }

            if (target == null)
            {
                return;
            }

            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            if (!force && _hasApplied)
            {
                return;
            }

            target.anchorMin = new Vector2(safe.x / width, safe.y / height);
            target.anchorMax = new Vector2((safe.x + safe.width) / width, (safe.y + safe.height) / height);
            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;

            _lastSafeArea = safe;
            _lastWidth = width;
            _lastHeight = height;
            _hasApplied = true;
        }
    }
}
