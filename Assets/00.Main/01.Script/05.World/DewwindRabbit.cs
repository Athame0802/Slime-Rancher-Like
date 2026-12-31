using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindRabbit : MonoBehaviour
    {
        [SerializeField] GameObject rabbit;
        [SerializeField] Transform dropPoint;

        const float RoamRange = 4.15f;
        const float CaptureRange = 3.8f;
        Transform body;
        WildAnimalRoam roaming;
        float nextSpawn;
        string key;
        float Age => (float)(GameManager.Instance.WorldSeconds - GameManager.Instance.WildStarts[key]);
        PlayerController player;

        void Awake()
        {
            body = new GameObject("Rabbit movement").transform;
            body.SetParent(transform, false);
            body.position = rabbit.transform.position;
            rabbit.transform.SetParent(body, true);
            // The meadow rabbit model faces along its original local X axis.
            rabbit.transform.localRotation = Quaternion.Euler(0f, -90f, 0f) * rabbit.transform.localRotation;
            var interaction = GetComponentInChildren<DewwindInteraction>(true).transform;
            Vector3 center = interaction.position - body.position;
            interaction.SetParent(body, true);
            interaction.localPosition = Quaternion.Euler(0f, -90f, 0f) * center;
            body.gameObject.SetActive(false);
        }

        void Update()
        {
            if (player == null) player = FindAnyObjectByType<PlayerController>();
            if (player == null || !GameManager.Instance || GameManager.Instance.IsRestoring) return;
            if (key == null)
            {
                var p = dropPoint.position;
                key = System.FormattableString.Invariant($"rabbit:{p.x:F3}:{p.y:F3}:{p.z:F3}");
                GameManager.Instance.WildStarts.TryAdd(key, GameManager.Instance.WorldSeconds - FoodItem.WildGrowth);
            }
            if (Age < 0) return;
            body.localScale = Vector3.one * Mathf.SmoothStep(.36f, 1, Age/FoodItem.WildGrowth);
            if (roaming == null)
            {
                if (Time.time < nextSpawn) return;
                nextSpawn = Time.time + .45f;
                if (!WildAnimalRoam.TrySpawn(player.ViewCamera, dropPoint.position, RoamRange, out var start)) return;
                roaming = new WildAnimalRoam(dropPoint.position, RoamRange, 1.8f, .13f, start);
                roaming.Advance(0f, out Vector3 position, out Quaternion rotation);
                body.SetPositionAndRotation(position, rotation);
                body.gameObject.SetActive(true);
            }
            else
            {
                roaming.Advance(Time.deltaTime, out Vector3 position, out Quaternion rotation);
                body.SetPositionAndRotation(position, rotation);
            }

            if (CanCatch(player.transform.position) && player.AimTarget != null &&
                player.AimTarget.GetComponentInParent<DewwindRabbit>() == this)
                player.Tutorials.OfferCapture();
        }

        internal bool CanCatch(Vector3 position) =>
            roaming != null && Age >= FoodItem.WildGrowth && (position - body.position).sqrMagnitude <= CaptureRange * CaptureRange;

        internal bool TryCatch(Vector3 position, float now)
        {
            if (!CanCatch(position)) return false;
            var food = FoodItem.Create(body.position + Vector3.up * .055f, ItemId.FieldRabbitMeat);
            food.transform.SetParent(transform, true);
            Recover(now);
            return true;
        }

        internal bool TryCaptureAlive(PlayerController catcher)
        {
            if (!CanCatch(catcher.transform.position) ||
                !catcher.Inventory.Add(new ItemStack(ItemId.LiveFieldRabbit, 1))) return false;
            Recover(Time.time);
            catcher.Tutorials.CompleteCapture();
            return true;
        }

        void Recover(float now)
        {
            roaming = null;
            GameManager.Instance.WildStarts[key] = GameManager.Instance.WorldSeconds + FoodItem.WildDelay;
            nextSpawn = now;
            body.gameObject.SetActive(false);
        }
    }
}
