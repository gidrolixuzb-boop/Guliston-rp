using System;
using UnityEngine;
using UnityEngine.UI;
using Guliston.Data;
using Guliston.Economy;

namespace Guliston.UI
{
    /// <summary>
    /// ShopView ro'yxatidagi bitta qator: tovar nomi, narxi va "Sotib olish" tugmasi (5-bosqich).
    /// Prefab sifatida yasaladi: ildizda ShopItemRow, bolalarida nom matni, narx matni va tugma.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Shop Item Row")]
    public sealed class ShopItemRow : MonoBehaviour
    {
        [Header("Qator elementlari")]
        [SerializeField] private Text nameText;
        [SerializeField] private Text priceText;
        [SerializeField] private Button buyButton;

        private ShopOffer _offer;
        private Action<ShopOffer> _onBuy;

        public ShopOffer Offer
        {
            get { return _offer; }
        }

        /// <summary>Qatorni taklif bilan to'ldiradi va tugmani ulaydi.</summary>
        public void Setup(ShopOffer offer, Action<ShopOffer> onBuy)
        {
            _offer = offer;
            _onBuy = onBuy;

            if (nameText != null)
            {
                nameText.text = offer != null && offer.Item != null ? offer.Item.DisplayName : "";
            }

            if (priceText != null)
            {
                priceText.text = offer != null ? PlayerWallet.FormatSom(offer.Price) : "";
            }

            if (buyButton != null)
            {
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(HandleClick);
            }
        }

        private void HandleClick()
        {
            Action<ShopOffer> callback = _onBuy;
            if (callback != null && _offer != null)
            {
                callback(_offer);
            }
        }
    }
}
