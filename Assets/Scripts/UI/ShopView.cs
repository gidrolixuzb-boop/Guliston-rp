using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Guliston.Data;
using Guliston.Economy;

namespace Guliston.UI
{
    /// <summary>
    /// Do'kon oynasi (5-bosqich): sarlavha, o'yinchi puli, tovarlar ro'yxati (nom + narx + "Sotib olish")
    /// va yopish tugmasi. Savat yo'q: har bir tugma bitta dona sotib oladi.
    /// Oyna ochiqligida UiModalState orqali o'yinchi harakati va kamera to'xtatiladi.
    ///
    /// panelRoot — alohida bola panel (Awake'da yashiriladi); ShopView komponenti doimiy ildizda turadi.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/UI/Shop View")]
    public sealed class ShopView : MonoBehaviour
    {
        [Header("Panel")]
        [Tooltip("Do'kon paneli (bola obyekt). Oyna yopilganda o'chadi.")]
        [SerializeField] private GameObject panelRoot;

        [Tooltip("Do'kon nomi.")]
        [SerializeField] private Text titleText;

        [Tooltip("O'yinchining joriy puli.")]
        [SerializeField] private Text moneyText;

        [Tooltip("Do'kon salomlashuvi (ixtiyoriy).")]
        [SerializeField] private Text greetingText;

        [Tooltip("Tovarlar ro'yxati joylashadigan konteyner (Vertical Layout Group tavsiya etiladi).")]
        [SerializeField] private RectTransform contentRoot;

        [Tooltip("Bitta tovar qatori prefabi (ShopItemRow komponentli).")]
        [SerializeField] private ShopItemRow rowPrefab;

        [Tooltip("Yopish tugmasi.")]
        [SerializeField] private Button closeButton;

        private readonly List<ShopItemRow> _rows = new List<ShopItemRow>();
        private ShopDefinition _shop;
        private PlayerWallet _wallet;
        private Inventory _inventory;
        private bool _isOpen;

        public bool IsOpen
        {
            get { return _isOpen; }
        }

        public ShopDefinition CurrentShop
        {
            get { return _shop; }
        }

        private void Awake()
        {
            if (panelRoot != null && panelRoot != gameObject)
            {
                panelRoot.SetActive(false);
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

            ClearRows();
            _shop = null;
        }

        /// <summary>Do'kon oynasini ochadi. wallet/inventory null bo'lsa ham ochiladi (xarid xatosi toastda chiqadi).</summary>
        public void Open(ShopDefinition shop, PlayerWallet wallet, Inventory inventory)
        {
            if (shop == null)
            {
                ToastView.Show("Do'kon ma'lumoti yo'q.");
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

            _shop = shop;
            _wallet = wallet;
            _inventory = inventory;

            if (titleText != null)
            {
                titleText.text = shop.DisplayName;
            }

            if (greetingText != null)
            {
                greetingText.text = shop.GreetingText;
            }

            RefreshMoney();
            BuildRows();
        }

        /// <summary>Tugma bosilganda bitta taklifni sotib oladi (natija toastda ko'rsatiladi).</summary>
        public PurchaseResult BuyOffer(ShopOffer offer)
        {
            PurchaseResult result = ShopLogic.TryBuyOffer(offer, _wallet, _inventory);
            ToastView.Show(result.Message);
            RefreshMoney();
            return result;
        }

        /// <summary>Item ID bo'yicha bitta dona sotib oladi (skript/test uchun qulay).</summary>
        public PurchaseResult BuyItem(string itemId)
        {
            PurchaseResult result = ShopLogic.TryBuy(_shop, itemId, _wallet, _inventory);
            ToastView.Show(result.Message);
            RefreshMoney();
            return result;
        }

        /// <summary>Oynani yopadi va modal holatni bo'shatadi.</summary>
        public void Close()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            UiModalState.Pop();
            ClearRows();
            _shop = null;

            if (panelRoot != null && panelRoot != gameObject)
            {
                panelRoot.SetActive(false);
            }
        }

        private void HandleBuyClicked(ShopOffer offer)
        {
            if (!_isOpen)
            {
                return;
            }

            BuyOffer(offer);
        }

        private void BuildRows()
        {
            ClearRows();

            if (_shop == null || contentRoot == null || rowPrefab == null)
            {
                return;
            }

            IReadOnlyList<ShopOffer> offers = _shop.Offers;
            for (int i = 0; i < offers.Count; i++)
            {
                ShopOffer offer = offers[i];
                if (offer == null || offer.Item == null)
                {
                    continue;
                }

                ShopItemRow row = Instantiate(rowPrefab, contentRoot, false);
                if (row == null)
                {
                    continue;
                }

                row.Setup(offer, HandleBuyClicked);
                _rows.Add(row);
            }
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                ShopItemRow row = _rows[i];
                if (row != null)
                {
                    Destroy(row.gameObject);
                }
            }

            _rows.Clear();
        }

        private void RefreshMoney()
        {
            if (moneyText == null)
            {
                return;
            }

            moneyText.text = _wallet != null ? PlayerWallet.FormatSom(_wallet.CurrentMoney) : "0 so'm";
        }
    }
}
