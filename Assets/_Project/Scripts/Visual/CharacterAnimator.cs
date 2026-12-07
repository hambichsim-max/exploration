using BelowTheFlame.Core;
using BelowTheFlame.Enemy;
using BelowTheFlame.Fire;
using BelowTheFlame.Player;
using UnityEngine;
using UnityEngine.AI;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 표현 전용: 이동 속도와 몬스터 상태를 애니메이션으로 보여 준다. 게임 규칙에는 관여하지 않는다.
    /// - Animator가 있으면 파라미터로 넘긴다: Speed(m/s), MoveScale(걷기 클립 재생 배율), Attack(trigger: 몬스터 공격·플레이어 둔기 휘두르기), Stunned(bool),
    ///   Pushing(bool, 플레이어가 블록을 미는 중. 컨트롤러에 이 파라미터가 있을 때만).
    /// - 뼈대 없는 모델(body만 지정)은 코드로 움직인다: 걷기 통통 뛰기, 대기 숨쉬기, 공격 돌진, 경직 흔들림.
    /// 일시정지·게임오버 동안은 멈춘다.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("걷기 클립의 Humanoid 정규화 속도 (RootT 이동량 / 길이). 실제 속도는 모델 크기를 곱해 계산한다")]
        [SerializeField] private float walkClipSpeed = 1f;
        [Tooltip("걷기 재생 배율에 곱하는 값. 낮을수록 다리가 느리게 움직인다")]
        [SerializeField] private float playbackScale = 0.7f;
        [SerializeField] private float minMoveScale = 0.5f;
        [SerializeField] private float maxMoveScale = 1.6f;
        [Tooltip("블록에서 잠깐 떨어져도(접촉이 끊겨도) 이 시간 동안은 밀기 동작을 유지한다 (꾹 누르고 밀 때 걷기와 번갈아 나오지 않게)")]
        [SerializeField] private float pushHold = 0.35f;

        [Header("뼈대 없는 모델 (Animator 없을 때)")]
        [SerializeField] private Transform body;
        [SerializeField] private float hopHeight = 0.12f;
        [SerializeField] private float hopsPerMeter = 1.6f;
        [SerializeField] private float attackTime = 0.7f;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int MoveScaleId = Animator.StringToHash("MoveScale");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int StunnedId = Animator.StringToHash("Stunned");
        private static readonly int PushingId = Animator.StringToHash("Pushing");

        private NavMeshAgent agent;
        private EnemyController enemy;
        private PlayerController player;
        private FireAttack fireAttack;
        private bool hasPushing;
        private float lastPushTime = -10f;
        private Vector3 lastPos;

        // 코드 애니메이션 상태
        private Vector3 bodyPos, bodyScale;
        private Quaternion bodyRot;
        private float phase, time, attackTimer = -1f, smoothSpeed;
        private bool stunned;
        private PlayerGearRig gear;

        private void Awake()
        {
            if (animator == null && body == null) animator = GetComponentInChildren<Animator>();
            agent = GetComponent<NavMeshAgent>();
            enemy = GetComponent<EnemyController>();
            player = GetComponent<PlayerController>();
            gear = GetComponent<PlayerGearRig>();
            fireAttack = GetComponent<FireAttack>();
            if (animator != null)
                foreach (var p in animator.parameters) if (p.nameHash == PushingId && p.type == AnimatorControllerParameterType.Bool) hasPushing = true;
            lastPos = transform.position;
            if (body != null) { bodyPos = body.localPosition; bodyRot = body.localRotation; bodyScale = body.localScale; }
        }

        private void OnEnable()
        {
            if (enemy != null) { enemy.StateChanged += OnEnemyState; enemy.AttackStarted += OnAttack; }
            if (fireAttack != null) fireAttack.Swung += OnAttack;
        }

        private void OnDisable()
        {
            if (enemy != null) { enemy.StateChanged -= OnEnemyState; enemy.AttackStarted -= OnAttack; }
            if (fireAttack != null) fireAttack.Swung -= OnAttack;
        }

        private void OnEnemyState(EnemyState s)
        {
            stunned = s == EnemyState.Stunned;
            if (stunned) attackTimer = -1f;
            if (animator != null) animator.SetBool(StunnedId, stunned);
        }

        private void OnAttack()
        {
            attackTimer = 0f;
            if (animator != null) animator.SetTrigger(AttackId);
        }

        private void LateUpdate()
        {
            if (animator == null && body == null) return;
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.IsPlaying;
            // 장비 연출(망치 내려두기·횃불 들기)은 대화 중에도 몸이 움직여야 한다
            bool performing = gear != null && gear.Busy;
            if (animator != null) animator.speed = playing || performing ? 1f : 0f;
            if (!playing || performing)
            {
                lastPos = transform.position;
                if (performing && animator != null) animator.SetFloat(SpeedId, 0f, 0.1f, Time.deltaTime);
                return;
            }

            float dt = Time.deltaTime;
            Vector3 delta = transform.position - lastPos;
            lastPos = transform.position;
            delta.y = 0f;
            // 순간 이동(체크포인트)은 속도로 치지 않는다
            float speed = dt > 0f && delta.magnitude < 2f ? delta.magnitude / dt : 0f;
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.isStopped) speed = 0f;

            if (animator != null) DriveAnimator(speed, dt);
            else DriveBody(speed, dt);
        }

        private void DriveAnimator(float speed, float dt)
        {
            animator.SetFloat(SpeedId, speed, 0.1f, dt);
            if (hasPushing)
            {
                // 미는 중이면서 실제로 걷고 있을 때만 밀기 동작. 손을 떼면(속도 0) 바로 끈다
                if (player != null && player.PushingBlock != null) lastPushTime = Time.time;
                bool moving = player != null && player.PlanarVelocity.sqrMagnitude > 0.01f;
                animator.SetBool(PushingId, moving && Time.time - lastPushTime < pushHold);
            }
            float worldWalk = walkClipSpeed * (animator.isHuman ? animator.humanScale : 1f) * animator.transform.lossyScale.y;
            float scale = worldWalk > 0f ? speed / worldWalk * playbackScale : 1f;
            animator.SetFloat(MoveScaleId, speed < 0.05f ? 0f : Mathf.Clamp(scale, minMoveScale, maxMoveScale));
        }

        private void DriveBody(float speed, float dt)
        {
            time += dt;
            smoothSpeed = Mathf.MoveTowards(smoothSpeed, speed, 8f * dt);
            float move01 = Mathf.Clamp01(smoothSpeed / 1.5f);
            phase += smoothSpeed * hopsPerMeter * playbackScale * dt;

            Vector3 pos = bodyPos;
            Vector3 euler = Vector3.zero;
            Vector3 scl = bodyScale;

            // 대기: 숨쉬기 (위아래로 살짝 부풀었다 줄어듦)
            float breath = Mathf.Sin(time * 2.4f) * (1f - move01);
            scl = Vector3.Scale(scl, new Vector3(1f - 0.02f * breath, 1f + 0.035f * breath, 1f - 0.02f * breath));

            // 걷기: 통통 뛰며 좌우로 기울기
            float hop = Mathf.Abs(Mathf.Sin(phase * Mathf.PI));
            pos.y += hop * hopHeight * move01;
            euler.z += Mathf.Sin(phase * Mathf.PI) * 6f * move01;
            euler.x += 6f * move01;   // 앞으로 살짝 숙임

            // 공격: 준비(뒤로 젖히며 웅크림) → 돌진
            if (attackTimer >= 0f)
            {
                attackTimer += dt;
                float t = attackTimer / attackTime;
                if (t >= 1f) attackTimer = -1f;
                else if (t < 0.55f)
                {
                    float k = t / 0.55f;
                    euler.x -= 18f * k;
                    scl = Vector3.Scale(scl, new Vector3(1f + 0.1f * k, 1f - 0.15f * k, 1f + 0.1f * k));
                }
                else
                {
                    float k = Mathf.Sin((t - 0.55f) / 0.45f * Mathf.PI);
                    euler.x += 25f * k;
                    pos += Vector3.forward * (0.4f * k / Mathf.Max(0.01f, body.parent != null ? body.parent.lossyScale.z : 1f));
                    pos.y += 0.15f * k;
                }
            }

            // 경직: 빠르게 흔들림
            if (stunned)
            {
                euler.z += Mathf.Sin(time * 45f) * 9f;
                euler.x -= 10f;
            }

            body.localPosition = pos;
            body.localRotation = bodyRot * Quaternion.Euler(euler);
            body.localScale = scl;
        }
    }
}
