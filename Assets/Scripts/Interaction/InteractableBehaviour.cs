using UnityEngine;

namespace Guliston.Interaction
{
    /// <summary>
    /// IInteractable ni amalga oshiruvchi komponentlar uchun qulay asos.
    /// Ro'yxatga qo'shish/olib tashlashni avtomatik bajaradi.
    /// </summary>
    public abstract class InteractableBehaviour : MonoBehaviour, IInteractable
    {
        public abstract Transform InteractionAnchor { get; }
        public abstract Transform MarkerAnchor { get; }
        public abstract string GetPrompt(GameObject interactor);
        public abstract bool CanInteract(GameObject interactor);
        public abstract void Interact(GameObject interactor);

        protected virtual void OnEnable()
        {
            InteractionRegistry.Register(this);
        }

        protected virtual void OnDisable()
        {
            InteractionRegistry.Unregister(this);
        }
    }
}
