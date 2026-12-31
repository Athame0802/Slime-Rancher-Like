using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class FieldPickup : MonoBehaviour, IFieldItem
    {
        Rigidbody motor;
        ItemStack stack;
        Vector3 hand;
        float pullSpeed, collectAfter;
        bool pulling;
        internal Shop DeliveryShop { get; private set; }
        float sellAt;
        internal float SaleDelay => Mathf.Max(0f, sellAt - Time.time);
        byte impactContacts;
        public Vector3 PickupCenter => transform.position;
        public bool CanCollect => isActiveAndEnabled && Time.time >= collectAfter;
        public bool IsLaunched { get; private set; }
        internal bool LaunchedByPlayer { get; set; }
        public ItemStack GetItem() => stack;

        void Awake()
        {
            motor = GetComponent<Rigidbody>();
            motor.mass = 0.3f;
            motor.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            GetComponent<SphereCollider>().radius = 0.24f;
        }

        public bool PullTowards(Vector3 target, float speed)
        {
            IsLaunched = false;
            DeliveryShop = null;
            pulling = true;
            hand = target;
            pullSpeed = speed;
            return (PickupCenter - hand).sqrMagnitude <= 0.25f;
        }

        public void CancelPull() => pulling = false;

        public void Reject(Vector3 velocity)
        {
            pulling = false;
            IsLaunched = false;
            motor.linearVelocity = velocity;
        }

        // The intake normally consumes this object first. Settle missed throws here.
        bool TrySettleDelivery()
        {
            if (!DeliveryShop || !DeliveryShop.isActiveAndEnabled || !isActiveAndEnabled) return false;
            if (Time.time < sellAt && transform.position.y >= -20f) return false;
            if (!DeliveryShop.TrySell(stack)) return false;
            DeliveryShop = null;
            return true;
        }

        void FixedUpdate()
        {
            if (TrySettleDelivery())
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            if (pulling)
                motor.linearVelocity = Vector3.MoveTowards(motor.linearVelocity,
                    Vector3.ClampMagnitude((hand - PickupCenter) / Time.fixedDeltaTime, pullSpeed),
                    45f * Time.fixedDeltaTime);
            if (transform.position.y < -20f) Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (pulling || !CanCollect) return;
            if (collision.collider.GetComponentInParent<StockPoint>() is StockPoint point && point.TryReceive(this)) return;
            if (IsLaunched)
                GameAudio.PlayThrownImpact(collision, stack.id is not (ItemId.Laundry or ItemId.CleanLaundry), ref impactContacts);
        }

        public static void Drop(ItemStack item, Vector3 position, Vector3 velocity)
        {
            if (item.Empty) return;
            int count = item.count;
            item.count = 1;
            for (int i = 0; i < count; i++)
                DropUnit(item, position, velocity);
        }

        static void DropUnit(ItemStack item, Vector3 position, Vector3 velocity)
        {
            if (ItemCatalog.IsFood(item.id))
            {
                FoodItem.Create(position, item).Launch(velocity);
                return;
            }
            DropSaleBundle(item, position, velocity);
        }

        internal static void DropLoose(ItemStack item, Vector3 position, Vector3 velocity)
        {
            if (ItemCatalog.IsFood(item.id) && item.count == 1)
            {
                FoodItem.Create(position, item).Reject(velocity);
                return;
            }
            var pickup = DropSaleBundle(item, position, velocity);
            pickup.IsLaunched = false;
            pickup.collectAfter = Time.time + .35f;
        }

        internal static void DropDelivery(Shop shop, ItemStack item, Vector3 position, Vector3 velocity,
            float delay = 3f)
        {
            var pickup = DropSaleBundle(item, position, velocity);
            pickup.DeliveryShop = shop;
            pickup.sellAt = Time.time + delay;
        }

        internal static FieldPickup DropSaleBundle(ItemStack item, Vector3 position, Vector3 velocity)
        {
            var go = new GameObject(ItemCatalog.DisplayName(item));
            go.transform.position = position;
            var pickup = go.AddComponent<FieldPickup>();
            pickup.stack = item;
            pickup.IsLaunched = velocity.sqrMagnitude > 0.01f;
            var model = MakeVisual(item, go.transform);
            if (item.count > 1)
            {
                model.transform.localScale *= .72f;
                model.transform.localPosition += new Vector3(-.085f, .028f, 0f);
                var second = MakeVisual(item, go.transform).transform;
                second.localScale *= .72f;
                second.localPosition += new Vector3(.090f, -.019f, .035f);
            }
            pickup.motor.linearVelocity = velocity;
            return pickup;
        }

        public static GameObject MakeVisual(ItemId id, Transform parent)
            => MakeVisual(new ItemStack(id, 1), parent);

        public static GameObject MakeVisual(ItemStack item, Transform parent)
        {
            ItemId id = item.id;
            if (ItemCatalog.IsFood(id))
            {
                var food = new GameObject(ItemCatalog.DisplayName(id));
                food.transform.SetParent(parent, false);
                FoodItem.MakeVisual(food.transform, id);
                return food;
            }
            if (id == ItemId.Slime) return WorkshopAssets.DisplaySlime(parent, item);
            string model = id switch
            {
                ItemId.Laundry => "LaundryCloth",
                ItemId.CleanLaundry => "CleanLaundryCloth",
                var animal when ItemCatalog.AnimalModel(animal) != null => ItemCatalog.AnimalModel(animal),
                _ => id.ToString()
            };
            var visual = WorkshopAssets.Place(model, parent);
            if (ItemCatalog.AnimalModel(id) != null && visual != null)
            {
                visual.localPosition = Vector3.down * .22f;
                visual.localScale = Vector3.one * .64f;
            }
            if (visual != null) return visual.gameObject;
            var fallback = new GameObject(model, typeof(SpriteRenderer));
            fallback.transform.SetParent(parent, false);
            var sprite = fallback.GetComponent<SpriteRenderer>();
            sprite.sprite = HudController.SpriteFor(HudController.ItemIcon(item));
            fallback.transform.localScale = Vector3.one * .25f;
            return fallback;
        }
    }
}
