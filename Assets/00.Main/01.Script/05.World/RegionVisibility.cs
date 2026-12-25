using System.Collections.Generic;
using UnityEngine;

namespace SlimeRancher
{
    // Only static scenery is registered. Gates, habitats and production keep simulating.
    [DefaultExecutionOrder(200)]
    public sealed class RegionVisibility : MonoBehaviour
    {
        const float CellSize = 20f;
        const float WakeMargin = 8f;
        readonly List<Cell> cells = new();
        readonly List<ParticleSystem> effects = new();
        readonly HashSet<ParticleSystem> paused = new();
        Camera view;
        Vector3 previous;
        float lastRange;
        bool initialized;
        float nextWildCheck;

        sealed class Cell
        {
            public Bounds bounds;
            public bool detail;
            public bool hidden;
            public readonly List<Renderer> renderers = new();

            public void Hide(bool value)
            {
                if (hidden == value) return;
                hidden = value;
                foreach (var renderer in renderers)
                    if (renderer) renderer.forceRenderingOff = value;
            }
        }

        void Register(GameObject region)
        {
            if (!region) return;
            var grid = new Dictionary<(int, int, bool), Cell>();
            foreach (var renderer in region.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff || renderer.GetComponentInParent<IFieldItem>(true) != null) continue;
                if (!(renderer is MeshRenderer) && !(renderer is ParticleSystemRenderer)) continue;
                var bounds = renderer.bounds;
                if (renderer is ParticleSystemRenderer)
                    bounds = new Bounds(renderer.transform.position, Vector3.one * 16f);
                // Shared sea and horizon meshes extend far beyond the owning region.
                if (bounds.size.sqrMagnitude > 300f * 300f || bounds.size == Vector3.zero) continue;
                var center = bounds.center;
                bool detail = bounds.size.sqrMagnitude < 2.25f &&
                              !renderer.GetComponentInParent<RegionGate>(true);
                var key = (Mathf.FloorToInt(center.x / CellSize), Mathf.FloorToInt(center.z / CellSize), detail);
                if (!grid.TryGetValue(key, out var cell))
                {
                    cell = new Cell { bounds = bounds, detail = detail };
                    grid.Add(key, cell);
                    cells.Add(cell);
                }
                cell.bounds.Encapsulate(bounds);
                cell.renderers.Add(renderer);
            }
            foreach (var effect in region.GetComponentsInChildren<ParticleSystem>(true))
                if (effect.GetComponentInParent<IFieldItem>(true) == null) effects.Add(effect);
        }

        void LateUpdate()
        {
            if (Time.timeScale == 0f) return;
            if (!view) view = Camera.main;
            if (!view) return;
            if (!initialized)
            {
                var frontiers = GameObject.Find("SR_Frontiers");
                if (frontiers)
                    foreach (Transform region in frontiers.transform) Register(region.gameObject);
                Register(GameObject.Find("Dewwind Meadow"));
                initialized = true;
            }

            var position = view.transform.position;
            float range = view.farClipPlane;
            if (RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear)
                range = Mathf.Min(range, RenderSettings.fogEndDistance);
            if (Time.time >= nextWildCheck || (previous - position).sqrMagnitude > 64f)
            {
                nextWildCheck = Time.time + 0.25f;
                SlimeSpawner.UpdateWildActivity(position, range);
            }
            if (range == lastRange && (previous - position).sqrMagnitude < 4f) return;
            previous = position;
            lastRange = range;
            Refresh(position, range);
        }

        void Refresh(Vector3 position, float range)
        {
            foreach (var cell in cells)
            {
                // Separate thresholds prevent flicker when walking along a boundary.
                float distance = range * (cell.detail ? 0.8f : 1f);
                if (!cell.hidden) distance += WakeMargin;
                cell.Hide(cell.bounds.SqrDistance(position) > distance * distance);
            }
            foreach (var effect in effects)
            {
                if (!effect || !effect.gameObject.activeInHierarchy) continue;
                float distance = (effect.transform.position - position).sqrMagnitude;
                float wakeRange = Mathf.Max(0f, range - WakeMargin);
                if (distance > range * range && effect.isPlaying)
                {
                    effect.Pause(false);
                    paused.Add(effect);
                }
                else if (distance <= wakeRange * wakeRange && paused.Remove(effect) && effect.isPaused)
                    effect.Play(false);
            }
        }

        void OnDisable()
        {
            foreach (var cell in cells) cell.Hide(false);
            foreach (var effect in paused)
                if (effect && effect.isPaused && effect.gameObject.activeInHierarchy) effect.Play(false);
            paused.Clear();
            SlimeSpawner.UpdateWildActivity(Vector3.zero, float.PositiveInfinity);
            lastRange = 0;
        }
    }
}
