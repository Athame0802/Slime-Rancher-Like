using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal static class WorkshopAssets
    {
        static readonly Dictionary<string, GameObject> Models = new Dictionary<string, GameObject>();
        static Material glass;

        internal static GameObject GetModel(string name)
        {
            if (!Models.TryGetValue(name, out var model) || model == null)
            {
                model = Resources.Load<GameObject>("WorkshopKit/" + name);
                if (model == null)
                {
                    Debug.LogError($"Workshop asset '{name}' is missing from WorkshopKit.");
                    return null;
                }
                Models[name] = model;
            }

            return model;
        }

        internal static Transform Place(string name, Transform parent, Vector3 localPosition = default)
        {
            var model = GetModel(name);
            if (model == null) return null;
            // The FBX root can carry unit conversion and axis rotation, even for a single mesh.
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = localPosition;
            Object.Instantiate(model, anchor, false).name = "Mesh components";
            return anchor;
        }

        internal static void ApplyGlass(Transform parent)
        {
            if (parent == null) return;
            if (glass == null)
            {
                var shader = Resources.Load<Shader>("Workshop/WorkshopGlass");
                if (shader == null) return;
                glass = new Material(shader) { name = "Washer glass", renderQueue = 3020 };
            }
            foreach (var renderer in parent.GetComponentsInChildren<Renderer>())
                renderer.sharedMaterial = glass;
        }

        internal static GameObject DisplaySlime(Transform parent, ItemStack item)
        {
            var prefab = SlimeAgent.PrefabFor(item.slimeKind);
            var rig = prefab.GetComponentInChildren<SlimeRig>(true);
            var model = Object.Instantiate(rig.gameObject, parent, false);
            model.transform.localPosition = Vector3.down * 0.16f;
            model.transform.localScale = Vector3.one * 0.40f;
            model.GetComponentInChildren<SlimePrototype.SlimePrototypeBody>().bodyColor = item.slimeColor;
            return model;
        }

        internal static void DressMap(Transform root)
        {
            foreach (var part in root.GetComponentsInChildren<Transform>(true))
            {
                switch (part.name)
                {
                    case "SR_Ground":
                        if (part.gameObject.activeSelf) TextureGround(part, "Grass");
                        break;
                    case "Workshop paving": TextureGround(part, "Paving"); break;
                    case "Passing yard": TextureGround(part, "Yard"); break;
                    case "Frontier terrain": TextureGround(part, part.parent.name == "Beach" ? "Sand" : "Basalt"); break;
                    case "SR_Tree": SwapGroup(part, "MeadowTree", Vector3.one * 1.25f); break;
                    case "SR_Rock": SwapGroup(part, "Pebbles", new Vector3(1.8f, 1.6f, 1.7f)); break;
                    case "Weathered stone":
                        var stone = ReplaceAt(part, "Pebbles", Vector3.Scale(part.localScale, new Vector3(1.05f, 1.65f, 1.15f)));
                        if (stone != null) stone.position -= Vector3.up * (part.lossyScale.y * 0.4f);
                        break;
                    case "Back wall":
                    case "Side wall":
                    case "Gate wing wall":
                        ReplaceWall(part);
                        break;
                    case "Back coping":
                    case "Side coping":
                    case "Gate wing coping":
                    case "Wall pilaster":
                    case "Chimney cap":
                    case "Chimney opening":
                    case "Vent glow":
                        Hide(part);
                        break;
                    case "Wall lamp":
                        var lamp = ReplaceAt(part, "WallSconce", Vector3.one * 0.72f);
                        if (lamp != null) lamp.localRotation = Quaternion.Euler(0f, part.localPosition.x > 0f ? -90f : 90f, 0f);
                        break;
                    case "Workshop chimney":
                        if (part.TryGetComponent<Renderer>(out var chimneyRenderer))
                        {
                            var stack = ReplaceAt(part, "FactoryStack", new Vector3(1.3f, chimneyRenderer.bounds.size.y, 1.3f));
                            if (stack != null) stack.position -= Vector3.up * (chimneyRenderer.bounds.size.y * 0.5f);
                        }
                        break;
                    case "Entry pavement stripe":
                    case "Paving seam":
                        ReplaceAt(part, "PavingInsert", part.localScale);
                        break;
                    case "Cliff north":
                    case "Cliff south":
                        ReplaceCliff(part);
                        break;
                    case "Shell":
                        ReplaceAt(part, "Shell", Vector3.Scale(part.localScale, new Vector3(1.65f, 2.8f, 1.62f)));
                        break;
                    case "Surf":
                        var foam = ReplaceAt(part, "ShoreFoam", new Vector3(1f, 0.56f, 2.1f));
                        if (foam != null) foam.localPosition += Vector3.up * 0.055f;
                        break;
                    case "Sea":
                        ReplaceAt(part, "ShoreWater", part.localScale);
                        break;
                    case "Lava pool":
                        if (Place("LavaVent", part.parent) != null) Hide(part);
                        break;
                }
            }

            var factory = root.Find("SR_Factory");
            if (factory == null) return;
            var posts = new List<Transform>();
            foreach (Transform child in factory)
                if (child.name == "Entrance pillar") posts.Add(child);
            if (posts.Count != 2) return;
            Vector3 center = (posts[0].localPosition + posts[1].localPosition) * 0.5f;
            center.y = 0.068f;
            var arch = Place("FactoryArch", factory, center);
            if (arch == null) return;
            float width = Vector3.Distance(posts[0].localPosition, posts[1].localPosition);
            arch.localScale = new Vector3(width / 4.12f, 1.20f, 1.35f);
            WorkshopAssets.Place("FactoryDoors", arch);
            foreach (Transform child in factory)
                if (child.name is "Entrance pillar" or "Entrance crown" or "Entrance lamp") Hide(child);
        }

        internal static Material GroundMaterial(string name) => Resources.Load<Material>("Field/Ground/" + name);

        static void TextureGround(Transform part, string name)
        {
            if (!part.TryGetComponent<Renderer>(out var surface)) return;
            var material = GroundMaterial(name);
            if (material == null) return;
            var terrain = ReplaceAt(part, "TerrainSurface", part.localScale);
            if (terrain == null) surface.sharedMaterial = material;
            else
                foreach (var renderer in terrain.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = material;
        }

        static void Hide(Transform part)
        {
            if (part.TryGetComponent<Renderer>(out var old)) old.enabled = false;
        }

        static Transform ReplaceAt(Transform part, string model, Vector3 scale)
        {
            var instance = Place(model, part.parent, part.localPosition);
            if (instance == null) return null;
            instance.localRotation = part.localRotation;
            instance.localScale = scale;
            Hide(part);
            return instance;
        }

        static void SwapGroup(Transform part, string model, Vector3 scale)
        {
            var old = part.GetComponentsInChildren<Renderer>();
            var instance = Place(model, part);
            if (instance == null) return;
            instance.localScale = scale;
            foreach (var renderer in old) renderer.enabled = false;
        }

        static void ReplaceCliff(Transform part)
        {
            float length = part.localScale.z;
            int blocks = Mathf.CeilToInt(length / 4.2f);
            for (int i = 0; i < blocks; i++)
            {
                var point = part.localPosition + Vector3.forward * ((i + 0.5f) * length / blocks - length * 0.5f);
                var section = Place("CliffFace", part.parent, point);
                if (section == null) return;
                section.localScale = new Vector3(part.localScale.x * 1.4f, part.localScale.y * (0.92f + 0.08f * (i % 3)),
                    length / blocks * 1.24f);
                if (i % 2 == 0) section.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }
            Hide(part);
        }

        internal static void ReplaceWall(Transform part)
        {
            bool side = part.name == "Side wall";
            float length = side ? part.localScale.z : part.localScale.x;
            if (length < 2f) return;
            int segments = Mathf.Max(1, Mathf.RoundToInt(length / 4f));
            float width = length / segments;
            Vector3 start = part.localPosition + Vector3.down * (part.localScale.y * 0.5f);
            for (int i = 0; i < segments; i++)
            {
                Vector3 position = start + (side ? Vector3.forward : Vector3.right) * ((i + 0.5f) * width - length * 0.5f);
                var model = Place("FactoryWall", part.parent, position);
                if (model == null) return;
                model.localScale = new Vector3(width / 4f, part.localScale.y / 2.22f, 1f);
                if (side) model.localRotation = Quaternion.Euler(0f, part.localPosition.x > 0f ? -90f : 90f, 0f);
                model.SetParent(part, true);
            }
            Hide(part);
        }
    }
}
