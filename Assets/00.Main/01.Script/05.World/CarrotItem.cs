using UnityEngine;

namespace SlimeRancher
{
    // Retains the component used by the carrots already placed in the Demo scene.
    public sealed class CarrotItem : FoodItem
    {
        public static CarrotItem Create(Vector3 position) => (CarrotItem)Create(position, ItemId.Carrot);
    }
}
