using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindMeadow : MonoBehaviour
    {
        [SerializeField] GameObject previewPlayer, previewManager, previewLight;
        [SerializeField] Transform arrival, legendSpawn;
        [SerializeField] DewwindWindCourse course;
        [SerializeField] Material clearSky;
        [SerializeField] GameObject[] vaneLights = System.Array.Empty<GameObject>();
        [SerializeField] DewwindBridge bridge;
        [SerializeField] DewwindCliffDoor legendDoor;
        [SerializeField] DewwindVane[] vanes;
        [SerializeField, Min(0f)] float legendReturnSeconds = 600f;
        Material ranchSky;
        SlimeAgent legend;
        bool openingReward, legendPresent;
        float legendReturnAt, nextAttempt;
        int alignedVanes;
        WindmillRune windmillRune;
        WorldWaterSurface previewOcean;

        internal bool WindNow => course != null && course.IsTailwind(Time.time);
        internal bool CanPullWindmillLever =>
            !legendPresent && !openingReward && (legendDoor == null || legendDoor.IsClosed) &&
            Time.time >= legendReturnAt && alignedVanes == 7 && WindNow;

        void Awake()
        {
            if (previewManager != null) previewManager.SetActive(true);
            if (previewPlayer != null) previewPlayer.SetActive(true);
            if (previewLight != null) previewLight.SetActive(true);
        }

        void Start()
        {
            if (FindFirstObjectByType<ShellwayTide>() == null)
                previewOcean = new WorldWaterSurface(transform, transform.position, false);
            if (legendDoor == null) return;
            if (bridge != null) bridge.Retire();
            foreach (var indicator in vaneLights)
                if (indicator != null) indicator.SetActive(false);
            foreach (var interaction in GetComponentsInChildren<DewwindInteraction>(true))
            {
                if (interaction.name != "A5 Windmill lever") continue;
                windmillRune = WindmillRune.Create(interaction.transform);
                break;
            }
        }

        void OnDestroy() => previewOcean?.Dispose();

        internal void SetVisit(PlayerController player, bool visiting)
        {
            if (visiting)
            {
                ranchSky = RenderSettings.skybox;
                if (clearSky != null) RenderSettings.skybox = clearSky;
            }
            else RenderSettings.skybox = ranchSky;
            player.SetMeadowCourse(visiting ? course : null, arrival, this);
        }

        internal void SetVane(int index, bool aligned)
        {
            if (aligned) alignedVanes |= 1 << index;
            else alignedVanes &= ~(1 << index);
            if (legendDoor == null && vaneLights != null && index < vaneLights.Length && vaneLights[index] != null)
                vaneLights[index].SetActive(aligned);
        }

        internal void PullWindmillLever()
        {
            if (!CanPullWindmillLever) return;
            var mechanism = legendDoor != null ? legendDoor.transform : bridge != null ? bridge.transform : transform;
            GameManager.PlayWorldSound(GameSound.Lever, mechanism.position, .76f);
            if (legendDoor != null) legendDoor.Open();
            else bridge?.Deploy();
            openingReward = true;
        }

        void Update()
        {
            UpdateReward(Time.time);
            int count = (alignedVanes & 1) + ((alignedVanes >> 1) & 1) + ((alignedVanes >> 2) & 1);
            windmillRune?.SetProgress(count, CanPullWindmillLever);
        }

        internal void UpdateReward(float now)
        {
            if (legendPresent && legend == null)
            {
                legendPresent = false;
                legendReturnAt = now + legendReturnSeconds;
            }
            if (legendReturnAt > 0f && now >= legendReturnAt && (legendDoor == null || legendDoor.TryClose()))
            {
                legendReturnAt = 0f;
                foreach (var vane in vanes) vane.ResetVane();
            }
            if (!openingReward || now < nextAttempt || !(legendDoor != null ? legendDoor.IsOpen : bridge != null && bridge.IsOpen)) return;
            nextAttempt = now + .35f;
            var prefab = SlimeAgent.PrefabFor(SlimeKind.Windseed);
            if (prefab == null) return;
            var motor = prefab.GetComponent<CharacterController>();
            Vector3 point = legendSpawn.position + Vector3.up * (motor.skinWidth + 0.04f + motor.height * 0.5f - motor.center.y);
            if (!SlimeAgent.HasSpawnClearance(prefab, point)) return;
            legend = Instantiate(prefab, point, legendSpawn.rotation);
            legendPresent = true;
            openingReward = false;
        }
    }
}
