using System.Collections.Generic;
using UnityEngine;

namespace Guliston.Interaction
{
    /// <summary>
    /// Faol interaktiv obyektlarning ro'yxati.
    /// PlayerInteractor har kadrda butun sahnani qidirmaydi, faqat shu ro'yxatni ko'radi.
    /// Bu mobil qurilmada tejamkor va collider bo'lmagan test obyektlari bilan ham ishlaydi.
    /// </summary>
    public static class InteractionRegistry
    {
        private static readonly List<IInteractable> Registered = new List<IInteractable>();

        /// <summary>Ro'yxatni o'qish uchun (o'zgartirmang; Register/Unregister ishlatilsin).</summary>
        public static IReadOnlyList<IInteractable> Items
        {
            get { return Registered; }
        }

        /// <summary>Obyektni ro'yxatga qo'shadi. Takroriy qo'shilmaydi.</summary>
        public static void Register(IInteractable interactable)
        {
            if (interactable == null)
            {
                return;
            }

            if (!Registered.Contains(interactable))
            {
                Registered.Add(interactable);
            }
        }

        /// <summary>Obyektni ro'yxatdan olib tashlaydi.</summary>
        public static void Unregister(IInteractable interactable)
        {
            if (interactable == null)
            {
                return;
            }

            Registered.Remove(interactable);
        }

        /// <summary>
        /// Domain reload o'chirilgan Editor sozlamalarida eski yozuvlar qolib ketmasligi uchun
        /// Play boshlanishida ro'yxatni tozalaymiz.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnSubsystemRegistration()
        {
            Registered.Clear();
        }
    }
}
