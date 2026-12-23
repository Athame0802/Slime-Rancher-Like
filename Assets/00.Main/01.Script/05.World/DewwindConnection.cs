using UnityEngine;

namespace SlimeRancher
{
    [DefaultExecutionOrder(15)]
    public sealed class DewwindConnection : MonoBehaviour
    {
        [SerializeField] DewwindMeadow meadow;
        [SerializeField] PlayerController player;
        [SerializeField] Transform cliffLip;
        [SerializeField] Collider entranceLock;
        [SerializeField, Min(.5f)] float entranceHalfWidth = 3.6f;

        internal Vector3 MeadowOrigin => meadow.transform.position;
        internal Transform CliffLip => cliffLip;

        void Start()
        {
            if (cliffLip == null) return;
            var gate = new GameObject("Meadow pass gate");
            gate.transform.SetParent(cliffLip, false);
            gate.transform.localPosition = new Vector3(0f, 0f, 3.65f);
            var passGate = gate.AddComponent<RegionGate>();
            passGate.destination = ZoneType.Dewwind;
            passGate.Width = entranceHalfWidth * 2f;
        }

        void LateUpdate()
        {
            if (player == null || meadow == null) return;
            bool entranceLocked = !player.HasDoubleJump;
            if (entranceLock != null && entranceLock.enabled != entranceLocked)
                entranceLock.enabled = entranceLocked;
            Vector3 feet = cliffLip.InverseTransformPoint(player.FeetPosition);
            if (player.InDewwind)
            {
                if (feet.z < -.45f) meadow.SetVisit(player, false);
                return;
            }
            bool hasPass = GameManager.HasPass(ZoneType.Dewwind);
            if (!entranceLocked && hasPass && player.IsGrounded && feet.y >= -.14f &&
                feet.z >= .25f && feet.z <= 8.5f && Mathf.Abs(feet.x) <= entranceHalfWidth)
                meadow.SetVisit(player, true);
        }
    }
}
