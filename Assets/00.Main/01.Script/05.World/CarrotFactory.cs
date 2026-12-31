using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    public sealed class CarrotFactory : MonoBehaviour
    {
        const float SurfaceLift = 0.047f;

        public SpawnArea area;
        public int maxCount = 32;
        [Min(0.5f)] public float interval = 10f;
        [Min(1f)] public float growthSeconds = 30f;

        sealed class Crop
        {
            internal string key;
            internal Vector3 position;
            internal FoodItem plant;
            internal ItemId item;
            internal float yaw, phase;
        }

        readonly List<Crop> crops = new List<Crop>();
        readonly List<(Mesh mesh, Vector3 center, Vector2 radii)> beds = new();
        Mesh soil;
        Vector3 bedCenter;
        Vector2 bedRadii;

        internal bool Covers(Vector3 position)
        {
            foreach (var bed in beds)
                if (Inside(position, bed.center, bed.radii)) return true;
            return false;
        }

        static bool Inside(Vector3 position, Vector3 bedCenter, Vector2 bedRadii)
        {
            Vector3 offset = position - bedCenter;
            float x = Mathf.Sign(offset.x) * Mathf.Pow(Mathf.Abs(offset.x) / bedRadii.x, 1f / 0.66f);
            float z = Mathf.Sign(offset.z) * Mathf.Pow(Mathf.Abs(offset.z) / bedRadii.y, 1f / 0.66f);
            float edge = Mathf.Pow(EdgeVariation(Mathf.Atan2(z, x)) + 0.024f, 1f / 0.66f);
            return x * x + z * z < edge * edge;
        }

        static float EdgeVariation(float angle) => 1f + 0.047f * Mathf.Sin(angle * 5f + 0.4f) +
            0.043f * Mathf.Cos(angle * 9f + 0.7f) + 0.024f * Mathf.Sin(angle * 14f);

        void Start()
        {
            if (area == null || maxCount < 1) return;
            int count = Mathf.Min(maxCount, 36);
            var space = area.halfSize;
            var origin = area.transform.TransformPoint(area.center);
            // Each contiguous group shares one loam mesh, but each plant owns its timer.
            Vector2[] patches = { new(2,2), new(-4,3), new(5,-3), new(-2,-4), new(0,6) };
            for (int g = 0; g < patches.Length; ++g)
            {
                var footprint = new Bounds();
                int n = 0;
                for (int i = g; i < count; i += patches.Length)
                {
                    int slot = i / patches.Length;
                    float phase = i * 2.39996f;
                    Vector3 p = origin + new Vector3(
                        patches[g].x * space.x / 10 + (slot%3-1)*1.08f + Mathf.Sin(phase)*.09f,
                        0, patches[g].y * space.z / 10 + slot/3 - .7f);
                    if (!SlimeNavigation.TryStand(p,.33f,.72f,out p)) continue;
                    if (n++ == 0) footprint = new Bounds(p,Vector3.zero);
                    else footprint.Encapsulate(p);
                    var crop = new Crop {
                        key = $"starter:{gameObject.name}:{i}",
                        position = p + Vector3.up * SurfaceLift,
                        item = g == 3 ? ItemId.Turnip : ItemId.Carrot,
                        yaw = Mathf.Sin(phase * .63f)*32, phase = i%9/8f
                    };
                    crops.Add(crop);
                }
                if (n > 0) MakeBed(footprint, 1f);
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (!gm || gm.IsRestoring) return;
            foreach (var crop in crops)
            {
                if (crop.plant && crop.plant.IsPlanted) continue;
                if (!gm.WildStarts.TryGetValue(crop.key, out double start))
                    gm.WildStarts[crop.key] = start = gm.WorldSeconds -
                        FoodItem.WildGrowth * (crop.phase < .4f ? 1f : crop.phase);
                float age = (float)(gm.WorldSeconds - start);
                if (age < 0) continue;
                crop.plant = FoodItem.Create(crop.position, crop.item);
                crop.plant.transform.SetParent(transform, true);
                crop.plant.Grow(crop.position, Quaternion.Euler(0f, crop.yaw, 0f), FoodItem.Attachment.Soil,
                    Time.time - age, FoodItem.WildGrowth, Mathf.Lerp(27f,43f,crop.phase));
                crop.plant.TrackSource(crop.key, age);
            }
        }

        void MakeBed(Bounds footprint, float spacing)
        {
            const int sectors = 92, rings = 9;
            var points = new Vector3[sectors * rings + 1];
            var triangles = new List<int>(sectors * (6 * rings - 3));
            bedRadii = new Vector2(footprint.extents.x + 0.87f, footprint.extents.z + 0.84f);
            bedCenter = footprint.center;
            points[0] = Vector3.up * SurfaceLift;
            for (int ring = 1; ring <= rings; ring++)
            {
                float t = (float)ring / rings;
                for (int sector = 0; sector < sectors; sector++)
                {
                    float angle = sector * (2f * Mathf.PI / sectors);
                    float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                    float waviness = EdgeVariation(angle);
                    float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.66f) * bedRadii.x * t * waviness;
                    float z = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.66f) * bedRadii.y * t * waviness;
                    float slope = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.76f, 1f, t));
                    float furrow = Mathf.Cos(z * (2f * Mathf.PI / spacing)) * 0.006f + Mathf.Sin(x * 8f + z * 4f) * 0.004f;
                    float y = 0.005f + (SurfaceLift - 0.005f + furrow) * slope;
                    int index = 1 + (ring - 1) * sectors + sector;
                    points[index] = new Vector3(x, y, z);
                    int next = 1 + (ring - 1) * sectors + (sector + 1) % sectors;
                    if (ring == 1)
                    {
                        triangles.Add(0);
                        triangles.Add(next);
                        triangles.Add(index);
                    }
                    else
                    {
                        int inner = index - sectors, innerNext = next - sectors;
                        triangles.Add(inner);
                        triangles.Add(next);
                        triangles.Add(index);
                        triangles.Add(inner);
                        triangles.Add(innerNext);
                        triangles.Add(next);
                    }
                }
            }

            soil = new Mesh { name = "Connected loam bed", vertices = points };
            beds.Add((soil, bedCenter, bedRadii));
            soil.SetTriangles(triangles, 0);
            soil.RecalculateNormals();
            var bed = new GameObject("Meadow crop bed", typeof(MeshFilter), typeof(MeshRenderer));
            bed.transform.SetParent(transform, true);
            bed.transform.position = bedCenter;
            bed.GetComponent<MeshFilter>().sharedMesh = soil;
            var surface = bed.GetComponent<MeshRenderer>();
            surface.sharedMaterial = WorkshopAssets.GroundMaterial("Loam");
            surface.shadowCastingMode = ShadowCastingMode.Off;
        }

        void OnDestroy()
        {
            foreach (var bed in beds) Destroy(bed.mesh);
        }
    }
}
