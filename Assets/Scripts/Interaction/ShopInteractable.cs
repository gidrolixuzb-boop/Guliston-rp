using UnityEngine;
using Guliston.Data;
using Guliston.Economy;
using Guliston.UI;

namespace Guliston.Interaction
{
    /// <summary>
    /// Do'kon peshtaxtasi yoki sotuvchi (5-bosqich). Yaqinlashganda "Sotib olish" (yoki "Gaplashish")
    /// taklifini beradi; Interact da ShopView oynasini ochadi. Xarid paytida pul va inventar
    /// ShopLogic tomonidan tekshiriladi.
    ///
    /// Qo'lda qo'yish: do'kon oldiga bo'sh GameObject yarating, unga ShopInteractable qo'shing,
    /// Shop maydoniga Assets/Data/Places/shop_*.asset ni torting.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Interaction/Shop Interactable")]
    public sealed class ShopInteractable : InteractableBehaviour
    {
        [Header("Do'kon")]
        [Tooltip("Do'kon katalogi (Assets/Data/Places).")]
        [SerializeField] private ShopDefinition shop;

        [Tooltip("Do'kon oynasi. Bo'sh bo'lsa, Interact paytida sahnadan topiladi.")]
        [SerializeField] private ShopView shopView;

        [Tooltip("Taklif matnini almashtirish (bo'sh bo'lsa, ShopDefinition.promptText ishlatiladi).")]
        [SerializeField] private string promptOverride = "";

        [Header("Nuqtalar (ixtiyoriy)")]
        [Tooltip("Masofa o'lchanadigan nuqta. Bo'sh bo'lsa, obyekt transformi.")]
        [SerializeField] private Transform interactionAnchor;

        [Tooltip("Marker ko'rinadigan nuqta. Bo'sh bo'lsa, obyekt transformi.")]
        [SerializeField] private Transform markerAnchor;

        public override Transform InteractionAnchor
        {
            get { return interactionAnchor != null ? interactionAnchor : transform; }
        }

        public override Transform MarkerAnchor
        {
            get { return markerAnchor != null ? markerAnchor : transform; }
        }

        public ShopDefinition Shop
        {
            get { return shop; }
        }

        /// <summary>Runtime/factory uchun sozlash.</summary>
        public void Configure(ShopDefinition definition, string prompt = null)
        {
            shop = definition;
            if (!string.IsNullOrEmpty(prompt))
            {
                promptOverride = prompt;
            }
        }

        /// <summary>ShopView ni qo'lda ulash (factory yoki test uchun).</summary>
        public void SetShopView(ShopView view)
        {
            shopView = view;
        }

        public override string GetPrompt(GameObject interactor)
        {
            if (!string.IsNullOrEmpty(promptOverride))
            {
                return promptOverride;
            }

            if (shop != null && !string.IsNullOrEmpty(shop.PromptText))
            {
                return shop.PromptText;
            }

            return "Sotib olish";
        }

        public override bool CanInteract(GameObject interactor)
        {
            if (shop == null)
            {
                return false;
            }

            if (shopView != null && shopView.IsOpen)
            {
                return false;
            }

            return UiModalState.OpenCount == 0;
        }

        public override void Interact(GameObject interactor)
        {
            if (shop == null)
            {
                ToastView.Show("Do'kon hozir ishlamayapti.");
                return;
            }

            ShopView view = shopView != null ? shopView : FindObjectOfType<ShopView>();
            if (view == null)
            {
                ToastView.Show("Do'kon oynasi topilmadi.");
                return;
            }

            PlayerWallet wallet = interactor != null ? interactor.GetComponentInParent<PlayerWallet>() : null;
            Inventory inventory = interactor != null ? interactor.GetComponentInParent<Inventory>() : null;
            if (wallet == null)
            {
                wallet = FindObjectOfType<PlayerWallet>();
            }

            if (inventory == null)
            {
                inventory = FindObjectOfType<Inventory>();
            }

            shopView = view;
            view.Open(shop, wallet, inventory);
        }
    }
}
