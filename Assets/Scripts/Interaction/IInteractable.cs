using UnityEngine;

namespace Guliston.Interaction
{
    /// <summary>
    /// Dunyodagi har qanday interaktiv obyekt (mashina, NPC, do'kon peshtaxtasi) uchun umumiy interfeys.
    /// PlayerInteractor faqat shu interfeys bilan ishlaydi; aniq turga bog'lanmaydi.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>O'yinchigacha bo'lgan masofa o'lchanadigan nuqta (odatda obyektning markazi yoki eshigi).</summary>
        Transform InteractionAnchor { get; }

        /// <summary>Dunyo markeri qalqib turadigan nuqta (odatda tom yoki NPC boshi ustida).</summary>
        Transform MarkerAnchor { get; }

        /// <summary>Interaksiya tugmasida ko'rsatiladigan matn: "Kirish", "Gaplashish" va h.k.</summary>
        string GetPrompt(GameObject interactor);

        /// <summary>Hozir bu o'yinchi bilan interaksiya qilish mumkinmi?</summary>
        bool CanInteract(GameObject interactor);

        /// <summary>Interaksiyani bajaradi. Masalan, mashinaga o'tkazadi yoki dialog boshlaydi.</summary>
        void Interact(GameObject interactor);
    }
}
