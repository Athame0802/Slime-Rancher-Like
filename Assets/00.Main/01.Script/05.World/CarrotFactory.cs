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
            internal Vector3 position;
            internal FoodItem plant;
            internal ItemId item;
            internal float yaw, phase;
        }

        readonly List<Crop> crops = new List<Crop>();
        Mesh soil;
        Vector3 bedCenter;
        Vector2 bedRadii;

        internal bool Covers(Vector3 position)
        {
            if (soil == null) return false;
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
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
            Vector3 space = area.halfSize;
            float spacing = Mathf.Min(1.11f, Mathf.Min(space.x, space.z) * 2f / (columns + 1));
            if (spacing < 0.45f) return;

            Vector3 center = area.transform.TransformPoint(area.center + new Vector3(
                Mathf.Min(space.x * 0.28f, 2.2f), 0f, space.z * 0.26f));
            center.y = area.transform.position.y;
            int rows = Mathf.CeilToInt((float)count / columns);
            var footprint = new Bounds(center, Vector3.zero);
            for (int i = 0; i < count; i++)
            {
                int row = i / columns, column = i % columns;
                float phase = i * 2.39996f;
                Vector3 position = center + new Vector3(
                    (column - (columns - 1) * 0.5f + (row % 2 == 0 ? -0.11f : 0.11f)) * spacing + Mathf.Sin(phase) * 0.09f, 0f,
                    (row - (rows - 1) * 0.5f) * spacing + Mathf.Cos(phase) * 0.08f);
                if (!SlimeNavigation.TryStand(position, 0.33f, 0.72f, out position)) continue;
                if (crops.Count == 0) footprint = new Bounds(position, Vector3.zero);
                else footprint.Encapsulate(position);

                ItemId item = i >= 4 && i % 5 == 0 ? ItemId.Turnip : ItemId.Carrot;
                var crop = new Crop
                {
                    position = position + Vector3.up * SurfaceLift,
                    item = item,
                    yaw = Mathf.Sin(phase * 0.63f) * 32f,
                    phase = i % 9 / 8f
                };
                crops.Add(crop);
                BeginGrowing(crop, Time.time - growthSeconds * (i < 4 ? 0.93f : i % 8 * 0.10f));
            }

            if (crops.Count > 0) MakeBed(footprint, spacing);
        }

        void Update()
        {
            foreach (var crop in crops)
                if (crop.plant == null || !crop.plant.IsPlanted)
                    BeginGrowing(crop, Time.time + interval);
        }

        void BeginGrowing(Crop crop, float start)
        {
            crop.plant = FoodItem.Create(crop.position, crop.item);
            crop.plant.transform.SetParent(transform, true);
            crop.plant.Grow(crop.position, Quaternion.Euler(0f, crop.yaw, 0f), FoodItem.Attachment.Soil,
                start, growthSeconds, Mathf.Lerp(27f, 43f, crop.phase));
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
            if (soil != null) Destroy(soil);
        }
    }
}
