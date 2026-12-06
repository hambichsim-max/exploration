using BelowTheFlame.Core;
using BelowTheFlame.Audio;
using BelowTheFlame.Fire;
using UnityEngine;
using UnityEngine.AI;

namespace BelowTheFlame.Enemy
{
    public enum EnemyState { Patrol, Alert, Chase, Stunned, Return }

    /// <summary>
    /// SYS-03 공통 FSM (Patrol → Alert → Chase → Stunned → Return). 근접 공격은 Chase의 하위 행동.
    /// 틱: EnemySense(0.2초 간격으로 실제 계산) + EnemyBrain(매 프레임).
    /// 처치 불가. 화염 충격 피격 시 경직 0.7초 + 넉백.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyController : MonoBehaviour, ITickable, IResettable, IFlameTarget
    {
        [SerializeField] private EnemyConfig config;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private Transform eye;                 // 시야 Raycast 시작점
        [SerializeField] private LayerMask obstacleMask;
        [SerializeField] private Renderer eyeRenderer;          // 발견 시 눈 발광 (선택)
        [SerializeField] private AudioSource alertSound;        // 발견 경고음 (선택)

        [Tooltip("추적 중 멈추는 거리 = 공격 거리 × 이 값. 0이면 플레이어를 계속 밀어붙인다")]
        [SerializeField] private float chaseStopRatio = 0.8f;   // 초안

        [Header("경보 추격 (S9 집행자)")]
        [Tooltip("켜면 시야와 상관없이 늘 플레이어 위치를 안다: 놓치지 않고 끝까지 쫓아온다")]
        [SerializeField] private bool relentless;
        [Tooltip("추격 속도 (m/s). 0이면 EnemyConfig.moveSpeed")]
        [SerializeField, Min(0f)] private float chaseSpeedOverride;

        public EnemyState State { get; private set; } = EnemyState.Patrol;

        /// <summary>표현용: 상태가 바뀔 때 (애니메이션 등).</summary>
        public event System.Action<EnemyState> StateChanged;
        /// <summary>표현용: 근접 공격 준비 동작을 시작할 때.</summary>
        public event System.Action AttackStarted;
        public EnemyConfig Config => config;
        public bool CanSeePlayer => canSeePlayer;
        public Vector3 LastSeenPosition => lastSeenPos;
        public float CurrentDetectRange => GameManager.Instance != null ? DetectRange(GameManager.Instance.Fire) : 0f;

        private NavMeshAgent agent;
        private Vector3 spawnPos;
        private Quaternion spawnRot;
        private int patrolIndex;

        private bool canSeePlayer;
        private Vector3 lastSeenPos;
        private float senseTimer;
        private float stateTimer;
        private float lostTimer;
        private float attackTimer;
        private float windupTimer = -1f;
        private Vector3 knockbackVel;
        private float knockbackTime;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            spawnPos = transform.position;
            spawnRot = transform.rotation;
            if (config == null)
            {
                Debug.LogError($"{name}: EnemyController에 EnemyConfig가 연결되지 않았습니다.", this);
                enabled = false;
                return;
            }
            senseTimer = Random.Range(0f, config.senseInterval); // 몬스터마다 감지 시점 분산
        }

        private void OnEnable()
        {
            GameManager.Register(TickGroup.EnemySense, this);
            GameManager.Register(TickGroup.EnemyBrain, this);
            GameEvents.GameStateChanged += OnGameStateChanged;
        }

        private void OnDisable()
        {
            GameManager.Unregister(TickGroup.EnemySense, this);
            GameManager.Unregister(TickGroup.EnemyBrain, this);
            GameEvents.GameStateChanged -= OnGameStateChanged;
        }

        // NavMeshAgent는 틱과 무관하게 움직이므로 일시정지·게임오버 때 직접 멈춘다
        private void OnGameStateChanged(GameState s)
        {
            // 타이틀 등으로 상태가 Start보다 먼저 바뀔 수 있다. NavMesh에 올라가기 전에는 건드리지 않는다
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return;
            agent.isStopped = s != GameState.Playing || State == EnemyState.Alert || State == EnemyState.Stunned;
            // isStopped만으로는 남은 속도로 미끄러지며 감속한다 (2.4m/s에서 약 0.25m). 일시정지는 즉시 멈춘다.
            if (s != GameState.Playing) agent.velocity = Vector3.zero;
        }

        private void Start()
        {
            // 빌드에서는 씬 로드 때 NavMeshAgent가 NavMeshSurface보다 먼저 만들어져
            // "Failed to create agent because there is no valid NavMesh"로 NavMesh 밖에 남는다.
            // 에이전트는 꺼 둔 채 두고(레벨 빌더), 모든 OnEnable이 끝난 Start에서 켜고 올린다.
            if (!agent.enabled) agent.enabled = true;
            if (!agent.isOnNavMesh) agent.Warp(transform.position);
            if (!agent.isOnNavMesh) { Debug.LogWarning($"{name}: NavMesh 위에 올리지 못했습니다", this); return; }
            EnterState(EnemyState.Patrol);
            var gm = GameManager.Instance;
            if (gm != null) OnGameStateChanged(gm.State);
        }

        public void Tick(TickGroup group, float dt)
        {
            if (group == TickGroup.EnemySense) SenseTick(dt);
            else BrainTick(dt);
        }

        // ---------- 감지 (0.2초) ----------

        private void SenseTick(float dt)
        {
            senseTimer -= dt;
            if (senseTimer > 0f) return;
            senseTimer += config.senseInterval;

            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) { canSeePlayer = false; return; }
            var player = gm.Player.transform;
            Vector3 eyePos = eye != null ? eye.position : transform.position + Vector3.up * 1.5f;
            Vector3 target = player.position + Vector3.up * 1.2f;
            float dist = Vector3.Distance(eyePos, target);

            canSeePlayer = relentless
                           || (dist <= DetectRange(gm.Fire)
                               && !Physics.Linecast(eyePos, target, obstacleMask, QueryTriggerInteraction.Ignore));
            if (canSeePlayer) lastSeenPos = player.position;
        }

        private float DetectRange(FireController fire)
        {
            if (fire == null) return config.baseDetectRange;
            if (!fire.IsLit) return config.darkDetectRange; // 소화: 두 몬스터 모두 8m
            if (config.lightReaction == LightReaction.AttractedByLight)
                return Mathf.Max(config.baseDetectRange, config.lightDetectRange[(int)fire.Mode]);
            return config.baseDetectRange;
        }

        // ---------- 행동 (매 프레임) ----------

        private void BrainTick(float dt)
        {
            if (knockbackTime > 0f)
            {
                knockbackTime -= dt;
                agent.Move(knockbackVel * dt);
            }

            stateTimer += dt;
            switch (State)
            {
                case EnemyState.Patrol:
                    if (canSeePlayer) { EnterState(EnemyState.Alert); break; }
                    if (!agent.pathPending && agent.remainingDistance < 0.3f) NextPatrolPoint();
                    break;

                case EnemyState.Alert:
                    FaceTowards(lastSeenPos, dt);
                    if (!canSeePlayer) EnterState(EnemyState.Patrol);
                    else if (stateTimer >= config.alertDuration) EnterState(EnemyState.Chase);
                    break;

                case EnemyState.Chase:
                    ChaseTick(dt);
                    break;

                case EnemyState.Stunned:
                    if (stateTimer >= config.stunDuration) EnterState(EnemyState.Chase);
                    break;

                case EnemyState.Return:
                    if (canSeePlayer) { EnterState(EnemyState.Alert); break; }
                    if (!agent.pathPending && agent.remainingDistance < 0.3f) EnterState(EnemyState.Patrol);
                    break;
            }
        }

        private void ChaseTick(float dt)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            var fire = gm.Fire;
            bool lit = fire == null || fire.IsLit;
            Vector3 playerPos = gm.Player.transform.position;

            lostTimer = canSeePlayer ? 0f : lostTimer + dt;
            if (lostTimer >= config.loseTargetTime) { EnterState(EnemyState.Return); return; }

            float baseSpeed = chaseSpeedOverride > 0f ? chaseSpeedOverride : config.moveSpeed;
            agent.speed = baseSpeed * (lit ? 1f : config.darkChaseSpeedMultiplier);

            float dist = Vector3.Distance(transform.position, playerPos);

            // 그림자 수호자: 강불 4m 이내면 접근 지연(멈추고 경계)
            bool repelled = config.lightReaction == LightReaction.RepelledByHighFlame
                            && fire != null && fire.IsLit && fire.Mode == FlameMode.High
                            && dist <= config.highFlameRepelRange;
            if (repelled)
            {
                agent.isStopped = true;
                windupTimer = -1f;
                FaceTowards(playerPos, dt);
                return;
            }

            agent.isStopped = false;
            agent.SetDestination(canSeePlayer ? playerPos : lastSeenPos);

            // 근접 공격 (Chase 하위 행동)
            attackTimer -= dt;
            if (windupTimer >= 0f)
            {
                windupTimer -= dt;
                if (windupTimer < 0f && dist <= config.attackRange + 0.3f)
                {
                    if (gm.PlayerHealth != null) gm.PlayerHealth.TakeDamage(config.damage);
                    attackTimer = config.attackCooldown;
                }
            }
            else if (dist <= config.attackRange && attackTimer <= 0f)
            {
                windupTimer = config.attackWindup;
                AttackStarted?.Invoke();
            }
        }

        // ---------- 화염 충격 ----------

        public void OnFlameHit(Vector3 hitDirection)
        {
            knockbackVel = hitDirection * (config.knockbackDistance / 0.15f);
            knockbackTime = 0.15f;
            var gm = GameManager.Instance;
            if (canSeePlayer && gm != null && gm.Player != null) lastSeenPos = gm.Player.transform.position;
            EnterState(EnemyState.Stunned);
            GameEvents.RaiseEnemyStunned(transform.position + Vector3.up * 0.6f);
        }

        // ---------- 상태 전환 ----------

        private void EnterState(EnemyState s)
        {
            bool wasCalm = State == EnemyState.Patrol || State == EnemyState.Return;
            State = s;
            stateTimer = 0f;
            windupTimer = -1f;
            agent.speed = config.moveSpeed;
            // 추적 중에만 공격 거리 앞에서 멈춘다 (순찰·복귀는 지점까지 정확히)
            agent.stoppingDistance = s == EnemyState.Chase ? config.attackRange * chaseStopRatio : 0f;

            switch (s)
            {
                case EnemyState.Patrol:
                    agent.isStopped = false;
                    if (patrolPoints != null && patrolPoints.Length > 0)
                        agent.SetDestination(patrolPoints[patrolIndex].position);
                    break;
                case EnemyState.Alert:
                    agent.isStopped = true;
                    if (wasCalm) PlayAlert();
                    break;
                case EnemyState.Chase:
                    agent.isStopped = false;
                    lostTimer = 0f;
                    break;
                case EnemyState.Stunned:
                    agent.isStopped = true;
                    break;
                case EnemyState.Return:
                    agent.isStopped = false;
                    agent.SetDestination(patrolPoints != null && patrolPoints.Length > 0
                        ? patrolPoints[patrolIndex].position : spawnPos);
                    break;
            }
            SetEyeGlow(s == EnemyState.Alert || s == EnemyState.Chase);
            StateChanged?.Invoke(s);
        }

        private void NextPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[patrolIndex].position);
        }

        private void FaceTowards(Vector3 pos, float dt)
        {
            Vector3 d = pos - transform.position; d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 8f * dt);
        }

        private void PlayAlert()
        {
            if (alertSound != null) alertSound.Play();
            else Sfx.Play(SfxId.EnemyAlert, 0.8f);
        }

        private void SetEyeGlow(bool on)
        {
            if (eyeRenderer == null) return;
            var mat = eyeRenderer.material;
            if (on) mat.EnableKeyword("_EMISSION"); else mat.DisableKeyword("_EMISSION");
        }

        // ---------- 체크포인트 복원 ----------

        public void ResetState()
        {
            agent.Warp(spawnPos);
            transform.rotation = spawnRot;
            patrolIndex = 0;
            canSeePlayer = false;
            knockbackTime = 0f;
            attackTimer = 0f;
            EnterState(EnemyState.Patrol);
        }
    }
}
