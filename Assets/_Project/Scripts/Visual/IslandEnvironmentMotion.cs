using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BelowTheFlame.Visual
{
    [DisallowMultipleComponent]
    public sealed class IslandEnvironmentMotion : MonoBehaviour
    {
        [Serializable]
        private sealed class Cloud
        {
            public Vector3 center;
            public Vector3 size = new Vector3(9f, 1.8f, 4f);
            [Tooltip("Horizontal radii of the closed path, in scene units.")]
            public Vector2 travel = new Vector2(14f, 3f);
            [Tooltip("Speed in scene units per second along the longer path axis.")]
            [Min(0f)] public float speed = 0.45f;
            [Range(0f, 1f)] public float phase;
            [NonSerialized] public Transform visual;
            [NonSerialized] public float cycle;
        }

        [Serializable]
        private sealed class Banner
        {
            public Vector3 basePosition;
            public float yaw;
            [Tooltip("Wind cycles per second.")]
            [Min(0f)] public float speed = 0.72f;
            [Tooltip("Cloth deflection in scene units.")]
            [Min(0f)] public float strength = 0.12f;
            [Range(0f, 1f)] public float phase;
            [NonSerialized] public Mesh mesh;
            [NonSerialized] public Vector3[] rest;
            [NonSerialized] public Vector3[] bent;
            [NonSerialized] public float cycle;
            [NonSerialized] public float appliedStrength;
        }

        [SerializeField] private Material cloudMaterial;
        [SerializeField] private Material decorationMaterial;
        [SerializeField] private Cloud[] clouds = Array.Empty<Cloud>();
        [SerializeField] private Banner[] banners = Array.Empty<Banner>();
        [SerializeField] private Transform plazaModel;
        [Tooltip("Degrees per second.")]
        [Min(0f)]
        [SerializeField] private float ringSpeed = 15f;
        [Min(0.15f)]
        [SerializeField] private float ringRadius = 0.78f;
        [SerializeField] private float ringLift = 0.32f;

        private const float FullTurn = Mathf.PI * 2f;
        private Mesh cloudMesh, standMesh, ringMesh;
        private Transform rotor;
        private float ringAngle;
        private float previousRadius;
        private Vector3 ringCenter;

        private void Awake()
        {
            if (cloudMaterial && clouds.Length > 0)
            {
                cloudMesh = IslandEnvironmentMeshes.CreateCloud();
                for (int i = 0; i < clouds.Length; i++)
                {
                    Cloud cloud = clouds[i];
                    cloud.cycle = cloud.phase * FullTurn;
                    cloud.visual = CreateVisual($"Cloud {i + 1}", cloudMesh, cloudMaterial, transform);
                    ApplyCloud(cloud);
                }
            }

            if (!decorationMaterial)
                return;

            if (banners.Length > 0)
            {
                standMesh = IslandEnvironmentMeshes.CreateBannerStand();
                for (int i = 0; i < banners.Length; i++)
                {
                    Banner banner = banners[i];
                    banner.cycle = banner.phase * FullTurn;
                    Transform stand = CreateVisual($"Banner {i + 1}", standMesh, decorationMaterial, transform);
                    stand.SetLocalPositionAndRotation(banner.basePosition, Quaternion.Euler(0f, banner.yaw, 0f));
                    banner.mesh = IslandEnvironmentMeshes.CreateBannerCloth(out banner.rest);
                    banner.bent = (Vector3[])banner.rest.Clone();
                    CreateVisual("Cloth", banner.mesh, decorationMaterial, stand);
                    ApplyBanner(banner);
                }
            }

            MeshRenderer crown = FindCrown();
            if (crown)
            {
                ringCenter = transform.InverseTransformPoint(crown.bounds.center);
                ringCenter.y = transform.InverseTransformPoint(crown.bounds.max).y;
                ringMesh = IslandEnvironmentMeshes.CreateRing();
                rotor = CreateVisual("Plaza ornament ring", ringMesh, decorationMaterial, transform);
                ApplyRing();
            }
        }

        private MeshRenderer FindCrown()
        {
            if (!plazaModel)
                return null;

            foreach (MeshRenderer renderer in plazaModel.GetComponentsInChildren<MeshRenderer>())
                if (renderer.name == "CentralPlaza_CrownStar")
                    return renderer;

            return null;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            foreach (Cloud cloud in clouds)
            {
                if (!cloud.visual)
                    continue;

                float radius = Mathf.Max(0.01f, Mathf.Max(Mathf.Abs(cloud.travel.x), Mathf.Abs(cloud.travel.y)));
                cloud.cycle = Mathf.Repeat(cloud.cycle + cloud.speed * dt / radius, FullTurn);
                ApplyCloud(cloud);
            }

            foreach (Banner banner in banners)
            {
                if (!banner.mesh || (banner.appliedStrength == banner.strength
                    && (banner.strength == 0f || banner.speed == 0f || dt == 0f)))
                    continue;

                banner.cycle = Mathf.Repeat(banner.cycle + banner.speed * dt * FullTurn, FullTurn);
                ApplyBanner(banner);
            }

            if (rotor)
            {
                ringAngle = Mathf.Repeat(ringAngle + ringSpeed * dt, 360f);
                ApplyRing();
            }
        }

        private static void ApplyCloud(Cloud cloud)
        {
            cloud.visual.localPosition = cloud.center + new Vector3(
                Mathf.Cos(cloud.cycle) * cloud.travel.x, 0f, Mathf.Sin(cloud.cycle) * cloud.travel.y);
            if (cloud.visual.localScale != cloud.size)
                cloud.visual.localScale = cloud.size;
        }

        private static void ApplyBanner(Banner banner)
        {
            float strength = Mathf.Max(0f, banner.strength);
            if (banner.appliedStrength != strength)
            {
                Bounds bounds = IslandEnvironmentMeshes.ClothBounds;
                bounds.Expand(new Vector3(0f, 0f, strength * 2.6f));
                banner.mesh.bounds = bounds;
                banner.appliedStrength = strength;
            }

            for (int i = 0; i < banner.rest.Length; i++)
            {
                Vector3 point = banner.rest[i];
                float drape = Mathf.Clamp01((IslandEnvironmentMeshes.ClothTop - point.y) / IslandEnvironmentMeshes.ClothLength);
                float wave = Mathf.Sin(banner.cycle + point.x * 5f - drape * 2f)
                    + 0.23f * Mathf.Sin(banner.cycle * 2f - point.x * 7f);
                point.z += wave * strength * drape * drape;
                banner.bent[i] = point;
            }

            banner.mesh.SetVertices(banner.bent, 0, banner.bent.Length, MeshUpdateFlags.DontRecalculateBounds);
        }

        private void ApplyRing()
        {
            rotor.SetLocalPositionAndRotation(ringCenter + Vector3.up * ringLift,
                Quaternion.Euler(0f, ringAngle, 0f));
            if (!Mathf.Approximately(previousRadius, ringRadius))
            {
                rotor.localScale = Vector3.one * ringRadius;
                previousRadius = ringRadius;
            }
        }

        private static Transform CreateVisual(string label, Mesh mesh, Material material, Transform parent)
        {
            var visual = new GameObject(label);
            visual.transform.SetParent(parent, false);
            visual.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return visual.transform;
        }

        private void OnDestroy()
        {
            foreach (Banner banner in banners)
                if (banner.mesh)
                    Destroy(banner.mesh);

            if (cloudMesh) Destroy(cloudMesh);
            if (standMesh) Destroy(standMesh);
            if (ringMesh) Destroy(ringMesh);
        }
    }
}
