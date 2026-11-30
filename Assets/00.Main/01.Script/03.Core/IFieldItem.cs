using UnityEngine;

namespace SlimeRancher
{
    /// <summary>Something the player can pull toward themselves (right click) and collect.</summary>
    public interface IFieldItem
    {
        /// <summary>Inventory item produced when this object is collected.</summary>
        ItemStack GetItem();

        /// <summary>
        /// Steers the item toward the hand at the requested speed in metres per second.
        /// Returns true once it is close enough to be collected.
        /// </summary>
        bool PullTowards(Vector3 handPosition, float speed);

        Vector3 PickupCenter { get; }
        bool CanCollect { get; }
        bool IsLaunched { get; }

        /// <summary>Called when suction stops without a collection; lets the object settle.</summary>
        void CancelPull();

        /// <summary>The vacuum had no room for it: stop pulling and spit it back out with this velocity.</summary>
        void Reject(Vector3 velocity);
    }

}
