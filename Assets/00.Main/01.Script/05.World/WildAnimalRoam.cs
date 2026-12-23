using UnityEngine;

namespace SlimeRancher
{
    internal sealed class WildAnimalRoam
    {
        const float BodyRadius = .27f;
        const float BodyHeight = .72f;
        readonly Vector3 home;
        readonly float range, speed, stride;
        Vector3 position, destination;
        Quaternion facing;
        float step, pause;

        internal WildAnimalRoam(Vector3 home, float range, float speed, float stride, Vector3 start)
        {
            this.home = home;
            this.range = range;
            this.speed = speed;
            this.stride = stride;
            position = destination = start;
            facing = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        internal static bool TrySpawn(Camera camera, Vector3 home, float range, out Vector3 position,
            float visibilityDistance = float.PositiveInfinity)
        {
            position = home;
            if (camera == null) return false;
            Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(camera);
            for (int i = 0; i < 20; i++)
            {
                Vector2 offset = Random.insideUnitCircle * range;
                Vector3 sample = home + new Vector3(offset.x, 0f, offset.y);
                if (!SlimeNavigation.TryStand(sample, BodyRadius, BodyHeight, out var ground, true, vertical: .65f))
                    continue;
                float distanceSquared = (ground - camera.transform.position).sqrMagnitude;
                if (distanceSquared < 3.1f * 3.1f) continue;
                var bounds = new Bounds(ground + Vector3.up * .4f, new Vector3(1.6f, 1.15f, 1.6f));
                if (distanceSquared <= visibilityDistance * visibilityDistance &&
                    GeometryUtility.TestPlanesAABB(frustum, bounds)) continue;
                position = ground;
                return true;
            }
            return false;
        }

        internal void Advance(float delta, out Vector3 displayPosition, out Quaternion rotation)
        {
            Vector3 heading = SlimeNavigation.Flat(destination - position);
            if (heading.sqrMagnitude < .018f)
            {
                pause -= delta;
                if (pause <= 0f) ChooseDestination();
            }
            else
            {
                Vector3 direction = heading.normalized;
                facing = Quaternion.RotateTowards(facing, Quaternion.LookRotation(direction), delta * 395f);
                Vector3 next = position + Vector3.ClampMagnitude(heading, speed * delta);
                if (SlimeNavigation.TryStand(next, BodyRadius, BodyHeight, out var ground))
                {
                    position = ground;
                    step += delta * 21f;
                }
                else destination = position;
            }

            float hop = heading.sqrMagnitude < .018f ? 0f : Mathf.Max(0f, Mathf.Sin(step)) * stride;
            displayPosition = position + Vector3.up * hop;
            rotation = facing * Quaternion.Euler(hop * -85f, 0f, hop * 30f);
        }

        void ChooseDestination()
        {
            pause = Random.Range(.45f, 1.35f);
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset = Random.insideUnitCircle * range;
                Vector3 sample = home + new Vector3(offset.x, 0f, offset.y);
                if (SlimeNavigation.Flat(sample - position).sqrMagnitude < .8f ||
                    !SlimeNavigation.TryStand(sample, BodyRadius, BodyHeight, out var ground, vertical: .65f) ||
                    !SlimeNavigation.ClearSegment(position, ground, BodyRadius, BodyHeight)) continue;
                destination = ground;
                return;
            }
        }
    }
}
