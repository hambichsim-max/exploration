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
        private Checkpoint lastCheckpoint;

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

        public void SetCheckpoint(Checkpoint cp)
        {
            lastCheckpoint = cp;
            FuelPickup.CommitTaken();     // 여기까지 주운 보급품은 재시작해도 그대로
        }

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
        }

        public bool IsHearthActivated(string id) => activatedHearths.Contains(id);
        public int ActivatedHearthCount => activatedHearths.Count;

        public void GameOver() => SetState(GameState.GameOver);

        public void ClearGame() => SetState(GameState.Clear);

        /// <summary>게임오버 화면의 재시작 버튼에서 호출. 원본 SYS-06 저장 항목 규칙.</summary>
        public void RestartFromCheckpoint()
        {
            if (lastCheckpoint != null) player.Teleport(lastCheckpoint.SpawnPoint);
            playerHealth.HealFull();
            fire.EnsureMinimumFuel(50f);
            fire.ClearReserve();          // 보유 보급품은 사망 시 사라지고
            FuelPickup.RespawnSinceCheckpoint();   // 체크포인트 이후 주운 보급품만 다시 생긴다

            // 몬스터 초기 위치, 함정 초기화, 미해결 퍼즐 초기화. 해결한 퍼즐·열린 문은 각자 유지.
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb is IResettable r) r.ResetState();

            GameEvents.RaisePuzzleProgress(null);   // 초기화된 퍼즐의 이전 진행 문구가 남지 않게
            SetState(GameState.Playing);
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
