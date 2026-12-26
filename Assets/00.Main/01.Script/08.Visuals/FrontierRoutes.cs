using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    internal sealed class FrontierRoutes
    {
        readonly Dictionary<Collider, (FrontierCrossing Route, Vector3 Checkpoint)> landings = new();
        readonly FrontierCrossing[] crossings;
        FrontierCrossing lastCrossing;
        Vector3 lastLanding;

        internal FrontierRoutes(FrontierCrossing[] crossings)
        {
            this.crossings = crossings;
            foreach (var route in crossings)
            foreach (var landing in route.Landings)
                if (landing.surface != null)
                    landings.Add(landing.surface, (route, landing.checkpoint));
        }

        internal bool IsOnApproach(Vector3 feet)
        {
            foreach (var route in crossings)
            {
                if (route == null || !route.isActiveAndEnabled) continue;
                Vector3 start = route.StartPoint;
                Vector3 end = route.EndPoint;
                Vector3 path = SlimeNavigation.Flat(end - start);
                if (path.sqrMagnitude < .01f) continue;
                float t = Vector3.Dot(SlimeNavigation.Flat(feet - start), path) / path.sqrMagnitude;
                if (t <= 0f || t >= 1f) continue;
                Vector3 offset = feet - Vector3.Lerp(start, end, t);
                // Allow for the sideways shelves and jumps above them, and ignore separate floors.
                if (Mathf.Abs(offset.y) < 3.5f && SlimeNavigation.Flat(offset).sqrMagnitude < 36f)
                    return true;
            }
            return false;
        }

        internal bool CheckCrossings(Vector3 feet, bool grounded, out Vector3 recovery)
        {
            recovery = default;
            if (grounded)
            {
                if (Physics.Raycast(feet + Vector3.up * .14f, Vector3.down, out var floor, .5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    landings.TryGetValue(floor.collider, out var landing))
                {
                    lastCrossing = landing.Route;
                    lastLanding = landing.Checkpoint;
                }
                return false;
            }

            if (lastCrossing == null) return false;
            Vector3 checkpoint = lastCrossing.transform.TransformPoint(lastLanding);
            if (feet.y >= checkpoint.y - 3f) return false;

            Vector3 start = lastCrossing.StartPoint;
            Vector3 end = lastCrossing.EndPoint;
            Vector3 path = SlimeNavigation.Flat(end - start);
            float t = Mathf.Clamp01(Vector3.Dot(SlimeNavigation.Flat(feet - start), path) / path.sqrMagnitude);
            if (SlimeNavigation.Flat(feet - Vector3.Lerp(start, end, t)).sqrMagnitude > 144f) return false;
            recovery = checkpoint;
            return true;
        }
    }
}
