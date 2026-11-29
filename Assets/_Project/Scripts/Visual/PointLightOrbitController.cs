using UnityEngine;

namespace BelowTheFlame.Visual
{
    public sealed class PointLightOrbitController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform orbitCenter;
        [SerializeField] private Light pointLight01;
        [SerializeField] private Light pointLight02;

        [Header("Orbit Settings")]
        [Tooltip("Angular speed in degrees per second.")]
        [Min(0f)]
        [SerializeField] private float orbitSpeed = 30f;
        [SerializeField] private bool clockwise = true;
        [SerializeField] private bool autoPlay = true;
        [Tooltip("Toggle during Play Mode to pause or resume the orbit.")]
        [SerializeField] private bool isPlaying;

        [Header("Radius Settings")]
        [Tooltip("Use each light's placed radius. Turn off to apply Radius Multiplier.")]
        [SerializeField] private bool useInitialRadius = true;
        [Min(0f)]
        [SerializeField] private float radiusMultiplier = 1f;

        [Header("Height Settings")]
        [Tooltip("Keep each light at its starting world Y. Turn off to allow runtime height edits.")]
        [SerializeField] private bool lockInitialHeight = true;

        [Header("Debug Settings")]
        [SerializeField] private bool showOrbitGizmos = true;

        private const float FullCircle = 2f * Mathf.PI;
        private const int GizmoSegments = 64;

        private OrbitStart firstOrbit;
        private OrbitStart secondOrbit;
        private float angleTravelled;
        private bool initialized;

        private readonly struct OrbitStart
        {
            public readonly Vector3 Position;
            public readonly Vector3 Offset;
            public readonly float Height;
            public readonly float Radius;
            public readonly float Angle;

            public OrbitStart(Vector3 position, Vector3 center)
            {
                Position = position;
                Offset = Position - center;
                Height = Position.y;
                Radius = new Vector2(Offset.x, Offset.z).magnitude;
                Angle = Mathf.Atan2(Offset.z, Offset.x);
            }
        }

        private void Start()
        {
            if (!orbitCenter || !pointLight01 || !pointLight02 ||
                pointLight01.type != LightType.Point || pointLight02.type != LightType.Point ||
                pointLight01.transform == pointLight02.transform ||
                orbitCenter.IsChildOf(pointLight01.transform) ||
                orbitCenter.IsChildOf(pointLight02.transform))
            {
                Debug.LogWarning("Assign an orbit center and two distinct Point Lights, with the center outside the light hierarchies.", this);
                enabled = false;
                return;
            }

            Vector3 center = orbitCenter.position;
            firstOrbit = new OrbitStart(pointLight01.transform.position, center);
            secondOrbit = new OrbitStart(pointLight02.transform.position, center);
            initialized = true;
            isPlaying = autoPlay;
        }

        private void Update()
        {
            if (!isPlaying || !orbitCenter || !pointLight01 || !pointLight02)
                return;

            float direction = clockwise ? -1f : 1f;
            angleTravelled = Mathf.Repeat(
                angleTravelled + direction * orbitSpeed * Mathf.Deg2Rad * Time.deltaTime, FullCircle);

            Vector3 center = orbitCenter.position;
            MoveLight(pointLight01.transform, firstOrbit, center);
            MoveLight(pointLight02.transform, secondOrbit, center);
        }

        private void MoveLight(Transform lightTransform, OrbitStart orbit, Vector3 center)
        {
            float height = lockInitialHeight ? orbit.Height : lightTransform.position.y;
            lightTransform.position = PointOnOrbit(center, height, GetRadius(orbit), orbit.Angle + angleTravelled);
        }

        private float GetRadius(OrbitStart orbit)
        {
            return useInitialRadius ? orbit.Radius : orbit.Radius * Mathf.Max(0f, radiusMultiplier);
        }

        private static Vector3 PointOnOrbit(Vector3 center, float height, float radius, float angle)
        {
            return new Vector3(center.x + radius * Mathf.Cos(angle), height, center.z + radius * Mathf.Sin(angle));
        }

        private void OnDrawGizmosSelected()
        {
            if (!showOrbitGizmos || !orbitCenter)
                return;

            Vector3 center = orbitCenter.position;
            Color previousColor = Gizmos.color;
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(center, 0.05f);
            DrawOrbit(pointLight01, firstOrbit, center, Color.yellow);
            DrawOrbit(pointLight02, secondOrbit, center, Color.cyan);
            Gizmos.color = previousColor;
        }

        private void DrawOrbit(Light light, OrbitStart start, Vector3 center, Color color)
        {
            if (!light)
                return;

            Vector3 position = light.transform.position;
            OrbitStart orbit = Application.isPlaying && initialized ? start : new OrbitStart(position, center);
            float height = lockInitialHeight ? orbit.Height : position.y;
            float radius = GetRadius(orbit);

            Gizmos.color = color;
            Gizmos.DrawLine(center, position);
            Gizmos.DrawLine(new Vector3(center.x, height, center.z), position);
            Vector3 previous = PointOnOrbit(center, height, radius, 0f);
            for (int i = 1; i <= GizmoSegments; i++)
            {
                Vector3 next = PointOnOrbit(center, height, radius, FullCircle * i / GizmoSegments);
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
