using UnityEngine;
using UnityEngine.EventSystems;

namespace Guliston.UI.Controls
{
    /// <summary>
    /// Sensorli ekran uchun oddiy tugma (uGUI EventSystem orqali, tashqi paketsiz).
    ///
    ///  - IsHeld: barmoq tugmani bosib turibdimi? (Yugurish uchun.)
    ///  - ConsumePress(): bosish bir marta "iste'mol qilinadi" (Sakrash, interaksiya uchun).
    ///
    /// Tugma bosilganda darhol javob beradi (OnPointerDown), "klik" kutilmaydi.
    /// Barmoq tugmadan siljib ketsa (releaseOnPointerExit = true) yoki tugma o'chirilsa, holat tozalanadi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Touch Button")]
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const int NoPointer = int.MinValue;

        [Tooltip("Tugma ishlayaptimi? false bo'lsa, bosishlar e'tiborga olinmaydi.")]
        [SerializeField] private bool interactable = true;

        [Tooltip("Barmoq tugmadan siljib ketsa, bosib turish to'xtatiladimi? (Yugurish uchun qulay.)")]
        [SerializeField] private bool releaseOnPointerExit = true;

        private int _pointerId = NoPointer;
        private bool _held;
        private bool _pressPending;

        /// <summary>Tugma bosilib turibdimi? (Interactable = false bo'lsa false.)</summary>
        public bool IsHeld
        {
            get { return _held && interactable; }
        }

        public bool IsInteractable
        {
            get { return interactable; }
        }

        /// <summary>Tugmani yoqish/o'chirish. O'chirilganda ushlab turish holati tozalanadi.</summary>
        public void SetInteractable(bool value)
        {
            interactable = value;
            if (!value)
            {
                ReleaseInternal();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!interactable || _pointerId != NoPointer)
            {
                return;
            }

            _pointerId = eventData.pointerId;
            _held = true;
            _pressPending = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_pointerId == eventData.pointerId)
            {
                ReleaseInternal();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (releaseOnPointerExit && _pointerId == eventData.pointerId)
            {
                ReleaseInternal();
            }
        }

        /// <summary>
        /// Oxirgi bosishni bir marta qaytaradi va tozalaydi.
        /// PlayerInputReader har kadrda bir marta chaqiradi.
        /// </summary>
        public bool ConsumePress()
        {
            if (!_pressPending)
            {
                return false;
            }

            _pressPending = false;
            return true;
        }

        /// <summary>Ushlab turishni majburan to'xtatadi (masalan, rejim almashganda).</summary>
        public void ForceRelease()
        {
            ReleaseInternal();
        }

        private void OnDisable()
        {
            _pointerId = NoPointer;
            _held = false;
            _pressPending = false;
        }

        private void ReleaseInternal()
        {
            _pointerId = NoPointer;
            _held = false;
        }
    }
}
