using BelowTheFlame.Audio;
using BelowTheFlame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    /// <summary>
    /// S6 석화 해방 (로엔). 처음엔 돌 재질로 멈춰 있다가, 최초의 불꽃을 가까이 대고 E를 누르면
    /// 불빛이 스며들며 돌빛이 걷히고 원래 색·동작이 돌아온다. 다 풀리면 onReleased (대화 재생 등).
    /// 구역 복구(ZoneRestoration)와 상관없이 E 한 번으로 푸는 단독 버전. 부탁 전 잠금·외곽선은 QuestGate가 맡는다.
    /// </summary>
    public class FlameRelease : MonoBehaviour, IInteractable
    {
        [Tooltip("돌로 보일 렌더러. 비우면 자식의 모든 렌더러")]
        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [SerializeField] private Material stoneMaterial;
        [Tooltip("석상일 때 멈춰 둘 애니메이터 (풀리면 다시 움직인다)")]
        [SerializeField] private Animator animator;
        [SerializeField] private float releaseDuration = 2f;
        [SerializeField] private Color stoneTint = new Color(0.45f, 0.45f, 0.45f);
        [SerializeField, ColorUsage(false, true)] private Color glow = new Color(1f, 0.55f, 0.2f) * 2.5f;
        [SerializeField] private string prompt = "E · 불꽃으로 석화 해방";
        [SerializeField] private UnityEvent onReleased;

        public bool Released { get; private set; }
        public bool Releasing { get; private set; }
        public string Prompt => prompt;
        public bool CanInteract => !Released && !Releasing;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private Material[][] originals;
        private Material[][] fade;
        private Color[][] baseColors;
        private float t;

        private void Awake()
        {
            if (renderers == null || renderers.Length == 0)
            {
                // QuestGate가 붙인 외곽선 껍질(_Outline*)은 돌로 바꾸지 않는다
                var list = new System.Collections.Generic.List<Renderer>();
                foreach (var r in GetComponentsInChildren<Renderer>(true)) if (!r.name.StartsWith("_Outline")) list.Add(r);
                renderers = list.ToArray();
            }
            if (animator == null) animator = GetComponentInChildren<Animator>();
            originals = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                originals[i] = renderers[i].sharedMaterials;
                if (stoneMaterial == null) continue;
                var arr = new Material[originals[i].Length];
                for (int k = 0; k < arr.Length; k++) arr[k] = stoneMaterial;
                renderers[i].sharedMaterials = arr;
            }
            if (animator != null) animator.speed = 0f;   // 석상: 멈춘 자세
        }

        public void Interact(PlayerInteraction by) => Release();

        public void Release()
        {
            if (!CanInteract) return;
            Releasing = true;
            t = 0f;
            Sfx.Play(SfxId.Ignite);
            // 원래 재질 사본에 돌빛을 덮었다가 걷어낸다
            fade = new Material[renderers.Length][];
            baseColors = new Color[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || originals[i] == null) continue;
                fade[i] = new Material[originals[i].Length];
                baseColors[i] = new Color[originals[i].Length];
                for (int k = 0; k < originals[i].Length; k++)
                {
                    var m = new Material(originals[i][k]);
                    baseColors[i][k] = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
                    m.EnableKeyword("_EMISSION");
                    fade[i][k] = m;
                }
                renderers[i].sharedMaterials = fade[i];
            }
            Apply(0f);
        }

        private void Update()
        {
            if (!Releasing) return;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, releaseDuration));
            Apply(k);
            if (k >= 1f) Finish();
        }

        private void Apply(float k)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                if (fade == null || fade[i] == null) continue;
                for (int j = 0; j < fade[i].Length; j++)
                {
                    var m = fade[i][j];
                    if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, Color.Lerp(stoneTint * baseColors[i][j], baseColors[i][j], k));
                    if (m.HasProperty(EmissionId)) m.SetColor(EmissionId, glow * Mathf.Sin(k * Mathf.PI));   // 불빛이 스며들었다 사라짐
                }
            }
            if (animator != null) animator.speed = k;
        }

        private void Finish()
        {
            Releasing = false;
            Released = true;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null && originals[i] != null) renderers[i].sharedMaterials = originals[i];
            if (animator != null) animator.speed = 1f;
            onReleased?.Invoke();
        }
    }
}
