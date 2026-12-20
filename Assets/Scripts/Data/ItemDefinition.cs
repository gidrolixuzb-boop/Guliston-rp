using UnityEngine;

namespace Guliston.Data
{
    /// <summary>Tovar kategoriyasi (do'kon filtri va UI guruhlash uchun).</summary>
    public enum ItemCategory
    {
        Food = 0,
        Drink = 1,
        Medicine = 2,
        Fuel = 3,
        Electronics = 4,
        Clothing = 5,
        Other = 6
    }

    /// <summary>
    /// Bitta tovar (item) katalogi. 5-bosqich: pul va inventar tizimi.
    ///
    /// Namunalar: Assets/Data/Items/*.asset (suv, non, somsa, osh, choy, dori,
    /// benzin kanistri, telefon, futbolka, batareya).
    /// Yangi tovar yaratish: Assets -> Create -> Guliston -> Data -> Item Definition.
    /// Ikonkalar keyinroq rasm sifatida biriktiriladi (hozir bo'sh bo'lishi mumkin).
    /// </summary>
    [CreateAssetMenu(fileName = "Yangi_item", menuName = "Guliston/Data/Item Definition", order = 0)]
    public sealed class ItemDefinition : ScriptableObject
    {
        [Header("Identifikatsiya")]
        [Tooltip("Noyob ID (lotin harflari, masalan: suv, non). Saqlash faylida shu ID ishlatiladi.")]
        [SerializeField] private string id = "";

        [Tooltip("O'yinchiga ko'rinadigan o'zbekcha nom.")]
        [SerializeField] private string displayName = "";

        [Tooltip("Qisqa tavsif (ixtiyoriy).")]
        [SerializeField] private string description = "";

        [Header("Savdo")]
        [Tooltip("Kategoriya.")]
        [SerializeField] private ItemCategory category = ItemCategory.Other;

        [Tooltip("Asosiy narx (so'm, butun son). Do'kon o'z narxini priceOverride bilan almashtirishi mumkin.")]
        [SerializeField, Min(0)] private int price = 0;

        [Tooltip("Inventar ikonkasi (ixtiyoriy).")]
        [SerializeField] private Sprite icon;

        [Tooltip("Bitta uyumga (stack) sig'adigan eng ko'p dona.")]
        [SerializeField, Min(1)] private int maxStack = 1;

        /// <summary>Noyob ID. Bo'sh bo'lsa, asset nomi ishlatiladi.</summary>
        public string Id
        {
            get { return string.IsNullOrEmpty(id) ? name : id; }
        }

        /// <summary>O'zbekcha ko'rinadigan nom.</summary>
        public string DisplayName
        {
            get { return string.IsNullOrEmpty(displayName) ? Id : displayName; }
        }

        public string Description
        {
            get { return description; }
        }

        public ItemCategory Category
        {
            get { return category; }
        }

        /// <summary>Asosiy narx (so'm).</summary>
        public int Price
        {
            get { return price < 0 ? 0 : price; }
        }

        public Sprite Icon
        {
            get { return icon; }
        }

        /// <summary>Uyum hajmi (kamida 1).</summary>
        public int MaxStack
        {
            get { return maxStack < 1 ? 1 : maxStack; }
        }

        /// <summary>
        /// Runtime/test uchun vaqtinchalik ItemDefinition yasaydi (asset yaratmasdan).
        /// Saqlash tizimi odatda Inspector'dagi assetlardan foydalanadi.
        /// </summary>
        public static ItemDefinition CreateTransient(string id, string displayName, ItemCategory category, int price, int maxStack = 1, Sprite icon = null)
        {
            ItemDefinition item = CreateInstance<ItemDefinition>();
            item.id = id ?? string.Empty;
            item.displayName = displayName ?? string.Empty;
            item.category = category;
            item.price = price < 0 ? 0 : price;
            item.maxStack = maxStack < 1 ? 1 : maxStack;
            item.icon = icon;
            item.name = item.id;
            return item;
        }
    }
}
