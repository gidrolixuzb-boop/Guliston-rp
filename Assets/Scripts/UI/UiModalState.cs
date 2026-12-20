using UnityEngine;

namespace Guliston.UI
{
    /// <summary>
    /// Modal UI oynalari (do'kon, dialog) ochiqligini hisoblaydi (5-bosqich).
    /// Oyna ochilganda PlayerInputReader harakat, sakrash, interaksiya va kamera kirishini to'xtatadi.
    /// Har bir ochilgan oyna Push(), yopilganda Pop() chaqiradi (juftlik saqlanishi shart).
    /// </summary>
    public static class UiModalState
    {
        private static int _openCount;

        /// <summary>Kamida bitta modal oyna ochiqmi?</summary>
        public static bool IsOpen
        {
            get { return _openCount > 0; }
        }

        /// <summary>Ochiq modal oynalar soni (debug/test uchun).</summary>
        public static int OpenCount
        {
            get { return _openCount; }
        }

        public static void Push()
        {
            _openCount++;
        }

        public static void Pop()
        {
            if (_openCount > 0)
            {
                _openCount--;
            }
        }

        /// <summary>Hisobni nolga tushiradi (yangi o'yin yoki testlar uchun).</summary>
        public static void Reset()
        {
            _openCount = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            _openCount = 0;
        }
    }
}
