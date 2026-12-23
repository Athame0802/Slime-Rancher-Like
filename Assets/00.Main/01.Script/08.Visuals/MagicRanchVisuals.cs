using UnityEngine;

namespace SlimeRancher
{
    public sealed class MagicRanchVisuals : MonoBehaviour
    {
        [SerializeField] GameObject rabbitModel;
        [SerializeField] Transform[] homes;
        [SerializeField] Transform nursery, intake, harvest, lantern;
        [SerializeField] ParticleSystem magic;
        [SerializeField] Vector3 residentSpace = new Vector3(.76f, .54f, .76f);

        Transform[] animals;
        Transform kit;
        Vector3 kitAdultScale;
        int residents;

        internal static MagicRanchVisuals Prefab =>
            Resources.Load<GameObject>("Buildings/MagicRanch")?.GetComponent<MagicRanchVisuals>();

        internal Transform Intake => intake;
        internal Transform Harvest => harvest;
        internal Vector3 LanternPosition => lantern.position;

        internal void SetResidents(int count)
        {
            animals ??= new Transform[homes.Length];
            while (residents < count)
            {
                animals[residents] = PlaceAnimal(rabbitModel, homes[residents]);
                residents++;
            }
        }

        Transform PlaceAnimal(GameObject prefab, Transform anchor)
        {
            var display = new GameObject(prefab.name).transform;
            // Imported markers supply a position. Their FBX scale does not describe the yard.
            display.SetParent(transform, false);
            display.localPosition = transform.InverseTransformPoint(anchor.position);
            var model = Instantiate(prefab, display, false).transform;

            Bounds occupied = default;
            bool hasBounds = false;
            var toDisplay = display.worldToLocalMatrix;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (!renderer.enabled || renderer is not (MeshRenderer or SkinnedMeshRenderer)) continue;
                var bounds = renderer.localBounds;
                var toLocal = toDisplay * renderer.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1f : 1f,
                        (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    var point = toLocal.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, sign));
                    if (hasBounds) occupied.Encapsulate(point);
                    else
                    {
                        occupied = new Bounds(point, Vector3.zero);
                        hasBounds = true;
                    }
                }
            }

            if (hasBounds)
            {
                Vector3 size = occupied.size;
                float scale = Mathf.Min(1f, residentSpace.x / Mathf.Max(.001f, size.x),
                    residentSpace.y / Mathf.Max(.001f, size.y), residentSpace.z / Mathf.Max(.001f, size.z));
                model.localPosition -= new Vector3(occupied.center.x, occupied.min.y, occupied.center.z);
                display.localScale = Vector3.one * scale;
            }
            return display;
        }

        internal void UpdateHusbandry(float progress, bool working, float now)
        {
            if (working && !magic.isEmitting) magic.Play();
            else if (!working && magic.isEmitting) magic.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            for (int i = 0; i < residents; i++)
            {
                float beat = Mathf.Repeat(now * .58f + .37f * i, 1f);
                float hop = Mathf.Sin(Mathf.Clamp01(beat * 2.6f) * Mathf.PI) * .20f;
                Vector3 home = transform.InverseTransformPoint(homes[i].position);
                animals[i].localPosition = home +
                    new Vector3(Mathf.Sin(now * .75f + i) * .26f, hop, Mathf.Cos(now * .8f + i) * .31f);
                animals[i].localRotation = Quaternion.Euler(0f, Mathf.Sin(now + i * .72f) * 24f, 0f);
            }

            bool growing = residents > 0 && progress > .03f;
            if (growing && kit == null)
            {
                kit = PlaceAnimal(rabbitModel, nursery);
                kitAdultScale = kit.localScale;
            }
            if (kit == null) return;
            if (kit.gameObject.activeSelf != growing) kit.gameObject.SetActive(growing);
            if (growing) kit.localScale = kitAdultScale * Mathf.Lerp(.30f, .80f, progress);
        }
    }
}
