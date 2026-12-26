using System;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class ShopConstruction : MonoBehaviour
    {
        [Serializable]
        sealed class Stage
        {
            public Transform part;
            [Min(0f)] public float start;
            [Min(0.05f)] public float travel = 0.36f;
            public Vector3 approach = Vector3.up;
            [Min(0f)] public float dustRadius;
            [NonSerialized] public Vector3 position, scale;
            [NonSerialized] public Quaternion rotation;
            [NonSerialized] public bool landed, settled;
        }

        const float SettleTime = 0.30f;
        [SerializeField] Stage[] stages;
        [SerializeField] Vector2 guardOffset = new Vector2(3.05f, 1.96f);
        Transform worksite;
        ParticleSystem dust;
        float elapsed, finishTime;

        public bool IsBuilding { get; private set; }
        internal float Progress => finishTime > 0f ? Mathf.Clamp01(elapsed / finishTime) : 0f;

        internal void Begin()
        {
            if (IsBuilding) return;
            IsBuilding = true;
            elapsed = 0f;
            finishTime = 0f;
            MarkWorksite();
            foreach (var stage in stages)
            {
                finishTime = Mathf.Max(finishTime, stage.start + stage.travel + SettleTime);
                stage.position = stage.part.localPosition;
                stage.rotation = stage.part.localRotation;
                stage.scale = stage.part.localScale;
                stage.landed = false;
                stage.settled = false;
                stage.part.gameObject.SetActive(false);
            }

            dust = ConstructionDust.Create(transform);
        }

        void MarkWorksite()
        {
            worksite = new GameObject("Construction guards").transform;
            worksite.SetParent(transform, false);
            for (int side = -1; side <= 1; side += 2)
                WorkshopAssets.Place("ConstructionGuard", worksite, new Vector3(side * guardOffset.x, 0f, guardOffset.y));
        }

        void Update()
        {
            if (!IsBuilding) return;
            float dt = Time.deltaTime;
            elapsed += dt;
            bool complete = true;
            for (int i = 0; i < stages.Length; i++)
            {
                var stage = stages[i];
                if (stage.settled) continue;
                float age = elapsed - stage.start;
                if (age >= stage.travel + SettleTime)
                {
                    Restore(stage);
                    Land(stage);
                    stage.settled = true;
                    continue;
                }
                complete = false;
                if (age < 0f) continue;
                if (!stage.part.gameObject.activeSelf) stage.part.gameObject.SetActive(true);

                if (age < stage.travel)
                {
                    float fall = age / stage.travel;
                    float remaining = 1f - fall * fall;
                    float tilt = (i % 2 == 0 ? 4f : -4f) * remaining;
                    stage.part.SetLocalPositionAndRotation(stage.position + stage.approach * remaining,
                        stage.rotation * Quaternion.Euler(0f, 0f, tilt));
                    continue;
                }

                Land(stage);

                float settle = Mathf.Clamp01((age - stage.travel) / SettleTime);
                float rebound = Mathf.Sin(settle * Mathf.PI) * (1f - settle);
                float squash = (1f - settle) * (1f - settle);
                stage.part.SetLocalPositionAndRotation(stage.position + Vector3.up * (0.13f * rebound), stage.rotation);
                stage.part.localScale = Vector3.Scale(stage.scale,
                    new Vector3(1f + 0.026f * squash, 1f - 0.075f * squash + 0.035f * rebound, 1f + 0.026f * squash));
            }

            if (complete) Finish();
        }

        void Land(Stage stage)
        {
            if (stage.landed) return;
            stage.landed = true;
            if (stage.dustRadius <= 0f) return;
            Vector3 position = stage.part.parent.TransformPoint(stage.position);
            ConstructionDust.Emit(dust, position, stage.dustRadius);
            GameAudio.PlayConstructionImpact(position, Mathf.InverseLerp(.2f, 2.8f, stage.dustRadius));
        }

        void Finish()
        {
            IsBuilding = false;
            foreach (var stage in stages) Restore(stage);
            Destroy(worksite.gameObject);
            if (dust != null) Destroy(dust.gameObject, ConstructionDust.Lifetime);
            if (isActiveAndEnabled)
                GameManager.PlayWorldSound(GameSound.ConstructionComplete, transform.position, .76f);
        }

        static void Restore(Stage stage)
        {
            stage.part.SetLocalPositionAndRotation(stage.position, stage.rotation);
            stage.part.localScale = stage.scale;
            stage.part.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (IsBuilding) Finish();
        }
    }
}
