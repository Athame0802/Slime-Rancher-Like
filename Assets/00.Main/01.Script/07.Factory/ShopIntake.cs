using UnityEngine;

namespace SlimeRancher
{
    public sealed class ShopIntake : MonoBehaviour
    {
        [SerializeField] Transform rearPanel;
        [SerializeField] Vector3 aimOffset;
        Shop shop;
        GameObject shutter;

        public Vector3 Target => transform.TransformPoint(aimOffset);
        internal bool IsAimingIntoOpening(Transform surface) => shop.IsReady && !shop.SalesPaused && surface == rearPanel;
        internal bool Closed => shop.SalesPaused;

        void Awake() => shop = GetComponentInParent<Shop>();

        void LateUpdate()
        {
            bool closed = shop.IsReady && Closed;
            if (closed && !shutter)
            {
                var opening = GetComponent<BoxCollider>();
                shutter = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shutter.name = "Sale shutter";
                shutter.transform.SetParent(transform, false);
                shutter.transform.localPosition = opening.center + Vector3.forward * (opening.size.z / 2 + .05f);
                shutter.transform.localScale = new Vector3(opening.size.x, opening.size.y, .1f);
                shutter.GetComponent<MeshRenderer>().sharedMaterial = ShopSaleMarker.Lining;
            }
            if (shutter && shutter.activeSelf != closed) shutter.SetActive(closed);
        }

        void OnTriggerEnter(Collider other)
        {
            if (shop == null || !shop.isActiveAndEnabled) return;
            if (other.GetComponentInParent<IFieldItem>() is not MonoBehaviour actor || !actor.isActiveAndEnabled) return;
            var item = (IFieldItem)actor;
            if (!item.CanCollect || !item.IsLaunched) return;
            if (Closed)
            {
                item.Reject(transform.forward * 3f + Vector3.up);
                return;
            }
            if (!shop.TrySell(item.GetItem())) return;
            if (actor is FoodItem { LaunchedByPlayer: true } or FieldPickup { LaunchedByPlayer: true })
                GameManager.Instance.Workshop.Deliver(item.GetItem().id, sale: true);
            actor.gameObject.SetActive(false);
            Destroy(actor.gameObject);
        }
    }
}
