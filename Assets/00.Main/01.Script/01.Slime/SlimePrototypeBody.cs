using UnityEngine;

namespace SlimePrototype
{
    public enum SlimeExpression { Neutral, Happy, Surprised, Angry, Sleepy }

    // Shared parametric mesh; deformation and face drawing run on the GPU.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SlimePrototypeBody : MonoBehaviour
    {
        [Header("Rest shape / 기본 형태")]
        [Tooltip("Maximum radius. Height before squash/stretch is one unit.")]
        [Range(0.4f, 0.8f)] public float bodyWidth = 0.58f;
        [Tooltip("Higher values narrow the upper body and sharpen the rounded tip.")]
        [Range(0.5f, 1.1f)] public float topTaper = 0.72f;
        [Tooltip("Lower values make the underside broader and flatter.")]
        [Range(0.16f, 0.5f)] public float baseRoundness = 0.24f;
        public Color bodyColor = new Color(1f, 0.24f, 0.07f);
        [Header("Deformation / 몸통 변형")]
        [Range(0.55f, 1.8f)] public float verticalScale = 1f;
        [Tooltip("Horizontal offset of the top, in local X/Z.")]
        public Vector2 lean;
        [Range(0f, 1f)] public float pull;
        [Tooltip("Local direction. This prototype supports sideways/upward pulling.")]
        public Vector3 pullDirection = new Vector3(1f, 0.25f, 0f);

        [Header("Face layout / 눈·입 위치")]
        [Tooltip("두 눈 중심 사이의 가로 간격입니다. 몸통 폭에 비례합니다.")]
        [Range(0.12f, 0.6f)] public float eyeSpacing = 0.36f;
        [Tooltip("두 눈을 함께 로컬 X 방향으로 이동합니다. 몸통 경계에서는 이동이 제한됩니다.")]
        [Range(-0.2f, 0.2f)] public float eyeHorizontalOffset;
        [Tooltip("두 눈이 놓이는 가로선의 높이입니다. 양수는 위쪽으로 이동합니다.")]
        [Range(-0.18f, 0.15f)] public float eyeVerticalOffset;
        [Tooltip("입과 혀를 함께 로컬 X 방향으로 이동합니다. 몸통 경계에서는 이동이 제한됩니다.")]
        [Range(-0.25f, 0.25f)] public float mouthHorizontalOffset;
        [Tooltip("입과 혀를 함께 위아래로 이동합니다. 양수는 위쪽으로 이동합니다.")]
        [Range(-0.18f, 0.2f)] public float mouthVerticalOffset;

        [Header("Face / 표정")]
        public SlimeExpression expression = SlimeExpression.Happy;
        [Tooltip("표정 변화 속도입니다. 클 수록 더 빠르게 표정을 바꿉니다.")]
        [Range(1f, 25f)] public float expressionSpeed = 12f;
        public bool autoBlink = true;
        [Min(0.5f)] public float blinkInterval = 3.2f;
        [Range(0.08f, 0.4f)] public float blinkDuration = 0.16f;

        [Header("Crowd performance / 대량 배치")]
        [Tooltip("플레이어 카메라. 비워 두면 MainCamera를 사용합니다.")]
        public Camera viewCamera;
        public bool cullOutsideCamera = true;

        [Tooltip("화면 밖으로 나간 뒤에도 이 시간 동안 시각적 갱신을 유지합니다. 애니메이션 시간은 초기화하지 않습니다.")]
        [Min(0f)] public float offscreenGraceSeconds = 3f;
        public bool useDistanceLOD = true;
        [Min(1f)] public float mediumDistance = 12f;
        [Min(2f)] public float farDistance = 28f;
        [Range(5f, 60f)] public float mediumUpdatesPerSecond = 20f;
        [Range(2f, 30f)] public float farUpdatesPerSecond = 8f;

        struct FacePose
        {
            public float eyeOpen, eyeTilt, eyeCurve;
            public float mouthWidth, mouthUpper, mouthLower, tongue;
            
            public FacePose(float open, float tilt, float curve,
                float width, float upper, float lower, float tongueAmount = 0)
            {
                eyeOpen = open; eyeTilt = tilt; eyeCurve = curve;
                mouthWidth = width; mouthUpper = upper; mouthLower = lower; tongue = tongueAmount;
            }

            public static FacePose Lerp(FacePose a, FacePose b, float t)
            {
                return new FacePose(Mathf.Lerp(a.eyeOpen, b.eyeOpen, t),
                    Mathf.Lerp(a.eyeTilt, b.eyeTilt, t), Mathf.Lerp(a.eyeCurve, b.eyeCurve, t),
                    Mathf.Lerp(a.mouthWidth, b.mouthWidth, t), Mathf.Lerp(a.mouthUpper, b.mouthUpper, t),
                    Mathf.Lerp(a.mouthLower, b.mouthLower, t), Mathf.Lerp(a.tongue, b.tongue, t));
            }
        }

        MeshFilter meshFilter;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock properties;

        FacePose currentFace;
        Vector4 shape, scale, bend, eyes, mouth, faceEyes, faceMouth;
        Vector4 sentShape, sentScale, sentBend, sentEyes, sentMouth, sentFaceEyes, sentFaceMouth;
        Color sentColor;
        
        float nextUpdateTime, lastVisualTime, lastInViewTime, blinkEpoch;
        float manualBlinkStart = float.NegativeInfinity;
        bool acquired, sent, wasInView;
        int currentLOD = -1;

        public bool VisualsActive { get; private set; }
        public uint VisualVersion { get; private set; }
        public int CurrentLOD => currentLOD;

        void OnEnable()
        {
            if (!Application.isPlaying) return;

            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();

            if (!SlimeRenderResources.Acquire())
            {
                Debug.LogError("SlimeCrowd material is missing from Resources/SlimePrototype.", this);
                enabled = false;
                return;
            }
            acquired = true;

            if (properties == null) properties = new MaterialPropertyBlock();

            meshRenderer.sharedMaterial = SlimeRenderResources.Material;
            
            currentFace = GetFacePose(expression);
            
            float now = Time.time;
            
            // 눈 깜빡임을 슬라임 별로 다른 타이밍에 되게 하기 위한 수치, 0 ~ 1
            float phase = (uint)GetInstanceID() % 997 / 997f;

            // 깜빡임 기준 시간 (이 때 시작했다고 생각하고 깜빡임)
            blinkEpoch = now - phase * Mathf.Max(0.5f, blinkInterval);
            manualBlinkStart = float.NegativeInfinity;

            lastInViewTime = lastVisualTime = now;
            nextUpdateTime = 0;
            
            currentLOD = -1;
            
            sent = false;
            VisualsActive = true;
            RefreshVisuals(now, true);
        }

        void LateUpdate()
        {
            if (acquired) RefreshVisuals(Time.time, false);
        }

        void RefreshVisuals(float now, bool force)
        {
            // O(1) bounds/camera check remains active while visual animation is culled.
            Vector4 nextScale, nextBend;
            GetDeformation(out nextScale, out nextBend);
            float width = Mathf.Clamp(bodyWidth, 0.4f, 0.8f);
            Bounds localBounds = DeformedBounds(width, nextScale, nextBend);
            Camera camera = viewCamera != null ? viewCamera : SlimeRenderResources.MainCamera;
            bool inView = camera == null || SlimeRenderResources.InView(camera, transform, localBounds, gameObject.layer);
            if (inView) lastInViewTime = now;
            VisualsActive = !cullOutsideCamera || inView || now - lastInViewTime <= Mathf.Max(0, offscreenGraceSeconds);
            bool returnedToView = inView && !wasInView;
            wasInView = inView;
            if (!force && !VisualsActive) return;

            int lod = 0;
            if (useDistanceLOD && camera != null)
            {
                float distanceSq = (camera.transform.position - transform.position).sqrMagnitude;
                // Large instances retain detail farther away. Hysteresis prevents boundary flicker.
                Vector3 size = transform.lossyScale;
                float sizeScale = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z))));
                float medium = Mathf.Max(1, mediumDistance) * sizeScale;
                float far = Mathf.Max(mediumDistance + 1, farDistance) * sizeScale;
                if (currentLOD >= 1) medium *= 0.9f;
                if (currentLOD >= 2) far *= 0.9f;
                lod = distanceSq >= far * far ? 2 : distanceSq >= medium * medium ? 1 : 0;
            }
            bool lodChanged = lod != currentLOD;
            if (!force && !returnedToView && !lodChanged && now < nextUpdateTime) return;
            float deltaTime = Mathf.Max(0, now - lastVisualTime);
            lastVisualTime = now;
            nextUpdateTime = lod == 0 ? now : now + 1f / Mathf.Max(1, lod == 1 ? mediumUpdatesPerSecond : farUpdatesPerSecond);
            if (lodChanged)
            {
                meshFilter.sharedMesh = SlimeRenderResources.GetMesh(lod);
                currentLOD = lod;
            }

            scale = nextScale;
            bend = nextBend;
            float bottom = Mathf.Clamp(baseRoundness, 0.16f, 0.5f);
            float top = Mathf.Clamp(topTaper, 0.5f, 1.1f);
            if (!sent || shape.x != width || shape.y != bottom || shape.z != top)
            {
                float peak = bottom / (bottom + top);
                shape = new Vector4(width, bottom, top, 1f / (Mathf.Pow(peak, bottom) * Mathf.Pow(1f - peak, top)));
            }
            UpdateFaceLayout();
            currentFace = FacePose.Lerp(currentFace, GetFacePose(expression),
                1f - Mathf.Exp(-Mathf.Max(1f, expressionSpeed) * deltaTime));
            float openness = currentFace.eyeOpen * BlinkOpen(now);
            float highlight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.12f, 0.5f, openness));
            faceEyes = new Vector4(Mathf.Lerp(0.004f, 0.065f, openness), currentFace.eyeTilt, currentFace.eyeCurve, highlight);
            faceMouth = new Vector4(currentFace.mouthWidth, currentFace.mouthUpper, currentFace.mouthLower, currentFace.tongue);

            // No per-frame vertex arrays, normal recalculation, material instances, or garbage.
            if (!sent || shape != sentShape || scale != sentScale || bend != sentBend || eyes != sentEyes ||
                mouth != sentMouth || faceEyes != sentFaceEyes || faceMouth != sentFaceMouth || bodyColor != sentColor)
            {
                properties.SetVector(SlimeRenderResources.ShapeId, shape);
                properties.SetVector(SlimeRenderResources.ScaleId, scale);
                properties.SetVector(SlimeRenderResources.BendId, bend);
                properties.SetVector(SlimeRenderResources.EyesId, eyes);
                properties.SetVector(SlimeRenderResources.MouthId, mouth);
                properties.SetVector(SlimeRenderResources.FaceEyesId, faceEyes);
                properties.SetVector(SlimeRenderResources.FaceMouthId, faceMouth);
                properties.SetColor(SlimeRenderResources.ColorId, bodyColor);
                meshRenderer.SetPropertyBlock(properties);
                meshRenderer.localBounds = localBounds;
                sentShape = shape; sentScale = scale; sentBend = bend; sentEyes = eyes;
                sentMouth = mouth; sentFaceEyes = faceEyes; sentFaceMouth = faceMouth; sentColor = bodyColor;
                sent = true;
                VisualVersion++;
            }
        }

        void UpdateFaceLayout()
        {
            float eyeY = 0.59f + Mathf.Clamp(eyeVerticalOffset, -0.18f, 0.15f);
            float mouthY = 0.44f + Mathf.Clamp(mouthVerticalOffset, -0.18f, 0.2f);
            float eyeLimit = HorizontalLimit(eyeY - 0.08f, eyeY + 0.08f);
            float halfSpacing = Mathf.Min(Mathf.Clamp(eyeSpacing, 0.12f, 0.6f) * 0.5f, eyeLimit - 0.041f);
            float eyeTravel = Mathf.Max(0, eyeLimit - halfSpacing - 0.041f);
            float mouthTravel = Mathf.Max(0, HorizontalLimit(mouthY - 0.18f, mouthY + 0.025f) - 0.155f);
            eyes = new Vector4(Mathf.Clamp(eyeHorizontalOffset, -eyeTravel, eyeTravel), eyeY, halfSpacing, 0);
            mouth = new Vector4(Mathf.Clamp(mouthHorizontalOffset, -mouthTravel, mouthTravel), mouthY, 0, 0);
        }

        float HorizontalLimit(float lower, float upper)
        {
            return Mathf.Min(Radius(lower, shape), Radius(upper, shape)) * 0.94f * 0.58f / shape.x;
        }

        void GetDeformation(out Vector4 deformationScale, out Vector4 deformationBend)
        {
            float sy = Mathf.Clamp(verticalScale, 0.55f, 1.8f);
            Vector3 direction = pullDirection;
            direction.y = Mathf.Max(0, direction.y);
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.right;
            Vector3 offset = direction * (0.8f * Mathf.Clamp01(pull));
            Vector2 clampedLean = Vector2.ClampMagnitude(lean, 0.5f);
            deformationScale = new Vector4(1f / Mathf.Sqrt(sy), sy, 0, 0);
            deformationBend = new Vector4(clampedLean.x + offset.x, offset.y, clampedLean.y + offset.z, 0);
        }

        static Bounds DeformedBounds(float width, Vector4 deformationScale, Vector4 deformationBend)
        {
            float radius = width * deformationScale.x;
            Vector3 minimum = new Vector3(-radius + Mathf.Min(0, deformationBend.x), 0, -radius + Mathf.Min(0, deformationBend.z));
            Vector3 maximum = new Vector3(radius + Mathf.Max(0, deformationBend.x), deformationScale.y + deformationBend.y, radius + Mathf.Max(0, deformationBend.z));
            var bounds = new Bounds((minimum + maximum) * 0.5f, maximum - minimum);
            bounds.Expand(0.04f);
            return bounds;
        }

        float BlinkOpen(float now)
        {
            float duration = Mathf.Max(0.08f, blinkDuration);
            float manual = now - manualBlinkStart;
            if (manual >= 0 && manual < duration) return 1f - Mathf.Sin(Mathf.PI * manual / duration);
            if (!autoBlink) return 1;
            float phase = Mathf.Repeat(now - blinkEpoch, Mathf.Max(0.5f, blinkInterval) + duration);
            return phase < duration ? 1f - Mathf.Sin(Mathf.PI * phase / duration) : 1;
        }

        public void SetExpression(SlimeExpression value) { expression = value; nextUpdateTime = 0; }
        public void Blink() { manualBlinkStart = Time.time; nextUpdateTime = 0; }
        public void ResetPose() { verticalScale = 1; lean = Vector2.zero; pull = 0; }

        // Rigid accessory anchors use the same profile and deformation as the shader.
        // In play mode use the last submitted pose, so distant accessories match throttled animation.
        public void GetSurfacePose(float height, float angleDegrees, out Vector3 position, out Quaternion rotation)
        {
            Vector4 s = shape, d = scale, b = bend;
            if (!Application.isPlaying || !sent)
            {
                float bottom = Mathf.Clamp(baseRoundness, 0.16f, 0.5f);
                float top = Mathf.Clamp(topTaper, 0.5f, 1.1f);
                float peak = bottom / (bottom + top);
                s = new Vector4(Mathf.Clamp(bodyWidth, 0.4f, 0.8f), bottom, top,
                    1f / (Mathf.Pow(peak, bottom) * Mathf.Pow(1f - peak, top)));
                GetDeformation(out d, out b);
            }
            float y = Mathf.Clamp01(height);
            float angle = angleDegrees * Mathf.Deg2Rad;
            Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            float radius = Radius(y, s);
            Vector3 rest = radial * radius + Vector3.up * y;
            position = new Vector3(rest.x * d.x + b.x * y * y, y * d.y + b.y * y * y, rest.z * d.x + b.z * y * y);
            Vector3 normal;
            if (y >= 0.9999f) normal = Vector3.up;
            else if (y <= 0.0001f) normal = Vector3.down;
            else normal = new Vector3(radial.x, -radius * (s.y / y - s.z / (1f - y)), radial.z).normalized;
            Vector3 up = new Vector3(normal.x / d.x,
                (normal.y - 2f * y * (b.x * normal.x + b.z * normal.z) / d.x) / (d.y + 2f * y * b.y), normal.z / d.x).normalized;
            Vector3 tangentUp = new Vector3(2f * y * b.x, d.y + 2f * y * b.y, 2f * y * b.z);
            Vector3 forward = Vector3.ProjectOnPlane(tangentUp, up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(Vector3.forward, up);
            rotation = Quaternion.LookRotation(forward.normalized, up);
        }

        static float Radius(float y, Vector4 s)
        {
            y = Mathf.Clamp01(y);
            return s.x * Mathf.Pow(y, s.y) * Mathf.Pow(1f - y, s.z) * s.w;
        }

        void OnDisable()
        {
            if (!acquired) return;
            meshFilter.sharedMesh = null;
            meshRenderer.sharedMaterial = null;
            meshRenderer.SetPropertyBlock(null);
            meshRenderer.ResetLocalBounds();
            SlimeRenderResources.Release();
            acquired = sent = VisualsActive = false;
        }

        static FacePose GetFacePose(SlimeExpression value)
        {
            switch (value)
            {
                case SlimeExpression.Happy: return new FacePose(1f, 0, 0, 0.155f, -0.025f, -0.18f, 1f);
                case SlimeExpression.Surprised: return new FacePose(1.15f, 0, 0, 0.058f, 0.025f, -0.095f);
                case SlimeExpression.Angry: return new FacePose(0.65f, 0.65f, 0, 0.09f, 0.025f, 0.010f);
                case SlimeExpression.Sleepy: return new FacePose(0, 0, -0.012f, 0.07f, -0.016f, -0.027f);
                default: return new FacePose(0.85f, 0, 0, 0.10f, -0.028f, -0.043f);
            }
        }

        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.color = bodyColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            float bottom = Mathf.Clamp(baseRoundness, 0.16f, 0.5f);
            float top = Mathf.Clamp(topTaper, 0.5f, 1.1f);
            float peak = bottom / (bottom + top);
            float normalization = Mathf.Pow(peak, bottom) * Mathf.Pow(1f - peak, top);
            for (int plane = 0; plane < 2; plane++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 previous = Vector3.zero;
                    for (int i = 1; i <= 48; i++)
                    {
                        float y = i / 48f;
                        float radius = side * ProfileRadius(y, Mathf.Clamp(bodyWidth, 0.4f, 0.8f), bottom, top, normalization);
                        Vector3 point = plane == 0 ? new Vector3(radius, y, 0) : new Vector3(0, y, radius);
                        Gizmos.DrawLine(previous, point);
                        previous = point;
                    }
                }
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }

        static float ProfileRadius(float y, float width, float bottom, float top, float normalization)
        {
            y = Mathf.Clamp01(y);
            return width * Mathf.Pow(y, bottom) * Mathf.Pow(1f - y, top) / normalization;
        }

    }
}
