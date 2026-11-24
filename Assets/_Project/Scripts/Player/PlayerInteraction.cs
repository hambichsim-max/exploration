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

        public bool IsHoldingBlock => heldBlock != null;
        public PushableBlock HeldBlock => heldBlock;

        private PushableBlock heldBlock;
        private string currentPrompt;

        private void Awake()
        {
            if (rayOrigin == null && Camera.main != null) rayOrigin = Camera.main.transform;
        }

        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Player, this);

        public void Tick(TickGroup group, float dt)
        {
            // 잡고 있는 동안: E에서 손을 떼면 놓는다. 블록 속도는 플레이어 이동을 따른다.
            if (heldBlock != null)
            {
                if (!input.InteractHeld) ReleaseBlock();
                else heldBlock.SetTargetVelocity(controller.PlanarVelocity);
                SetPrompt(null);
                return;
            }

            var target = FindTarget(out PushableBlock block);
            if (block != null)
            {
                SetPrompt("E · 돌 블록 잡기");
                if (input.InteractPressed) { heldBlock = block; block.Grab(); }
                return;
            }

            SetPrompt(target != null && target.CanInteract ? target.Prompt : null);
            if (target != null && target.CanInteract && input.InteractPressed) target.Interact(this);
        }

        private IInteractable FindTarget(out PushableBlock block)
        {
            block = null;
            if (rayOrigin == null) return null;
            // 3인칭 카메라는 플레이어 뒤에 있으므로 카메라~플레이어 거리만큼 사거리를 늘린다
            float extra = Vector3.Distance(rayOrigin.position, transform.position);
            if (!Physics.Raycast(rayOrigin.position, rayOrigin.forward, out var hit, range + extra, interactMask, QueryTriggerInteraction.Ignore))
                return null;
            if (Vector3.Distance(hit.point, transform.position) > range) return null;

            block = hit.collider.GetComponentInParent<PushableBlock>();
            return block != null ? null : hit.collider.GetComponentInParent<IInteractable>();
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
