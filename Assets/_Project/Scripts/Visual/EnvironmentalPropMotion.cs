using UnityEngine;

namespace BelowTheFlame.Visual
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Below the Flame/Environmental Prop Motion")]
    public sealed class EnvironmentalPropMotion : MonoBehaviour
    {
        [Header("Rotation")]
        [SerializeField] private bool rotate;
        [SerializeField] private Vector3 rotationAxis = Vector3.up;
        [SerializeField] private float degreesPerSecond = 12f;

        [Header("Sway")]
        [SerializeField] private bool sway;
        [SerializeField] private Vector3 swayAxis = Vector3.forward;
        [SerializeField, Range(0f, 45f)] private float swayDegrees = 3f;
        [SerializeField, Min(0f)] private float swayCyclesPerSecond = 0.23f;

        [Header("Bob")]
        [SerializeField] private bool bob;
        [SerializeField, Min(0f)] private float bobDistance = 0.06f;
        [SerializeField, Min(0f)] private float bobCyclesPerSecond = 0.18f;

        [Header("Starting Phase")]
        [SerializeField] private bool randomizePhase = true;
        [SerializeField, Range(0f, 1f)] private float phase;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private float rotationTurns;
        private float swayTurns;
        private float bobTurns;
        private bool ready;

        private void Awake()
        {
            if (GetComponentInChildren<Collider>(true) || GetComponentInChildren<Collider2D>(true)
                || GetComponentInChildren<Rigidbody>(true) || GetComponentInChildren<Rigidbody2D>(true))
            {
                Debug.LogWarning("Environmental Prop Motion requires a visual-only branch.", this);
                enabled = false;
                return;
            }

            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            rotationTurns = swayTurns = bobTurns = randomizePhase ? Random.value : phase;
            ready = true;
        }

        private void LateUpdate()
        {
            if (!ready)
                return;

            float delta = Time.deltaTime;
            if (rotate)
                rotationTurns = Mathf.Repeat(rotationTurns + delta * degreesPerSecond / 360f, 1f);
            if (sway)
                swayTurns = Mathf.Repeat(swayTurns + delta * swayCyclesPerSecond, 1f);
            if (bob)
                bobTurns = Mathf.Repeat(bobTurns + delta * bobCyclesPerSecond, 1f);

            Quaternion rotation = rotate
                ? Quaternion.AngleAxis(rotationTurns * 360f, rotationAxis.normalized)
                : Quaternion.identity;
            Quaternion oscillation = sway
                ? Quaternion.AngleAxis(Wave(swayTurns) * swayDegrees, swayAxis.normalized)
                : Quaternion.identity;

            transform.SetLocalPositionAndRotation(
                restPosition + Vector3.up * (bob ? Wave(bobTurns) * bobDistance : 0f),
                restRotation * rotation * oscillation);
        }

        private void OnDisable()
        {
            if (ready)
                transform.SetLocalPositionAndRotation(restPosition, restRotation);
        }

        private static float Wave(float turns) => Mathf.Sin(turns * 2f * Mathf.PI);
    }
}
