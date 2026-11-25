# 씬 세팅

## 본 레벨 (Main.unity)

`Assets/_Project/Scenes/Main.unity`가 실제 게임 씬이다 (Build Settings 0번).
레벨 배치는 에디터 스크립트로 만든다: **`BelowTheFlame > Build Graybox Level`** (`Assets/_Project/Editor/LevelGrayboxBuilder.cs`).

- 열린 씬의 `Level` 오브젝트를 지우고 다시 만든 뒤 NavMesh를 베이크한다 (`Main_NavMesh.asset`). 손으로 고친 배치는 다시 돌리면 사라진다
- 씬에 Player·카메라·GameManager가 있어야 한다 (Level 밖에 있으므로 다시 만들어도 유지)
- `Level/Geometry` = 바닥·벽만 (NavMesh 베이크 대상), `Level/Gameplay` = 구역별 퍼즐·함정·몬스터·재점화 지점·보급품
- 문·블록·화로·석판은 NavMeshObstacle(Carve)이라 닫힌 문은 몬스터 길도 막는다

| 구역 | z | 내용 |
| --- | --- | --- |
| 입구 | 0~28 | 시작 재점화 지점, 보급품 1, 화로 1개 튜토리얼 → 문 1 |
| 석재 보관실 | 36~66 | 재점화 지점, 압력판 2 + 블록 2 → 문 2, 그림자 수호자, 보급품 2 |
| 봉인의 회랑 | 74~124 | 재점화 지점, 폭 4m 함정 통로(가시 2·진자 2), 석판 3 → 문 3a, 불꽃 추적자, 화로 3(B2→B1→B3) + 재점화 지점 → 문 3b, 보급품 2 |
| 최종 제단 | 132~158 | 재점화 지점, 압력판·석판·화로 조합 → 첫 불씨 점등 + `GameManager.ClearGame`, 보급품 1 |

구역 사이는 폭 3m, 길이 8m 통로. 수치는 모두 초안이며 밸런싱(T36)에서 조정한다.

## 0. 태그·레이어

- 태그 `Player` (플레이어 루트)
- 레이어 `Obstacle` (벽·기둥: 화염 공격과 몬스터 시야를 막음), `Enemy`, `Interactable`

## 1. 에셋 만들기

- `Create > BelowTheFlame > Fire Config` → `FireConfig`
- `Create > BelowTheFlame > Enemy Config` 2개
  - `ShadowGuardian`: 속도 2, baseDetect 5, lightReaction = RepelledByHighFlame, attackRange 1.5
  - `FlameStalker`: 속도 2.7, baseDetect 3, lightReaction = AttractedByLight, lightDetect 2/5/8, attackRange 1.2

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
- 참고 씬: `Assets/_Project/Scenes/D2_Fire.unity`

## 4. 카메라

- Player 자식 `CameraTarget`(높이 0.6) + `CameraRig`: 마우스로 이 대상을 돌린다 (수직 -30~+55°)
- Main Camera + Cinemachine Brain
- Cinemachine Camera(Follow = CameraTarget, FOV 65) + ThirdPersonFollow
  (거리 3.5, 어깨 오프셋 (0.6, 0.2, 0), Avoid Obstacles 켬, Collision Filter = Obstacle, Ignore Tag = Player)
- 벽 충돌은 Deoccluder 대신 ThirdPersonFollow 내장 Avoid Obstacles를 쓴다 (Cinemachine 3 권장 방식)
- PlayerController·PlayerInteraction의 카메라 칸은 비워두면 Main Camera를 쓴다.
- 참고 씬: `Assets/_Project/Scenes/D1_Movement.unity` (그레이박스, 1m·1.6m 단, 경사로, 좁은 통로)

## 5. 몬스터

캡슐/로우폴리 모델 + NavMeshAgent + EnemyController(Config, 순찰 지점들, eye, obstacleMask).
바닥에 NavMeshSurface를 두고 Bake. 문에는 NavMeshObstacle(Carve).
- 레이어 Enemy. 캡슐 피벗이 중심이면 NavMeshAgent Base Offset = 1
- `eye`는 높이 1.5m 근처. 시야는 eye → 플레이어 가슴(+1.2m) Linecast, 벽(Obstacle)에 막힌다
- NavMeshSurface는 `Environment`에 두고 Collect Objects = Children (플레이어·몬스터가 베이크에 들어가지 않게)
- 몬스터가 오를 수 있는 단 높이는 약 0.75m. 길을 막을 낮은 벽은 1m 이상으로 (0.8m는 NavMesh가 이어짐)
- 추적 중 멈추는 거리 = 공격 거리 × 0.8 (EnemyController.chaseStopRatio)
- 참고 씬: `Assets/_Project/Scenes/D5_Enemy.unity` (그림자 수호자 1, 순찰 지점 3, 시야벽, 1m 낮은 벽)
- 에셋: `Data/ShadowGuardian.asset`, `Data/FlameStalker.asset` (위 "1. 에셋 만들기"의 값 그대로)
  - 같은 프리팹 구조에 Config·재질·순찰 지점만 바꾸면 2종이 된다 (NavMeshAgent Speed는 Config.moveSpeed와 맞춘다)
- 참고 씬: `Assets/_Project/Scenes/D6_EnemyTypes.unity` (수호자 + 추적자)

## 6. 퍼즐

- 퍼즐마다 빈 오브젝트 + `PuzzleController` (puzzleId는 고유하게, parts에 파트 컴포넌트들)
- 압력판: Trigger 콜라이더 + `PressurePlate` (puzzle, 원위치시킬 blocksToReset)
- 돌 블록: Rigidbody + BoxCollider + `PushableBlock` (레이어 Interactable)
  - 잡은 동안만 마찰 0 재질로 바뀐다 (바닥 마찰 때문에 블록이 플레이어보다 느려져 간격이 벌어지는 문제)
  - 잡은 동안 플레이어는 바라보는 방향 앞뒤로만 움직인다 (밀기·당기기). 2.5m 넘게 떨어지면 자동으로 놓는다
- 플레이어에 `PlayerInteraction`이 있어야 E 상호작용이 된다 (D1~D3 테스트 씬에는 없음)
- 참고 씬: `Assets/_Project/Scenes/D4_Puzzle.unity` (압력판 2, 블록 2, 문, 밀 수 없는 상자)
- 석판: 콜라이더(Trigger 아님) + `RotatingStone` (startState ≠ targetState)
  - 레이어 Interactable. 회전은 rotor의 로컬 Z축이라 석판 앞면이 플레이어 쪽(-Z)을 보게 둔다
  - 문양 머티리얼은 Emission을 켜 두고 기본 Emission 색은 검정 (강불 8m 안에서만 발광)
  - 퍼즐이 풀리면 더 돌릴 수 없다
- 화로: 콜라이더 + `Brazier`, PuzzleController.brazierOrder에 정답 순서대로
  - 화염 충격 한 번에 화로 여러 개가 맞으면 가까운 것부터 점화된다 (순서 퍼즐이면 의도치 않은 실패가 날 수 있으니
    화로 간격은 3.5m 넘게 두는 것을 권장)
  - 순서가 틀리면 "화로 순서가 틀렸다 · 불이 꺼졌다" 진행 문구가 뜬다 (progressLabel이 있을 때)
  - 화로·석판 주변은 경사로·단 같은 높이 차가 없게 둔다 (플레이어가 높이 서면 화염 충격 사거리가 줄어든다)
- 참고 씬: `Assets/_Project/Scenes/D7_StoneBrazier.unity` (석판 3, 화로 3 순서 B2→B1→B3, 문 2, 재점화 지점)
- `onSolved`에 `Door.Open` 연결. 최종 제단은 `GameManager.ClearGame`도 연결

## 7. 월드

- 재점화 지점: Trigger + `Checkpoint` (spawnPoint, zoneName). 구역 입구마다 + 화로 퍼즐 근처
- 보급품: Trigger + `FuelPickup`
- 가시: 발판 Trigger + `TrapController(Spike)`, 가시 메쉬에 Trigger + `TrapHitbox`
  - 발판 위에 머물러 있으면 복귀 후 자동으로 다시 작동한다 (OnTriggerStay)
  - `warningVisual`(빨간 발광판 + 작은 Point Light)은 경고 0.6초 동안 8Hz로 깜빡인다
  - `warningSound`(AudioSource)에 클립이 없으면 코드로 만든 비프음을 쓴다 (사운드 T33 전까지)
  - 가시 묶음은 바닥 아래(-0.55)에 두고, 상승 시 +0.6 올라와 발을 덮게 한다
- 진자: `TrapController(Pendulum, pivot)`, 추에 Trigger + `TrapHitbox(knockback 2)`
  - pivot의 로컬 Z축으로 흔들린다. 여러 진자는 phaseOffset으로 엇갈리게 (주기 3초면 1.5 = 반대 위상)
- 참고 씬: `Assets/_Project/Scenes/D8_Traps.unity` (가시 2, 진자 2)

## 7-1. 테스트 전용 (Scripts/Dev)

본 레벨에는 넣지 않는다. 시스템이 생기기 전 확인용.
- `FlameTargetDummy`: 화염 충격을 맞으면 횟수를 세고 주황색으로 빛남 (몬스터 대용)
- `DamageZone`: 머무는 동안 피해 1 (함정 대용, 무적 1.2초는 PlayerHealth가 처리)
- 참고 씬: `Assets/_Project/Scenes/D3_Combat.unity` (판정 지점 2곳, 피해 구역, 보급품 3개, 재점화 지점)

## 8. UI

**Main.unity는 `BelowTheFlame > Build HUD`로 만든다** (`Assets/_Project/Editor/HudBuilder.cs`, 기존 "HUD"는 지우고 다시).
- TMP Essential Resources(`Assets/TextMesh Pro`)가 필요하다
- 한글: TMP 기본 폰트에 한글이 없어서 실행 시 OS의 "맑은 고딕"을 대체 폰트로 붙인다 (`KoreanFontFallback`).
  폰트 파일은 저장소에 넣지 않는다. 한글 폰트가 없는 OS에서는 네모로 보이므로 배포 전에는 OFL 폰트(예: Noto Sans KR)로 바꿀 것
- EventSystem은 `InputSystemUIInputModule` (Input System 전용 프로젝트)
- 클리어 화면 "처음부터"는 씬을 다시 불러온다 (`HUDView.OnClickRestartGame`)

아래는 손으로 만들 때의 구성이다.

Canvas + `HUDView`: 하트 Image 3개, 연료바(Image Filled), TMP 텍스트들(연료, 불 상태, 구역, 퍼즐 진행, 상호작용 안내),
일시정지·게임오버·클리어 패널. 버튼 OnClick → `HUDView.OnClickResume / OnClickRestart / OnClickQuit`.

## 9. 타이틀과 스토리 2D 컷 (프로토타입)

- `Create > BelowTheFlame > Story Sequence`로 시퀀스 에셋을 만든다: S1, S2, S3, H1~H4, E1 (내용은 [Story2D.md](Story2D.md))
  - 패널마다 그림(Sprite), 자막, 모션(ZoomIn/PanDown 등), 불꽃 깜빡임 여부
  - 프로토타입 그림은 세계관 슬라이드를 잘라 `Assets/_Project/Art/Story/`에 넣고 Texture Type = Sprite
- StoryPlayer용 Canvas (Sort Order 높게, Screen Space Overlay):
  `StoryRoot`(CanvasGroup) > `Background`(검정 Image, 전체) > `Frame`(RectMask2D, 전체) > `PanelImage`(Image, 전체, Preserve Aspect)
  > `FlameOverlay`(주황 Image, 선택) > `Caption`(TMP, 하단) > `Hint`(TMP "클릭하여 계속 · Esc 건너뛰기")
  빈 오브젝트에 `StoryPlayer`를 붙이고 root=StoryRoot, panelRect/panelImage=PanelImage, caption, flameOverlay 연결
- 타이틀: 같은 Canvas에 `TitlePanel`(단면도 그림 + 로고 + 시작·종료 버튼) + `TitleScreen`
  (titlePanel, firstFlameGlow, prologue = [S1, S2, S3]). 버튼 OnClick → `OnClickStart` / `OnClickQuit`
  에디터에서 타이틀을 건너뛰려면 skipInEditor 체크
- 회상 H1~H3: 각 구역 재점화 지점 옆에 Trigger + `StoryTrigger`(sequence)
- 엔딩: 최종 PuzzleController.onSolved → H4 `StoryTrigger.PlayNow` (playOnTriggerEnter 해제)
  → H4 onFinished → E1 `StoryTrigger.PlayNow` → E1 onFinished → `GameManager.ClearGame`
- 상태: 타이틀은 `GameState.Title`, 컷 재생 중은 `GameState.Cutscene` (게임플레이 틱과 몬스터가 멈춤)

