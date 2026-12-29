using UnityEngine;

namespace SlimeRancher
{
    internal sealed class PartyStation : MonoBehaviour
    {
        internal bool IsPantry { get; set; }
        internal string Title => IsPantry ? "음식 보관함" : "회전 식탁 작업대";
    }
}
