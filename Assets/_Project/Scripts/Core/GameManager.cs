using System.Collections.Generic;
using BelowTheFlame.Fire;
using BelowTheFlame.Player;
using BelowTheFlame.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BelowTheFlame.Core
{
    /// <summary>
    /// 게임 상태와 프레임 틱 순서를 소유한다. 다른 게임플레이 컴포넌트는 Update를 쓰지 않고
    /// Register로 등록해 Tick(group, dt)을 받는다. Playing일 때만 틱이 돈다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private FireController fire;

        public GameState State { get; private set; } = GameState.Playing;
        public bool IsPlaying => State == GameState.Playing;

        /// <summary>Playing 상태에서만 흐르는 시계. 함정 주기 등에 사용.</summary>
        public float GameTime { get; private set; }

        public PlayerController Player => player;
        public PlayerHealth PlayerHealth => playerHealth;
        public FireController Fire => fire;

        private readonly List<ITickable>[] groups = new List<ITickable>[6];
        private readonly HashSet<string> solvedPuzzles = new HashSet<string>();
        private Transform respawnPoint;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<ITickable>();
        }

        public static void Register(TickGroup group, ITickable t)
        {
            if (Instance == null) { Debug.LogWarning($"GameManager 없음: {t}"); return; }
            var list = Instance.groups[(int)group];
            if (!list.Contains(t)) list.Add(t);
        }

        public static void Unregister(TickGroup group, ITickable t)
        {
            if (Instance == null) return;
            Instance.groups[(int)group].Remove(t);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (State == GameState.Playing) SetState(GameState.Paused);
                else if (State == GameState.Paused) SetState(GameState.Playing);
            }

            if (!IsPlaying) return;

            float dt = Time.deltaTime;
            GameTime += dt;
            for (int g = 0; g < groups.Length; g++)
            {
                var list = groups[g];
                // 역순: 틱 중 Unregister 되어도 안전
                for (int i = list.Count - 1; i >= 0; i--)
                {
                    if (i < list.Count) list[i].Tick((TickGroup)g, dt);
                }
            }
        }

        public void SetState(GameState s)
        {
            if (State == s) return;
            State = s;
            Cursor.lockState = s == GameState.Playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = s != GameState.Playing;
            GameEvents.RaiseGameStateChanged(s);
        }

        // ---------- 진행 / 체크포인트 ----------

        /// <summary>
        /// 부활 지점 등록 (T52). 고대 화로 최초 활성화 때 호출된다. 첫 화로 전에는 시작 위치.
        /// </summary>
        public void SetRespawn(Transform point, string checkpointId)
        {
            if (point == null) return;
            respawnPoint = point;
            LatestCheckpointId = checkpointId;
            FuelPickup.CommitTaken();     // 여기까지 주운 보급품은 재시작해도 그대로
        }

        /// <summary>가장 최근에 등록된 체크포인트 (화로 ID, 시작 전이면 "START").</summary>
        public string LatestCheckpointId { get; private set; } = "START";
        public Transform RespawnPoint => respawnPoint;

        public void MarkPuzzleSolved(string id)
        {
            if (string.IsNullOrEmpty(id) || !solvedPuzzles.Add(id)) return;
            GameEvents.RaisePuzzleSolved(id);
        }

        public bool IsPuzzleSolved(string id) => solvedPuzzles.Contains(id);

        // ---------- 고대 화로 (T51) ----------

        private readonly HashSet<string> activatedHearths = new HashSet<string>();

        /// <summary>화로 최초 활성화 기록. 세션 안에서 유지 (사망 후에도).</summary>
        public void MarkHearthActivated(MainHearth hearth)
        {
            if (hearth == null || !activatedHearths.Add(hearth.HearthId)) return;
            // T52: 최초 활성화만 체크포인트를 바꾼다 (재접근·충전은 바꾸지 않음)
            SetRespawn(hearth.SpawnPoint, hearth.HearthId);
            if (playerHealth != null) playerHealth.HealFull();
        }

        public bool IsHearthActivated(string id) => activatedHearths.Contains(id);

        // ---------- 구역 복구 (T53) ----------

        private readonly HashSet<string> restoredZones = new HashSet<string>();
        public void MarkZoneRestored(string zoneId) { if (!string.IsNullOrEmpty(zoneId)) restoredZones.Add(zoneId); }
        public bool IsZoneRestored(string zoneId) => restoredZones.Contains(zoneId);
        public int ActivatedHearthCount => activatedHearths.Count;

        public void GameOver() => SetState(GameState.GameOver);

        public void ClearGame() => SetState(GameState.Clear);

        /// <summary>게임오버 화면의 재시작 버튼에서 호출. 원본 SYS-06 저장 항목 규칙.</summary>
        public void RestartFromCheckpoint()
        {
            if (respawnPoint != null)
            {
                player.Teleport(respawnPoint);
                var rig = player.GetComponentInChildren<CameraRig>();
                if (rig != null) rig.SnapYaw(respawnPoint.eulerAngles.y);
            }
            playerHealth.HealFull();
            fire.EnsureMinimumFuel(fire.Config != null ? fire.Config.checkpointMinFuel : 50f);   // 최소 50 보장
            fire.ClearReserve();          // 보유 보급품은 사망 시 사라지고
            FuelPickup.RespawnSinceCheckpoint();   // 체크포인트 이후 주운 보급품만 다시 생긴다

            // 몬스터 초기 위치, 함정 초기화, 미해결 퍼즐 초기화. 해결한 퍼즐·열린 문은 각자 유지.
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb is IResettable r) r.ResetState();

            GameEvents.RaisePuzzleProgress(null);   // 초기화된 퍼즐의 이전 진행 문구가 남지 않게
            GameEvents.RaiseHint(null);             // 죽기 전에 떠 있던 안내·혼잣말도 지운다 (이미 본 안내는 다시 뜨지 않는다)
            SetState(GameState.Playing);
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            // 첫 화로를 켜기 전에 죽으면 시작 위치로 돌아온다
            if (respawnPoint == null && player != null)
            {
                var start = new GameObject("StartSpawn").transform;
                start.SetParent(transform, false);
                start.SetPositionAndRotation(player.transform.position, player.transform.rotation);
                respawnPoint = start;
            }
        }
    }
}
