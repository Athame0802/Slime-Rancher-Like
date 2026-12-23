using UnityEngine;

namespace SlimePrototype
{
    public enum SlimeAttachmentAnchor { Head, Back, Surface, Tail, LeftWing, RightWing, Base, Center }
    public enum SlimeAttachmentAlignment { Surface, Body }

    [ExecuteAlways, DefaultExecutionOrder(200)]
    public sealed class SlimeAttachment : MonoBehaviour
    {
        public SlimePrototypeBody body;
        public SlimeAttachmentAnchor anchor = SlimeAttachmentAnchor.Head;
        public SlimeAttachmentAlignment alignment;
        [Range(0.05f, 0.98f)] public float height = 0.65f;
        [Tooltip("Surface에서 0은 얼굴 쪽, 180은 등 쪽입니다. 날개는 옆에서 뒤쪽으로 더 돌아가는 각도입니다.")]
        [Range(-180f, 180f)] public float angle;
        [Tooltip("부착 지점 기준 위치 보정. Y는 몸통 표면 바깥쪽입니다.")]
        public Vector3 positionOffset;
        public Vector3 rotationOffset;
        [Tooltip("날개 좌우를 대칭으로 흔드는 각도입니다.")]
        [Range(0f, 45f)] public float wingSway;
        uint lastVersion = uint.MaxValue;

        int WingSide => anchor == SlimeAttachmentAnchor.LeftWing ? -1 : anchor == SlimeAttachmentAnchor.RightWing ? 1 : 0;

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
            if (Application.isPlaying && (!body.VisualsActive ||
                (body.VisualVersion == lastVersion && (WingSide == 0 || wingSway <= 0f)))) return;
            Refresh();
        }

        public void Refresh()
        {
            if (body == null || transform == body.transform) return;
            float y = anchor == SlimeAttachmentAnchor.Head ? 1f : anchor == SlimeAttachmentAnchor.Base ? 0f : height;
            int wing = WingSide;
            float azimuth = anchor is SlimeAttachmentAnchor.Back or SlimeAttachmentAnchor.Tail ? 180f
                : wing != 0 ? wing * (90f + angle) : angle;
            body.GetSurfacePose(y, azimuth, out Vector3 point, out Quaternion orientation);
            if (anchor == SlimeAttachmentAnchor.Center)
            {
                body.GetSurfacePose(y, azimuth + 180f, out Vector3 opposite, out _);
                point = (point + opposite) * .5f;
                orientation = Quaternion.identity;
            }
            Vector3 offset = positionOffset;
            Quaternion adjustment = Quaternion.Euler(rotationOffset);
            if (anchor == SlimeAttachmentAnchor.Tail)
            {
                // The root follows the deformed back, but the tail's bend stays in the body YZ plane.
                Vector3 outward = Vector3.ProjectOnPlane(orientation * Vector3.up, Vector3.right).normalized;
                orientation = Quaternion.LookRotation(Vector3.Cross(Vector3.right, outward), outward);
                offset.x = 0f;
                adjustment = Quaternion.AngleAxis(rotationOffset.x, Vector3.right);
            }
            point += orientation * offset;
            if (anchor != SlimeAttachmentAnchor.Tail && alignment == SlimeAttachmentAlignment.Body)
                orientation = Quaternion.identity;
            if (Application.isPlaying && wing != 0 && wingSway > 0f)
                adjustment *= Quaternion.AngleAxis(wing * Mathf.Sin(Time.time * 5f) * wingSway, Vector3.forward);
            transform.SetPositionAndRotation(body.transform.TransformPoint(point),
                body.transform.rotation * orientation * adjustment);
            lastVersion = body.VisualVersion;
        }
    }
}
