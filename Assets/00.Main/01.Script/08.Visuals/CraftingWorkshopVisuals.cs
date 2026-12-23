using UnityEngine;

namespace SlimeRancher
{
    public sealed class CraftingWorkshopVisuals : MonoBehaviour
    {
        [SerializeField] Transform intake, harvest;
        [SerializeField] Transform[] assemblyOrder;

        internal static CraftingWorkshopVisuals Prefab =>
            Resources.Load<GameObject>("Buildings/CraftingWorkshop")?.GetComponent<CraftingWorkshopVisuals>();

        internal Transform Intake => intake;
        internal Transform Harvest => harvest;
        internal Transform[] AssemblyOrder => assemblyOrder;
    }
}
