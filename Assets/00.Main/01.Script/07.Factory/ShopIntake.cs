using UnityEngine;

namespace SlimeRancher
{
    public sealed class ShopIntake : MonoBehaviour
    {
        [SerializeField] Transform rearPanel;
        [SerializeField] Vector3 aimOffset;
        Shop shop;

        public Vector3 Target => transform.TransformPoint(aimOffset);
        internal bool IsAimingIntoOpening(Transform surface) => shop.IsReady && surface == rearPanel;

        void Awake() => shop = GetComponentInParent<Shop>();

        void OnTriggerEnter(Collider other)
        {
            if (shop == null || !shop.isActiveAndEnabled) return;
            if (other.GetComponentInParent<IFieldItem>() is not MonoBehaviour actor || !actor.isActiveAndEnabled) return;
            var item = (IFieldItem)actor;
            if (!item.CanCollect || !item.IsLaunched || !shop.TrySell(item.GetItem())) return;
            if (actor is FoodItem { LaunchedByPlayer: true } or FieldPickup { LaunchedByPlayer: true })
                GameManager.Instance.Workshop.Deliver(item.GetItem().id, sale: true);
            actor.gameObject.SetActive(false);
            Destroy(actor.gameObject);
        }
    }
}
