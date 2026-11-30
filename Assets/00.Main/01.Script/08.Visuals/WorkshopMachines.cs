using UnityEngine;
using UnityEngine.Rendering;

namespace SlimeRancher
{
    internal sealed class WorkshopMachines
    {
        internal static readonly Vector3 FireWorkerBase = new Vector3(0f, 0.39f, 0.58f);
        internal static Vector3 WasherCenter(int i) => new Vector3((i - 1) * 1.93f, 0.92f, -0.145f);

        sealed class DrumLoad
        {
            readonly float travelRadius, grip;
            Vector2 velocity;
            float spin;
            internal Vector2 Position { get; private set; }
            internal float Roll { get; private set; }

            internal DrumLoad(float travelRadius, float grip, float startingAngle)
            {
                this.travelRadius = travelRadius;
                this.grip = grip;
                Position = new Vector2(Mathf.Sin(startingAngle), -Mathf.Cos(startingAngle)) * travelRadius;
                Roll = -startingAngle * Mathf.Rad2Deg;
            }

            internal void Advance(float dt, float angularSpeed)
            {
                velocity = (velocity + Vector2.down * (2.55f * dt)) * Mathf.Max(0f, 1f - 0.20f * dt);
                Vector2 next = Position + velocity * dt;
                if (next.sqrMagnitude > travelRadius * travelRadius)
                {
                    Vector2 normal = next.normalized;
                    next = normal * travelRadius;
                    float outward = Vector2.Dot(velocity, normal);
                    velocity -= normal * (Mathf.Max(0f, outward) * 1.12f);
                    var tangent = new Vector2(normal.y, -normal.x);
                    float alongWall = Vector2.Dot(velocity, tangent);
                    float dragged = Mathf.MoveTowards(alongWall, angularSpeed * travelRadius, grip * dt);
                    velocity += tangent * (dragged - alongWall);
                    spin = Mathf.MoveTowards(spin, -dragged * 305f, dt * 1500f);
                }
                Position = next;
                Roll = Mathf.Repeat(Roll + spin * dt, 360f);
            }
        }

        sealed class Washer
        {
            internal Transform Drum, Water;
            internal readonly Transform[] Cloth = new Transform[2];
            internal readonly DrumLoad Slime = new DrumLoad(0.232f, 7.3f, 0.18f);
            internal readonly DrumLoad[] Laundry = { new DrumLoad(0.287f, 5.6f, -0.77f), new DrumLoad(0.293f, 8.1f, 1.12f) };
            internal Light Lamp;
            internal float Elapsed, DrumAngle;
        }

        readonly Washer[] washers;
        readonly Transform copper, iron;
        readonly Light ember, flameLight;
        readonly ParticleSystem fire;

        internal WorkshopMachines(Transform root, StationKind kind, Transform[] drums, Transform[] water)
        {
            if (kind == StationKind.Laundry)
            {
                washers = new Washer[drums.Length];
                for (int i = 0; i < washers.Length; i++)
                {
                    var center = WasherCenter(i);
                    var washer = new Washer
                    {
                        Drum = drums[i],
                        Water = water[i],
                        Lamp = Lamp(root, "Drum interior light", new Vector3(center.x + 0.10f, 1.23f, 0.01f),
                            new Color(1f, 0.95f, 0.80f), 0.94f)
                    };
                    for (int n = 0; n < washer.Cloth.Length; n++)
                    {
                        var cloth = WorkshopAssets.Place(n == 0 ? "LaundryCloth" : "CleanLaundryCloth", root);
                        cloth.name = "Spinning laundry";
                        cloth.localScale = Vector3.one * 0.48f;
                        cloth.gameObject.SetActive(false);
                        washer.Cloth[n] = cloth;
                    }
                    washers[i] = washer;
                }
            }
            else
            {
                copper = OreGroup(root, "Roasting copper ore", "CopperOre");
                iron = OreGroup(root, "Roasting iron ore", "IronOre");
                ember = Lamp(root, "Red firebox light", new Vector3(-0.32f, 0.69f, 0.55f),
                    new Color(1f, 0.19f, 0.063f), 1.58f);
                flameLight = Lamp(root, "Golden firebox light", new Vector3(0.29f, 0.76f, 0.69f),
                    new Color(1f, 0.72f, 0.27f), 1.53f);
                fire = MakeFlame(root);
            }
        }

        internal void UpdateWasher(int slot, bool running, float now, float dt)
        {
            var washer = washers[slot];
            washer.Lamp.intensity = Mathf.MoveTowards(washer.Lamp.intensity, running ? 1.18f : 0f, dt * 6f);
            washer.Lamp.enabled = washer.Lamp.intensity > 0.001f;
            washer.Water.gameObject.SetActive(running);
            for (int i = 0; i < washer.Cloth.Length; i++) washer.Cloth[i].gameObject.SetActive(running);
            if (!running) return;

            float elapsed = Mathf.Min(dt, 0.075f);
            washer.Elapsed += elapsed;
            float drive = 2.46f * Mathf.Clamp(2.45f * Mathf.Sin(washer.Elapsed * 0.52f + 1f + slot * 0.3f), -1f, 1f);
            washer.DrumAngle = Mathf.Repeat(washer.DrumAngle - drive * Mathf.Rad2Deg * elapsed, 360f);
            washer.Drum.localRotation = Quaternion.AngleAxis(washer.DrumAngle, Vector3.forward);
            washer.Water.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(now * 4.6f) * 6f - drive * 2f);

            int steps = Mathf.Max(1, Mathf.CeilToInt(elapsed / 0.010f));
            float step = elapsed / steps;
            for (int i = 0; i < steps; i++)
            {
                washer.Slime.Advance(step, drive);
                foreach (var cloth in washer.Laundry) cloth.Advance(step, drive);
            }

            var center = WasherCenter(slot);
            for (int i = 0; i < washer.Cloth.Length; i++)
            {
                var load = washer.Laundry[i];
                Vector2 offset = load.Position;
                var cloth = washer.Cloth[i];
                float wobble = Mathf.Sin(load.Roll * Mathf.Deg2Rad + i);
                cloth.SetLocalPositionAndRotation(new Vector3(center.x + offset.x, center.y + offset.y, 0.076f - 0.074f * i),
                    Quaternion.Euler(12f * wobble, -13f * wobble, load.Roll));
            }
        }

        internal void WasherPose(int slot, out Vector3 center, out float roll)
        {
            var load = washers[slot].Slime;
            center = WasherCenter(slot) + (Vector3)load.Position;
            roll = load.Roll;
        }

        internal void UpdateFirebox(bool running, ItemId input, float now)
        {
            copper.gameObject.SetActive(running && input == ItemId.CopperOre);
            iron.gameObject.SetActive(running && input == ItemId.IronOre);
            ember.enabled = flameLight.enabled = running;
            if (!running)
            {
                if (fire.isEmitting) fire.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }

            float flicker = 0.70f + 0.18f * Mathf.Sin(now * 13.5f) + 0.12f * Mathf.Sin(now * 21.8f);
            ember.intensity = 2.7f * flicker;
            flameLight.intensity = 2.25f * (1.48f - flicker);
            if (!fire.isEmitting) fire.Play();
        }

        static Light Lamp(Transform root, string name, Vector3 local, Color color, float range)
        {
            var holder = new GameObject(name, typeof(Light)).transform;
            holder.SetParent(root, false);
            holder.localPosition = local;
            var lamp = holder.GetComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = color;
            lamp.range = range;
            lamp.intensity = 0f;
            lamp.shadows = LightShadows.None;
            lamp.enabled = false;
            return lamp;
        }

        static Transform OreGroup(Transform root, string name, string material)
        {
            var group = new GameObject(name).transform;
            group.SetParent(root, false);
            for (int i = 0; i < 3; i++)
            {
                var ore = WorkshopAssets.Place(material, group, new Vector3(
                    i == 0 ? -0.28f : i == 1 ? 0.26f : 0.43f, 0.435f + 0.02f * i, 0.19f + 0.10f * i));
                ore.localScale = Vector3.one * (i == 2 ? 0.85f : 1.17f);
                ore.localRotation = Quaternion.Euler(4f, 29f + i * 89f, 0f);
            }
            group.gameObject.SetActive(false);
            return group;
        }

        static Material flameMaterial;

        static ParticleSystem MakeFlame(Transform root)
        {
            var emitter = new GameObject("Flames around the fire slime");
            emitter.transform.SetParent(root, false);
            emitter.transform.localPosition = FireWorkerBase + new Vector3(0f, 0.17f, -0.015f);
            var particles = emitter.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 76;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.32f, 0.58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.67f, 1.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.40f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.26f, 0.26f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.47f, 0.13f, 0.80f), new Color(1f, 0.77f, 0.32f, 0.91f));
            var emission = particles.emission;
            emission.rateOverTime = 29f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = 0.35f;
            shape.radiusThickness = 0.33f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.angle = 11f;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.54f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0.15f)));
            var fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.62f, 0.34f), 1f) },
                new[] { new GradientAlphaKey(0.30f, 0f), new GradientAlphaKey(0.92f, 0.18f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            var shader = Resources.Load<Shader>("Workshop/FireboxFlame");
            if (flameMaterial == null && shader != null) flameMaterial = new Material(shader) { name = "Firebox flames" };
            renderer.sharedMaterial = flameMaterial != null ? flameMaterial : SuctionVortex.EffectMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return particles;
        }
    }
}
