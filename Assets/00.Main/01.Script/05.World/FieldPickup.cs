using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class FieldPickup : MonoBehaviour, IFieldItem
    {
        Rigidbody motor;
        ItemStack stack;
        Vector3 hand;
        float pullSpeed;
        bool pulling;
        public Vector3 PickupCenter => transform.position;
        public bool CanCollect => isActiveAndEnabled;
        public bool IsLaunched { get; private set; }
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

        void FixedUpdate()
        {
            if (pulling)
                motor.linearVelocity = Vector3.MoveTowards(motor.linearVelocity,
                    Vector3.ClampMagnitude((hand - PickupCenter) / Time.fixedDeltaTime, pullSpeed),
                    45f * Time.fixedDeltaTime);
            if (transform.position.y < -20f) Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (pulling || !CanCollect) return;
            collision.collider.GetComponentInParent<StockPoint>()?.TryReceive(this);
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
                FoodItem.Create(position, item.id).Launch(velocity);
                return;
            }
            var go = new GameObject(ItemCatalog.DisplayName(item));
            go.transform.position = position;
            var pickup = go.AddComponent<FieldPickup>();
            pickup.stack = item;
            pickup.IsLaunched = velocity.sqrMagnitude > 0.01f;
            MakeVisual(item.id, go.transform);
            pickup.motor.linearVelocity = velocity;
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
                _ => id.ToString()
            };
            return WorkshopAssets.Place(model, parent).gameObject;
        }
    }
}
