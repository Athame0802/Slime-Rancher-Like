using SlimePrototype;
using UnityEngine;

namespace SlimeRancher
{
    [DefaultExecutionOrder(210)]
    public sealed class DewwindSlimeAppearance : MonoBehaviour
    {
        static readonly int MirrorTint = Shader.PropertyToID("_BaseColor");

        [SerializeField] SlimeAgent slime;
        [SerializeField] SlimePrototypeBody body;
        [SerializeField] Transform windTuft;
        [SerializeField] MeshRenderer mirror;
        [SerializeField] MeshFilter peel;

        MaterialPropertyBlock mirrorProperties;
        Color glassColor;
        ItemId reflectedItem;
        Mesh animatedPeel;
        Vector3[] restVertices, animatedVertices;
        uint peelVersion = uint.MaxValue;

        void Awake()
        {
            if (mirror != null) glassColor = mirror.sharedMaterial.GetColor(MirrorTint);
            if (peel == null) return;
            var restPeel = peel.sharedMesh;
            animatedPeel = Instantiate(restPeel);
            animatedPeel.MarkDynamic();
            restVertices = restPeel.vertices;
            animatedVertices = new Vector3[restVertices.Length];
            peel.sharedMesh = animatedPeel;
        }

        void LateUpdate()
        {
            if (body == null || !body.VisualsActive) return;
            if (windTuft != null) windTuft.Rotate(0f, 57f * Time.deltaTime, 0f, Space.Self);
            if (mirror != null && slime != null)
            {
                ItemId item = slime.AppearanceItem;
                if (reflectedItem != item)
                {
                    reflectedItem = item;
                    mirrorProperties ??= new MaterialPropertyBlock();
                    Color tint = item == ItemId.None ? glassColor : Color.Lerp(glassColor, ItemCatalog.IconColor(item), 0.68f);
                    mirrorProperties.SetColor(MirrorTint, tint);
                    mirror.SetPropertyBlock(mirrorProperties);
                }
            }
            if (animatedPeel == null || peelVersion == body.VisualVersion) return;
            body.DeformRestAccessory(restVertices, animatedVertices, body.transform.worldToLocalMatrix * peel.transform.localToWorldMatrix);
            animatedPeel.vertices = animatedVertices;
            animatedPeel.RecalculateNormals();
            animatedPeel.RecalculateBounds();
            peelVersion = body.VisualVersion;
        }

        void OnDestroy()
        {
            if (animatedPeel != null) Destroy(animatedPeel);
        }
    }
}
