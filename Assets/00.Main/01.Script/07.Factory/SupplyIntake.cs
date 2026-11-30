using UnityEngine;

namespace SlimeRancher
{
    internal sealed class SupplyIntake : MonoBehaviour
    {
        SupplyDepot depot;
        void Awake() => depot = GetComponentInParent<SupplyDepot>();

        void OnTriggerEnter(Collider other)
        {
            if (depot == null) depot = GetComponentInParent<SupplyDepot>();
            if (depot != null && other.TryGetComponent(out FoodItem food)) depot.TryReceive(food);
        }
    }
}
