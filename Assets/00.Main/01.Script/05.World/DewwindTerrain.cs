using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindTerrain : MonoBehaviour
    {
        [SerializeField] DewwindWindCourse course;
        [SerializeField] BoxCollider[] shelter;
        [SerializeField] Collider[] windbreaks = System.Array.Empty<Collider>();
        [SerializeField] Transform[] rotors, windsocks, slidePath;

        static readonly Vector3 FieldWind = new Vector3(-.35f, 0f, .90f);
        static readonly Vector3 WindDirection = FieldWind.normalized;
        static readonly Vector3 AcrossWind = Vector3.Cross(Vector3.up, WindDirection);
        const float WallShelterDistance = 6f;

        struct WindStreak
        {
            public Vector3 Origin;
            public float Start, End, Length, Width, Lift;
            public bool HasGround;
        }

        readonly RaycastHit[] upwindHits = new RaycastHit[16];
        readonly System.Random windRandom = new();
        HashSet<Collider> walls;
        readonly WindStreak[] streaks = new WindStreak[28];
        PlayerController windObserver;
        WindRibbonVfx windVfx;
        Quaternion[] sockRest;
        Vector3[] rotorAxes;
        bool warnedOfGust;

        void Awake()
        {
            walls = new HashSet<Collider>(windbreaks);
            sockRest = new Quaternion[windsocks.Length];
            for (int i = 0; i < windsocks.Length; i++) sockRest[i] = windsocks[i].rotation;
            rotorAxes = new Vector3[rotors.Length];
            for (int i = 0; i < rotors.Length; i++)
                rotorAxes[i] = rotors[i].InverseTransformDirection(rotors[i].parent.right);
        }

        void Update()
        {
            if (GameManager.Night)
            {
                for (int i=0; i<windsocks.Length; i++) windsocks[i].rotation = sockRest[i];
                return;
            }
            float time = Time.time;
            bool gust = course.IsTailwind(time);
            bool warning = course.IsWarning(time);
            if (warning && !warnedOfGust && windObserver != null && windObserver.isActiveAndEnabled)
            {
                GameManager.PlayWorldSound(GameSound.GustWarning,
                    windObserver.FeetPosition - transform.right * 2.5f, .78f);
                warnedOfGust = true;
            }
            else if (!warning)
                warnedOfGust = false;
            float agitation = gust ? 1f : warning ? .5f : .18f;
            AdvanceRotors(gust, Time.deltaTime);
            for (int i = 0; i < windsocks.Length; i++)
            {
                float lift = -20f * agitation + Mathf.Sin(time * 8f + i) * (3f + agitation * 6f);
                float sway = Mathf.Sin(time * 5.1f + i) * (3f + agitation * 11f);
                windsocks[i].rotation = Quaternion.Euler(lift, sway, 0f) * sockRest[i];
            }
        }

        internal void AdvanceRotors(bool tailwind, float seconds)
        {
            if (!tailwind) return;
            for (int i = 0; i < rotors.Length; i++)
                if (ExposedWindAt(rotors[i].position, true) != Vector3.zero)
                    rotors[i].Rotate(rotorAxes[i], 71f * seconds, Space.Self);
        }

        void LateUpdate() => DrawWind(Time.time);

        void OnDisable() => windVfx?.Hide();

        void OnDestroy() => windVfx?.Dispose();

        internal void ObserveWindFrom(PlayerController observer)
        {
            if (windObserver == observer) return;
            windObserver = observer;
            for (int i = 0; i < streaks.Length; i++) streaks[i].End = 0f;
            windVfx?.Hide();
        }

        internal Vector3 WindAt(Vector3 feet, bool airborne, float now)
        {
            if (!course.IsTailwind(now)) return Vector3.zero;
            return ExposedWindAt(feet, airborne, .65f);
        }

        Vector3 ExposedWindAt(Vector3 position, bool airborne, float heightOffset = 0f)
        {
            if (GameManager.Night) return Vector3.zero;
            Vector3 coastal = airborne ? course.CoastalWindAt(position) : Vector3.zero;
            Vector3 wind = coastal == Vector3.zero ? FieldWind : coastal;
            return IsSheltered(position + Vector3.up * heightOffset, wind.normalized) ? Vector3.zero : wind;
        }

        internal bool IsSheltered(Vector3 position, Vector3 direction)
        {
            foreach (var zone in shelter)
                if (Contains(zone, position)) return true;

            int count = Physics.RaycastNonAlloc(position, -direction, upwindHits, WallShelterDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (walls.Contains(upwindHits[i].collider)) return true;
            return false;
        }

        void DrawWind(float now)
        {
            if (GameManager.Night) { windVfx?.Hide(); return; }
            Camera camera = windObserver != null && windObserver.isActiveAndEnabled ? windObserver.ViewCamera : null;
            if (camera == null || !course.ShowWindVfx(now))
            {
                windVfx?.Hide();
                return;
            }

            bool gust = course.IsTailwind(now);
            windVfx ??= new WindRibbonVfx(transform, "Dewwind Tailwind VFX");
            windVfx.Begin(camera);
            DrawFieldWind(now, gust, camera.transform.position);
            course.DrawCoastalWind(this, now, gust);
            windVfx.Draw();
        }

        void DrawFieldWind(float now, bool gust, Vector3 eye)
        {
            float speed = gust ? 7f : 3.5f;
            for (int i = 0; i < streaks.Length; i++)
            {
                ref var streak = ref streaks[i];
                if (now >= streak.End) PlaceStreak(ref streak, now);
                if (!streak.HasGround) continue;

                float elapsed = now - streak.Start;
                float fade = Mathf.Sin(Mathf.PI * elapsed / (streak.End - streak.Start));
                float length = streak.Length * Mathf.Lerp(.65f, 1f, fade) * (gust ? 1f : .62f);
                Vector3 tail = streak.Origin + WindDirection * (elapsed * speed);
                Vector3 head = tail + WindDirection * length;
                if (course.CoastalWindAt((tail + head) * .5f) != Vector3.zero) continue;

                float distanceAlong = Mathf.Clamp(Vector3.Dot(eye - tail, WindDirection), 0f, length);
                float distanceToEye = (tail + WindDirection * distanceAlong - eye).magnitude;
                fade *= Mathf.InverseLerp(.85f, 2.75f, distanceToEye);
                Vector3 bend = Vector3.up * streak.Lift + AcrossWind * (i % 2 == 0 ? .09f : -.09f);
                Color tint = new Color(.76f, .99f, .92f, fade * (gust ? .72f : .37f));
                AddOutdoorRibbon(tail, head, bend, WindDirection, streak.Width, tint);
            }
        }

        internal void AddOutdoorRibbon(Vector3 tail, Vector3 head, Vector3 bend, Vector3 direction, float width, Color tint)
        {
            if (tint.a < .02f || IsSheltered(tail, direction) || IsSheltered(head, direction) ||
                IsSheltered((tail + head) * .5f + bend, direction)) return;
            windVfx.Add(tail, head, bend, width, tint);
        }

        void PlaceStreak(ref WindStreak streak, float now)
        {
            Vector3 sample = windObserver.transform.position + AcrossWind * Range(-12f, 12f) + WindDirection * Range(-14f, 9f);
            bool hasGround = Physics.Raycast(sample + Vector3.up * 8f, Vector3.down, out var floor, 24f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > .45f &&
                !(floor.collider is CharacterController);
            streak.Start = now;
            streak.End = now + (hasGround ? Range(.65f, 1.35f) : Range(.16f, .35f));
            streak.HasGround = hasGround;
            if (!hasGround) return;
            streak.Origin = floor.point + Vector3.up * Range(.65f, 2.4f);
            streak.Length = Range(2.15f, 4.2f);
            streak.Width = Range(.09f, .19f);
            streak.Lift = Range(-.17f, .19f);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)windRandom.NextDouble());

        internal bool TrySlide(Vector3 feet, Vector3 input, bool continuing, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (slidePath.Length < 2) return false;
            Vector3 entrance = slidePath[0].position;
            Vector3 exit = slidePath[slidePath.Length - 1].position;
            if (!continuing && (feet - entrance).sqrMagnitude > 2.1f * 2.1f ||
                continuing && (feet - exit).sqrMagnitude < 1.25f * 1.25f) return false;

            float closest = 1.95f * 1.95f;
            Vector3 center = Vector3.zero, downhill = Vector3.zero;
            for (int i = 0; i < slidePath.Length - 1; i++)
            {
                Vector3 a = slidePath[i].position;
                Vector3 b = slidePath[i + 1].position;
                Vector3 segment = Vector3.ProjectOnPlane(b - a, Vector3.up);
                float t = Mathf.Clamp01(Vector3.Dot(feet - a, segment) / segment.sqrMagnitude);
                Vector3 nearest = Vector3.Lerp(a, b, t);
                if (Mathf.Abs(nearest.y - feet.y) > 1.05f) continue;
                float distance = Vector3.ProjectOnPlane(nearest - feet, Vector3.up).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                center = nearest;
                downhill = segment.normalized;
            }
            if (downhill == Vector3.zero || !continuing && Vector3.Dot(downhill, input) < .1f) return false;
            Vector3 correction = Vector3.ProjectOnPlane(center - feet, Vector3.up);
            velocity = downhill * 9.1f + Vector3.ClampMagnitude(correction * 3.9f, 4.2f);
            return true;
        }

        static bool Contains(BoxCollider box, Vector3 position)
        {
            if (box == null || !box.enabled || !box.gameObject.activeInHierarchy) return false;
            Vector3 local = box.transform.InverseTransformPoint(position) - box.center;
            Vector3 half = box.size * .5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }
    }
}
