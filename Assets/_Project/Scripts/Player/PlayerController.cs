using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using BelowTheFlame.Puzzle;
using UnityEngine;

namespace BelowTheFlame.Player
{
    /// <summary>
    /// SYS-01 이동. CharacterController 기반, 카메라 기준 이동.
    /// 걷기 3.5 / 달리기 5.5 m/s, 점프 1.2m, 회전 보간 12. 틱: Player 그룹.
    /// 카메라는 Cinemachine(3인칭 Follow, 거리 3.5m, 수직 -30~+55°, FOV 65)으로 별도 구성.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, ITickable
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private FireController fire;
        [SerializeField] private Transform cameraTransform;

        [Header("이동 (원본 테스트 기준값)")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 5.5f;
        [SerializeField] private float jumpHeight = 1.2f;
        [Tooltip("이동 방향이 블록 면과 이만큼 맞아야 민다 (1 = 정면만, 0 = 옆으로 스쳐도)")]
        [SerializeField] private float pushAlign = 0.6f;
        [SerializeField] private float rotationLerp = 12f;
        [SerializeField] private float gravity = -20f;

        private CharacterController cc;
        private float verticalVelocity;

        /// <summary>이번 프레임 수평 이동 속도(m/s).</summary>
        public Vector3 PlanarVelocity { get; private set; }

        /// <summary>지금 몸으로 밀고 있는 돌 블록 (없으면 null).</summary>
        public PushableBlock PushingBlock => pushingBlock != null && pushingBlock.IsBeingPushed ? pushingBlock : null;
        private PushableBlock pushingBlock;

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
            // 프레임이 빠르면(VSync 끔) 한 프레임 이동량이 기본 minMoveDistance(0.001m)보다 작아
            // Move가 통째로 무시된다 → 착지 판정이 안 돼 점프 불가, 블록(2 m/s)에 닿지 못해 밀기 불가.
            cc.minMoveDistance = 0f;
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (interaction == null) interaction = GetComponent<PlayerInteraction>();
            if (fire == null) fire = GetComponent<FireController>();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void OnEnable() => GameManager.Register(TickGroup.Player, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.Player, this);

        public void Tick(TickGroup group, float dt)
        {
            if (input == null) return;

            // 불 조작 (F, R). 불이 없는 테스트 씬에서도 이동은 동작해야 한다.
            if (fire != null)
            {
                if (input.FlameCyclePressed) fire.CycleMode();
                if (input.RefuelPressed) fire.UseReserve();
            }

            // 카메라 기준 방향
            Vector3 camF = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 camR = cameraTransform != null ? cameraTransform.right : Vector3.right;
            camF.y = 0f; camR.y = 0f; camF.Normalize(); camR.Normalize();
            Vector3 dir = camF * input.Move.y + camR * input.Move.x;
            float speed = input.Run ? runSpeed : walkSpeed;

            // 블록을 미는 중: 미는 축으로 곧게, 블록 속도에 맞춰 걷는다 (뒤로 걸으면 그냥 떨어진다 = 당기기 없음)
            var pushing = PushingBlock;
            if (pushing != null && Vector3.Dot(dir, pushing.PushAxis) > pushAlign * dir.magnitude && dir.sqrMagnitude > 0.001f)
            {
                dir = pushing.PushAxis * dir.magnitude;
                speed = Mathf.Min(speed, pushing.PushSpeed);
            }
            PlanarVelocity = dir * speed;

            // 회전: 조준(우클릭) 중이면 카메라 방향
            if (input.Aim)
                RotateTowards(camF, dt);
            else if (dir.sqrMagnitude > 0.001f)
                RotateTowards(dir, dt);

            // 점프·중력
            if (cc.isGrounded)
            {
                verticalVelocity = -2f;
                if (input.JumpPressed && pushing == null) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalVelocity += gravity * dt;

            cc.Move((PlanarVelocity + Vector3.up * verticalVelocity) * dt);
        }

        private void RotateTowards(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            Quaternion target = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationLerp * dt);
        }

        /// <summary>체크포인트 복원용 순간 이동.</summary>
        public void Teleport(Transform point)
        {
            if (point == null) return;
            TeleportTo(point.position, point.rotation);
        }

        /// <summary>위치로 순간 이동 (낙하 복귀 등). 낙하 속도도 없앤다.</summary>
        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            cc.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            verticalVelocity = 0f;
            cc.enabled = true;
            pushingBlock = null;
        }

        public bool IsGrounded => cc != null && cc.isGrounded;

        /// <summary>
        /// 몸으로 밀기: 블록 옆면에 부딪힌 채 그 면 쪽으로 걸으면 면의 반대 방향(동·서·남·북 중 하나)으로 민다.
        /// 윗면에 올라선 경우·옆으로 스치는 경우는 밀지 않는다.
        /// </summary>
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            var block = hit.collider.GetComponentInParent<PushableBlock>();
            if (block == null || !Quest.QuestGate.Allows(block)) return;   // 부탁받기 전에는 밀리지 않는다
            Vector3 move = PlanarVelocity;
            if (move.sqrMagnitude < 0.01f) return;
            Vector3 n = -hit.normal; n.y = 0f;
            if (n.sqrMagnitude < 0.25f) return;                           // 윗면
            Vector3 axis = PushableBlock.SnapToAxis(n);
            if (Vector3.Dot(move.normalized, axis) < pushAlign) return;   // 정면으로 밀 때만
            block.Push(axis);
            pushingBlock = block;
        }
    }
}
