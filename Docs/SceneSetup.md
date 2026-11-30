# 씬 세팅

씬과 프리팹이 어떻게 구성되어 있는지 정리한 참고 문서다. 레벨·HUD·스토리 UI는 빌더 메뉴와 프리팹으로 만들어져 있으니
처음부터 손으로 만들 필요는 없다. 아래 0~7은 각 오브젝트에 어떤 컴포넌트가 붙어 있는지 확인할 때 본다.

## 본 레벨 (TestScene.unity)

`Assets/_Project/Scenes/Dev-test/TestScene.unity`는 4구역 그레이박스 통합 씬이다 (Build Settings 1번, PlayMode 테스트가 사용). 실제 스테이지는 `Scenes/Stages/StageN.unity` (0번 `Stage1` 마을).
레벨 배치는 에디터 스크립트로 만든다: **`BelowTheFlame > Build Graybox Level`** (`Assets/_Project/Editor/LevelGrayboxBuilder.cs`).

- 열린 씬의 `Level` 오브젝트를 지우고 다시 만든 뒤 NavMesh를 베이크한다 (`TestScene_NavMesh.asset`). 손으로 고친 배치는 다시 돌리면 사라진다
- 씬에 Player·카메라·GameManager가 있어야 한다 (Level 밖에 있으므로 다시 만들어도 유지)
- `Level/Geometry` = 바닥·벽만 (NavMesh 베이크 대상), `Level/Gameplay` = 구역별 퍼즐·함정·몬스터·고대 화로·구역 복구·보급품, `HearthLinks` (T60)
- 문·블록·화로·석판은 NavMeshObstacle(Carve)이라 닫힌 문은 몬스터 길도 막는다

| 구역 | z | 내용 |
| --- | --- | --- |
| 입구 | 0~28 | 시작 위치, 보급품 1, 화로 1개 튜토리얼 → 고대 화로 HEARTH_00 → 문 1 |
| 석재 보관실 | 36~66 | 압력판 2 + 블록 2 → HEARTH_01 → 문 2, 그림자 수호자, 보급품 2, 석화 NPC·식물 |
| 봉인의 회랑 | 74~124 | 폭 4m 함정 통로(가시 2·진자 2), 석판 3 → 문 3a, 불꽃 추적자, 화로 3(B2→B1→B3) → HEARTH_02 → 문 3b, 보급품 2, 톱니 기계·문양 |
| 최종 제단 | 132~158 | 압력판·석판·화로 조합 → 제단 고대 화로 HEARTH_03 봉인 해제 → E 점화 → H4 → E1 → 클리어, 보급품 1 |

구역 사이는 폭 3m, 길이 8m 통로. 수치는 모두 초안이며 밸런싱(T36)에서 조정한다.

## 0. 태그·레이어

- 태그 `Player` (플레이어 루트)
- 레이어 `Obstacle` (벽·기둥: 화염 공격과 몬스터 시야를 막음), `Enemy`, `Interactable`

## 1. 설정 에셋

`Assets/_Project/Data`: `FireConfig`, `ShadowGuardian`·`FlameStalker`(EnemyConfig). 수치는 인스펙터에서 고친다.
- 새로 만들 때: `Create > BelowTheFlame > Fire Config / Enemy Config`

## 2. GameManager

빈 오브젝트 `GameManager` + `GameManager`, `DebugHUD`. Inspector에 Player / PlayerHealth / Fire 연결.

## 3. 플레이어

`Player` (태그 Player) 한 오브젝트에:
- CharacterController
- PlayerInputReader, PlayerController, PlayerInteraction, PlayerHealth
- FireController (FireConfig, 자식 횃불의 Point Light·불꽃 파티클 연결)
  - 횃불 구조: `Torch`(오른손 위치) > `Stick`, `FlameTip` > `TorchLight`(Point, 주황, Soft Shadow) + `FlameParticles`(M_Flame)
  - 파티클 크기·양은 불 크기에 따라 0.6 / 1 / 1.6배 (FireController.particleScale)
- FireAttack (origin = 횃불 끝(VFX 위치), obstacleMask = Obstacle)
  - 판정 기준점은 횃불 끝이 아니라 플레이어 가슴(중심 + 0.5m). 횃불 끝은 벽에 붙으면 벽 안에 들어가
    벽 너머 대상이 맞는 문제가 있어서 바꿨다.

참조는 같은 오브젝트의 컴포넌트끼리 Inspector에서 연결한다.

## 3-1. 조명 (어둠)

- Directional Light 없음. 빛은 횃불과 화로·문양 발광만
- Lighting > Environment: Ambient = Color (0.17, 0.17, 0.21), Reflection Intensity = 0
  (반사를 끄지 않으면 기본 하늘 반사 때문에 바닥이 밝게 보인다)
- Fog Exponential 0.04 (거의 검정), 카메라 배경 Solid Color 검정
- 참고 씬: `Assets/_Project/Scenes/Dev-test/TestScene.unity` (불 구역)

## 4. 카메라

- Player 자식 `CameraTarget`(높이 0.6) + `CameraRig`: 마우스로 이 대상을 돌린다 (수직 -30~+55°)
- Main Camera + Cinemachine Brain
- Cinemachine Camera(Follow = CameraTarget, FOV 65) + ThirdPersonFollow
  (거리 3.5, 어깨 오프셋 (0.6, 0.2, 0), Avoid Obstacles 켬, Collision Filter = Obstacle, Ignore Tag = Player)
- 벽 충돌은 Deoccluder 대신 ThirdPersonFollow 내장 Avoid Obstacles를 쓴다 (Cinemachine 3 권장 방식)
- PlayerController·PlayerInteraction의 카메라 칸은 비워두면 Main Camera를 쓴다.
- 참고 씬: `Assets/_Project/Scenes/Dev-test/TestScene.unity`

## 5. 몬스터

캡슐/로우폴리 모델 + NavMeshAgent + EnemyController(Config, 순찰 지점들, eye, obstacleMask).
바닥에 NavMeshSurface를 두고 Bake. 문에는 NavMeshObstacle(Carve).
- 레이어 Enemy. 캡슐 피벗이 중심이면 NavMeshAgent Base Offset = 1
- `eye`는 높이 1.5m 근처. 시야는 eye → 플레이어 가슴(+1.2m) Linecast, 벽(Obstacle)에 막힌다
- NavMeshSurface는 `Environment`에 두고 Collect Objects = Children (플레이어·몬스터가 베이크에 들어가지 않게)
- 몬스터가 오를 수 있는 단 높이는 약 0.75m. 길을 막을 낮은 벽은 1m 이상으로 (0.8m는 NavMesh가 이어짐)
- 추적 중 멈추는 거리 = 공격 거리 × 0.8 (EnemyController.chaseStopRatio)
- 참고 씬: `Assets/_Project/Scenes/Dev-test/D5_Enemy.unity` (그림자 수호자 1, 순찰 지점 3, 시야벽, 1m 낮은 벽)
- 에셋: `Data/ShadowGuardian.asset`, `Data/FlameStalker.asset` (위 "1. 에셋 만들기"의 값 그대로)
  - 같은 프리팹 구조에 Config·재질·순찰 지점만 바꾸면 2종이 된다 (NavMeshAgent Speed는 Config.moveSpeed와 맞춘다)
- 참고 씬: `Assets/_Project/Scenes/Dev-test/TestScene.unity` (수호자 + 추적자)

## 6. 퍼즐

- 퍼즐마다 빈 오브젝트 + `PuzzleController` (puzzleId는 고유하게, parts에 파트 컴포넌트들)
- 압력판: Trigger 콜라이더 + `PressurePlate` (puzzle, 원위치시킬 blocksToReset)
- 돌 블록: Rigidbody + BoxCollider + `PushableBlock` (레이어 Interactable)
  - **몸으로 민다** (E 없음): 블록 옆면에 붙어 그 면 쪽으로 걸으면 면 반대 방향(동·서·남·북 중 하나)으로만 밀린다. 당기기 없음
  - 미는 동안 블록·플레이어 모두 `pushSpeed`(2.0 m/s), 블록은 마찰 0 재질. 밀지 않으면 0.12초 안에 멈춘다
- 플레이어에 `PlayerInteraction`이 있어야 E 상호작용이 된다 (D1~D3 테스트 씬에는 없음)
- 참고 씬: `Assets/_Project/Scenes/Dev-test/D4_Puzzle.unity` (압력판 2, 블록 2, 문, 밀 수 없는 상자)
- 석판: 콜라이더(Trigger 아님) + `RotatingStone` (startState ≠ targetState)
  - 레이어 Interactable. 회전은 rotor의 로컬 Z축이라 석판 앞면이 플레이어 쪽(-Z)을 보게 둔다
  - 문양 머티리얼은 Emission을 켜 두고 기본 Emission 색은 검정 (강불 8m 안에서만 발광)
  - 퍼즐이 풀리면 더 돌릴 수 없다
- 화로: 콜라이더 + `Brazier`, PuzzleController.brazierOrder에 정답 순서대로
  - 화염 충격 한 번에 화로 여러 개가 맞으면 가까운 것부터 점화된다 (순서 퍼즐이면 의도치 않은 실패가 날 수 있으니
    화로 간격은 3.5m 넘게 두는 것을 권장)
  - 순서가 틀리면 "화로 순서가 틀렸다 · 불이 꺼졌다" 진행 문구가 뜬다 (progressLabel이 있을 때)
  - 화로·석판 주변은 경사로·단 같은 높이 차가 없게 둔다 (플레이어가 높이 서면 화염 충격 사거리가 줄어든다)
- 참고 씬: `Assets/_Project/Scenes/Dev-test/D7_StoneBrazier.unity` (석판 3, 화로 3 순서 B2→B1→B3, 문 2, 재점화 지점)
- `onSolved`에 `Door.Open` 연결. 최종 제단은 `GameManager.ClearGame`도 연결

## 7. 월드

- 구역 입구: Trigger + `ZoneEntry` (zoneName, 회상 컷). 체크포인트는 고대 화로 `MainHearth`가 맡는다 (T52)
- 보급품: Trigger + `FuelPickup`
- 가시: 발판 Trigger + `TrapController(Spike)`, 가시 메쉬에 Trigger + `TrapHitbox`
  - 발판 위에 머물러 있으면 복귀 후 자동으로 다시 작동한다 (OnTriggerStay)
  - `warningVisual`(빨간 발광판 + 작은 Point Light)은 경고 0.6초 동안 8Hz로 깜빡인다
  - `warningSound`(AudioSource)에 클립이 없으면 코드로 만든 비프음을 쓴다 (사운드 T33 전까지)
  - 가시 묶음은 바닥 아래(-0.55)에 두고, 상승 시 +0.6 올라와 발을 덮게 한다
- 진자: `TrapController(Pendulum, pivot)`, 추에 Trigger + `TrapHitbox(knockback 2)`
  - pivot의 로컬 Z축으로 흔들린다. 여러 진자는 phaseOffset으로 엇갈리게 (주기 3초면 1.5 = 반대 위상)
- 참고 씬: `Assets/_Project/Scenes/Dev-test/TestScene.unity` (함정 구역)

## 7-1. 테스트 전용 (Scripts/Dev)

본 레벨에는 넣지 않는다. 시스템이 생기기 전 확인용.
- `FlameTargetDummy`: 화염 충격을 맞으면 횟수를 세고 주황색으로 빛남 (몬스터 대용)
- `DamageZone`: 머무는 동안 피해 1 (함정 대용, 무적 1.2초는 PlayerHealth가 처리)
- 참고 씬: `Assets/_Project/Scenes/Dev-test/D3_Combat.unity` (판정 지점 2곳, 피해 구역, 보급품 3개, 재점화 지점)

## 8. UI

**HUD는 프리팹이다: `Assets/_Project/Prefabs/UI/HUD.prefab`.** 배치·색·그림·글꼴은 프리팹을 열어 에디터에서 고친다.
- 실행 중 연출(`HudFx`, `HUDView`)은 에디터에서 정한 위치·크기·색을 기준으로 그 위에서만 움직인다 (코드가 레이아웃을 덮어쓰지 않음)
  - 불꽃 아이콘: 에디터 크기 × 불 단계 배율(`HudFx.modeScale`), 켜진 색 = Image 색, 꺼진 색 = `smokeColor`
  - 연료바 점멸: Image 투명도 기준
  - 화면 문구("약불/중불/강불", "연료 0/2", 클리어 통계)는 `HUDView` 인스펙터의 문구 칸에서 바꾼다
- 임시 그림 `UI/Sprites/UI_SoftDot.png` (불꽃 아이콘·게임오버 불씨). 그림이 오면 Image의 sprite만 바꾼다
- 메뉴 `BelowTheFlame > Build HUD`: 프리팹이 없을 때만 기본 HUD를 만들고, 씬에 없으면 프리팹을 놓는다. 기존 것은 덮어쓰지 않는다
  - 기본 배치로 되돌리려면 `Rebuild HUD Prefab (덮어쓰기)` (확인 창이 뜬다)
- TMP Essential Resources(`Assets/TextMesh Pro`)가 필요하다
- 한글: TMP 기본 폰트(LiberationSans)에 한글이 없어서 `Fonts/NotoSansKR SDF`(Noto Sans KR, OFL)를
  **TMP Settings의 Fallback Font Assets**에 등록해 두었다. 에디터·플레이·빌드 모두 같은 폰트로 나온다.
  - 동적 폰트라 필요한 글자만 아틀라스에 채운다. 빌드할 때 채워진 데이터를 비운다 (Clear Dynamic Data On Build)
  - 가변 폰트 기본 굵기가 가늘어서 머티리얼 Face Dilate 0.18로 두껍게 했다
  - 다른 한글 폰트로 바꾸려면 Window > TextMeshPro > Font Asset Creator로 만들고 TMP Settings의 Fallback을 교체
  - 라이선스: SIL Open Font License 1.1 — 배포할 때 `Fonts/OFL.txt`(공식 라이선스 전문)를 함께 둔다
- EventSystem은 `InputSystemUIInputModule` (Input System 전용 프로젝트)
- 클리어 화면 "처음부터"는 씬을 다시 불러온다 (`HUDView.OnClickRestartGame`)

## 9. 타이틀, 스토리 2D 컷, 임시 사운드

**타이틀·컷신 UI는 프리팹이다: `Assets/_Project/Prefabs/UI/StoryUI.prefab`.** 배치·그림은 프리팹에서, 컷 내용은 시퀀스 에셋에서 고친다.
에디터를 열 때 자동으로 만들던 기능은 없앴다 (코드가 씬·UI를 몰래 다시 만들지 않게).

- 메뉴 **BelowTheFlame/Build Story, Title and Audio**: 없는 것만 만든다 (시퀀스 에셋, StoryUI 프리팹, 씬의 StoryUI·Audio, 회상·엔딩 연결).
  이미 있는 시퀀스 에셋과 프리팹은 덮어쓰지 않는다. 기본 배치로 되돌리려면 `Rebuild StoryUI Prefab (덮어쓰기)`
- 컷 그림의 위치·크기, 불빛 투명도는 프리팹에서 정한 값이 기준이다. 팬/줌 모션은 그 위에 더해진다
- `Art/Story/*.png`: 세계관 슬라이드를 잘라 둔 임시 그림 → Sprite로 설정
- `Data/Story/Story_*.asset`: 시퀀스 S1~S3, H1~H4, E1 (그림·자막·모션은 여기서 고친다 — 메뉴를 다시 실행해도 유지)
- `StoryUI` Canvas(정렬 20): `StoryPlayer` + `TitlePanel`(`TitleScreen`) + `StoryEnding`(H4, E1 트리거)
- `Audio`: `SfxPlayer` (코드로 만든 임시 효과음, overrides에 실제 클립을 넣으면 교체)
- 회상 H1~H3: `Checkpoint_Storage`, `Checkpoint_Corridor`, `Checkpoint_Altar`에 `StoryTrigger`
- 엔딩: `Puzzle_FinalAltar`.onSolved → H4 → E1 → `GameManager.ClearGame`
- 그레이박스 레벨을 다시 만들면 회상·엔딩 연결도 자동으로 다시 된다
- 에디터에서 타이틀을 건너뛰려면 `StoryUI`의 TitleScreen에서 skipInEditor 체크
- 자동 테스트는 `StoryPlayer.DisabledForTests`로 타이틀과 컷을 건너뛴다 (BtfTestBase)

## 대화 · 목표 UI (Stage1)

메뉴 `BelowTheFlame/Dialogue/...`, 플레이어 프리팹은 `BelowTheFlame/Build Player Prefabs`.

1. **Build Dialogue · Objective UI**: `Prefabs/UI/DialogueUI.prefab`(UI_NpcDialogue: 초상화·이름·대사)와 `ObjectiveUI.prefab`(UI_CurrentTarget)를 만들고 씬에 놓는다. 이미 있으면 덮어쓰지 않는다.
2. **Setup Opening Dialogue (임시 대사)**: 씬에 `Dialogue/DLG_Opening`(시작하자마자 불씨 대사)과 `DLG_Evan`(에반 근처 영역)을 놓는다. 대사는 `Data/Dialogue/Dlg_*.asset`.
3. 대화 오브젝트(`DialogueTrigger`): 위치·BoxCollider 크기로 대화가 뜨는 곳을 정한다 (씬 뷰에 주황 상자로 보임). `nextObjects`는 시작할 때 꺼지고 이 대화가 끝나야 켜진다. 대사 에셋의 `objectiveAfter`로 목표 UI 문구가 바뀐다.
4. 대화 중에는 `GameState.Dialogue`라 이동·연료 소모·몬스터가 멈춘다. Space · E · 클릭으로 넘긴다.
5. **Build Player Prefabs**: 씬의 Player를 `Prefabs/Player/Player_Torch`(횃불 자루 포함)와 그 Variant `Player_NoTorch`(자루만 끔, 손 위 불씨는 유지)로 나누고, 씬은 NoTorch로 바꾼다. 모델을 바꿨다면 먼저 `Apply Character Models`.
