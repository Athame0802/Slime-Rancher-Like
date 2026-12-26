using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindBridge : MonoBehaviour
    {
        [SerializeField] Transform deck, lever;
        [SerializeField] Collider deckFloor, lockedCrossing;
        [SerializeField] GameObject returnGate;

        const float DeploymentSeconds = 1.25f;
        Quaternion deckAtRest, leverAtRest;
        float progress;
        bool deploying;

        internal bool IsOpen => progress >= 1f;

        void Awake()
        {
            deckAtRest = deck.rotation;
            if (lever != null) leverAtRest = lever.rotation;
            deckFloor.enabled = false;
            lockedCrossing.enabled = true;
            returnGate.SetActive(true);
            Pose();
        }

        internal void Deploy()
        {
            if (deploying || IsOpen) return;
            deploying = true;
            GameManager.PlayWorldSound(GameSound.Gate, deck.position, .66f);
        }

        internal void Retire()
        {
            if (deck != null) deck.gameObject.SetActive(false);
            if (deckFloor != null) deckFloor.enabled = false;
            if (lockedCrossing != null) lockedCrossing.gameObject.SetActive(false);
            if (returnGate != null) returnGate.SetActive(false);
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (!deploying) return;
            progress = Mathf.MoveTowards(progress, 1f, Time.deltaTime / DeploymentSeconds);
            Pose();
            if (!IsOpen) return;
            deploying = false;
            deckFloor.enabled = true;
            lockedCrossing.enabled = false;
            returnGate.SetActive(false);
        }

        void Pose()
        {
            float amount = Mathf.SmoothStep(0f, 1f, progress);
            deck.rotation = Quaternion.AngleAxis(Mathf.Lerp(-84f, 0f, amount), Vector3.forward) * deckAtRest;
            if (lever != null) lever.rotation = Quaternion.AngleAxis(36f * amount, Vector3.forward) * leverAtRest;
        }
    }
}
