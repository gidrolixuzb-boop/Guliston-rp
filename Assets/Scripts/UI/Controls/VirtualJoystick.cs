using UnityEngine;
using UnityEngine.EventSystems;

namespace Guliston.UI.Controls
{
    /// <summary>
    /// Virtual joystick (uGUI, tashqi paketsiz). Chap pastda joylashtiriladi.
    ///
    /// Talablar:
    ///  - Background: RectTransform (odatda 180x180 piksel, Image bilan), Raycast Target yoqilgan.
    ///  - Handle: Background ichidagi RectTransform, Anchor/Pivot = Center (0.5, 0.5).
    ///  - Joystick komponenti Background yoki uning ota-obyektida turadi.
    ///
    /// Chiqish: Value (-1..1). Barmoq qo'yilganda va surilganda yangilanadi, qo'yib yuborilganda nolga qaytadi.
    /// Dead zone dan keyin qiymat 0..1 gacha qayta masshtablanadi (kichik harakatlar "sakramaydi").
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Virtual Joystick")]
    public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [Tooltip("Joystick foni (RectTransform). Bo'sh bo'lsa, shu obyektning RectTransform i ishlatiladi.")]
        [SerializeField] private RectTransform background;

        [Tooltip("Harakatlanuvchi tutqich (ixtiyoriy). Background ichida, markazga bog'langan bo'lsin.")]
        [SerializeField] private RectTransform handle;

        [Tooltip("Tutqich background radiusining qancha qismigacha harakatlanishi (0.3..1).")]
        [SerializeField, Range(0.3f, 1f)] private float handleRange = 0.8f;

        [Tooltip("Nolga teng hisoblanadigan kichik harakat (0..0.5).")]
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.12f;

        private RectTransform _background;
        private Vector2 _handleHome;
        private int _pointerId = NoPointer;
        private Vector2 _value;

        /// <summary>Joriy yo'nalish: x - o'ng/chap, y - old/orqa, uzunlik 0..1.</summary>
        public Vector2 Value
        {
            get { return _value; }
        }

        /// <summary>Joystick hozir barmoq tomonidan ushlanganmi?</summary>
        public bool IsActive
        {
            get { return _pointerId != NoPointer; }
        }

        private void Awake()
        {
            _background = background != null ? background : transform as RectTransform;

            if (handle != null)
            {
                _handleHome = handle.anchoredPosition;
            }
        }

        private void OnDisable()
        {
            ResetJoystick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pointerId != NoPointer || _background == null)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            UpdateJoystick(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_pointerId != eventData.pointerId || _background == null)
            {
                return;
            }

            UpdateJoystick(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId != eventData.pointerId)
            {
                return;
            }

            ResetJoystick();
        }

        /// <summary>Joystick ni nol holatiga qaytaradi (masalan, rejim almashganda).</summary>
        public void ResetJoystick()
        {
            _pointerId = NoPointer;
            _value = Vector2.zero;

            if (handle != null)
            {
                handle.anchoredPosition = _handleHome;
            }
        }

        private void UpdateJoystick(PointerEventData eventData)
        {
            if (_background == null)
            {
                return;
            }

            Vector2 localPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _background,
                    eventData.position,
                    eventData.pressEventCamera,
                    out localPoint))
            {
                return;
            }

            // Background markazidan barmoqgacha siljish.
            Vector2 offset = localPoint - _background.rect.center;
            float radius = Mathf.Min(_background.rect.width, _background.rect.height) * 0.5f * handleRange;

            if (radius <= 0.001f)
            {
                ResetJoystick();
                return;
            }

            Vector2 clampedOffset = Vector2.ClampMagnitude(offset, radius);
            Vector2 normalized = clampedOffset / radius;
            float magnitude = normalized.magnitude;
            float zone = Mathf.Clamp(deadZone, 0f, 0.9f);

            if (magnitude <= zone)
            {
                _value = Vector2.zero;
            }
            else
            {
                float rescaled = Mathf.InverseLerp(zone, 1f, magnitude);
                _value = normalized * rescaled;
            }

            if (handle != null)
            {
                handle.anchoredPosition = _handleHome + normalized * radius;
            }
        }
    }
}
