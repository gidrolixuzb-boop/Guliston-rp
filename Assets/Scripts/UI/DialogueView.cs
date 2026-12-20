using System;
using UnityEngine;
using UnityEngine.UI;

namespace Guliston.UI
{
    /// <summary>
    /// NPC dialog oynasi (5-bosqich): ma'ruzachi ismi, matn, "Keyingi" va "Yopish" tugmalari.
    /// Ochiqligida UiModalState orqali o'yinchi harakati va kamera to'xtatiladi.
    ///
    /// panelRoot — alohida bola panel; DialogueView komponenti doimiy ildizda turadi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Dialogue View")]
    public sealed class DialogueView : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text speakerText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text nextButtonText;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;

        [Header("Matnlar")]
        [SerializeField] private string nextLabel = "Keyingi";
        [SerializeField] private string closeLabel = "Yopish";

        private string[] _lines = new string[0];
        private int _index;
        private bool _loop;
        private bool _isOpen;
        private Action _onFinished;

        public bool IsOpen
        {
            get { return _isOpen; }
        }

        private void Awake()
        {
            if (panelRoot != null && panelRoot != gameObject)
            {
                panelRoot.SetActive(false);
            }

            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(Next);
            }

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
        }

        private void OnDisable()
        {
            if (_isOpen)
            {
                _isOpen = false;
                UiModalState.Pop();
            }

            _onFinished = null;
            _lines = new string[0];
        }

        /// <summary>Dialogni boshlaydi. loop=true bo'lsa, oxirgi matndan keyin boshiga qaytadi.</summary>
        public void Open(string speakerName, string[] lines, bool loop = false, Action onFinished = null)
        {
            if (lines == null || lines.Length == 0)
            {
                ToastView.Show("Aytadigan gapi yo'q.");
                if (onFinished != null)
                {
                    onFinished();
                }

                return;
            }

            if (!_isOpen)
            {
                _isOpen = true;
                UiModalState.Push();
                if (panelRoot != null && panelRoot != gameObject)
                {
                    panelRoot.SetActive(true);
                }
            }

            _lines = lines;
            _index = 0;
            _loop = loop;
            _onFinished = onFinished;

            if (speakerText != null)
            {
                speakerText.text = speakerName ?? "";
            }

            ShowCurrentLine();
        }

        /// <summary>Keyingi matnga o'tadi; oxirgi matnda dialog yopiladi (loop bo'lmasa).</summary>
        public void Next()
        {
            if (!_isOpen)
            {
                return;
            }

            _index++;
            if (_index >= _lines.Length)
            {
                if (_loop)
                {
                    _index = 0;
                }
                else
                {
                    Close();
                    return;
                }
            }

            ShowCurrentLine();
        }

        /// <summary>Dialogni yopadi va tugash callbackini chaqiradi.</summary>
        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            UiModalState.Pop();

            Action callback = _onFinished;
            _onFinished = null;
            _lines = new string[0];

            if (panelRoot != null && panelRoot != gameObject)
            {
                panelRoot.SetActive(false);
            }

            if (callback != null)
            {
                callback();
            }
        }

        private void ShowCurrentLine()
        {
            if (bodyText != null)
            {
                bodyText.text = _lines[_index] ?? "";
            }

            if (nextButtonText != null)
            {
                nextButtonText.text = _index >= _lines.Length - 1 ? closeLabel : nextLabel;
            }
        }
    }
}
