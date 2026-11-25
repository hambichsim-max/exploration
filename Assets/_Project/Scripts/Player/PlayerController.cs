using BelowTheFlame.Core;
using BelowTheFlame.Fire;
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
        [SerializeField] private float holdingSpeed = 2.0f;   // 블록 잡은 동안 (초안)
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float rotationLerp = 12f;
        [SerializeField] private float gravity = -20f;

        private CharacterController cc;
        private float verticalVelocity;

        /// <summary>이번 프레임 수평 이동 속도(m/s). 잡은 블록이 따라 움직이는 데 사용.</summary>
        public Vector3 PlanarVelocity { get; private set; }

        private void Awake()
        {
            cc = GetComponent<CharacterController>();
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
            bool holding = interaction != null && interaction.IsHoldingBlock;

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
            // 블록을 잡은 동안은 바라보는 방향의 앞뒤(밀기·당기기)로만 움직인다
            if (holding)
            {
                Vector3 fwd = transform.forward; fwd.y = 0f; fwd.Normalize();
                dir = fwd * Vector3.Dot(dir, fwd);
            }

            float speed = holding ? holdingSpeed : (input.Run ? runSpeed : walkSpeed);
            PlanarVelocity = dir * speed;

            // 회전: 조준(우클릭) 중이거나 블록을 잡으면 방향 고정
            if (input.Aim && !holding)
                RotateTowards(camF, dt);
            else if (!holding && dir.sqrMagnitude > 0.001f)
                RotateTowards(dir, dt);

            // 점프·중력
            if (cc.isGrounded)
            {
                verticalVelocity = -2f;
                if (input.JumpPressed && !holding) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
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
            cc.enabled = false;
            transform.SetPositionAndRotation(point.position, point.rotation);
            verticalVelocity = 0f;
            cc.enabled = true;
            if (interaction != null) interaction.ReleaseBlock();
        }
    }
}
