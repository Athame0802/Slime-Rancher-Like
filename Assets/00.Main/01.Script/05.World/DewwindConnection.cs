using UnityEngine;

namespace SlimeRancher
{
    [DefaultExecutionOrder(15)]
    public sealed class DewwindConnection : MonoBehaviour
    {
        [SerializeField] DewwindMeadow meadow;
        [SerializeField] PlayerController player;
        [SerializeField] Transform cliffLip;
        [SerializeField] Collider[] entranceLocks;
        [SerializeField, Min(.5f)] float entranceHalfWidth = 3.6f;

        internal Vector3 MeadowOrigin => meadow.transform.position;
        internal Transform CliffLip => cliffLip;
        private bool entranceLockedAlready = true;

        void LateUpdate()
        {
            if (player == null || meadow == null) return;
            bool entranceLocked = !player.HasDoubleJump;
            if (entranceLocks != null && entranceLockedAlready != entranceLocked)
                foreach (Collider entranceLock in entranceLocks)
                    entranceLock.enabled = entranceLocked;
            if (player.IsRecovering) return;
            Vector3 feet = cliffLip.InverseTransformPoint(player.FeetPosition);
            if (player.InDewwind)
            {
                if (feet.z < -.45f) meadow.SetVisit(player, false);
                return;
            }
            if (!entranceLocked && player.IsGrounded && feet.y >= -.14f &&
                feet.z >= .25f && feet.z <= 8.5f && Mathf.Abs(feet.x) <= entranceHalfWidth)
                meadow.SetVisit(player, true);
        }
    }
}
