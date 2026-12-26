using System.Collections.Generic;
using SlimePrototype;
using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    [RequireComponent(typeof(ShopConstruction))]
    public sealed class MagicFarmVisuals : MonoBehaviour
    {
        const int StreamCapacity = 288;
        const int SparkleCapacity = 108;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int Star = Shader.PropertyToID("_Star");
        static readonly Color Sky = new Color(0.27f, 0.73f, 1f);
        static readonly Color Ice = new Color(0.80f, 0.97f, 1f);

        struct Mote
        {
            public Vector3 origin;
            public float age, life, phase, size;
        }

        [SerializeField] Transform sprouts, lampCenter, stockAnchor, soilCenter;
        [SerializeField] Transform[] crops;
        [SerializeField] Renderer lanternCore;
        [SerializeField] Light lanternLight;
        [SerializeField] Material magicMaterial;

        readonly Mote[] streams = new Mote[StreamCapacity];
        readonly Mote[] sparkles = new Mote[SparkleCapacity];
        readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[StreamCapacity];
        ShopConstruction construction;
        ParticleSystem streamSystem, sparkleSystem, haloSystem;
        MaterialPropertyBlock coreProperties;
        float[] streamBudget;
        int streamCount, sparkleCount;
        float soilBudget, cropBudget, echoStreamBudget, charge;

        internal static MagicFarmVisuals Prefab => Resources.Load<GameObject>("Buildings/MagicFarm")?.GetComponent<MagicFarmVisuals>();
        internal bool IsBuilding => construction.IsBuilding;
        internal float ConstructionProgress => construction.Progress;
        internal Vector3 LanternPosition => lampCenter.position;
        internal Transform StockAnchor => stockAnchor;

        void Awake()
        {
            construction = GetComponent<ShopConstruction>();
        }

        Transform plantedBed, generatedBed;
        ItemId generatedCrop;
        bool carrotCollidersFitted;
        readonly List<Transform> planted = new List<Transform>();

        // The crops currently growing in the bed. The farm's seed slot is these plants themselves.
        internal IReadOnlyList<Transform> PlantedCrops()
        {
            planted.Clear();
            if (plantedBed != null)
                foreach (Transform plant in plantedBed) planted.Add(plant);
            return planted;
        }

        // Give each plant its own hit box so suction can aim at any single crop.
        void FitPlantColliders(Transform group)
        {
            foreach (Transform plant in group)
            {
                bool first = true;
                var bounds = new Bounds();
                Matrix4x4 toPlant = plant.worldToLocalMatrix;
                foreach (var part in plant.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (part.sharedMesh == null) continue;
                    var mesh = part.sharedMesh.bounds;
                    Matrix4x4 placement = toPlant * part.transform.localToWorldMatrix;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var point = placement.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents,
                            new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                        if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                        else bounds.Encapsulate(point);
                    }
                }
                if (first) continue;
                var box = plant.gameObject.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = Vector3.Max(bounds.size, Vector3.one * 0.12f);
            }
        }

        internal void SetCrop(ItemId crop)
        {
            sprouts.gameObject.SetActive(crop == ItemId.Carrot);
            if (generatedBed != null) generatedBed.gameObject.SetActive(false);
            plantedBed = null;
            if (!ItemCatalog.IsFarmCrop(crop)) return;
            if (crop == ItemId.Carrot)
            {
                if (!carrotCollidersFitted)
                {
                    FitPlantColliders(sprouts);
                    carrotCollidersFitted = true;
                }
                plantedBed = sprouts;
                return;
            }
            if (generatedBed == null || generatedCrop != crop)
            {
                if (generatedBed != null) Destroy(generatedBed.gameObject);
                generatedBed = new GameObject(ItemCatalog.DisplayName(crop)).transform;
                generatedBed.SetParent(sprouts.parent, false);
                generatedCrop = crop;
                float soilOffset = ItemCatalog.CategoryOf(crop) == FoodCategory.Fish ? .12f : -FoodItem.PlantDepth(crop);
                for (int i = 0; i < crops.Length; i++)
                {
                    var plant = FoodItem.MakeVisual(generatedBed, crop);
                    if (plant == null) continue;
                    Vector3 position = crops[i].position;
                    position.y = soilCenter.position.y + soilOffset;
                    plant.SetPositionAndRotation(position, transform.rotation * Quaternion.Euler(0f, i * 47f, 0f));
                    plant.localScale *= 0.83f;
                }
                FitPlantColliders(generatedBed);
            }
            generatedBed.gameObject.SetActive(true);
            plantedBed = generatedBed;
        }
        internal void BeginConstruction() => construction.Begin();

        internal void UpdateMagic(SlimeAgent[] workers, int[] skill, int workerPower,
            SlimePrototypeBody echo, float echoPower, float dt)
        {
            if (!isActiveAndEnabled || IsBuilding || dt <= 0f) return;
            float total = workerPower + echoPower;
            if (streamSystem == null)
            {
                if (total == 0) return;
                streamSystem = MakeParticles("Magic streams", StreamCapacity);
                sparkleSystem = MakeParticles("Soil and crop sparkles", SparkleCapacity);
                haloSystem = MakeParticles("Seed lantern halo", 1, halo: true);
                streamBudget = new float[workers.Length];
            }

            for (int i = 0; i < workers.Length; i++)
            {
                if (skill[i] <= 0)
                {
                    streamBudget[i] = 0f;
                    continue;
                }
                Vector3 start = workers[i].PickupCenter;
                start.y = Mathf.Lerp(workers[i].transform.position.y, start.y, 0.76f);
                AddStreams(ref streamBudget[i], start, skill[i], dt);
            }
            if (echo != null && echoPower > 0f)
                AddStreams(ref echoStreamBudget, echo.transform.position + Vector3.up * .36f, echoPower, dt);
            else echoStreamBudget = 0f;

            float strength = total / (total + 5f);
            charge = Mathf.MoveTowards(charge, strength, dt * (total > 0 ? 0.56f : 1.1f));
            if (total > 0)
            {
                soilBudget += 29f * strength * dt;
                cropBudget += 39f * strength * dt;
                AddSparkles(ref soilBudget, false);
                AddSparkles(ref cropBudget, true);
            }
            else
            {
                soilBudget = cropBudget = 0f;
            }

            DrawStreams(dt);
            DrawSparkles(dt);
            DrawLantern();
        }

        void AddStreams(ref float budget, Vector3 start, float power, float dt)
        {
            budget += 25f * power / (power + 3f) * dt;
            start += (LanternPosition - start).normalized * 0.20f;
            while (budget >= 1f)
            {
                budget -= 1f;
                if (streamCount >= streams.Length) continue;
                streams[streamCount++] = NewMote(start, 1.65f, 2.45f, 0.13f, 0.25f);
            }
        }

        void AddSparkles(ref float budget, bool onCrop)
        {
            while (budget >= 1f)
            {
                budget -= 1f;
                if (sparkleCount >= sparkles.Length) continue;
                Vector2 offset = Random.insideUnitCircle * (onCrop ? 0.20f : 1.62f);
                Vector3 start = onCrop
                    ? crops[Random.Range(0, crops.Length)].position + Vector3.up * Random.Range(0.22f, 0.50f)
                    : soilCenter.position + Vector3.up * Random.Range(0.02f, 0.19f);
                start += transform.TransformVector(new Vector3(offset.x, 0f, offset.y));
                sparkles[sparkleCount++] = NewMote(start, 0.66f, 1.45f, 0.14f, onCrop ? 0.30f : 0.24f);
            }
        }

        static Mote NewMote(Vector3 position, float minLife, float maxLife, float minSize, float maxSize) => new Mote
        {
            origin = position,
            life = Random.Range(minLife, maxLife),
            phase = Random.Range(0f, 2f * Mathf.PI),
            size = Random.Range(minSize, maxSize)
        };

        void DrawStreams(float dt)
        {
            Vector3 target = LanternPosition;
            int i = 0;
            while (i < streamCount)
            {
                ref var mote = ref streams[i];
                mote.age += dt;
                if (mote.age >= mote.life)
                {
                    mote = streams[--streamCount];
                    continue;
                }

                float t = mote.age / mote.life;
                float envelope = Mathf.Sin(t * Mathf.PI);
                Vector3 path = target - mote.origin;
                Vector3 side = Vector3.Cross(Vector3.up, path).normalized;
                float turn = mote.phase + t * 9f;
                Vector3 offset = side * (Mathf.Sin(turn) * 0.22f * envelope)
                    + Vector3.up * ((Mathf.Cos(turn) * 0.12f + 0.36f) * envelope);
                Color color = Color.Lerp(Sky, Ice, t * 0.68f);
                WriteParticle(i, mote.origin + path * (t * (0.73f + 0.27f * t)) + offset,
                    mote.size * Mathf.Lerp(1f, 0.69f, t), Mathf.Min(1f, envelope * 1.9f) * 0.93f, color, mote.phase * 62f);
                i++;
            }
            streamSystem.SetParticles(particles, streamCount);
        }

        void DrawSparkles(float dt)
        {
            int i = 0;
            while (i < sparkleCount)
            {
                ref var mote = ref sparkles[i];
                mote.age += dt;
                if (mote.age >= mote.life)
                {
                    mote = sparkles[--sparkleCount];
                    continue;
                }

                float t = mote.age / mote.life;
                float glow = Mathf.Sin(t * Mathf.PI);
                float twinkle = glow * glow * (0.78f + 0.22f * Mathf.Cos(t * 12f + mote.phase));
                Vector3 drift = new Vector3(Mathf.Cos(mote.phase), 2.2f, Mathf.Sin(mote.phase)) * (0.11f * t);
                WriteParticle(i, mote.origin + drift, mote.size * (0.58f + 0.52f * glow), twinkle * 0.94f,
                    Color.Lerp(Ice, Sky, 0.24f), mote.phase * 42f + 28f * t);
                i++;
            }
            sparkleSystem.SetParticles(particles, sparkleCount);
        }

        void DrawLantern()
        {
            float pulse = 0.93f + 0.07f * Mathf.Sin(Time.time * 4.3f);
            float glow = (0.65f * Mathf.Sqrt(charge) + 0.35f * charge) * pulse;
            lanternLight.enabled = glow > 0.001f;
            lanternLight.intensity = 3.7f * glow;
            coreProperties ??= new MaterialPropertyBlock();
            coreProperties.SetColor(Emission, new Color(0.33f, 0.90f, 1f) * (4.1f * glow));
            lanternCore.SetPropertyBlock(coreProperties);
            WriteParticle(0, LanternPosition, 0.50f + 0.92f * glow, glow * 0.88f, Sky, Time.time * 17f);
            haloSystem.SetParticles(particles, glow > 0.001f ? 1 : 0);
        }

        void WriteParticle(int index, Vector3 position, float size, float alpha, Color color, float rotation)
        {
            color.a = alpha;
            particles[index] = new ParticleSystem.Particle
            {
                position = position,
                startColor = color,
                startSize = size,
                rotation = rotation,
                startLifetime = 1f,
                remainingLifetime = 1f
            };
        }

        ParticleSystem MakeParticles(string label, int max, bool halo = false)
        {
            var particleObject = new GameObject(label);
            particleObject.SetActive(false);
            particleObject.transform.SetParent(transform, false);
            var system = particleObject.AddComponent<ParticleSystem>();
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.maxParticles = max;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = magicMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
            {
                ParticleSystemVertexStream.Position,
                ParticleSystemVertexStream.Color,
                ParticleSystemVertexStream.UV
            });
            if (halo)
            {
                var properties = new MaterialPropertyBlock();
                properties.SetFloat(Star, 0f);
                renderer.SetPropertyBlock(properties);
            }
            particleObject.SetActive(true);
            system.Play();
            return system;
        }

        internal void ClearMagic()
        {
            if (streamSystem == null) return;
            streamCount = sparkleCount = 0;
            soilBudget = cropBudget = echoStreamBudget = charge = 0f;
            System.Array.Clear(streamBudget, 0, streamBudget.Length);
            streamSystem.Clear();
            sparkleSystem.Clear();
            DrawLantern();
        }

        void OnDisable() => ClearMagic();
    }
}
