using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Guliston.UI.Controls
{
    /// <summary>
    /// Ekranning o'ng tomonidagi ko'rinmas surish maydoni (uGUI Image, alpha 0, Raycast Target = true).
    ///
    ///  - Bir barmoq bilan surish: kamera yaw/pitch deltasini to'playdi (ekran balandligiga normallashtirilgan).
    ///  - Ikki barmoq bilan pinch: zoom deltasini to'playdi; pinch paytida bir barmoq harakati kamera aylantirmaydi.
    ///  - To'plangan qiymatlarni PlayerInputReader Consume metodlari orqali oladi.
    ///
    /// Maydon joystick va tugmalar ORQASIDA (hierarchy'da ulardan yuqorida emas, oldin) turishi kerak:
    /// shunda tugmalar bosilganda ularning eventlari LookArea ga yetib bormaydi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Touch Look Area")]
    public sealed class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const int NoPointer = int.MinValue;

        [Tooltip("Surish sezgirligini qo'shimcha sozlash (1 = o'zgarishsiz).")]
        [SerializeField, Range(0.25f, 2f)] private float sensitivityScale = 1f;

        private readonly Dictionary<int, Vector2> _pointers = new Dictionary<int, Vector2>(2);
        private int _lookPointerId = NoPointer;
        private Vector2 _lastLookPosition;
        private float _lastPinchDistance;
        private bool _pinching;
        private Vector2 _pendingLook;
        private float _pendingZoom;

        /// <summary>Hozir kamera burish yoki pinch faolmi?</summary>
        public bool HasActivePointer
        {
            get { return _pointers.Count > 0; }
        }

        /// <summary>Hozir ikki barmoq bilan pinch qilinmoqdami?</summary>
        public bool IsPinching
        {
            get { return _pinching; }
        }

        private void OnDisable()
        {
            ResetInput();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointers[eventData.pointerId] = eventData.position;

            if (_pointers.Count == 1)
            {
                _lookPointerId = eventData.pointerId;
                _lastLookPosition = eventData.position;
                _pinching = false;
            }
            else if (_pointers.Count == 2)
            {
                // Ikkinchi barmoq: endi pinch rejimi, kamera aylanishi to'xtaydi.
                _pinching = true;
                _lookPointerId = NoPointer;
                _lastPinchDistance = GetPinchDistance();
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_pointers.ContainsKey(eventData.pointerId))
            {
                return;
            }

            _pointers[eventData.pointerId] = eventData.position;

            float screenHeight = Screen.height;
            if (screenHeight <= 0f)
            {
                return;
            }

            if (_pointers.Count >= 2)
            {
                float distance = GetPinchDistance();

                if (!_pinching)
                {
                    _pinching = true;
                    _lastPinchDistance = distance;
                    return;
                }

                // Barmoqlar uzoqlashsa (distance ortadi) - zoom in (musbat delta).
                _pendingZoom += (distance - _lastPinchDistance) / screenHeight * sensitivityScale;
                _lastPinchDistance = distance;
                return;
            }

            if (eventData.pointerId == _lookPointerId)
            {
                Vector2 delta = eventData.position - _lastLookPosition;
                _lastLookPosition = eventData.position;
                _pendingLook += delta / screenHeight * sensitivityScale;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pointers.ContainsKey(eventData.pointerId))
            {
                return;
            }

            _pointers.Remove(eventData.pointerId);

            if (_pointers.Count == 0)
            {
                _lookPointerId = NoPointer;
                _pinching = false;
                return;
            }

            if (_pointers.Count == 1)
            {
                // Pinch tugadi; qolgan barmoq yana kamera aylantirishni davom ettiradi.
                foreach (KeyValuePair<int, Vector2> pair in _pointers)
                {
                    _lookPointerId = pair.Key;
                    _lastLookPosition = pair.Value;
                    break;
                }

                _pinching = false;
                return;
            }

            _lastPinchDistance = GetPinchDistance();
        }

        /// <summary>To'plangan kamera burilish deltasini qaytaradi va tozalaydi.</summary>
        public Vector2 ConsumeLookDelta()
        {
            Vector2 value = _pendingLook;
            _pendingLook = Vector2.zero;
            return value;
        }

        /// <summary>To'plangan zoom deltasini qaytaradi va tozalaydi (musbat = yaqinlashish).</summary>
        public float ConsumeZoomDelta()
        {
            float value = _pendingZoom;
            _pendingZoom = 0f;
            return value;
        }

        /// <summary>Barcha faol barmoqlar va to'plangan deltalarni tozalaydi.</summary>
        public void ResetInput()
        {
            _pointers.Clear();
            _lookPointerId = NoPointer;
            _pinching = false;
            _lastPinchDistance = 0f;
            _pendingLook = Vector2.zero;
            _pendingZoom = 0f;
        }

        private float GetPinchDistance()
        {
            if (_pointers.Count < 2)
            {
                return 0f;
            }

            bool hasFirst = false;
            Vector2 first = Vector2.zero;

            foreach (KeyValuePair<int, Vector2> pair in _pointers)
            {
                if (!hasFirst)
                {
                    first = pair.Value;
                    hasFirst = true;
                }
                else
                {
                    return (pair.Value - first).magnitude;
                }
            }

            return 0f;
        }
    }
}
