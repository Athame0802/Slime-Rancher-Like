using UnityEngine;

namespace SlimeRancher
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class HeatVent : MonoBehaviour
    {
        void Awake()
        {
            var volume = GetComponent<SphereCollider>();
            volume.radius = 2f;
            volume.center = Vector3.up * 0.35f;
            volume.isTrigger = true;
        }

        void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out PlayerController player))
                player.TakeDamage(23f * Time.fixedDeltaTime);
        }
    }
}
