using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using UnityEngine;

namespace BelowTheFlame.World
{
    /// <summary>
    /// T44 유적 벽화 (재앙 4컷). 평소에는 어둡게 보이고, 강불을 든 플레이어가 가까이 오면 문양이 발광한다
    /// (석판 문양과 같은 규칙: 강불 + 시야 반경 안). 머티리얼은 Emission을 켜 두고 Emission Map = 그림.
    /// 그림을 다시 그리면 Art/Story의 같은 파일을 덮어쓰면 된다.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class Mural : MonoBehaviour
    {
        [SerializeField] private float idleGlow = 0.08f;
        [SerializeField] private float litGlow = 1.1f;
        [SerializeField] private float fadeSpeed = 3f;
        [SerializeField] private Color glowTint = new Color(1f, 0.6f, 0.3f);

        private Renderer rend;
        private MaterialPropertyBlock mpb;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        /// <summary>현재 발광 세기 (0~litGlow).</summary>
        public float Glow { get; private set; }
        public bool Revealed { get; private set; }

        private void Awake()
        {
            rend = GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
            Glow = idleGlow;
            Apply();
        }

        private void LateUpdate()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || gm.Fire == null || gm.Player == null) return;
            var f = gm.Fire;
            Revealed = f.IsLit && f.Mode == FlameMode.High
                       && Vector3.Distance(gm.Player.transform.position, transform.position) <= f.LightRadius;
            Glow = Mathf.MoveTowards(Glow, Revealed ? litGlow : idleGlow, fadeSpeed * Time.deltaTime);
            Apply();
        }

        private void Apply()
        {
            rend.GetPropertyBlock(mpb);
            mpb.SetColor(EmissionId, glowTint * Glow);
            rend.SetPropertyBlock(mpb);
        }
    }
}
