using UnityEngine;

namespace SlimePrototype
{
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(225)]
    public sealed class SlimeJellyMesh : MonoBehaviour
    {
        [SerializeField] SlimePrototypeBody body;
        [SerializeField] Renderer target;
        [SerializeField, Min(0)] int materialSlot;

        MeshRenderer bodyRenderer;
        Material originalMaterial, bodyMaterial;
        MaterialPropertyBlock properties;
        Bounds originalSkinBounds;
        bool skinBoundsExpanded;

        public void Bind(SlimePrototypeBody source, Renderer renderer, int slot)
        {
            RestoreMaterial();
            RestoreSkinBounds();
            bodyRenderer = null;
            body = source;
            target = renderer;
            materialSlot = slot;
        }

        void OnEnable() => Refresh();
        void LateUpdate() => Refresh();

        void Refresh()
        {
            if (body == null || target == null || materialSlot < 0 || (Application.isPlaying && !body.VisualsActive)) return;
            if (bodyRenderer == null) bodyRenderer = body.GetComponent<MeshRenderer>();
            if (bodyRenderer == null) return;
            var material = bodyRenderer.sharedMaterial;
            if (material == null) return;
            if (material != bodyMaterial)
            {
                var slots = target.sharedMaterials;
                if (materialSlot >= slots.Length) return;
                if (bodyMaterial == null) originalMaterial = slots[materialSlot];
                slots[materialSlot] = bodyMaterial = material;
                target.sharedMaterials = slots;
            }

            properties ??= new MaterialPropertyBlock();
            body.FillJellyMeshProperties(properties);
            target.SetPropertyBlock(properties, materialSlot);
            if (Application.isPlaying && target is SkinnedMeshRenderer skin && !skinBoundsExpanded)
            {
                originalSkinBounds = skin.localBounds;
                var motionBounds = originalSkinBounds;
                motionBounds.Expand(Vector3.Max(motionBounds.size * .24f, Vector3.one * .08f));
                skin.localBounds = motionBounds;
                skinBoundsExpanded = true;
            }
        }

        void OnDisable()
        {
            RestoreMaterial();
            RestoreSkinBounds();
        }

        void RestoreSkinBounds()
        {
            if (skinBoundsExpanded && target is SkinnedMeshRenderer skin) skin.localBounds = originalSkinBounds;
            skinBoundsExpanded = false;
        }

        void RestoreMaterial()
        {
            if (bodyMaterial == null || target == null) return;
            var slots = target.sharedMaterials;
            if (materialSlot < slots.Length && slots[materialSlot] == bodyMaterial)
            {
                slots[materialSlot] = originalMaterial;
                target.sharedMaterials = slots;
                target.SetPropertyBlock(null, materialSlot);
            }
            bodyMaterial = null;
        }
    }
}
