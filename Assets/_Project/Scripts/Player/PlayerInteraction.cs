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
    /// 카메라 중앙 Raycast로 상호작용 대상을 찾는다. 돌 블록은 E를 누르고 있는 동안 잡는다.
    /// 틱: Player 그룹 (PlayerController보다 먼저 등록되도록 같은 오브젝트에 두고 순서 무관하게 동작).
    /// </summary>
    public class PlayerInteraction : MonoBehaviour, ITickable
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerController controller;
        [SerializeField] private Transform rayOrigin;      // 비워두면 메인 카메라
        [SerializeField] private float range = 3f;         // 초안
        [SerializeField] private LayerMask interactMask = ~0;
        [Tooltip("잡은 블록이 이 거리보다 멀어지면(벽에 걸리는 등) 자동으로 놓는다")]
        [SerializeField] private float releaseDistance = 2.5f;   // 초안

        public bool IsHoldingBlock => heldBlock != null;
        public PushableBlock HeldBlock => heldBlock;
        public string CurrentPrompt => currentPrompt;

        private PushableBlock heldBlock;
        private string currentPrompt;
        private readonly RaycastHit[] rayHits = new RaycastHit[8];

        private void Awake()
        {
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (controller == null) controller = GetComponent<PlayerController>();
            if (rayOrigin == null && Camera.main != null) rayOrigin = Camera.main.transform;
        }

        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Player, this);

        public void Tick(TickGroup group, float dt)
        {
            if (input == null) return;

            // 잡고 있는 동안: E에서 손을 떼거나 블록이 너무 멀어지면 놓는다. 블록 속도는 플레이어 이동을 따른다.
            if (heldBlock != null)
            {
                if (!input.InteractHeld || PlanarDistance(heldBlock.transform.position) > releaseDistance) ReleaseBlock();
                else heldBlock.SetTargetVelocity(controller != null ? controller.PlanarVelocity : Vector3.zero);
                SetPrompt(null);
                return;
            }

            var target = FindTarget(out PushableBlock block);
            if (block != null)
            {
                SetPrompt("E · 돌 블록 잡기");
                if (input.InteractPressed) GrabBlock(block);
                return;
            }

            SetPrompt(target != null && target.CanInteract ? target.Prompt : null);
            if (target != null && target.CanInteract && input.InteractPressed) target.Interact(this);
        }

        /// <summary>블록을 잡는다. E 입력 처리와 테스트에서 쓴다.</summary>
        public void GrabBlock(PushableBlock block)
        {
            if (block == null || heldBlock != null) return;
            heldBlock = block;
            block.Grab();
        }

        /// <summary>지금 조준 중인 대상 (블록이면 block, 그 외 IInteractable이면 반환값).</summary>
        public IInteractable FindTarget(out PushableBlock block)
        {
            block = null;
            if (rayOrigin == null) return null;
            // 3인칭 카메라는 플레이어 뒤에 있으므로 카메라~플레이어 거리만큼 사거리를 늘린다
            float extra = Vector3.Distance(rayOrigin.position, transform.position);
            int n = Physics.RaycastNonAlloc(rayOrigin.position, rayOrigin.forward, rayHits, range + extra, interactMask, QueryTriggerInteraction.Ignore);

            // 가장 가까운 것부터, 플레이어 자신의 콜라이더는 건너뛴다
            RaycastHit best = default;
            float bestDist = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (rayHits[i].collider.transform.IsChildOf(transform)) continue;
                if (rayHits[i].distance < bestDist) { bestDist = rayHits[i].distance; best = rayHits[i]; }
            }
            if (best.collider == null) return null;
            if (Vector3.Distance(best.point, transform.position) > range) return null;

            block = best.collider.GetComponentInParent<PushableBlock>();
            return block != null ? null : best.collider.GetComponentInParent<IInteractable>();
        }

        private float PlanarDistance(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0f;
            return d.magnitude;
        }

        public void ReleaseBlock()
        {
            if (heldBlock == null) return;
            heldBlock.Release();
            heldBlock = null;
        }

        private void SetPrompt(string p)
        {
            if (p == currentPrompt) return;
            currentPrompt = p;
            GameEvents.RaiseInteractPrompt(p);
        }
    }
}
