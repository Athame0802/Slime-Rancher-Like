using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindRabbit : MonoBehaviour
    {
        [SerializeField] GameObject rabbit;
        [SerializeField] Transform dropPoint;
        [SerializeField, Min(1f)] float respawnSeconds = 120f;

        const float RoamRange = 4.15f;
        const float CaptureRange = 3.8f;
        Transform body;
        WildAnimalRoam roaming;
        float nextSpawn;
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
            if (player == null) return;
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
                OfferCaptureLesson(player);
        }

        internal bool CanCatch(Vector3 position) =>
            roaming != null && (position - body.position).sqrMagnitude <= CaptureRange * CaptureRange;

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
            OfferCaptureLesson(catcher);
            catcher.Tutorials.Advance(TutorialId.CaptureRabbit, 1f);
            return true;
        }

        static void OfferCaptureLesson(PlayerController catcher) =>
            catcher.Tutorials.Begin(TutorialId.CaptureRabbit, "풀귀토끼 생포", "Shift+E", "풀귀토끼를 바라보고 생포하세요.", 1f);

        void Recover(float now)
        {
            roaming = null;
            nextSpawn = now + respawnSeconds;
            body.gameObject.SetActive(false);
        }
    }
}
