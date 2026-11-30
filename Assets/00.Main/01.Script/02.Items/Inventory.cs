using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    /// <summary>
    /// A 4-slot inventory. This is the single source of truth for what the player holds:
    /// suction collects into these slots, and the selected slot is what gets ejected/used.
    /// </summary>
    [Serializable]
    public sealed class Inventory
    {
        public const int SlotCount = 4;

        // Each entry retains one item's payload. The top slime is the next one ejected.
        readonly Stack<ItemStack>[] slots = new Stack<ItemStack>[SlotCount];
        int selected;

        public Inventory()
        {
            for (int i = 0; i < SlotCount; i++) slots[i] = new Stack<ItemStack>();
        }

        public event Action Changed;
        public event Action<int> SelectionChanged;

        public int Selected
        {
            get { return selected; }
            private set
            {
                if (selected == value) return;
                selected = value;
                SelectionChanged?.Invoke(selected);
            }
        }

        public ItemStack this[int index]
        {
            get
            {
                if (index < 0 || index >= SlotCount || slots[index].Count == 0) return ItemStack.None;
                var top = slots[index].Peek();
                top.count = slots[index].Count;
                return top;
            }
        }

        public ItemStack SelectedItem => this[selected];
        public bool SelectedEmpty => SelectedItem.Empty;

        public void Select(int index)
        {
            index = ((index % SlotCount) + SlotCount) % SlotCount;
            Selected = index;
        }

        public void SelectDelta(int delta) { Select(selected + delta); }

        public bool CanAdd(ItemStack item)
        {
            if (item.Empty) return false;
            int remaining = item.count;
            int limit = ItemCatalog.MaxStack(item.id);
            foreach (var slot in slots)
            {
                if (slot.Count == 0 || slot.Peek().CanStackWith(item))
                    remaining -= limit - slot.Count;
                if (remaining <= 0) return true;
            }
            return false;
        }

        /// <summary>Adds to a compatible slot. Returns false when there is no room.</summary>
        public bool Add(ItemStack item)
        {
            if (!CanAdd(item)) return false;
            int remaining = item.count;
            item.count = 1;
            foreach (var slot in slots)
                if (slot.Count > 0 && slot.Peek().CanStackWith(item)) Fill(slot, item, ref remaining);
            foreach (var slot in slots)
                if (slot.Count == 0) Fill(slot, item, ref remaining);
            Changed?.Invoke();
            return true;
        }

        static void Fill(Stack<ItemStack> slot, ItemStack unit, ref int remaining)
        {
            int added = Mathf.Min(remaining, ItemCatalog.MaxStack(unit.id) - slot.Count);
            for (int i = 0; i < added; i++) slot.Push(unit);
            remaining -= added;
        }

        /// <summary>Removes the given amount from the selected slot. Returns false if it does not contain enough.</summary>
        public bool TryTake(ItemId itemId, int amount = 1)
        {
            var slot = slots[selected];
            if (amount <= 0 || slot.Count < amount || slot.Peek().id != itemId) return false;
            for (int i = 0; i < amount; i++) slot.Pop();
            Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            foreach (var slot in slots) slot.Clear();
            Changed?.Invoke();
        }
    }
}
