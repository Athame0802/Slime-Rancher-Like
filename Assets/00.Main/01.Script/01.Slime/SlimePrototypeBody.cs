using UnityEngine;
using UnityEngine.Rendering;

namespace SlimePrototype
{
    // Values are serialized in scenes and prefabs and mirrored in SlimeFace.hlsl.
    public enum SlimeExpression
    {
        Neutral = 0, Happy = 1, Surprised = 2, Angry = 3, Sleepy = 4,
        Focused = 5, Chewing = 6, Calling = 7, Pleased = 8, Curious = 9,
        Excited = 10, Hungry = 11, Eager = 12, Worried = 13, Teary = 14,
        Bashful = 15, Determined = 16, Dizzy = 17, Relieved = 18, Playful = 19
    }
    public enum SlimeFinish { Jelly, Clear, Ember, Water, Stone }
    public enum SlimeBodyMarking { None, FacetedPatch, CrownDip, Strata, ChalkCracks, WhiteVeins, Crescent, FireflyPoints, ClayRings, ParcelTape }
    // Values are mirrored in SlimeSilhouette.hlsl.
    public enum SlimeSilhouette { Classic = 0, Pudding = 1, Eared = 2, Droplet = 3, Flame = 4, Boulder = 5, RoundedParcel = 6 }

    // The renderer uses one parametric mesh per LOD. Attachments sample the same profile on the CPU.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SlimePrototypeBody : MonoBehaviour
    {
        const float FaceReferenceWidth = 0.60f;
        const float EyeHeight = 0.47f;
        const float MouthHeight = 0.344f;
        public const float DefaultEyeSpacing = 0.44f;

        [Header("Rest shape / 기본 형태")]
        public SlimeSilhouette silhouette = SlimeSilhouette.Pudding;
        [Tooltip("Maximum radius measured along the X and Z axes.")]
        [Range(0.4f, 0.8f)] public float bodyWidth = 0.59f;
        [Range(0.6f, 1.1f)] public float restHeight = 0.95f;
        [Tooltip("Higher values narrow and soften the upper shoulder.")]
        [Range(0.5f, 1.1f)] public float topTaper = 0.59f;
        [Tooltip("Lower values make the lower edge flatter and fuller.")]
        [Range(0.16f, 0.5f)] public float baseRoundness = 0.24f;
        public Color bodyColor = new Color(1f, 0.54f, 0.38f);

        [Header("Jelly finish / 젤리 마감")]
        public SlimeFinish finish;
        [Range(0f, 1f)] public float gloss = 0.85f;
        public SlimeBodyMarking marking;
        public Color markingColor = Color.white;
        static readonly int MarkingId = Shader.PropertyToID("_SlimeMarking");


        [Header("Deformation / 몸통 변형")]
        [Range(0.55f, 1.8f)] public float verticalScale = 1f;
        [Tooltip("Horizontal offset of the top, in local X/Z.")]
        public Vector2 lean;
        [Range(0f, 1f)] public float glide;
        float glidePhase;
        [Range(0f, 1f)] public float pull;
        [Tooltip("Local direction. Pull deforms the lower body most strongly.")]
        public Vector3 pullDirection = new Vector3(1f, 0.25f, 0f);

        [Header("Face layout / 눈·입 위치")]
        [Range(0.12f, 0.6f)] public float eyeSpacing = DefaultEyeSpacing;
        [Range(-0.2f, 0.2f)] public float eyeHorizontalOffset;
        [Range(-0.18f, 0.15f)] public float eyeVerticalOffset = -0.03f;
        [Range(-0.25f, 0.25f)] public float mouthHorizontalOffset;
        [Range(-0.18f, 0.2f)] public float mouthVerticalOffset;

        [Header("Face / 표정")]
        public SlimeExpression expression = SlimeExpression.Happy;
        public bool autoBlink = true;
        [Min(0.5f)] public float blinkInterval = 3.2f;
        [Range(0.08f, 0.4f)] public float blinkDuration = 0.16f;

        [Header("Crowd performance / 대량 배치")]
        [Tooltip("플레이어 카메라. 비워 두면 MainCamera를 사용한다.")]
        public Camera viewCamera;
        public bool cullOutsideCamera = true;
        [Min(0f)] public float offscreenGraceSeconds = 3f;
        public bool useDistanceLOD = true;
        [Min(1f)] public float mediumDistance = 12f;
        [Min(2f)] public float farDistance = 28f;
        [Range(5f, 60f)] public float mediumUpdatesPerSecond = 20f;
        [Range(2f, 30f)] public float farUpdatesPerSecond = 8f;

        MeshFilter meshFilter;
        MeshRenderer meshRenderer;
        Mesh previewMesh;
        Material previewMaterial, workshopTransparent;
        float workshopOpacity = 1f;
        bool workshopLight;
        [SerializeField] Material materialOverride;
        MaterialPropertyBlock properties;
        ParticleSystem callWaves;

        Vector4 shape, scale, bend, drag, eyes, mouth;
        Vector4 sentShape, sentScale, sentBend, sentDrag, sentEyes, sentMouth, sentFace, sentSurface;
        Color sentColor;
        float nextUpdateTime, lastInViewTime, blinkEpoch, expressionEpoch, nextCallWaveTime;
        float manualBlinkStart = float.NegativeInfinity;
        float chew;
        Color skillGlowTint;
        float skillGlowStart = float.NegativeInfinity, skillGlowDuration;
        bool acquired, sent, wasInView;
        int currentLOD = -1;

        public bool VisualsActive { get; private set; }
        public uint VisualVersion { get; private set; }
        public int CurrentLOD => currentLOD;
        internal Bounds LightingBounds { get; private set; } = new Bounds(Vector3.up * 0.55f, new Vector3(1.7f, 1.4f, 1.7f));
        public static Mesh CreatePreviewMesh() => SlimeRenderResources.CreateMesh(0);

        void OnEnable()
        {
            if (!Application.isPlaying) return;

            meshFilter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            previewMesh = meshFilter.sharedMesh;
            previewMaterial = meshRenderer.sharedMaterial;

            if (!SlimeRenderResources.Acquire(this))
            {
                Debug.LogError("SlimeCrowd material is missing from Resources/SlimePrototype.", this);
                enabled = false;
                return;
            }

            acquired = true;
            if (properties == null) properties = new MaterialPropertyBlock();
            meshRenderer.sharedMaterial = materialOverride != null ? materialOverride : SlimeRenderResources.Material;

            float now = Time.time;
            float phase = (uint)GetInstanceID() % 997 / 997f;
            blinkEpoch = now - phase * Mathf.Max(0.5f, blinkInterval);
            expressionEpoch = now - phase;
            manualBlinkStart = float.NegativeInfinity;
            skillGlowStart = float.NegativeInfinity;
            lastInViewTime = now;
            nextUpdateTime = 0;
            currentLOD = -1;
            sent = false;
            VisualsActive = true;
            RefreshVisuals(now, true);
        }

        void LateUpdate()
        {
            if (!acquired) return;
            float now = Time.time;
            RefreshVisuals(now, false);
            UpdateCallWaves(now);
        }

        void UpdateCallWaves(float now)
        {
            bool calling = expression == SlimeExpression.Calling && VisualsActive;
            if (calling && callWaves == null) callWaves = SlimeCallWaves.Create(transform);
            if (callWaves == null) return;

            if (!calling && callWaves.particleCount == 0)
            {
                if (callWaves.gameObject.activeSelf) callWaves.gameObject.SetActive(false);
                return;
            }

            callWaves.transform.localPosition = GetMouthPosition();
            if (!calling || now < nextCallWaveTime) return;
            if (!callWaves.gameObject.activeSelf) callWaves.gameObject.SetActive(true);
            if (!callWaves.isPlaying) callWaves.Play(false);
            SlimeCallWaves.Emit(callWaves);
            nextCallWaveTime = now + SlimeCallWaves.Interval;
        }

        internal void SetWorkshopLighting(bool illuminated, float opacity)
        {
            bool materialChanged = (workshopOpacity < 1f) != (opacity < 1f);
            workshopLight = illuminated;
            workshopOpacity = opacity;
            if (!materialChanged || !acquired) return;
            Material normal = materialOverride != null ? materialOverride : SlimeRenderResources.Material;
            if (opacity < 1f)
            {
                if (workshopTransparent == null)
                {
                    workshopTransparent = new Material(normal)
                    {
                        name = "Firebox jelly",
                        renderQueue = (int)RenderQueue.Transparent
                    };
                    workshopTransparent.SetOverrideTag("RenderType", "Transparent");
                    workshopTransparent.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    workshopTransparent.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    workshopTransparent.SetFloat("_ZWrite", 0f);
                    workshopTransparent.SetShaderPassEnabled("DepthOnly", false);
                    workshopTransparent.SetShaderPassEnabled("DepthNormals", false);
                }
                meshRenderer.sharedMaterial = workshopTransparent;
            }
            else meshRenderer.sharedMaterial = normal;

            sent = false;
            nextUpdateTime = 0f;
        }

        void RefreshVisuals(float now, bool force)
        {
            GetDeformation(out var nextScale, out var nextBend, out var nextDrag);
            float width = Mathf.Clamp(bodyWidth, 0.4f, 0.8f);
            Bounds localBounds = DeformedBounds(width, silhouette, nextScale, nextBend, nextDrag);
            LightingBounds = localBounds;
            Camera camera = viewCamera != null ? viewCamera : SlimeRenderResources.MainCamera;
            bool inView = camera == null || SlimeRenderResources.InView(camera, transform, localBounds, gameObject.layer);
            if (inView) lastInViewTime = now;
            VisualsActive = !cullOutsideCamera || inView || now - lastInViewTime <= offscreenGraceSeconds;
            bool returnedToView = inView && !wasInView;
            wasInView = inView;
            if (!force && !VisualsActive) return;

            int lod = 0;
            if (useDistanceLOD && camera != null)
            {
                float distanceSq = (camera.transform.position - transform.position).sqrMagnitude;
                Vector3 size = transform.lossyScale;
                float sizeScale = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z))));
                float medium = Mathf.Max(1, mediumDistance) * sizeScale;
                float far = Mathf.Max(mediumDistance + 1, farDistance) * sizeScale;
                if (currentLOD >= 1) medium *= 0.9f;
                if (currentLOD >= 2) far *= 0.9f;
                lod = distanceSq >= far * far ? 2 : distanceSq >= medium * medium ? 1 : 0;
            }
            bool lodChanged = lod != currentLOD;
            bool detailedLighting = workshopLight || inView && camera != null && SlimeRenderResources.HasDetailedLighting(camera, this);
            bool lightingChanged = detailedLighting != (sentSurface.z > 0.5f);
            if (!force && !returnedToView && !lodChanged && !lightingChanged && now < nextUpdateTime) return;
            nextUpdateTime = lod == 0 ? now : now + 1f / Mathf.Max(1, lod == 1 ? mediumUpdatesPerSecond : farUpdatesPerSecond);
            if (lodChanged)
            {
                meshFilter.sharedMesh = SlimeRenderResources.GetMesh(lod);
                currentLOD = lod;
            }

            shape = ShapeParameters();
            scale = nextScale;
            bend = nextBend;
            drag = nextDrag;
            GetFaceLayout(shape, out eyes, out mouth);
            var face = new Vector4((int)expression, UsesOpenEyes(expression) ? BlinkOpen(now) : 1f, chew,
                lod < 2 ? ExpressionPhase(now) : 0.32f);
            var surface = SurfaceParameters(detailedLighting);
            Color pigment = bodyColor;
            float elapsed = now - skillGlowStart;
            if (elapsed < skillGlowDuration)
            {
                float pulse = Mathf.Clamp01(elapsed / .06f) * (1f - Mathf.SmoothStep(0f, 1f, elapsed / skillGlowDuration));
                pigment = Color.Lerp(bodyColor, skillGlowTint, pulse * .87f);
                pigment.a = bodyColor.a;
            }
            pigment.a *= workshopOpacity;
            if (sent && shape == sentShape && scale == sentScale && bend == sentBend && drag == sentDrag &&
                eyes == sentEyes && mouth == sentMouth && face == sentFace && surface == sentSurface &&
                pigment == sentColor) return;

            ApplyProperties(meshRenderer, shape, scale, bend, drag, eyes, mouth, face, surface, pigment);
            meshRenderer.localBounds = localBounds;
            sentShape = shape; sentScale = scale; sentBend = bend; sentDrag = drag;
            sentEyes = eyes; sentMouth = mouth; sentFace = face; sentSurface = surface; sentColor = pigment;
            sent = true;
            VisualVersion++;
        }

        internal void ShowSkillGlow(Color tint, float duration)
        {
            skillGlowTint = tint;
            skillGlowStart = Time.time;
            skillGlowDuration = duration;
            nextUpdateTime = skillGlowStart;
        }

        void ApplyProperties(MeshRenderer renderer, Vector4 profile, Vector4 poseScale, Vector4 poseBend,
            Vector4 posePull, Vector4 eyeLayout, Vector4 mouthLayout, Vector4 face, Vector4 surface, Color pigment)
        {
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetVector(SlimeRenderResources.ShapeId, profile);
            properties.SetVector(SlimeRenderResources.ScaleId, poseScale);
            properties.SetVector(SlimeRenderResources.BendId, poseBend);
            properties.SetVector(SlimeRenderResources.PullId, posePull);
            properties.SetVector(SlimeRenderResources.EyesId, eyeLayout);
            properties.SetVector(SlimeRenderResources.MouthId, mouthLayout);
            properties.SetVector(SlimeRenderResources.ExpressionId, face);
            properties.SetVector(SlimeRenderResources.SurfaceId, surface);
            properties.SetColor(SlimeRenderResources.ColorId, pigment);
            properties.SetColor(MarkingId, MarkingParameters());
            renderer.SetPropertyBlock(properties);
        }

        Color MarkingParameters() => new Color(markingColor.r, markingColor.g, markingColor.b, (int)marking);

        Vector4 ShapeParameters()
        {
            float foot = Mathf.InverseLerp(0.16f, 0.5f, baseRoundness);
            float shoulder = Mathf.InverseLerp(0.5f, 1.1f, topTaper);
            float width = Mathf.Clamp(bodyWidth, 0.4f, 0.8f);
            if (silhouette == SlimeSilhouette.Classic)
                return new Vector4(width, Mathf.Lerp(0.30f, 0.48f, foot), Mathf.Lerp(0.63f, 0.85f, shoulder),
                    Mathf.Lerp(0.045f, 0.17f, shoulder));
            return new Vector4(width, Mathf.Lerp(0.22f, 0.40f, foot), Mathf.Lerp(0.77f, 0.94f, shoulder),
                Mathf.Lerp(0.025f, 0.12f, shoulder));
        }

        Vector4 SurfaceParameters(bool detailedLighting = true) =>
            new Vector4((int)finish, Mathf.Clamp01(gloss), detailedLighting ? 1f : 0f, (int)silhouette);

        void GetFaceLayout(Vector4 profile, out Vector4 eyeLayout, out Vector4 mouthLayout)
        {
            float eyeY = EyeHeight + Mathf.Clamp(eyeVerticalOffset, -0.18f, 0.15f);
            float mouthY = MouthHeight + Mathf.Clamp(mouthVerticalOffset, -0.18f, 0.2f);
            float eyeLimit = HorizontalLimit(eyeY - 0.09f, eyeY + 0.09f, profile);
            float halfSpacing = Mathf.Min(Mathf.Clamp(eyeSpacing, 0.12f, 0.6f) * 0.5f, eyeLimit - 0.155f);
            float eyeTravel = Mathf.Max(0, eyeLimit - halfSpacing - 0.155f);
            float mouthTravel = Mathf.Max(0, HorizontalLimit(mouthY - 0.095f, mouthY + 0.083f, profile) - 0.115f);
            eyeLayout = new Vector4(Mathf.Clamp(eyeHorizontalOffset, -eyeTravel, eyeTravel), eyeY, halfSpacing, 0);
            mouthLayout = new Vector4(Mathf.Clamp(mouthHorizontalOffset, -mouthTravel, mouthTravel), mouthY, 0, 0);
        }

        static float HorizontalLimit(float lower, float upper, Vector4 profile) =>
            Mathf.Min(Radius(lower, profile), Radius(upper, profile)) * 0.94f * FaceReferenceWidth / profile.x;

        void GetDeformation(out Vector4 deformationScale, out Vector4 deformationBend, out Vector4 deformationPull)
        {
            float slide = Mathf.Clamp01(glide);
            float pulse = Mathf.Sin(glidePhase) * 0.035f * slide;
            float sy = Mathf.Clamp(verticalScale + pulse, 0.55f, 1.8f);
            Vector3 direction = new Vector3(pullDirection.x, Mathf.Max(0f, pullDirection.y), pullDirection.z);
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.right;
            Vector3 offset = Vector3.Scale(direction.normalized, new Vector3(0.67f, 0.19f, 0.67f)) * Mathf.Clamp01(pull);
            Vector2 clampedLean = Vector2.ClampMagnitude(lean, 0.5f);
            float height = Mathf.Clamp(restHeight, 0.6f, 1.1f) * sy * (1f - 0.055f * slide);
            float lowerBulge = 0.075f * slide + 0.13f * Mathf.Max(0f, 1f - sy);
            deformationScale = new Vector4(1f / Mathf.Sqrt(sy), height, lowerBulge, 0);
            deformationBend = new Vector4(clampedLean.x, 0f, clampedLean.y, 0f);
            deformationPull = new Vector4(offset.x, offset.y, offset.z, 0f);
        }

        public void SetGroundGlide(float travelled, float speedFraction, float dt)
        {
            // Advance by distance so the visible compression slows down with the slide.
            glidePhase = Mathf.Repeat(glidePhase + travelled * (2f * Mathf.PI / 0.85f), 2f * Mathf.PI);
            glide = Mathf.MoveTowards(glide, Mathf.Clamp01(speedFraction), 5f * dt);
        }

        static Bounds DeformedBounds(float width, SlimeSilhouette contour, Vector4 deformationScale,
            Vector4 deformationBend, Vector4 deformationPull)
        {
            float stretch = contour == SlimeSilhouette.Classic ? 1f : 1.18f;
            float sweep = contour is SlimeSilhouette.Droplet or SlimeSilhouette.Flame ? 0.19f : 0f;
            float top = contour is SlimeSilhouette.Eared or SlimeSilhouette.Flame ? 1.12f : 1f;
            float radius = (width * stretch + sweep) * deformationScale.x * (1f + deformationScale.z);
            Vector3 extent = new Vector3(radius + Mathf.Abs(deformationBend.x) + Mathf.Abs(deformationPull.x),
                deformationScale.y * top + deformationPull.y, radius + Mathf.Abs(deformationBend.z) + Mathf.Abs(deformationPull.z));
            var bounds = new Bounds(Vector3.up * (extent.y * 0.5f), new Vector3(2f * extent.x, extent.y, 2f * extent.z));
            bounds.Expand(0.04f);
            return bounds;
        }

        static bool UsesOpenEyes(SlimeExpression value) => value is SlimeExpression.Neutral or SlimeExpression.Pleased
            or SlimeExpression.Surprised or SlimeExpression.Focused or SlimeExpression.Calling
            or SlimeExpression.Curious or SlimeExpression.Excited or SlimeExpression.Hungry or SlimeExpression.Eager
            or SlimeExpression.Worried or SlimeExpression.Teary or SlimeExpression.Playful;

        float ExpressionPhase(float now)
        {
            float speed = expression switch
            {
                SlimeExpression.Sleepy => 0.6f,
                SlimeExpression.Calling or SlimeExpression.Teary => 1.3f,
                SlimeExpression.Excited or SlimeExpression.Eager or SlimeExpression.Dizzy => 1.8f,
                SlimeExpression.Hungry or SlimeExpression.Worried => 1.1f,
                _ => 0f
            };
            return Mathf.Repeat((now - expressionEpoch) * speed, 1f);
        }

        float BlinkOpen(float now)
        {
            float duration = Mathf.Max(0.08f, blinkDuration);
            float manual = now - manualBlinkStart;
            if (manual >= 0 && manual < duration) return 1f - Mathf.Sin(Mathf.PI * manual / duration);
            if (!autoBlink) return 1f;
            float phase = Mathf.Repeat(now - blinkEpoch, Mathf.Max(0.5f, blinkInterval) + duration);
            return phase < duration ? 1f - Mathf.Sin(Mathf.PI * phase / duration) : 1f;
        }

        public void SetExpression(SlimeExpression value) => SetExpression(value, restart: false);

        public void SetExpression(SlimeExpression value, bool restart)
        {
            if (expression == value && !restart) return;
            expression = value;
            expressionEpoch = Time.time;
            nextUpdateTime = 0;
            nextCallWaveTime = 0f;
        }
        public void SetChew(float amount) => chew = Mathf.Clamp01(amount);
        public void Blink() { manualBlinkStart = Time.time; nextUpdateTime = 0; }

        public void ResetPose()
        {
            verticalScale = 1;
            lean = Vector2.zero;
            glide = pull = chew = 0f;
        }

        public void ConfigurePreviewMaterial(Material material)
        {
            var profile = ShapeParameters();
            GetFaceLayout(profile, out var eyeLayout, out var mouthLayout);
            GetDeformation(out var restScale, out var restBend, out var restPull);
            material.SetColor(SlimeRenderResources.ColorId, bodyColor);
            material.SetVector(SlimeRenderResources.ShapeId, profile);
            material.SetVector(SlimeRenderResources.ScaleId, restScale);
            material.SetVector(SlimeRenderResources.BendId, restBend);
            material.SetVector(SlimeRenderResources.PullId, restPull);
            material.SetVector(SlimeRenderResources.EyesId, eyeLayout);
            material.SetVector(SlimeRenderResources.MouthId, mouthLayout);
            material.SetVector(SlimeRenderResources.ExpressionId, PreviewFace());
            material.SetVector(SlimeRenderResources.SurfaceId, SurfaceParameters());
            material.SetColor(MarkingId, MarkingParameters());
        }

        public void RefreshEditorPreview()
        {
            if (Application.isPlaying) return;
            var renderer = GetComponent<MeshRenderer>();
            if (renderer.sharedMaterial == null) return;
            var profile = ShapeParameters();
            GetFaceLayout(profile, out var eyeLayout, out var mouthLayout);
            GetDeformation(out var poseScale, out var poseBend, out var posePull);
            ApplyProperties(renderer, profile, poseScale, poseBend, posePull, eyeLayout, mouthLayout,
                PreviewFace(), SurfaceParameters(), bodyColor);
        }

        internal void FillJellyMeshProperties(MaterialPropertyBlock block)
        {
            var profile = sentShape;
            var poseScale = sentScale;
            var poseBend = sentBend;
            var posePull = sentDrag;
            var surface = sentSurface;
            Color pigment = sentColor;
            if (!Application.isPlaying || !sent)
            {
                profile = ShapeParameters();
                GetDeformation(out poseScale, out poseBend, out posePull);
                surface = SurfaceParameters();
                pigment = bodyColor;
            }

            poseScale.w = 1f; // The mesh is already skinned. Only its shading uses the body pose.
            block.SetVector(SlimeRenderResources.ShapeId, profile);
            block.SetVector(SlimeRenderResources.ScaleId, poseScale);
            block.SetVector(SlimeRenderResources.BendId, poseBend);
            block.SetVector(SlimeRenderResources.PullId, posePull);
            block.SetVector(SlimeRenderResources.SurfaceId, surface);
            block.SetColor(SlimeRenderResources.ColorId, pigment);
            block.SetMatrix(SlimeRenderResources.BodyWorldToLocalId, transform.worldToLocalMatrix);
        }

        Vector4 PreviewFace() => new Vector4((int)expression, 1f, 0.45f, 0.32f);

        // Uses the same normalized face coordinates as the shader, including Inspector offsets.
        public Vector3 GetMouthPosition()
        {
            var profile = sent ? shape : ShapeParameters();
            var layout = mouth;
            if (!sent) GetFaceLayout(profile, out _, out layout);
            float radius = Radius(layout.y, profile);
            float x = layout.x * profile.x / FaceReferenceWidth;
            float u = Mathf.Abs(x) / Mathf.Max(0.0001f, radius);
            float z = radius * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
            GetDeformation(out var d, out var b, out var p);
            var contour = sent ? (SlimeSilhouette)sentSurface.w : silhouette;
            var radial = new Vector2(x, z) / Mathf.Max(0.0001f, radius);
            return Deform(ContourRest(layout.y, radial, radius, contour), layout.y, d, b, p) + Vector3.forward * 0.012f;
        }

        // Use the last submitted pose during play so attachments stay glued to throttled LODs.
        public void GetSurfacePose(float height, float angleDegrees, out Vector3 position, out Quaternion rotation)
        {
            var profile = shape;
            var d = scale;
            var b = bend;
            var p = drag;
            var contour = (SlimeSilhouette)sentSurface.w;
            if (!Application.isPlaying || !sent)
            {
                profile = ShapeParameters();
                GetDeformation(out d, out b, out p);
                contour = silhouette;
            }
            float y = Mathf.Clamp01(height);
            float angle = angleDegrees * Mathf.Deg2Rad;
            var radial = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            position = Deform(ContourRest(y, radial, Radius(y, profile), contour), y, d, b, p);

            float lower = Mathf.Max(0f, y - 0.009f), upper = Mathf.Min(1f, y + 0.009f);
            Vector3 tangent = Deform(ContourRest(upper, radial, Radius(upper, profile), contour), upper, d, b, p)
                - Deform(ContourRest(lower, radial, Radius(lower, profile), contour), lower, d, b, p);
            Vector3 up;
            if (y <= 0.0001f) up = Vector3.down;
            else if (y >= 0.9999f) up = Vector3.up;
            else
            {
                var turn = new Vector2(radial.y, -radial.x) * 0.033f;
                float radius = Radius(y, profile);
                Vector3 around = Deform(ContourRest(y, (radial + turn).normalized, radius, contour), y, d, b, p)
                    - Deform(ContourRest(y, (radial - turn).normalized, radius, contour), y, d, b, p);
                up = Vector3.Cross(around, tangent).normalized;
            }
            Vector3 forward = Vector3.ProjectOnPlane(tangent.normalized, up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(Vector3.forward, up);
            rotation = Quaternion.LookRotation(forward.normalized, up);
        }

        static Vector3 Deform(Vector3 rest, float y, Vector4 d, Vector4 b, Vector4 p)
        {
            float low = 1f - y;
            float radial = d.x * (1f + d.z * low * low);
            return new Vector3(rest.x * radial, rest.y * d.y, rest.z * radial)
                + (Vector3)b * (y * y) + (Vector3)p * (0.25f * y + 0.9f * low * low);
        }

        internal void DeformRestAccessory(Vector3[] rest, Vector3[] destination, Matrix4x4 meshToBody)
        {
            var d = scale;
            var b = bend;
            var p = drag;
            if (!sent) GetDeformation(out d, out b, out p);
            float restSize = Mathf.Clamp(restHeight, 0.6f, 1.1f);
            Matrix4x4 bodyToMesh = meshToBody.inverse;
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 point = meshToBody.MultiplyPoint3x4(rest[i]);
                point.y /= restSize;
                destination[i] = bodyToMesh.MultiplyPoint3x4(Deform(point, Mathf.Clamp01(point.y), d, b, p));
            }
        }

        // Keep this rest profile in sync with SlimeSilhouette.hlsl for mouth and accessory placement.
        static Vector3 ContourRest(float y, Vector2 radial, float radius, SlimeSilhouette contour)
        {
            var rest = new Vector3(radial.x * radius, y, radial.y * radius);
            switch (contour)
            {
                case SlimeSilhouette.Pudding:
                    radius *= 1f + 0.027f * (1f - Ramp(0.30f, 0.64f, y));
                    return new Vector3(radial.x * radius, y, radial.y * radius * 0.95f);
                case SlimeSilhouette.Eared:
                    float ears = Ramp(0.75f, 0.99f, Mathf.Abs(radial.x) * 0.94f + radial.y * 0.34f)
                        * (1f - Ramp(0.018f, 0.182f, Mathf.Abs(y - 0.793f)));
                    return new Vector3(rest.x * (1f + 0.045f * ears), y + 0.135f * ears, rest.z * 0.95f);
                case SlimeSilhouette.Droplet:
                    float neck = Ramp(0.46f, 1f, y);
                    radius *= Mathf.Lerp(1.01f, 0.88f, neck);
                    return new Vector3(radial.x * radius - 0.060f * neck, y, radial.y * radius * 0.96f);
                case SlimeSilhouette.Flame:
                    float curl = Ramp(0.50f, 1f, y);
                    float lick = Ramp(0.61f, 0.98f, radial.x * 0.96f + radial.y * 0.28f)
                        * (1f - Ramp(0.012f, 0.18f, Mathf.Abs(y - 0.71f)));
                    radius *= Mathf.Lerp(1.01f, 0.88f, curl);
                    return new Vector3(radial.x * radius - 0.070f * curl, y + 0.085f * lick, radial.y * radius * 0.95f);
                case SlimeSilhouette.RoundedParcel:
                    radius *= 1f + .23f * Ramp(.38f,.79f,y) * (1f - Ramp(.86f,1f,y));
                    float x2 = radial.x * radial.x, z2 = radial.y * radial.y;
                    radius /= Mathf.Sqrt(Mathf.Sqrt(Mathf.Max(.0001f, x2 * x2 + z2 * z2)));
                    return new Vector3(radial.x * radius, y, radial.y * radius * .91f);
                case SlimeSilhouette.Boulder:
                    float corners = radial.x * radial.y;
                    radius *= (0.985f + 0.24f * corners * corners) * (1f + 0.025f * (1f - Ramp(0.63f, 0.97f, y)));
                    return new Vector3(radial.x * radius, y, radial.y * radius * 0.95f);
                default:
                    return rest;
            }
        }

        static float Ramp(float a, float b, float value)
        {
            float t = Mathf.InverseLerp(a, b, value);
            return t * t * t * (t * (6f * t - 15f) + 10f);
        }

        static float Cap(float t)
        {
            // Average the squared cap deficit across the join so its curvature reaches zero gradually.
            const float blend = 0.32f;
            const float normalization = 1f + blend * blend / 3f;
            if (t <= 1f - blend) return Mathf.Sqrt(t * (2f - t) / normalization);
            float edge = Mathf.Max(0f, 1f + blend - t);
            return Mathf.Sqrt(1f - edge * edge * edge / (6f * blend * normalization));
        }

        static float Radius(float y, Vector4 s)
        {
            y = Mathf.Clamp01(y);
            return s.x * Cap(y / s.y) * Cap((1f - y) / s.z) * (1f - s.w * y);
        }

        void OnDisable()
        {
            if (workshopTransparent != null) Destroy(workshopTransparent);
            workshopTransparent = null;
            workshopLight = false;
            workshopOpacity = 1f;
            if (callWaves != null)
            {
                callWaves.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                callWaves.gameObject.SetActive(false);
                nextCallWaveTime = 0f;
            }
            if (!acquired) return;
            meshFilter.sharedMesh = previewMesh;
            meshRenderer.sharedMaterial = previewMaterial;
            meshRenderer.SetPropertyBlock(null);
            meshRenderer.ResetLocalBounds();
            SlimeRenderResources.Release(this);
            acquired = sent = VisualsActive = false;
        }

        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Color previousColor = Gizmos.color;
            Gizmos.color = bodyColor;
            Gizmos.matrix = transform.localToWorldMatrix;
            var profile = ShapeParameters();
            for (int plane = 0; plane < 2; plane++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 previous = Vector3.zero;
                    for (int i = 1; i <= 48; i++)
                    {
                        float y = i / 48f;
                    Vector2 radial = plane == 0 ? new Vector2(side, 0f) : new Vector2(0f, side);
                    Vector3 point = ContourRest(y, radial, Radius(y, profile), silhouette);
                    point.y *= restHeight;
                        Gizmos.DrawLine(previous, point);
                        previous = point;
                    }
                }
            Gizmos.matrix = previousMatrix;
            Gizmos.color = previousColor;
        }
    }
}
