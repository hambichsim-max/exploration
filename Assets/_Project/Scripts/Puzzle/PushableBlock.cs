using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.Puzzle
{
    /// <summary>
    /// PZ-01 돌 블록. Rigidbody + BoxCollider.
    /// 몸으로 민다: 플레이어가 블록 면에 붙어 그 방향으로 걸으면(PlayerController가 Push 호출)
    /// 동·서·남·북 중 가까운 한 축으로만 밀린다. 당기기 없음. 밀지 않으면 제자리에 선다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PushableBlock : MonoBehaviour
    {
        // 미는 동안 바닥 마찰 때문에 블록이 플레이어보다 느려져 간격이 벌어지므로
        // 미는 동안만 마찰 0 재질로 바꾼다. 멈추면 원래 재질로 돌아가 제자리에 선다.
        private static PhysicsMaterial frictionless;

        [Tooltip("밀리는 속도 (m/s). 플레이어도 미는 동안 이 속도로 걷는다")]
        [SerializeField] private float pushSpeed = 2.0f;   // 초안

        private Rigidbody rb;
        private Collider col;
        private PhysicsMaterial originalMaterial;
        private Vector3 pushVelocity;
        private float lastPushTime = -10f;
        private bool moving;
        private Vector3 startPos;
        private Quaternion startRot;

        /// <summary>미는 입력이 이 시간 안에 없으면 멈춘다.</summary>
        private const float PushHold = 0.12f;

        public float PushSpeed => pushSpeed;
        public bool IsBeingPushed => Time.time - lastPushTime < PushHold;
        /// <summary>마지막으로 밀린 축 방향 (동·서·남·북 단위 벡터).</summary>
        public Vector3 PushAxis { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            startPos = transform.position;
            startRot = transform.rotation;
            if (col != null) originalMaterial = col.sharedMaterial;
            if (frictionless == null)
            {
                frictionless = new PhysicsMaterial("PushableBlock_Pushed")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum
                };
            }
        }

        /// <summary>플레이어가 미는 방향을 알린다. 가장 가까운 축(동·서·남·북)으로 맞춘다.</summary>
        public void Push(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            PushAxis = SnapToAxis(direction);
            pushVelocity = PushAxis * pushSpeed;
            lastPushTime = Time.time;
        }

        public static Vector3 SnapToAxis(Vector3 d) =>
            Mathf.Abs(d.x) >= Mathf.Abs(d.z) ? new Vector3(Mathf.Sign(d.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(d.z));

        private void FixedUpdate()
        {
            var gm = GameManager.Instance;
            bool playing = gm != null && gm.IsPlaying;
            if (rb.isKinematic == playing) rb.isKinematic = !playing; // 일시정지 중 정지
            if (!playing) return;

            if (IsBeingPushed)
            {
                if (!moving) { moving = true; if (col != null) col.sharedMaterial = frictionless; }
                rb.linearVelocity = new Vector3(pushVelocity.x, rb.linearVelocity.y, pushVelocity.z);
            }
            else if (moving)
            {
                moving = false;
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                if (col != null) col.sharedMaterial = originalMaterial;
            }
        }

        /// <summary>퍼즐 미해결 상태로 체크포인트 복원 시 PressurePlate가 호출해 원위치시킨다.</summary>
        public void ResetToStart()
        {
            moving = false;
            lastPushTime = -10f;
            if (col != null) col.sharedMaterial = originalMaterial;
            rb.linearVelocity = Vector3.zero;
            rb.position = startPos;
            rb.rotation = startRot;
            transform.SetPositionAndRotation(startPos, startRot);
        }
    }
}
