using System;
using UnityEngine;

namespace SlimeRancher
{
    internal enum FootstepSurface
    {
        Earth,
        Stone,
    }

    internal static class FootstepGround
    {
        internal static FootstepSurface At(Vector3 feet, Collider support, Vector3 contactPoint)
        {
            if (Physics.Raycast(feet + Vector3.up * .25f, Vector3.down, out var hit, .55f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                hit.normal.y >= .45f && (support == null || hit.point.y >= contactPoint.y - .12f))
                return From(hit.collider, hit.triangleIndex);

            if (support == null) return FootstepSurface.Earth;
            // A capsule can still stand on the edge of a shelf with its center over a gap.
            var overContact = new Ray(contactPoint + Vector3.up * .18f, Vector3.down);
            return From(support, support.Raycast(overContact, out hit, .36f) ? hit.triangleIndex : -1);
        }

        static FootstepSurface From(Collider floor, int triangle)
        {
            if (floor.name is "Boulder" or "Paving seam") return FootstepSurface.Stone;
            if (!floor.TryGetComponent<Renderer>(out var renderer)) return FootstepSurface.Earth;
            var materials = renderer.sharedMaterials;
            int slot = MaterialSlot(floor, triangle, materials.Length);
            var material = slot < materials.Length ? materials[slot] : null;
            return material != null && IsStone(material.name) ? FootstepSurface.Stone : FootstepSurface.Earth;
        }

        static int MaterialSlot(Collider floor, int triangle, int materialCount)
        {
            if (materialCount < 2 || triangle < 0 || floor is not MeshCollider collision) return 0;
            var mesh = collision.sharedMesh;
            if (mesh == null) return 0;

            // The collision triangle belongs to one submesh of the original terrain mesh.
            int count = Mathf.Min(mesh.subMeshCount, materialCount);
            for (int slot = 0; slot < count; slot++)
            {
                int triangles = (int)mesh.GetIndexCount(slot) / 3;
                if (triangle < triangles) return slot;
                triangle -= triangles;
            }
            return 0;
        }

        static bool IsStone(string name) => name switch
        {
            "Basalt" or "Paving" or "Layered Cliff" or "Ivory" or "StoneTrim" or
            "RidgeOchre" or "RidgeSage" or "Shellway_Gate Stone" or "Coast Chalk" or
            "Coast Sandstone" or "Coast Mauve" or "Coast Shale" or "Pool Gravel" or
            "Shellway Sluice Cavern Palette" => true,
            "Emberglass_Ash" or "Emberglass_Cinder" => false,
            _ => name.StartsWith("Rock", StringComparison.Ordinal) ||
                 name.StartsWith("Echolime", StringComparison.Ordinal) ||
                 name.StartsWith("Emberglass_", StringComparison.Ordinal) ||
                 name.StartsWith("Cavern_", StringComparison.Ordinal) ||
                 name.StartsWith("Moonmist_Slate", StringComparison.Ordinal) ||
                 name.StartsWith("Shellway_Stone", StringComparison.Ordinal) ||
                 name.StartsWith("Pool Rock", StringComparison.Ordinal),
        };
    }
}
