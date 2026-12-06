using UnityEngine;

namespace BelowTheFlame.Visual
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class CloudSeaLayer : MonoBehaviour
    {
        [SerializeField] private Color cloudColor = Color.white;
        [SerializeField, Range(0f, 1f)] private float cloudOpacity = 1f;
        [Tooltip("Height in scene units relative to the CloudSea_Low origin.")]
        [SerializeField] private float cloudLayerHeight;
        [Tooltip("Horizontal scale of the card footprint.")]
        [SerializeField, Min(0.05f)] private float cloudScale = 1f;
        [SerializeField] private Vector2 scrollDirection = Vector2.right;
        [Tooltip("Texture repeats per second.")]
        [SerializeField, Min(0f)] private float scrollSpeed = 0.00065f;
        [SerializeField] private bool animationEnabled = true;

        [Tooltip("Radial distances for inner fade start and end, then outer fade start and end.")]
        [SerializeField] private Vector4 edgeRange = new(-1f, -0.5f, 0.78f, 1f);
        [SerializeField] private Vector2 textureOffset;

        private static readonly int Tint = Shader.PropertyToID("_CloudTint");
        private static readonly int Controls = Shader.PropertyToID("_CloudControls");
        private static readonly int EdgeRange = Shader.PropertyToID("_EdgeRange");

        private MeshRenderer cardRenderer;
        private MaterialPropertyBlock properties;
        private Vector2 phase;
        private bool settingsDirty;

        private void OnEnable()
        {
            cardRenderer = GetComponent<MeshRenderer>();
            properties ??= new MaterialPropertyBlock();
            ApplySettings();
        }

        private void OnValidate() => settingsDirty = true;

        private void Update()
        {
            if (settingsDirty)
                ApplySettings();

            if (!animationEnabled || scrollSpeed <= 0f || !Application.IsPlaying(gameObject))
                return;

            phase += scrollDirection.normalized * (scrollSpeed * Time.deltaTime);
            phase.x = Mathf.Repeat(phase.x, 1f);
            phase.y = Mathf.Repeat(phase.y, 1f);
            ApplyMaterialProperties();
        }

        private void ApplySettings()
        {
            settingsDirty = false;
            Vector3 position = transform.localPosition;
            position.y = cloudLayerHeight;
            transform.localPosition = position;
            float scale = Mathf.Max(0.05f, cloudScale);
            transform.localScale = new Vector3(scale, 1f, scale);
            ApplyMaterialProperties();
        }

        private void ApplyMaterialProperties()
        {
            Vector2 offset = textureOffset + phase;
            properties.SetColor(Tint, cloudColor);
            properties.SetVector(Controls, new Vector4(offset.x, offset.y, cloudOpacity, 0f));
            properties.SetVector(EdgeRange, edgeRange);
            cardRenderer.SetPropertyBlock(properties);
        }
    }
}
