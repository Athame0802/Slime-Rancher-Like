using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class BuildingAssembly : MonoBehaviour
    {
        sealed class Part
        {
            internal Transform Transform;
            internal Vector3 Position, Scale, Foot, Approach, Rebound;
            internal Quaternion Rotation;
            internal float Start, Travel, Tilt, Width;
            internal int SortOrder;
            internal bool Landed, Settled;
        }

        readonly List<Part> parts = new List<Part>();
        ParticleSystem dust;
        float elapsed, finishTime;
        bool initialized, complete;
        const float Settle = 0.26f;

        internal static void Request(GameObject building) => building.AddComponent<BuildingAssembly>();
        internal static bool IsRunning(Component building)
        {
            var animation = building.GetComponent<BuildingAssembly>();
            return animation != null && !animation.complete;
        }

        internal static float Progress(Component building)
        {
            var animation = building.GetComponent<BuildingAssembly>();
            return animation != null && animation.finishTime > 0f
                ? Mathf.Clamp01(animation.elapsed / animation.finishTime) : 0f;
        }

        internal static void ApplyIfRequested(Component building, Transform[] order = null)
        {
            var assembly = building.GetComponent<BuildingAssembly>();
            if (assembly != null) assembly.Collect(order);
        }

        void Collect(Transform[] sequence)
        {
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.enabled) continue;
                var part = renderer.transform;
                var bounds = renderer.bounds;
                string name = renderer.name.ToLowerInvariant();
                Vector3 anchor = transform.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
                int order = Mathf.RoundToInt(anchor.y * 40f);
                if (name.Contains("foundation") || name.Contains("plinth") || name.Contains("footing")) order -= 180;
                if (name.Contains("fabric") || name.Contains("canopy panel") || name.Contains("sign") ||
                    name.Contains("towel") || name.Contains("lid slat")) order += 150;
                if (sequence != null)
                {
                    int index = System.Array.IndexOf(sequence, part);
                    order = index >= 0 ? index : sequence.Length + 1024 + order;
                }
                parts.Add(new Part
                {
                    Transform = part,
                    Position = part.localPosition,
                    Rotation = part.localRotation,
                    Scale = part.localScale,
                    Foot = anchor,
                    Width = Mathf.Max(bounds.size.x, bounds.size.z),
                    SortOrder = order
                });
            }
            parts.Sort((a, b) =>
            {
                int order = a.SortOrder.CompareTo(b.SortOrder);
                return order != 0 ? order : a.Foot.x.CompareTo(b.Foot.x);
            });

            float duration = Mathf.Clamp(2.45f + parts.Count * 0.034f, 2.75f, 5.35f);
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                float seed = (i + 1) * 2.39996f;
                float weight = Mathf.Clamp01(part.Width / 2.5f);
                part.Start = i * duration / Mathf.Max(1, parts.Count - 1);
                part.Travel = 0.34f + 0.23f * weight + 0.04f * Mathf.Cos(seed);
                finishTime = Mathf.Max(finishTime, part.Start + part.Travel + Settle);
                part.Tilt = Mathf.Cos(seed) * Mathf.Lerp(18f, 6f, weight);
                Vector3 offset = new Vector3(Mathf.Sin(seed) * (0.40f - weight * 0.18f),
                    Mathf.Lerp(1.44f, 2.80f, weight), Mathf.Cos(seed) * 0.39f);
                var toParent = part.Transform.parent.worldToLocalMatrix * transform.localToWorldMatrix;
                part.Approach = toParent.MultiplyVector(offset);
                // The rebound distance is in building units even when the mesh parent has an FBX scale.
                part.Rebound = toParent.MultiplyVector(offset.normalized * 0.16f);
            }
            // Capture every pose before removing any of the renderers from view.
            foreach (var part in parts) part.Transform.gameObject.SetActive(false);

            float spread = 2.8f;
            foreach (var part in parts) spread = Mathf.Max(spread, Mathf.Abs(part.Foot.x) + 0.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                var guard = WorkshopAssets.Place("ConstructionGuard", transform, new Vector3(side * spread, 0f, 2.63f));
                if (guard != null) guards.Add(guard.gameObject);
            }
            dust = ConstructionDust.Create(transform);
            initialized = true;
        }

        readonly List<GameObject> guards = new List<GameObject>(2);

        void Update()
        {
            if (!initialized || complete) return;
            elapsed += Time.deltaTime;
            complete = true;
            foreach (var part in parts)
            {
                if (part.Settled || part.Transform == null) continue;
                float age = elapsed - part.Start;
                if (age >= part.Travel + Settle)
                {
                    Restore(part);
                    Land(part);
                    part.Settled = true;
                    continue;
                }

                complete = false;
                if (age < 0f) continue;
                if (age < part.Travel)
                {
                    float t = age / part.Travel;
                    float remaining = 1f - t * t;
                    Quaternion rotation = part.Rotation *
                        Quaternion.Euler(8f * remaining, part.Tilt * 0.65f * remaining, part.Tilt * remaining);
                    part.Transform.SetLocalPositionAndRotation(part.Position + part.Approach * remaining, rotation);
                    if (!part.Transform.gameObject.activeSelf) part.Transform.gameObject.SetActive(true);
                    continue;
                }

                Land(part);

                float settle = (age - part.Travel) / Settle;
                float rebound = Mathf.Sin(settle * Mathf.PI * 2.3f) * (1f - settle) * (1f - settle);
                part.Transform.SetLocalPositionAndRotation(part.Position + part.Rebound * Mathf.Max(0f, rebound),
                    part.Rotation * Quaternion.Euler(0f, 0f, rebound * part.Tilt * 0.26f));
                part.Transform.localScale = Vector3.Scale(part.Scale,
                    new Vector3(1f + (1f - settle) * 0.028f, 1f - (1f - settle) * 0.065f, 1f + (1f - settle) * 0.028f));
                if (!part.Transform.gameObject.activeSelf) part.Transform.gameObject.SetActive(true);
            }
            if (complete)
            {
                GameManager.PlayWorldSound(GameSound.ConstructionComplete, transform.position, .76f);
                Destroy(this);
            }
        }

        void Land(Part part)
        {
            if (part.Landed) return;
            part.Landed = true;
            if (part.Width <= 0.28f) return;
            Vector3 position = transform.TransformPoint(part.Foot);
            ConstructionDust.Emit(dust, position, Mathf.Min(1.45f, part.Width * 0.42f));
            GameAudio.PlayConstructionImpact(position, Mathf.InverseLerp(.28f, 2.5f, part.Width));
        }

        static void Restore(Part part)
        {
            part.Transform.SetLocalPositionAndRotation(part.Position, part.Rotation);
            part.Transform.localScale = part.Scale;
            part.Transform.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            foreach (var part in parts)
                if (part.Transform != null) Restore(part);
            foreach (var guard in guards)
                if (guard != null) Destroy(guard);
            if (dust != null) Destroy(dust.gameObject, complete ? ConstructionDust.Lifetime : 0f);
        }
    }
}
