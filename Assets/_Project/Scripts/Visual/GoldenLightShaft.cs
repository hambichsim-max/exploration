using UnityEngine;

namespace BelowTheFlame.Visual
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GoldenLightShaft : MonoBehaviour
    {
        [SerializeField] private MeshRenderer[] planes = System.Array.Empty<MeshRenderer>();
        [SerializeField, Min(0.01f)] private float length = 5.5f;
        [SerializeField, Min(0.01f)] private float width = 1.45f;
        [SerializeField, Range(0f, 0.25f)] private float opacity = 0.065f;
        [SerializeField, Range(0f, 1f)] private float pulseAmount = 0.14f;
        [SerializeField, Min(0f)] private float pulseCyclesPerSecond = 0.065f;

        private static readonly int ShaftControls = Shader.PropertyToID("_ShaftControls");
        private Vector4 appliedControls;
        private MaterialPropertyBlock properties;
        private bool applied;
        private float appliedAmount;
        private float appliedRate;

        private void OnEnable() => applied = false;

        private void Update()
        {
            var controls = new Vector4(length, width, opacity, 0f);
            if (applied && controls == appliedControls && pulseAmount == appliedAmount
                && pulseCyclesPerSecond == appliedRate)
                return;

            applied = true;
            appliedControls = controls;
            appliedAmount = pulseAmount;
            appliedRate = pulseCyclesPerSecond;
            properties ??= new MaterialPropertyBlock();

            foreach (MeshRenderer plane in planes)
            {
                if (!plane)
                    continue;

                plane.transform.localScale = new Vector3(width, length, 1f);
                plane.transform.localPosition = Vector3.down * (length * 0.5f);
                plane.GetPropertyBlock(properties);
                properties.SetVector(ShaftControls, new Vector4(opacity, pulseAmount, pulseCyclesPerSecond, 0f));
                plane.SetPropertyBlock(properties);
            }
        }

    }
}
