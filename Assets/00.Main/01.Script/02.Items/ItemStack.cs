using System;
using UnityEngine;

namespace SlimeRancher
{
    /// <summary>Contents of a single inventory slot.</summary>
    [Serializable]
    public struct ItemStack
    {
        public ItemId id;
        public int count;
        public SlimeKind slimeKind;
        public Color slimeColor;
        public float fullness;
        [SerializeField] internal bool playerHarvested;

        public ItemStack(ItemId itemId, int amount)
        {
            id = itemId;
            count = amount;
            slimeKind = SlimeKind.Pink;
            slimeColor = ItemCatalog.IconColor(itemId);
            fullness = 80f;
            playerHarvested = false;
        }

        public bool Empty => id == ItemId.None || count <= 0;

        public bool Contains(ItemId itemId) => id == itemId && count > 0;

        public bool CanStackWith(ItemStack other) =>
            id == other.id && (id != ItemId.Slime || slimeKind == other.slimeKind);

        public static ItemStack None => new ItemStack(ItemId.None, 0);
    }
}
