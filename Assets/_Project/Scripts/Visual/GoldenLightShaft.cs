using UnityEngine;

namespace BelowTheFlame.Visual
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GoldenLightShaft : MonoBehaviour
    {
        [System.Serializable]
        private struct DayPhase
        {
            [Range(0f, 1f)] public float intensity;
            public Vector3 rotationOffset;
            [Range(0f, 1f)] public float pulseMultiplier;
            [Range(0f, 1f)] public float warmth;

            public DayPhase(float intensity, Vector3 rotationOffset, float pulseMultiplier, float warmth)
            {
                this.intensity = intensity;
                this.rotationOffset = rotationOffset;
                this.pulseMultiplier = pulseMultiplier;
                this.warmth = warmth;
            }
        }

        [SerializeField] private MeshRenderer[] planes = System.Array.Empty<MeshRenderer>();
        [SerializeField, Min(0.01f)] private float length = 5.5f;
        [SerializeField, Min(0.01f)] private float width = 1.45f;
        [SerializeField, Range(0f, 0.25f)] private float opacity = 0.065f;
        [SerializeField, Range(0f, 1f)] private float pulseAmount = 0.14f;
        [SerializeField, Min(0f)] private float pulseCyclesPerSecond = 0.065f;

        [Header("Time of Day")]
        [SerializeField] private bool reactToTimeOfDay = false;
        [SerializeField, Range(0f, 24f)] private float startHour = 12f;
        [Tooltip("Real-time minutes per in-game day. Zero uses Start Hour as a fixed time.")]
        [SerializeField, Min(0f)] private float dayDurationMinutes = 24f;
        [SerializeField] private DayPhase morning = new(0.82f, new Vector3(5f, 0f, 0f), 0.92f, 0.2f);
        [SerializeField] private DayPhase day = new(1f, Vector3.zero, 1f, 0f);
        [SerializeField] private DayPhase sunset = new(0.78f, new Vector3(10f, 0f, 0f), 0.95f, 0.65f);
        [SerializeField] private DayPhase night = new(0.025f, new Vector3(6f, 0f, 0f), 0.85f, 0f);

        [Header("Drift")]
        [SerializeField, Min(0f)] private float driftCyclesPerSecond = 0.008f;
        [SerializeField, Min(0f)] private float driftAngleDegrees = 0.7f;
        [SerializeField, Min(0f)] private float driftDistance = 0.035f;
        [SerializeField] private bool useIndividualOffset = true;

        private static readonly int ShaftControls = Shader.PropertyToID("_ShaftControls");
        private static readonly int Tint = Shader.PropertyToID("_Tint");

        private MaterialPropertyBlock properties;
        private Vector4 appliedControls;
        private Vector2 appliedSize;
        private float appliedWarmth;
        private bool applied;
        private bool motionActive;
        private Vector3 anchorPosition;
        private Quaternion anchorRotation;
        private float instancePhase;
        private double nextMaterialUpdate;

        private void OnEnable()
        {
            applied = false;
            nextMaterialUpdate = 0;
            uint seed = unchecked((uint)GetInstanceID() * 2654435761u);
            instancePhase = (seed >> 8) / 16777216f * (2f * Mathf.PI);
        }

        private void OnValidate()
        {
            applied = false;
            nextMaterialUpdate = 0;
        }

        private void OnDisable()
        {
            if (!motionActive)
                return;

            RestorePlacement();
            Apply(opacity, pulseAmount, 0f, 0f);
        }

        private void Update()
        {
            if (!reactToTimeOfDay || !Application.IsPlaying(gameObject))
            {
                RestorePlacement();
                Apply(opacity, pulseAmount, 0f, 0f);
                return;
            }

            if (!motionActive)
            {
                anchorPosition = transform.localPosition;
                anchorRotation = transform.localRotation;
                motionActive = true;
                nextMaterialUpdate = 0;
            }

            double elapsed = Time.timeSinceLevelLoadAsDouble;
            float hour = Mathf.Repeat(startHour + (dayDurationMinutes > 0f
                ? (float)(elapsed * 0.4 / dayDurationMinutes)
                : 0f), 24f);
            DayPhase phase = EvaluatePhase(hour);

            float offset = useIndividualOffset ? instancePhase : 0f;
            float wave = driftCyclesPerSecond > 0f
                ? (float)(elapsed * driftCyclesPerSecond % 1.0) * (2f * Mathf.PI) + offset
                : 0f;
            float sway = Mathf.Sin(wave);
            float slide = driftCyclesPerSecond > 0f ? Mathf.Cos(wave) : 0f;
            transform.localPosition = anchorPosition + anchorRotation * (Vector3.right * (slide * driftDistance));
            transform.localRotation = anchorRotation * Quaternion.Euler(
                phase.rotationOffset + new Vector3(0f, sway * driftAngleDegrees, sway * driftAngleDegrees * 0.25f));

            // The shader handles the continuous pulse. The phase and tint change much more slowly.
            if (elapsed >= nextMaterialUpdate)
            {
                nextMaterialUpdate = elapsed + 0.1;
                Apply(opacity * phase.intensity, pulseAmount * phase.pulseMultiplier, offset, phase.warmth);
            }
        }

        private DayPhase EvaluatePhase(float hour)
        {
            if (hour < 7f)
                return Blend(night, morning, (hour - 4f) / 3f);
            if (hour < 12f)
                return Blend(morning, day, (hour - 7f) / 5f);
            if (hour < 18f)
                return Blend(day, sunset, (hour - 12f) / 6f);
            if (hour < 22f)
                return Blend(sunset, night, (hour - 18f) / 4f);
            return night;
        }

        private static DayPhase Blend(DayPhase from, DayPhase to, float t)
        {
            t = Mathf.SmoothStep(0f, 1f, t);
            return new DayPhase(
                Mathf.Lerp(from.intensity, to.intensity, t),
                Vector3.Lerp(from.rotationOffset, to.rotationOffset, t),
                Mathf.Lerp(from.pulseMultiplier, to.pulseMultiplier, t),
                Mathf.Lerp(from.warmth, to.warmth, t));
        }

        private void RestorePlacement()
        {
            if (!motionActive)
                return;

            transform.SetLocalPositionAndRotation(anchorPosition, anchorRotation);
            motionActive = false;
        }

        private void Apply(float currentOpacity, float currentPulse, float pulsePhase, float warmth)
        {
            var size = new Vector2(width, length);
            var controls = new Vector4(currentOpacity, currentPulse, pulseCyclesPerSecond, pulsePhase);
            bool resize = !applied || size != appliedSize;
            if (!resize && controls == appliedControls && warmth == appliedWarmth)
                return;

            applied = true;
            appliedControls = controls;
            appliedSize = size;
            appliedWarmth = warmth;
            properties ??= new MaterialPropertyBlock();

            foreach (MeshRenderer plane in planes)
            {
                if (!plane)
                    continue;

                if (resize)
                {
                    plane.transform.localScale = new Vector3(width, length, 1f);
                    plane.transform.localPosition = Vector3.down * (length * 0.5f);
                }

                plane.GetPropertyBlock(properties);
                properties.SetVector(ShaftControls, controls);
                Material material = plane.sharedMaterial;
                if (material && material.HasProperty(Tint))
                {
                    Color tint = material.GetColor(Tint);
                    tint.g *= 1f - warmth * 0.13f;
                    tint.b *= 1f - warmth * 0.30f;
                    properties.SetColor(Tint, tint);
                }
                plane.SetPropertyBlock(properties);
            }
        }
    }
}
