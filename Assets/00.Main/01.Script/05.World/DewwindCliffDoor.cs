using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindCliffDoor : MonoBehaviour
    {
        [SerializeField] Transform leftSlab, rightSlab, handle;
        [SerializeField] BoxCollider entrance, chamber;
        [SerializeField] Light chamberLight;
        [SerializeField] Material sunbeamMaterial;
        [SerializeField] Transform sunbeamTarget;

        const float SecondsToOpen = 1.35f;
        const float SlabTravel = 1.47f;
        const float SlabRecess = .48f;
        readonly Collider[] chamberHits = new Collider[16];
        Vector3 leftClosed, rightClosed;
        Quaternion handleClosed;
        bool opening;
        float progress, lightIntensity;
        DewwindSunbeam sunbeam;

        internal bool IsOpen => progress >= 1f;
        internal bool IsClosed => progress <= 0f && !opening;

        void Awake()
        {
            leftClosed = transform.InverseTransformPoint(leftSlab.position);
            rightClosed = transform.InverseTransformPoint(rightSlab.position);
            handleClosed = Quaternion.Inverse(transform.rotation) * handle.rotation;
            lightIntensity = chamberLight.intensity;
            if (sunbeamMaterial != null && sunbeamTarget != null)
                sunbeam = new DewwindSunbeam(chamberLight, sunbeamTarget, sunbeamMaterial);
            ApplyPose();
        }

        void OnDestroy() => sunbeam?.Dispose();

        internal void Open()
        {
            if (opening) return;
            opening = true;
            GameManager.PlayWorldSound(GameSound.Gate, handle.position, .70f);
        }

        internal bool TryClose()
        {
            if (ChamberOccupied()) return false;
            opening = false;
            return true;
        }

        void Update() => Advance(Time.deltaTime);

        internal void Advance(float seconds)
        {
            float target = opening ? 1f : 0f;
            if (progress == target || !opening && ChamberOccupied()) return;
            progress = Mathf.MoveTowards(progress, target, seconds / SecondsToOpen);
            ApplyPose();
        }

        bool ChamberOccupied()
        {
            Vector3 center = chamber.transform.TransformPoint(chamber.center);
            Vector3 halfSize = Vector3.Scale(chamber.size * .5f, chamber.transform.lossyScale);
            int count = Physics.OverlapBoxNonAlloc(center, halfSize, chamberHits, chamber.transform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (chamberHits[i] is CharacterController) return true;
            return count == chamberHits.Length;
        }

        void ApplyPose()
        {
            float amount = Mathf.SmoothStep(0f, 1f, progress);
            Vector3 travel = Vector3.forward * (SlabTravel * amount);
            Vector3 recess = Vector3.left * (SlabRecess * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, progress * 3f)));
            leftSlab.position = transform.TransformPoint(leftClosed - travel + recess);
            rightSlab.position = transform.TransformPoint(rightClosed + travel + recess);
            handle.rotation = transform.rotation * Quaternion.AngleAxis(-64f * amount, Vector3.forward) * handleClosed;
            entrance.enabled = !IsOpen;
            chamberLight.enabled = amount > 0f;
            chamberLight.intensity = lightIntensity * amount;
            sunbeam?.SetReveal(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.22f, .95f, amount)));
        }
    }
}
