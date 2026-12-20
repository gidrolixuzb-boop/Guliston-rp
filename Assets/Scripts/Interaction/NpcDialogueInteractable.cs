using System;
using UnityEngine;
using Guliston.UI;

namespace Guliston.Interaction
{
    /// <summary>
    /// Oddiy NPC dialogi (5-bosqich): matnlar ro'yxati, "Keyingi"/"Yopish" tugmalari.
    /// Kelajakda vazifalar (quest) uchun kengaytirish nuqtalari:
    ///  - DialogueStarted / DialogueEnded eventlari;
    ///  - OnDialogueStarted(), OnDialogueFinished() virtual metodlari;
    ///  - Configure(...) orqali runtime sozlash.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Interaction/NPC Dialogue Interactable")]
    public class NpcDialogueInteractable : InteractableBehaviour
    {
        [Header("NPC")]
        [Tooltip("NPC ismi (dialog sarlavhasida).")]
        [SerializeField] private string npcName = "Aka";

        [Tooltip("Interaksiya tugmasida chiqadigan matn.")]
        [SerializeField] private string promptText = "Gaplashish";

        [Tooltip("Dialog matnlari ketma-ket ko'rsatiladi.")]
        [SerializeField] private string[] lines = new string[0];

        [Tooltip("Oxirgi matndan keyin boshiga qaytsinmi? (odatda false: dialog yopiladi).")]
        [SerializeField] private bool loopLines = false;

        [Tooltip("Dialog oynasi. Bo'sh bo'lsa, Interact paytida sahnadan topiladi.")]
        [SerializeField] private DialogueView dialogueView;

        [SerializeField] private Transform interactionAnchor;
        [SerializeField] private Transform markerAnchor;

        /// <summary>Dialog boshlanganda chiqadi.</summary>
        public event Action<NpcDialogueInteractable> DialogueStarted;

        /// <summary>Dialog yopilganda chiqadi.</summary>
        public event Action<NpcDialogueInteractable> DialogueEnded;

        public override Transform InteractionAnchor
        {
            get { return interactionAnchor != null ? interactionAnchor : transform; }
        }

        public override Transform MarkerAnchor
        {
            get { return markerAnchor != null ? markerAnchor : transform; }
        }

        public string NpcName
        {
            get { return npcName; }
        }

        public string[] Lines
        {
            get { return lines ?? new string[0]; }
        }

        /// <summary>Runtime/factory uchun sozlash.</summary>
        public void Configure(string speakerName, string[] dialogueLines, bool loop = false)
        {
            npcName = string.IsNullOrEmpty(speakerName) ? "Aka" : speakerName;
            lines = dialogueLines ?? new string[0];
            loopLines = loop;
        }

        public void SetDialogueView(DialogueView view)
        {
            dialogueView = view;
        }

        public override string GetPrompt(GameObject interactor)
        {
            return string.IsNullOrEmpty(promptText) ? "Gaplashish" : promptText;
        }

        public override bool CanInteract(GameObject interactor)
        {
            return UiModalState.OpenCount == 0;
        }

        public override void Interact(GameObject interactor)
        {
            DialogueView view = dialogueView != null ? dialogueView : FindObjectOfType<DialogueView>();
            if (view == null)
            {
                ToastView.Show("Dialog oynasi topilmadi.");
                return;
            }

            if (lines == null || lines.Length == 0)
            {
                ToastView.Show("Aytadigan gapi yo'q.");
                return;
            }

            dialogueView = view;
            OnDialogueStarted();
            if (DialogueStarted != null)
            {
                DialogueStarted(this);
            }

            view.Open(npcName, lines, loopLines, HandleDialogueClosed);
        }

        /// <summary>Kelajakda vazifa berish uchun override qilinadi.</summary>
        protected virtual void OnDialogueStarted()
        {
        }

        /// <summary>Kelajakda vazifa holatini yangilash uchun override qilinadi.</summary>
        protected virtual void OnDialogueFinished()
        {
        }

        private void HandleDialogueClosed()
        {
            OnDialogueFinished();
            if (DialogueEnded != null)
            {
                DialogueEnded(this);
            }
        }
    }
}
