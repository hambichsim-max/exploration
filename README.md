# Below the Flame

> 불이 비추는 곳만이 세계다.

불을 지키며 어둠 속 지하세계 유적의 함정과 수호자를 돌파하는 3인칭 액션 퍼즐 어드벤처.
게임개발실습 14일 프로젝트 · Unity 6 · URP · PC 싱글플레이 · 첫 클리어 15~20분.

## 프로젝트 열기

| 항목 | 값 |
| --- | --- |
| Unity | **6000.3.24f1** (`ProjectSettings/ProjectVersion.txt`) |
| 렌더 파이프라인 | URP (`Assets/Settings/PC_RPAsset`) |
| 주요 패키지 | Input System, Cinemachine, AI Navigation, TextMeshPro |
| 게임 씬 | `Assets/_Project/Scenes/Stages/Stage1.unity` (빌드 0번, 마을), `Assets/_Project/Scenes/Dev-test/TestScene.unity` (빌드 1번, 4구역 그레이박스 통합 씬) |

1. [Git LFS](https://git-lfs.com)를 설치하고 `git lfs install`을 한 번 실행한다 (GitHub Desktop은 기본 포함)
2. 저장소를 받고 Unity Hub → **Add project from disk**로 이 폴더를 연다
3. `Stage1.unity`(마을)를 열고 Play. 타이틀부터 엔딩까지 이어지는 흐름은 `Dev-test/TestScene.unity`에서 확인한다

## 조작

WASD 이동 · 마우스 카메라 · Shift 달리기 · Space 점프 · E 상호작용 · 돌 블록은 걸어서 밀기
· 좌클릭 화염 충격 · 우클릭 조준 · F 불 크기 · R 연료 보급 · Esc 일시정지 · F3 디버그 HUD

## 테스트

`Window > General > Test Runner` → **PlayMode** → Run All.
검증 기준(`ChecklistTests`), 조작 키(`InputTests`), 타이틀~엔딩 흐름(`StoryFlowTests`), 연출(`FxTests`).
PR을 올리기 전에 모두 통과해야 한다.

## 폴더 구조

```
Assets/_Project/          ← 우리 프로젝트의 모든 것 (외부 에셋은 이 밖에)
  Art/
    Characters/  캐릭터별 Models/ Animations/ Materials/ Textures/   ← 모델링
    Environment/ 배경 (Town/<소품>/, Sky/), 소품별 Models/ Materials/ Textures/  ← 모델링
    Props/       레벨 소품 (Bridge, Checkpoint, Device, Common)        ← 모델링
    Materials/   Dev/(그레이박스), Fx/(연출), Murals/(벽화), Outline/, Environment/
    Shaders/     셰이더
    Story/       스토리 2D 컷                           ← UI
    UI/          UI 스프라이트                          ← UI
  Prefabs/UI/  HUD, StoryUI 프리팹                ← UI(배치·그림) / 개발(스크립트)
  Fonts/       Noto Sans KR + TMP 폰트 에셋, OFL.txt
  Resources/   실행 중 불러오는 리소스 (Fx)
  Data/        ScriptableObject: Config/, Enemies/, Dialogue/, Quests/, Story/
  Scenes/      Stages/Stage1(실제 스테이지), Dev-test/TestScene(테스트 씬) — 씬은 이 둘만
  Scripts/     런타임 코드 (아래)
  Editor/      빌더 메뉴 (BelowTheFlame > …)
  Tests/       PlayMode 테스트
Docs/                     ← 기획·개발 문서
```

```
Assets/_Project/Scripts/
  Core/    GameManager(틱 순서·게임 상태·체크포인트), GameEvents, TickGroup/ITickable/IResettable
  Player/  PlayerInputReader, PlayerController, PlayerInteraction, PlayerHealth, CameraRig
  Fire/    FireConfig(SO), FireController, FireAttack, FuelPickup
  Enemy/   EnemyConfig(SO), EnemyController(공통 FSM)
  Puzzle/  PuzzleController, PressurePlate, PushableBlock, RotatingStone, Brazier
  World/   TrapController, TrapHitbox, Checkpoint, Door
  UI/      HUDView, HudFx, DebugHUD(F3)
  Story/   StorySequence(SO), StoryPlayer(2D 컷 재생), StoryTrigger, TitleScreen
  Audio/   SfxPlayer (임시 효과음, 실제 클립으로 교체 가능)
  Fx/      FxPlayer (임시 VFX)
  Dev/     테스트 전용 (본 레벨에는 넣지 않음)
```

## 문서

| 문서 | 내용 | 주로 보는 사람 |
| --- | --- | --- |
| [Docs/Tickets.md](Docs/Tickets.md) | **작업 목록과 진행 상황**, 담당, 디자인 교체 목록, 결정할 것 | 모두 |
| [Docs/GDD.md](Docs/GDD.md) | 핵심 수치 요약 (원본 상세 시스템 기획서 v0.3 기준) | 기획·개발 |
| [Docs/Balance.md](Docs/Balance.md) | 연료 수입·지출, 구역별 예산, 조정 방법 | 기획·개발 |
| [Docs/Story2D.md](Docs/Story2D.md) | 타이틀·프롤로그·회상·엔딩 2D 컷 배치 | 기획·디자인 |
| [Docs/TickStructure.md](Docs/TickStructure.md) | 프레임 틱 순서, 이벤트, 일시정지·체크포인트 규칙 | 개발 |
| [Docs/SceneSetup.md](Docs/SceneSetup.md) | 씬·프리팹 구성과 빌더 메뉴 | 개발·디자인 |
| [Docs/Checklist.md](Docs/Checklist.md) | 시스템 검증 기준, 지연 시 우선순위 | 개발 |
| [Docs/Presentation.md](Docs/Presentation.md) | 발표 자료 초안 | 발표 |
| [CONTRIBUTING.md](CONTRIBUTING.md) | **분야별 브랜치 3개(`feat/dev`·`art/ui`·`art/modeling`), 한 틱 한 커밋, 씬·프리팹 충돌 피하기** | 모두 |

## 라이선스

- 한글 폰트 Noto Sans KR: SIL Open Font License 1.1 — [Assets/_Project/Fonts/OFL.txt](Assets/_Project/Fonts/OFL.txt)
