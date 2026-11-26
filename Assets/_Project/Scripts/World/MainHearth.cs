using BelowTheFlame.Audio;
using BelowTheFlame.Core;
using BelowTheFlame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace BelowTheFlame.World
{
    public enum HearthState { Dormant, Igniting, Activated }

    /// <summary>
    /// 고대 화로 (메인 화로). 퍼즐 화로(Brazier)와 별개이며 서로 간섭하지 않는다.
    /// T51: Dormant → (조건 충족 + E) → Igniting(연출 2초) → Activated. 최초 활성화 때 한 번만
    ///      GameEvents.HearthActivated와 onActivated(문 열기·엔딩 등)를 발생시킨다.
    /// T50: 활성화되어 있으면 반경 안의 플레이어 불꽃을 자동 충전한다 (연료는 FireController가 바꾼다).
    /// 활성화 기록은 GameManager에 남아 사망 후에도 유지된다. 틱: World 그룹.
    /// </summary>
    public class MainHearth : MonoBehaviour, ITickable, IInteractable, IResettable
    {
        [SerializeField] private string hearthId = "HEARTH_00";
        [SerializeField] private string zoneId = "zone1";
        [Tooltip("충전 반경 (m, 수평 거리)")]
        [SerializeField] private float rechargeRadius = 4f;

        [Header("활성화 조건 (T54)")]
        [Tooltip("완료해야 할 퍼즐 ID. 비우면 조건 없음")]
        [SerializeField] private string[] requiredPuzzleIds = new string[0];
        [Tooltip("켜면 모두(AND), 끄면 하나라도(OR)")]
        [SerializeField] private bool requireAll = true;

        [Header("점화")]
        [SerializeField] private float ignitionDuration = 2f;
        [Tooltip("점화 비용. 0이면 연료가 0이어도 점화할 수 있다 (진행 불능 방지)")]
        [SerializeField] private float ignitionFuelCost = 0f;
        [SerializeField] private Transform spawnPoint;

        [Header("표현")]
        [SerializeField] private GameObject flameVisual;     // 활성화되면 켜지는 불꽃
        [SerializeField] private Light hearthLight;          // 점화 중 서서히 밝아짐
        [SerializeField] private float lightIntensity = 8f;
        [SerializeField] private Renderer glyphRenderer;     // 봉인 해제 가능하면 문양이 희미하게 빛남 (선택)

        [Header("문구 (코드 수정 없이 여기서 바꾼다)")]
        [Tooltip("반전(H3) 전 구역에서는 '최초의 불꽃'이라 부르지 않는다 (T58)")]
        [SerializeField] private string promptIgnite = "E · 화로에 불꽃을 전달한다";
        [SerializeField] private string promptSealed = "고대 화로가 봉인되어 있다";

        [Tooltip("최초 활성화 완료 시 한 번 (문 열기, 엔딩 등)")]
        [SerializeField] private UnityEvent onActivated;

        public string HearthId => hearthId;
        public string ZoneId => zoneId;
        public float RechargeRadius => rechargeRadius;
        public HearthState State { get; private set; } = HearthState.Dormant;
        public bool IsHearthActive => State == HearthState.Activated;
        public bool IsPlayerInRange { get; private set; }
        public bool HasActivatedOnce { get; private set; }
        public float IgnitionProgress => State == HearthState.Activated ? 1f : State == HearthState.Igniting ? Mathf.Clamp01(igniteTimer / Mathf.Max(0.01f, ignitionDuration)) : 0f;
        public Transform SpawnPoint => spawnPoint != null ? spawnPoint : transform;

        /// <summary>선행 퍼즐 조건 충족 여부.</summary>
        public bool IsUnlockConditionMet
        {
            get
            {
                if (requiredPuzzleIds == null || requiredPuzzleIds.Length == 0) return true;
                var gm = GameManager.Instance;
                if (gm == null) return false;
                bool any = false, all = true;
                foreach (var id in requiredPuzzleIds)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    bool s = gm.IsPuzzleSolved(id);
                    any |= s; all &= s;
                }
                return requireAll ? all : any;
            }
        }

        private float igniteTimer;
        private Material glyphMat;

        // ---------- IInteractable (E) ----------

        public bool CanInteract => State == HearthState.Dormant;
        public string Prompt => IsUnlockConditionMet ? promptIgnite : promptSealed;

        public void Interact(PlayerInteraction by) => TryIgnite();

        /// <summary>점화 시도. 조건 미충족·이미 점화 중·활성화 완료면 false.</summary>
        public bool TryIgnite()
        {
            if (State != HearthState.Dormant || !IsUnlockConditionMet) return false;
            var gm = GameManager.Instance;
            if (ignitionFuelCost > 0f && gm != null && gm.Fire != null && !gm.Fire.TrySpend(ignitionFuelCost)) return false;
            State = HearthState.Igniting;
            igniteTimer = 0f;
            Sfx.Play(SfxId.Ignite);
            return true;
        }

        // ---------- 수명 ----------

        private void Awake()
        {
            if (glyphRenderer != null) glyphMat = glyphRenderer.material;
            ApplyVisual(0f);
        }

        private void OnEnable()
        {
            GameManager.Register(TickGroup.World, this);
            GameEvents.PuzzleSolved += OnPuzzleSolved;
        }

        private void OnDisable()
        {
            GameManager.Unregister(TickGroup.World, this);
            GameEvents.PuzzleSolved -= OnPuzzleSolved;
            SetInRange(false);
        }

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.IsHearthActivated(hearthId)) Activate(silent: true);
            RefreshGlyph();
        }

        private void OnPuzzleSolved(string id) => RefreshGlyph();

        public void Tick(TickGroup group, float dt)
        {
            if (State == HearthState.Igniting)
            {
                igniteTimer += dt;
                ApplyVisual(IgnitionProgress);
                if (igniteTimer >= ignitionDuration) Activate(silent: false);
            }

            var gm = GameManager.Instance;
            bool inRange = false;
            if (IsHearthActive && gm != null && gm.Player != null)
            {
                Vector3 d = gm.Player.transform.position - transform.position; d.y = 0f;
                inRange = d.sqrMagnitude <= rechargeRadius * rechargeRadius;
            }
            SetInRange(inRange);
        }

        private void Activate(bool silent)
        {
            if (State == HearthState.Activated) return;
            State = HearthState.Activated;
            ApplyVisual(1f);
            RefreshGlyph();
            if (silent || HasActivatedOnce) { HasActivatedOnce = true; return; }
            HasActivatedOnce = true;

            var gm = GameManager.Instance;
            if (gm != null) gm.MarkHearthActivated(this);
            Sfx.Play(SfxId.PuzzleSolved);
            GameEvents.RaiseHearthActivated(hearthId, zoneId);
            onActivated?.Invoke();
        }

        /// <summary>사망 복귀: 점화 도중이었다면 꺼진 상태로. 활성화된 화로는 그대로.</summary>
        public void ResetState()
        {
            if (State != HearthState.Igniting) return;
            State = HearthState.Dormant;
            igniteTimer = 0f;
            ApplyVisual(0f);
        }

        private void SetInRange(bool on)
        {
            if (IsPlayerInRange == on) return;
            IsPlayerInRange = on;
            var fire = GameManager.Instance != null ? GameManager.Instance.Fire : null;
            if (fire != null) fire.SetRechargeSource(this, on);
        }

        // ---------- 표현 ----------

        private void ApplyVisual(float t)
        {
            if (flameVisual != null) flameVisual.SetActive(t > 0f);
            if (flameVisual != null && t > 0f) flameVisual.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, t);
            if (hearthLight != null)
            {
                hearthLight.enabled = t > 0f;
                hearthLight.intensity = lightIntensity * t;
            }
        }

        private void RefreshGlyph()
        {
            if (glyphMat == null) return;
            Color c = State == HearthState.Activated ? new Color(1f, 0.55f, 0.2f) * 2.5f
                    : IsUnlockConditionMet ? new Color(1f, 0.45f, 0.15f) * 0.6f
                    : Color.black;
            glyphMat.EnableKeyword("_EMISSION");
            glyphMat.SetColor("_EmissionColor", c);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, rechargeRadius);
        }
    }
}
