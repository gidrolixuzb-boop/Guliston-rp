using Guliston.Data;

namespace Guliston.Economy
{
    /// <summary>Do'kondan xarid natijasi.</summary>
    public struct PurchaseResult
    {
        public bool Success;
        public string Message;
        public int Price;
        public ItemDefinition Item;
        public ShopOffer Offer;
    }

    /// <summary>Xizmat (yoqilg'i, ta'mirlash) natijasi.</summary>
    public struct ServiceResult
    {
        public bool Success;
        public string Message;

        /// <summary>To'langan yoki kerak bo'lgan summa (so'm).</summary>
        public long Cost;

        /// <summary>Quyilgan litr yoki tiklangan HP.</summary>
        public float Amount;
    }

    /// <summary>
    /// Sof savdo qoidalari (Unity komponentlariga bog'lanmagan, test qilish oson):
    /// do'kondan xarid tekshiruvi, yoqilg'i va ta'mirlash narxini hisoblash.
    /// Interaktivlar va UI oynalari shu qoidalarni chaqiradi.
    /// </summary>
    public static class ShopLogic
    {
        /// <summary>Do'kon taklifidan bitta dona sotib oladi (pul, inventar joyi, narx tekshiriladi).</summary>
        public static PurchaseResult TryBuy(ShopDefinition shop, string itemId, PlayerWallet wallet, Inventory inventory)
        {
            PurchaseResult result = new PurchaseResult();
            if (shop == null)
            {
                result.Message = "Do'kon ma'lumoti yo'q.";
                return result;
            }

            ShopOffer offer = shop.FindOffer(itemId);
            if (offer == null || offer.Item == null)
            {
                result.Message = "Bunday tovar do'konda yo'q.";
                return result;
            }

            return TryBuyOffer(offer, wallet, inventory);
        }

        /// <summary>Do'kon taklifidan bitta dona sotib oladi.</summary>
        public static PurchaseResult TryBuyOffer(ShopOffer offer, PlayerWallet wallet, Inventory inventory)
        {
            PurchaseResult result = new PurchaseResult();
            if (offer == null || offer.Item == null)
            {
                result.Message = "Bunday tovar do'konda yo'q.";
                return result;
            }

            ItemDefinition item = offer.Item;
            int price = offer.Price;
            result.Item = item;
            result.Offer = offer;
            result.Price = price;

            if (wallet == null || inventory == null)
            {
                result.Message = "Xarid xizmati mavjud emas.";
                return result;
            }

            if (price < 0)
            {
                result.Message = "Narx noto'g'ri belgilangan.";
                return result;
            }

            if (!inventory.CanAdd(item, 1))
            {
                result.Message = "Inventar to'la!";
                return result;
            }

            if (!wallet.CanAfford(price))
            {
                result.Message = "Pul yetarli emas! Kerak: " + PlayerWallet.FormatSom(price) +
                                 ", sizda: " + PlayerWallet.FormatSom(wallet.CurrentMoney);
                return result;
            }

            if (!wallet.TrySpend(price))
            {
                result.Message = "Pul yetarli emas! Kerak: " + PlayerWallet.FormatSom(price);
                return result;
            }

            int added = inventory.Add(item, 1);
            if (added < 1)
            {
                // Xavfsizlik: inventarga qo'shilmasa, pulni qaytaramiz.
                wallet.Add(price);
                result.Message = "Inventar to'la!";
                return result;
            }

            result.Success = true;
            result.Message = "Sotib olindi: " + item.DisplayName + " (" + PlayerWallet.FormatSom(price) + ")";
            return result;
        }
    }
}
