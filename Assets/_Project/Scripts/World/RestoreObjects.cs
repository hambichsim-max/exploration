using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    /// <summary>
    /// T53 기본 복구 대상: 기존 기능만 호출한다 (새 메시 생성·복잡한 변형 없음).
    /// 오브젝트 켜기/끄기, 조명 켜기, 머티리얼 교체·발광, Animator, 문 열기, 회전 장치.
    /// 연출(playEffect)일 때만 조명이 서서히 밝아지고 Animator 트리거·onRestoreEffect가 실행된다.
    /// </summary>
    public class RestoreObjects : RestorationTarget, ITickable
    {
        [Header("상태 (항상 적용)")]
        [SerializeField] private GameObject[] enableObjects = new GameObject[0];
        [SerializeField] private GameObject[] disableObjects = new GameObject[0];
        [SerializeField] private Light[] lights = new Light[0];
        [Tooltip("복구 후 머티리얼 (비우면 교체 안 함)")]
        [SerializeField] private Material restoredMaterial;
        [SerializeField] private Renderer[] swapRenderers = new Renderer[0];
        [Tooltip("발광시킬 렌더러 (문양 등)")]
        [SerializeField] private Renderer[] emissiveRenderers = new Renderer[0];
        [SerializeField, ColorUsage(false, true)] private Color emissionColor = new Color(1f, 0.55f, 0.2f) * 2f;
        [SerializeField] private Door[] doors = new Door[0];
        [Tooltip("복구 후 계속 도는 장치 (기계, 톱니)")]
        [SerializeField] private Transform[] spinners = new Transform[0];
        [SerializeField] private Vector3 spinAxis = Vector3.forward;
        [SerializeField] private float spinSpeed = 45f;
        [SerializeField] private Animator animator;
        [Tooltip("Animator Bool (상태)")]
        [SerializeField] private string restoredBool = "Restored";
        [Tooltip("Animator Trigger (연출 때만)")]
        [SerializeField] private string restoreTrigger = "Restore";
        [SerializeField] private UnityEvent onRestored;

        [Header("연출 (최초 활성화 때만)")]
        [SerializeField] private float lightFadeTime = 1.2f;
        [SerializeField] private UnityEvent onRestoreEffect;

        private float[] lightTargets;
        private float fadeTimer = -1f;

        private void Awake()
        {
            lightTargets = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                lightTargets[i] = lights[i].intensity;
                if (!IsRestored) lights[i].enabled = false;
            }
        }

        private void OnEnable() => GameManager.Register(TickGroup.World, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.World, this);

        protected override void OnRestore(bool playEffect)
        {
            foreach (var g in enableObjects) if (g != null) g.SetActive(true);
            foreach (var g in disableObjects) if (g != null) g.SetActive(false);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null) continue;
                lights[i].enabled = true;
                lights[i].intensity = playEffect ? 0f : lightTargets[i];
            }
            if (restoredMaterial != null) foreach (var r in swapRenderers) if (r != null) r.sharedMaterial = restoredMaterial;
            foreach (var r in emissiveRenderers)
            {
                if (r == null) continue;
                var m = r.material;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissionColor);
            }
            foreach (var d in doors) if (d != null) d.Open();
            if (animator != null)
            {
                if (!string.IsNullOrEmpty(restoredBool)) animator.SetBool(restoredBool, true);
                if (playEffect && !string.IsNullOrEmpty(restoreTrigger)) animator.SetTrigger(restoreTrigger);
            }
            onRestored?.Invoke();
            if (playEffect)
            {
                fadeTimer = 0f;
                onRestoreEffect?.Invoke();
            }
        }

        public void Tick(TickGroup group, float dt)
        {
            if (!IsRestored) return;
            if (fadeTimer >= 0f)
            {
                fadeTimer += dt;
                float k = lightFadeTime <= 0f ? 1f : Mathf.Clamp01(fadeTimer / lightFadeTime);
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = lightTargets[i] * k;
                if (k >= 1f) fadeTimer = -1f;
            }
            foreach (var s in spinners) if (s != null) s.Rotate(spinAxis, spinSpeed * dt, Space.Self);
        }
    }
}
