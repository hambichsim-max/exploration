# 틱 구조

GameManager 하나가 게임 상태가 `Playing`일 때만 아래 순서로 `Tick(group, dt)`를 호출한다.
게임플레이 컴포넌트는 자기 `Update`를 쓰지 않고 `GameManager.Register(group, this)`로 등록한다.
불이 몬스터보다 먼저 갱신되므로 몬스터는 항상 이번 프레임의 불 상태를 본다.

| 순서 | 그룹 | 주기 | 클래스 | 하는 일 |
| --- | --- | --- | --- | --- |
| 1 | Input | 매 프레임 | PlayerInputReader | 입력을 한 번만 읽어 저장 |
| 2 | Player | 매 프레임 | PlayerController, PlayerInteraction, FireAttack | 이동·점프, F/R, 상호작용, 화염 충격 |
| 3 | Fire | 매 프레임 | FireController | 연료 소모, 소화 판정, 이벤트 발행 |
| 4 | EnemySense | 0.2초 (몬스터별 분산) | EnemyController | 거리 + Linecast 감지, 불 상태로 탐지 거리 결정 |
| 5 | EnemyBrain | 매 프레임 | EnemyController | FSM, NavMeshAgent, 넉백, 근접 공격 |
| 6 | World | 매 프레임 | TrapController | 가시 단계 타이머, 진자 각도 = f(GameTime) |
| F | (물리) | FixedUpdate | PushableBlock | 잡힌 블록 수평 목표 속도 |
| 7 | (표현) | LateUpdate | FireController 조명, RotatingStone, HUDView | 빛·석판 보간, HUD 점멸 |
| - | 퍼즐 | 틱 없음 | PuzzleController, PressurePlate, Brazier | Trigger·입력·피격 이벤트로만 판정 |

## 이벤트 (GameEvents)

값이 바뀔 때만 발행한다: FuelChanged, FuelLow, FlameModeChanged, Extinguished, Relit, ReserveChanged,
HealthChanged, InteractPromptChanged, PuzzleSolved, ZoneEntered, PuzzleProgress, GameStateChanged.
예외: EnemySense는 FireController의 `IsLit`, `Mode`를 직접 읽는다.

## 일시정지

- `GameState != Playing`이면 그룹 1~6을 호출하지 않는다. `Time.timeScale`은 건드리지 않는다.
- NavMeshAgent는 `GameStateChanged`를 받아 `isStopped`, 블록은 `isKinematic`으로 멈춘다.
- 함정은 `GameTime`(Playing에서만 흐르는 시계)을 쓰므로 재개해도 리듬이 어긋나지 않는다.

## 게임오버와 체크포인트 복원

1. 체력 0 → `GameState.GameOver`, 게임오버 화면
2. 재시작 버튼 → `GameManager.RestartFromCheckpoint()`
3. 마지막 체크포인트로 이동, 체력 3, 연료 최소 50, 보유 보급품 0
4. 모든 `IResettable.ResetState()`: 몬스터 초기 위치, 함정 초기화, 미해결 퍼즐 초기화(블록 원위치)
5. 마지막 체크포인트 이후 주운 보급품만 다시 생긴다 (체크포인트 전에 주운 것은 주운 상태 유지, `FuelPickup`)
6. 해결한 퍼즐·열린 문은 유지 → `Playing`

