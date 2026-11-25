# Below the Flame

> 불이 비추는 곳만이 세계다.

불을 지키며 어둠 속 지하세계 유적의 함정과 수호자를 돌파하는 3인칭 액션 퍼즐 어드벤처.
게임개발실습 14일 프로젝트 · Unity 6 · URP · PC 싱글플레이 · 첫 클리어 15~20분.

## 문서

| 문서 | 내용 |
| --- | --- |
| [Docs/GDD.md](Docs/GDD.md) | 핵심 수치 요약 (원본 상세 시스템 기획서 v0.3 기준) |
| [Docs/TickStructure.md](Docs/TickStructure.md) | 프레임 틱 순서, 이벤트, 일시정지·체크포인트 규칙 |
| [Docs/Tickets.md](Docs/Tickets.md) | D1~D14 개발 티켓 진행 순서 (P0/P1) |
| [Docs/Remaining.md](Docs/Remaining.md) | **지금 남은 일** (디자인·플레이 테스트·제출) |
| [Docs/Story2D.md](Docs/Story2D.md) | 타이틀·프롤로그·회상·엔딩 2D 컷 배치 |
| [Docs/SceneSetup.md](Docs/SceneSetup.md) | 스크립트를 씬에 붙이는 방법 |
| [Docs/Checklist.md](Docs/Checklist.md) | 시스템 검증 기준, 지연 시 우선순위 |

## 시작하기

1. Unity Hub에서 **Unity 6 / Universal 3D(URP)** 템플릿으로 새 프로젝트를 만든다.
   - 이 레포 폴더는 비어 있지 않아 Hub가 바로 만들지 못할 수 있다. 그때는 다른 위치에 만든 뒤
     `Assets`, `Packages`, `ProjectSettings` 폴더를 이 레포 폴더로 옮긴다. (`Assets/_Project`는 그대로 둔다)
2. Package Manager에서 확인·설치: **Input System**, **Cinemachine**, **AI Navigation**, TextMeshPro(uGUI 포함).
3. `Project Settings > Player > Active Input Handling` = Input System Package (New) 또는 Both.
4. `Docs/SceneSetup.md` 순서대로 씬을 구성한다.

## 폴더 구조

```
Assets/_Project/Scripts/
  Core/    GameManager(틱 순서·게임 상태·체크포인트), GameEvents, TickGroup/ITickable/IResettable
  Player/  PlayerInputReader, PlayerController, PlayerInteraction, PlayerHealth
  Fire/    FireConfig(SO), FireController, FireAttack, FuelPickup
  Enemy/   EnemyConfig(SO), EnemyController(공통 FSM)
  Puzzle/  PuzzleController, PressurePlate, PushableBlock, RotatingStone, Brazier
  World/   TrapController, TrapHitbox, Checkpoint, Door
  UI/      HUDView, DebugHUD(F3)
  Story/   StorySequence(SO), StoryPlayer(2D 컷 재생), StoryTrigger, TitleScreen
  Audio/   SfxPlayer (코드로 만든 임시 효과음, 실제 클립으로 교체 가능)
```

## 조작

WASD 이동 · 마우스 카메라 · Shift 달리기 · Space 점프 · E 상호작용(누르고 있으면 블록 잡기)
· 좌클릭 화염 충격 · 우클릭 조준 · F 불 크기 · R 연료 보급 · Esc 일시정지 · F3 디버그 HUD

## 상태

- 스크립트는 뼈대(동작하는 기본 구현)이며 아직 Unity에서 컴파일 확인 전이다. 첫 실행 때 콘솔 오류부터 확인할 것.
- `초안`이라고 적힌 값은 원본 기획서에 없어 임시로 넣은 값이다.
