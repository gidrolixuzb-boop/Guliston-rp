using System;
using System.Collections.Generic;
using UnityEngine;
using Guliston.Data;

namespace Guliston.Economy
{
    /// <summary>Inventardagi bitta uyum (stack): tovar va dona soni.</summary>
    [Serializable]
    public sealed class InventoryStack
    {
        [SerializeField] private ItemDefinition item;
        [SerializeField] private int count;

        public ItemDefinition Item
        {
            get { return item; }
        }

        public int Count
        {
            get { return count; }
        }

        public bool IsEmpty
        {
            get { return item == null || count <= 0; }
        }

        internal InventoryStack(ItemDefinition item, int count)
        {
            this.item = item;
            this.count = count;
        }

        internal void AddCount(int delta)
        {
            count += delta;
            if (count < 0)
            {
                count = 0;
            }
        }

        internal void RemoveCount(int delta)
        {
            count -= delta;
            if (count < 0)
            {
                count = 0;
            }
        }
    }

    /// <summary>
    /// Oddiy inventar (5-bosqich): tovarlar uyumlarga (stack) joylashadi.
    /// Har bir uyum sig'imi ItemDefinition.MaxStack bilan cheklanadi; jami uyumlar soni maxSlots.
    /// Qo'shish/olib tashlash, soni bo'yicha so'rov va eventlar (InventoryChanged, ItemAdded, ItemRemoved).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Guliston/Economy/Inventory")]
    public sealed class Inventory : MonoBehaviour
    {
        [Header("Inventar")]
        [Tooltip("Maksimal uyumlar soni (slotlar).")]
        [SerializeField, Min(1)] private int maxSlots = 24;

        [Tooltip("Boshlang'ich uyumlar (odatda bo'sh qoldiriladi).")]
        [SerializeField] private List<InventoryStack> stacks = new List<InventoryStack>();

        /// <summary>Inventar tarkibi o'zgarganda (qo'shish, olib tashlash, tozalash) chiqadi.</summary>
        public event Action InventoryChanged;

        /// <summary>Tovar qo'shilganda chiqadi: (tovar, nechta dona qo'shildi).</summary>
        public event Action<ItemDefinition, int> ItemAdded;

        /// <summary>Tovar olib tashlanganda chiqadi: (tovar, nechta dona olib tashlandi).</summary>
        public event Action<ItemDefinition, int> ItemRemoved;

        public int MaxSlots
        {
            get { return maxSlots < 1 ? 1 : maxSlots; }
        }

        /// <summary>Uyumlar ro'yxati (faqat o'qish uchun; o'zgartirmang).</summary>
        public IReadOnlyList<InventoryStack> Stacks
        {
            get
            {
                EnsureStacks();
                return stacks;
            }
        }

        /// <summary>Berilgan tovordan nechta dona bor (ID bo'yicha)?</summary>
        public int GetCount(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return 0;
            }

            EnsureStacks();
            int total = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                InventoryStack stack = stacks[i];
                if (stack != null && !stack.IsEmpty && stack.Item.Id == itemId)
                {
                    total += stack.Count;
                }
            }

            return total;
        }

        /// <summary>Berilgan tovardan nechta dona bor?</summary>
        public int GetCount(ItemDefinition item)
        {
            if (item == null)
            {
                return 0;
            }

            EnsureStacks();
            int total = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                InventoryStack stack = stacks[i];
                if (stack != null && !stack.IsEmpty && IsSameItem(stack.Item, item))
                {
                    total += stack.Count;
                }
            }

            return total;
        }

        /// <summary>Tovar kamida shu sonda bormi?</summary>
        public bool Has(ItemDefinition item, int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            return GetCount(item) >= amount;
        }

        /// <summary>Shu sonda tovarni sig'dira oladimi (uyum va slot chegarasini hisobga oladi)?</summary>
        public bool CanAdd(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0)
            {
                return false;
            }

            EnsureStacks();
            return GetFreeCapacity(item) >= amount;
        }

        /// <summary>
        /// Tovar qo'shadi. Nechta dona haqiqatan qo'shilganini qaytaradi
        /// (joy yetmasa, qolgani qo'shilmaydi).
        /// </summary>
        public int Add(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0)
            {
                return 0;
            }

            EnsureStacks();
            int limit = item.MaxStack;
            int remaining = amount;
            int totalAdded = 0;

            // 1) Mavjud uyumlarni to'ldiramiz.
            for (int i = 0; i < stacks.Count && remaining > 0; i++)
            {
                InventoryStack stack = stacks[i];
                if (stack == null || stack.IsEmpty || !IsSameItem(stack.Item, item) || stack.Count >= limit)
                {
                    continue;
                }

                int put = Math.Min(remaining, limit - stack.Count);
                stack.AddCount(put);
                remaining -= put;
                totalAdded += put;
            }

            // 2) Bo'sh joyga yangi uyumlar ochamiz.
            int usedSlots = CountUsedSlots();
            while (remaining > 0 && usedSlots < MaxSlots)
            {
                int put = Math.Min(remaining, limit);
                stacks.Add(new InventoryStack(item, put));
                remaining -= put;
                totalAdded += put;
                usedSlots++;
            }

            if (totalAdded > 0)
            {
                if (ItemAdded != null)
                {
                    ItemAdded(item, totalAdded);
                }

                if (InventoryChanged != null)
                {
                    InventoryChanged();
                }
            }

            return totalAdded;
        }

        /// <summary>
        /// Tovar olib tashlaydi. Nechta dona haqiqatan olib tashlanganini qaytaradi.
        /// Yetarli bo'lmasa, mavjud qismini olib tashlaydi (hammasini xohlasangiz TryRemove ishlatilsin).
        /// </summary>
        public int Remove(ItemDefinition item, int amount)
        {
            if (item == null || amount <= 0)
            {
                return 0;
            }

            EnsureStacks();
            int remaining = amount;
            int totalRemoved = 0;

            for (int i = stacks.Count - 1; i >= 0 && remaining > 0; i--)
            {
                InventoryStack stack = stacks[i];
                if (stack == null || stack.IsEmpty || !IsSameItem(stack.Item, item))
                {
                    continue;
                }

                int take = Math.Min(stack.Count, remaining);
                stack.RemoveCount(take);
                remaining -= take;
                totalRemoved += take;

                if (stack.Count <= 0)
                {
                    stacks.RemoveAt(i);
                }
            }

            if (totalRemoved > 0)
            {
                if (ItemRemoved != null)
                {
                    ItemRemoved(item, totalRemoved);
                }

                if (InventoryChanged != null)
                {
                    InventoryChanged();
                }
            }

            return totalRemoved;
        }

        /// <summary>Yetarli miqdorda bo'lsa olib tashlaydi va true qaytaradi; aks holda hech narsa o'zgarmaydi.</summary>
        public bool TryRemove(ItemDefinition item, int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (item == null || GetCount(item) < amount)
            {
                return false;
            }

            Remove(item, amount);
            return true;
        }

        /// <summary>Inventarni butunlay tozalaydi (yangi o'yin yoki saqlashdan yuklashdan oldin).</summary>
        public void Clear()
        {
            EnsureStacks();
            if (stacks.Count == 0)
            {
                return;
            }

            stacks.Clear();
            if (InventoryChanged != null)
            {
                InventoryChanged();
            }
        }

        /// <summary>Tovar uchun umumiy bo'sh joy (dona).</summary>
        public int GetFreeCapacity(ItemDefinition item)
        {
            if (item == null)
            {
                return 0;
            }

            EnsureStacks();
            int limit = item.MaxStack;
            int capacity = 0;

            for (int i = 0; i < stacks.Count; i++)
            {
                InventoryStack stack = stacks[i];
                if (stack == null || stack.IsEmpty)
                {
                    continue;
                }

                if (IsSameItem(stack.Item, item) && stack.Count < limit)
                {
                    capacity += limit - stack.Count;
                }
            }

            int freeSlots = MaxSlots - CountUsedSlots();
            if (freeSlots > 0)
            {
                capacity += freeSlots * limit;
            }

            return capacity;
        }

        private void EnsureStacks()
        {
            if (stacks == null)
            {
                stacks = new List<InventoryStack>();
            }
        }

        private int CountUsedSlots()
        {
            int used = 0;
            for (int i = 0; i < stacks.Count; i++)
            {
                InventoryStack stack = stacks[i];
                if (stack != null && !stack.IsEmpty)
                {
                    used++;
                }
            }

            return used;
        }

        private static bool IsSameItem(ItemDefinition a, ItemDefinition b)
        {
            return a != null && b != null && a == b;
        }
    }
}
