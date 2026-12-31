using UnityEngine;

namespace SlimeRancher
{
    public sealed class DewwindVane : MonoBehaviour
    {
        [SerializeField] Transform swivel;
        [SerializeField] MeshRenderer[] glowSails;
        [SerializeField] Material[] alignedMaterials;
        [SerializeField, Range(0, 2)] int index;
        [SerializeField, Range(1, 3)] int turnsToAlign = 1;

        const float TurnSpeed = 300f;

        DewwindMeadow meadow;
        Material[] unlit;
        Quaternion rest;
        int turns;
        float angle, targetAngle;
        bool aligned;

        void Awake()
        {
            meadow = GetComponentInParent<DewwindMeadow>();
            rest = swivel.localRotation;
            unlit = new Material[glowSails.Length];
            for (int i = 0; i < glowSails.Length; i++) unlit[i] = glowSails[i].sharedMaterial;
        }

        internal int SavedTurns => turns << (index*2);
        internal void RestoreTurns(int packed)
        {
            turns = (packed >> (index*2)) & 3;
            angle = targetAngle = turns * 90;
            swivel.localRotation = Quaternion.AngleAxis(angle, Vector3.up) * rest;
            SetAligned(turns == turnsToAlign);
        }

        internal void Turn()
        {
            if (GameManager.Night) return;
            turns = (turns + 1) % 4;
            targetAngle += 90f;
            SetAligned(false);
            GameManager.PlayWorldSound(GameSound.Vane, swivel.position, .69f);
        }

        void Update()
        {
            if (angle == targetAngle) return;
            angle = Mathf.MoveTowards(angle, targetAngle, TurnSpeed * Time.deltaTime);
            swivel.localRotation = Quaternion.AngleAxis(angle, Vector3.up) * rest;
            if (angle != targetAngle) return;
            angle = targetAngle = Mathf.Repeat(angle, 360f);
            SetAligned(turns == turnsToAlign);
        }

        internal void ResetVane()
        {
            turns = 0;
            angle = targetAngle = 0f;
            swivel.localRotation = rest;
            SetAligned(false);
        }

        void SetAligned(bool value)
        {
            if (aligned == value) return;
            aligned = value;
            for (int i = 0; i < glowSails.Length; i++)
                glowSails[i].sharedMaterial = value ? alignedMaterials[i] : unlit[i];
            meadow.SetVane(index, value);
        }
    }
}
