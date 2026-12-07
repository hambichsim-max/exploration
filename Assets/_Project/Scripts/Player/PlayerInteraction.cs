using BelowTheFlame.Core;
using BelowTheFlame.Puzzle;
using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>E로 상호작용할 수 있는 대상.</summary>
    public interface IInteractable
    {
        /// <summary>화면 중앙 안내 문구. 예: "E · 석판 회전"</summary>
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerInteraction by);
    }

    /// <summary>
    /// 카메라 중앙 Raycast로 상호작용 대상을 찾는다. 돌 블록은 E가 아니라 몸으로 민다 (PlayerController).
    /// 틱: Player 그룹.
    /// </summary>
    public class PlayerInteraction : MonoBehaviour, ITickable
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerController controller;
        [SerializeField] private Transform rayOrigin;      // 비워두면 메인 카메라
        [SerializeField] private float range = 3f;         // 초안
        [SerializeField] private LayerMask interactMask = ~0;
        [Tooltip("돌 블록을 바라볼 때 안내 (E 없음)")]
        [SerializeField] private string blockHint = "화물 쪽으로 걸어서 밀기";
        [Tooltip("조준하지 않아도 이 거리 안에서 블록 쪽을 보고 있으면 밀기 안내를 띄운다 (m)")]
        [SerializeField] private float nearBlockRadius = 1.4f;

        private readonly Collider[] nearHits = new Collider[16];

        /// <summary>가까이 있고 플레이어 앞쪽(카메라 기준)에 있는 밀 수 있는 블록.</summary>
        private PushableBlock NearbyBlock()
        {
            if (nearBlockRadius <= 0f) return null;
            Vector3 fwd = rayOrigin != null ? rayOrigin.forward : transform.forward; fwd.y = 0f;
            int n = Physics.OverlapSphereNonAlloc(transform.position, nearBlockRadius, nearHits, interactMask, QueryTriggerInteraction.Ignore);
            PushableBlock best = null; float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var b = nearHits[i].GetComponentInParent<PushableBlock>();
                if (b == null || !Quest.QuestGate.Allows(b)) continue;
                Vector3 to = nearHits[i].ClosestPoint(transform.position) - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.0001f && Vector3.Dot(fwd.normalized, to.normalized) < 0.3f) continue;
                if (to.magnitude < bestDist) { bestDist = to.magnitude; best = b; }
            }
            return best;
        }

        [Tooltip("조준하지 않아도 이 거리 안에서 그쪽을 보고 있으면 주울 수 있는 물건(QuestItem)을 대상으로 잡는다 (m)")]
        [SerializeField] private float nearItemRadius = 1.8f;

        /// <summary>가까이 있고 앞쪽(카메라 기준)에 있는 주울 수 있는 물건. 여럿이면 가장 가까운 것.</summary>
        private IInteractable NearbyItem()
        {
            if (nearItemRadius <= 0f) return null;
            Vector3 fwd = rayOrigin != null ? rayOrigin.forward : transform.forward; fwd.y = 0f;
            int n = Physics.OverlapSphereNonAlloc(transform.position, nearItemRadius, nearHits, interactMask, QueryTriggerInteraction.Ignore);
            World.QuestItem best = null; float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var item = nearHits[i].GetComponentInParent<World.QuestItem>();
                if (item == null || !item.CanInteract || !Quest.QuestGate.Allows(item)) continue;
                Vector3 to = nearHits[i].ClosestPoint(transform.position) - transform.position; to.y = 0f;
                if (to.sqrMagnitude > 0.0001f && Vector3.Dot(fwd.normalized, to.normalized) < 0.5f) continue;
                if (to.magnitude < bestDist) { bestDist = to.magnitude; best = item; }
            }
            return best;
        }

        [Header("조준 대상 강조 (T70)")]
        [Tooltip("E로 쓸 수 있는 대상을 조준하면 이 색으로 물들여 밝힌다. 알파 = 밝기(0이면 끔)")]
        [SerializeField] private Color highlightTint = new Color(1f, 0.85f, 0.55f, 0.45f);

        public string CurrentPrompt => currentPrompt;
        /// <summary>지금 강조 중인 대상 (테스트·디버그용).</summary>
        public Component Highlighted => highlighted;

        private string currentPrompt;
        private readonly RaycastHit[] rayHits = new RaycastHit[8];
        private const int IgnoreRaycastLayer = 2;
        private Component highlighted;
        private Renderer[] highlightedRenderers;
        private MaterialPropertyBlock mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (controller == null) controller = GetComponent<PlayerController>();
            if (rayOrigin == null && Camera.main != null) rayOrigin = Camera.main.transform;
        }

        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable()
        {
            GameManager.Unregister(TickGroup.Player, this);
            SetHighlight(null);
        }

        public void Tick(TickGroup group, float dt)
        {
            if (input == null) return;

            var target = FindTarget(out PushableBlock block);
            // 부탁 대화(퀘스트 시작) 전에는 그 대상과 상호작용하지 않는다
            if (block != null && !Quest.QuestGate.Allows(block)) block = null;
            if (target != null && !Quest.QuestGate.Allows(target as Component)) target = null;
            // 조준하지 않아도 가까이서 블록 쪽을 보고 있으면 밀 수 있다고 알려 준다
            if (block == null && (target == null || !target.CanInteract)) block = NearbyBlock();
            if (block != null)
            {
                // 미는 중에는 안내·강조를 숨기고, 바라보기만 할 때는 밀 수 있는 블록도 밝혀 준다
                bool pushing = controller != null && controller.PushingBlock != null;
                SetPrompt(pushing ? null : blockHint);
                SetHighlight(pushing ? null : block);
                return;
            }

            // 바닥에 떨어진 물건은 조준하기 어려우므로 가까이서 그쪽을 보고 있으면 대상으로 잡는다 (T82)
            if (target == null || !target.CanInteract) target = NearbyItem() ?? target;

            bool usable = target != null && target.CanInteract;
            SetPrompt(usable ? target.Prompt : null);
            SetHighlight(usable ? target as Component : null);
            if (usable && input.InteractPressed) target.Interact(this);
        }

        /// <summary>조준 대상의 렌더러를 밝게 칠한다 (머티리얼은 건드리지 않고 PropertyBlock만).</summary>
        private void SetHighlight(Component target)
        {
            if (target == highlighted) return;
            if (highlightedRenderers != null)
                foreach (var r in highlightedRenderers) if (r != null) r.SetPropertyBlock(null);
            highlighted = target;
            highlightedRenderers = null;
            if (target == null || highlightTint.a <= 0f) return;

            mpb ??= new MaterialPropertyBlock();
            highlightedRenderers = target.GetComponentsInChildren<Renderer>();
            foreach (var r in highlightedRenderers)
            {
                var m = r.sharedMaterial;
                if (m == null || !m.HasProperty(BaseColorId)) continue;
                // 텍스처 색에 곱해지므로 1보다 크게 줘서 밝히고, 따뜻한 쪽으로 물들인다
                var b = m.GetColor(BaseColorId);
                float gain = 1f + highlightTint.a * 2f;
                var tint = new Color(b.r * highlightTint.r * gain, b.g * highlightTint.g * gain, b.b * highlightTint.b * gain, b.a);
                r.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColorId, tint);
                r.SetPropertyBlock(mpb);
            }
        }

        /// <summary>지금 조준 중인 대상 (블록이면 block, 그 외 IInteractable이면 반환값).</summary>
        public IInteractable FindTarget(out PushableBlock block)
        {
            block = null;
            if (rayOrigin == null) return null;
            // 3인칭 카메라는 플레이어 뒤에 있으므로 카메라~플레이어 거리만큼 사거리를 늘린다
            float extra = Vector3.Distance(rayOrigin.position, transform.position);
            int n = Physics.RaycastNonAlloc(rayOrigin.position, rayOrigin.forward, rayHits, range + extra, interactMask, QueryTriggerInteraction.Ignore);

            // 가장 가까운 것부터, 플레이어 자신의 콜라이더와 카메라~플레이어 사이(플레이어 등 뒤)의 물체는 건너뛴다
            RaycastHit best = default;
            float bestDist = float.MaxValue;
            float behind = Mathf.Max(0f, extra - 0.3f);
            for (int i = 0; i < n; i++)
            {
                if (rayHits[i].collider.transform.IsChildOf(transform)) continue;
                // 투명벽(Ignore Raycast 레이어)은 몸만 막고 조준은 막지 않는다
                if (rayHits[i].collider.gameObject.layer == IgnoreRaycastLayer) continue;
                if (rayHits[i].distance < behind) continue;
                if (rayHits[i].distance < bestDist) { bestDist = rayHits[i].distance; best = rayHits[i]; }
            }
            if (best.collider == null) return null;
            if (Vector3.Distance(best.point, transform.position) > range) return null;

            block = best.collider.GetComponentInParent<PushableBlock>();
            return block != null ? null : best.collider.GetComponentInParent<IInteractable>();
        }

        private void SetPrompt(string p)
        {
            if (p == currentPrompt) return;
            currentPrompt = p;
            GameEvents.RaiseInteractPrompt(p);
        }
    }
}
