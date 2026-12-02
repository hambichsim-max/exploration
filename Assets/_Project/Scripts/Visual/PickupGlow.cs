using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 표현 전용 (T84): 주울 수 있는 물건(바닥 공고 등)이 눈에 띄게 은은하게 빛나며 숨쉬듯 깜빡인다.
    /// 자식 렌더러의 _EmissionColor를 PropertyBlock으로 바꾸고(머티리얼에 Emission이 켜져 있어야 함),
    /// 자식 Light가 있으면 밝기도 같이 맥동한다. 물건을 주워 꺼지면 같이 꺼진다.
    /// </summary>
    public class PickupGlow : MonoBehaviour
    {
        [SerializeField] private Color glowColor = new Color(0.8f, 0.92f, 1f);
        [Tooltip("발광 세기 (최소~최대 사이를 오간다)")]
        [SerializeField] private float minEmission = 0.5f;
        [SerializeField] private float maxEmission = 1.8f;
        [Tooltip("한 번 밝아졌다 어두워지는 데 걸리는 시간 (초)")]
        [SerializeField] private float period = 1.6f;

        [Tooltip("종이가 바닥에서 떠 있는 높이와 오르내림 폭 (m). 바닥 룬과 구분되게 살짝 띄운다")]
        [SerializeField] private float hover = 0.08f;
        [SerializeField] private float bob = 0.04f;
        [Tooltip("천천히 좌우로 흔들리는 각도")]
        [SerializeField] private float wobbleDeg = 6f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private Renderer[] renderers;
        private Light glowLight;
        private float lightMax;
        private MaterialPropertyBlock mpb;
        private float seed;
        private Transform visual;
        private Vector3 visualPos;
        private Quaternion visualRot;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            glowLight = GetComponentInChildren<Light>();
            if (glowLight != null) lightMax = glowLight.intensity;
            mpb = new MaterialPropertyBlock();
            seed = Random.value * 10f;
            // 렌더러가 자식이면 그 자식만 띄워 흔든다 (콜라이더·QuestItem이 있는 루트는 그대로)
            if (renderers.Length > 0 && renderers[0].transform != transform)
            {
                visual = renderers[0].transform;
                visualPos = visual.localPosition;
                visualRot = visual.localRotation;
            }
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.State == GameState.Paused) return;

            float k = 0.5f + 0.5f * Mathf.Sin((Time.time + seed) * Mathf.PI * 2f / Mathf.Max(0.2f, period));
            float e = Mathf.Lerp(minEmission, maxEmission, k);
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(EmissionId, glowColor * e);
                r.SetPropertyBlock(mpb);
            }
            if (visual != null)
            {
                float t = Time.time + seed;
                visual.localPosition = visualPos + Vector3.up * (hover + bob * Mathf.Sin(t * 2.1f));
                visual.localRotation = visualRot * Quaternion.Euler(Mathf.Sin(t * 1.3f) * wobbleDeg, 0f, Mathf.Sin(t * 1.7f) * wobbleDeg * 0.6f);
            }
            if (glowLight != null) glowLight.intensity = lightMax * Mathf.Lerp(0.55f, 1f, k);
        }
    }
}
