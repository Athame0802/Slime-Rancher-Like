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
        public const int MaximumSlots = 5;

        // Each entry retains one item's payload. The top slime is the next one ejected.
        readonly List<Stack<ItemStack>> slots = new(MaximumSlots);
        int selected;

        public Inventory()
        {
            for (int i = 0; i < SlotCount; i++) slots.Add(new Stack<ItemStack>());
        }
        public int Count => slots.Count;

        internal void Expand()
        {
            if (Count == MaximumSlots) return;
            slots.Add(new Stack<ItemStack>());
            Changed?.Invoke();
        }

        public event Action Changed;
        public event Action<int> SelectionChanged;
        internal event Action<ItemStack> ItemAdded;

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
                if (index < 0 || index >= Count || slots[index].Count == 0) return ItemStack.None;
                var top = slots[index].Peek();
                top.count = slots[index].Count;
                return top;
            }
        }

        public ItemStack SelectedItem => this[selected];
        public bool SelectedEmpty => SelectedItem.Empty;

        public void Select(int index)
        {
            index = ((index % Count) + Count) % Count;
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
            var unit = item;
            unit.count = 1;
            foreach (var slot in slots)
                if (slot.Count > 0 && slot.Peek().CanStackWith(unit)) Fill(slot, unit, ref remaining);
            foreach (var slot in slots)
                if (slot.Count == 0) Fill(slot, unit, ref remaining);
            Changed?.Invoke();
            ItemAdded?.Invoke(item);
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

        internal int CountOf(ItemId id)
        {
            int total = 0;
            foreach (var slot in slots)
                if (slot.Count > 0 && slot.Peek().id == id) total += slot.Count;
            return total;
        }

        internal bool Has(ItemId id) => slots.Exists(slot => slot.Count > 0 && slot.Peek().id == id);

        internal bool Take(ItemId id)
        {
            foreach (var slot in slots)
            {
                if (slot.Count == 0 || slot.Peek().id != id) continue;
                slot.Pop();
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        public void Clear()
        {
            foreach (var slot in slots) slot.Clear();
            Changed?.Invoke();
        }

        internal InventorySlotSave[] CaptureSave()
        {
            var saved = new InventorySlotSave[Count];
            for (int i = 0; i < saved.Length; i++)
                saved[i] = new InventorySlotSave { items = slots[i].ToArray() };
            return saved;
        }

        internal void RestoreSave(InventorySlotSave[] saved, int activeSlot)
        {
            slots.Clear();
            foreach (var slot in saved)
            {
                var items = new Stack<ItemStack>(slot.items.Length);
                // Stack.ToArray stores the top first. Push from the bottom to preserve individual slime payloads.
                for (int i = slot.items.Length - 1; i >= 0; i--) items.Push(slot.items[i]);
                slots.Add(items);
            }
            Selected = activeSlot;
            Changed?.Invoke();
        }
    }
}
