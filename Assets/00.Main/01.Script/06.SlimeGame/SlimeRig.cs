using UnityEngine;

namespace SlimeRancher
{
    public enum SlimeMotion
    {
        Idle, Wander, Farm, Mine, Smelt, Wash, Carry, Hungry, Eat, Cheer, Order
    }

    [RequireComponent(typeof(Animator))]
    public sealed class SlimeRig : MonoBehaviour
    {
        Animator animator;
        SlimeMotion current;
        bool hasPose;

        void Awake() => animator = GetComponent<Animator>();
        void OnDisable() => hasPose = false;

        public void Play(SlimeMotion motion, bool restart = false)
        {
            if (hasPose && current == motion && !restart) return;
            int state = Animator.StringToHash("Base Layer." + motion);
            if (!hasPose || restart) animator.Play(state, 0, 0f);
            else animator.CrossFadeInFixedTime(state, 0.09f, 0, 0f);
            current = motion;
            hasPose = true;
        }
    }
}
