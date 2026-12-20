using System;
using System.Collections.Generic;
using UnityEngine;

namespace Guliston.Data
{
    /// <summary>Do'kon turi. YAML assetda butun son sifatida saqlanadi (tartibni o'zgartirmang).</summary>
    public enum ShopType
    {
        Minimarket = 0,
        Choyxona = 1,
        Avtosalon = 2,
        Avtoservis = 3,
        KiyimDokoni = 4,
        Zapravka = 5,
        Boshqa = 6
    }

    /// <summary>Do'kondagi bitta taklif: tovar + ixtiyoriy do'kon narxi.</summary>
    [Serializable]
    public sealed class ShopOffer
    {
        [Tooltip("Sotiladigan tovar (Assets/Data/Items).")]
        [SerializeField] private ItemDefinition item;

        [Tooltip("Do'kon narxi (so'm). 0 bo'lsa, tovarning asosiy narxi ishlatiladi.")]
        [SerializeField, Min(0)] private int priceOverride = 0;

        public ItemDefinition Item
        {
            get { return item; }
        }

        /// <summary>Amaldagi narx (so'm).</summary>
        public int Price
        {
            get
            {
                if (priceOverride > 0)
                {
                    return priceOverride;
                }

                return item != null ? item.Price : 0;
            }
        }

        public int PriceOverride
        {
            get { return priceOverride; }
        }

        public bool IsValid
        {
            get { return item != null; }
        }

        public static ShopOffer Create(ItemDefinition item, int priceOverride = 0)
        {
            ShopOffer offer = new ShopOffer();
            offer.item = item;
            offer.priceOverride = priceOverride < 0 ? 0 : priceOverride;
            return offer;
        }
    }

    /// <summary>
    /// Joy (do'kon) katalogi: turi, nomi, taklif matni va sotiladigan tovarlar ro'yxati.
    ///
    /// Namunalar: Assets/Data/Places/shop_*.asset (minimarket, choyxona, avtosalon,
    /// avtoservis, kiyim do'koni, zapravka).
    /// Yangi do'kon: Assets -> Create -> Guliston -> Data -> Shop Definition.
    /// </summary>
    [CreateAssetMenu(fileName = "Yangi_dokon", menuName = "Guliston/Data/Shop Definition", order = 1)]
    public sealed class ShopDefinition : ScriptableObject
    {
        private static readonly ShopOffer[] EmptyOffers = new ShopOffer[0];

        [Header("Identifikatsiya")]
        [Tooltip("Noyob ID (masalan: minimarket_markaz).")]
        [SerializeField] private string id = "";

        [Tooltip("Do'kon nomi (ShopView sarlavhasida ko'rinadi).")]
        [SerializeField] private string displayName = "";

        [Tooltip("Do'kon turi.")]
        [SerializeField] private ShopType shopType = ShopType.Boshqa;

        [Header("Muloqot")]
        [Tooltip("Interaksiya tugmasida chiqadigan matn: 'Sotib olish' yoki 'Gaplashish'.")]
        [SerializeField] private string promptText = "Sotib olish";

        [Tooltip("Do'kon ochilgandagi salomlashuv (ixtiyoriy).")]
        [SerializeField] private string greetingText = "";

        [Header("Savdo")]
        [Tooltip("Sotiladigan tovarlar va ularning narxlari.")]
        [SerializeField] private ShopOffer[] offers = new ShopOffer[0];

        public string Id
        {
            get { return string.IsNullOrEmpty(id) ? name : id; }
        }

        public string DisplayName
        {
            get { return string.IsNullOrEmpty(displayName) ? Id : displayName; }
        }

        public ShopType ShopType
        {
            get { return shopType; }
        }

        public string PromptText
        {
            get { return string.IsNullOrEmpty(promptText) ? "Sotib olish" : promptText; }
        }

        public string GreetingText
        {
            get { return greetingText; }
        }

        /// <summary>Takliflar. Ro'yxatni o'zgartirmang (faqat o'qish uchun).</summary>
        public IReadOnlyList<ShopOffer> Offers
        {
            get { return offers ?? EmptyOffers; }
        }

        public int OfferCount
        {
            get { return offers != null ? offers.Length : 0; }
        }

        /// <summary>Item ID bo'yicha taklifni topadi; bo'lmasa null.</summary>
        public ShopOffer FindOffer(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || offers == null)
            {
                return null;
            }

            for (int i = 0; i < offers.Length; i++)
            {
                ShopOffer offer = offers[i];
                if (offer != null && offer.Item != null && offer.Item.Id == itemId)
                {
                    return offer;
                }
            }

            return null;
        }

        /// <summary>Runtime/test uchun vaqtinchalik ShopDefinition yasaydi (asset yaratmasdan).</summary>
        public static ShopDefinition CreateTransient(string id, string displayName, ShopType shopType, ShopOffer[] offers, string promptText = "Sotib olish", string greetingText = "")
        {
            ShopDefinition shop = CreateInstance<ShopDefinition>();
            shop.id = id ?? string.Empty;
            shop.displayName = displayName ?? string.Empty;
            shop.shopType = shopType;
            shop.offers = offers ?? new ShopOffer[0];
            shop.promptText = string.IsNullOrEmpty(promptText) ? "Sotib olish" : promptText;
            shop.greetingText = greetingText ?? string.Empty;
            shop.name = shop.id;
            return shop;
        }
    }
}
