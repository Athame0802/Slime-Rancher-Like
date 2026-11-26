using UnityEngine;

namespace SlimePrototype
{
    public enum SlimeAttachmentAnchor { Head, Back, Surface }

    [ExecuteAlways, DefaultExecutionOrder(200)]
    public sealed class SlimeAttachment : MonoBehaviour
    {
        public SlimePrototypeBody body;
        public SlimeAttachmentAnchor anchor = SlimeAttachmentAnchor.Head;
        [Range(0.05f, 0.98f)] public float height = 0.65f;
        [Tooltip("Surface 모드의 둘레 각도. 0은 얼굴 쪽, 180은 등 쪽입니다.")]
        [Range(-180f, 180f)] public float angle;
        [Tooltip("부착 지점 기준 위치 보정. Y는 몸통 표면 바깥쪽입니다.")]
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
        uint lastVersion = uint.MaxValue;

        void OnEnable()
        {
            if (body == null) body = GetComponentInParent<SlimePrototypeBody>();
            lastVersion = uint.MaxValue;
            Refresh();
        }

        void OnValidate() { lastVersion = uint.MaxValue; }

        void LateUpdate()
        {
            if (body == null || !body.isActiveAndEnabled) return;
            if (Application.isPlaying && (!body.VisualsActive || body.VisualVersion == lastVersion)) return;
            Refresh();
        }

        public void Refresh()
        {
            if (body == null || transform == body.transform) return;
            float y = anchor == SlimeAttachmentAnchor.Head ? 1f : height;
            float azimuth = anchor == SlimeAttachmentAnchor.Back ? 180f : angle;
            body.GetSurfacePose(y, azimuth, out Vector3 point, out Quaternion orientation);
            point += orientation * positionOffset;
            transform.SetPositionAndRotation(body.transform.TransformPoint(point),
                body.transform.rotation * orientation * Quaternion.Euler(rotationOffset));
            lastVersion = body.VisualVersion;
        }
    }
}
