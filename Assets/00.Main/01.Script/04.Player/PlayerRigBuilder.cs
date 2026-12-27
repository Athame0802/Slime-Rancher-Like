using UnityEngine;
using UnityEngine.Rendering.Universal;
using SlimePrototype;

namespace SlimeRancher
{
    public sealed class PlayerRigBuilder : MonoBehaviour
    {
        internal const float DefaultFieldOfView = 66f;
        [Range(0.08f, 0.3f)] public float shoulderSlimeScale = 0.15f;
        public Vector3 shoulderLocalPos = new Vector3(0.36f, -0.32f, 0.66f);
        public Camera ViewCamera { get; private set; }

        GameManager game;
        GameObject foreman;
        SlimeRig rig;
        SlimePrototypeBody body;
        AudioSource voice;
        AudioClip call;
        float reactionEnd;

        void Awake()
        {
            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            ViewCamera = GetComponentInChildren<Camera>();
            if (ViewCamera == null) ViewCamera = BuildCamera();
            // Beyond the linear fog horizon the neighbouring biomes still cost draw calls.
            if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear && RenderSettings.fogEndDistance > 0f)
                ViewCamera.farClipPlane = Mathf.Min(ViewCamera.farClipPlane, RenderSettings.fogEndDistance + 7f);
            ViewCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        void Start()
        {
            game = GameManager.Instance;
            if (game == null) return;
            var prefab = Resources.Load<GameObject>("Slimes/ForemanSlime");
            if (prefab == null) return;
            foreman = Instantiate(prefab, ViewCamera.transform, false);
            foreman.transform.localPosition = shoulderLocalPos;
            foreman.transform.localRotation = Quaternion.Euler(0f, 208f, 0f);
            foreman.transform.localScale = Vector3.one * shoulderSlimeScale;
            rig = foreman.GetComponent<SlimeRig>();
            body = foreman.GetComponentInChildren<SlimePrototypeBody>();
            body.viewCamera = ViewCamera;
            voice = foreman.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.volume = 0.25f;
            foreman.AddComponent<EffectVolume>();
            call = CreateCall();
            SetVisible(game.IsWorkMode);
            game.WorkModeChanged += SetVisible;
            game.OrderAccepted += ReactToOrder;
        }

        void OnDestroy()
        {
            if (game != null)
            {
                game.WorkModeChanged -= SetVisible;
                game.OrderAccepted -= ReactToOrder;
            }
            if (call != null) Destroy(call);
        }

        Camera BuildCamera()
        {
            var go = new GameObject("Camera");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>();
            camera.nearClipPlane = 0.045f;
            camera.fieldOfView = DefaultFieldOfView;
            go.AddComponent<AudioListener>();
            return camera;
        }

        void SetVisible(bool on)
        {
            foreman.SetActive(on);
            reactionEnd = 0f;
            if (!on) return;
            rig.Play(SlimeMotion.Idle, true);
            body.SetExpression(SlimeExpression.Happy);
        }

        void ReactToOrder()
        {
            if (!foreman.activeInHierarchy) return;
            reactionEnd = Time.time + 0.8f;
            rig.Play(SlimeMotion.Order, true);
            body.Blink();
            body.SetExpression(SlimeExpression.Calling, restart: true);
            voice.PlayOneShot(call);
        }

        void Update()
        {
            if (reactionEnd <= 0f || Time.time < reactionEnd) return;
            reactionEnd = 0f;
            body.SetExpression(SlimeExpression.Happy);
            rig.Play(SlimeMotion.Idle);
        }

        static AudioClip CreateCall()
        {
            const int rate = 24000;
            var samples = new float[(int)(rate * 0.32f)];
            float phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float u = t < 0.135f ? t / 0.135f : (t - 0.164f) / 0.156f;
                if (u < 0f || u > 1f) continue;
                float frequency = (t < 0.135f ? 535f : 700f) + 160f * Mathf.Sin(Mathf.PI * u)
                    + 22f * Mathf.Sin(2f * Mathf.PI * 23f * t);
                phase += 2f * Mathf.PI * frequency / rate;
                float envelope = Mathf.Sin(u * Mathf.PI);
                samples[i] = envelope * envelope * (0.60f * Mathf.Sin(phase) + 0.24f * Mathf.Sin(phase * 2f));
            }
            var clip = AudioClip.Create("Foreman call", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
