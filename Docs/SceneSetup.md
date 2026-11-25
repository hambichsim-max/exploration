# 씬 세팅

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
- FireAttack (origin = 횃불 끝, obstacleMask = Obstacle)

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

## 6. 퍼즐

- 퍼즐마다 빈 오브젝트 + `PuzzleController` (puzzleId는 고유하게, parts에 파트 컴포넌트들)
- 압력판: Trigger 콜라이더 + `PressurePlate` (puzzle, 원위치시킬 blocksToReset)
- 돌 블록: Rigidbody + BoxCollider + `PushableBlock`
- 석판: 콜라이더(Trigger 아님) + `RotatingStone` (startState ≠ targetState)
- 화로: 콜라이더 + `Brazier`, PuzzleController.brazierOrder에 정답 순서대로
- `onSolved`에 `Door.Open` 연결. 최종 제단은 `GameManager.ClearGame`도 연결

## 7. 월드

- 재점화 지점: Trigger + `Checkpoint` (spawnPoint, zoneName). 구역 입구마다 + 화로 퍼즐 근처
- 보급품: Trigger + `FuelPickup`
- 가시: 발판 Trigger + `TrapController(Spike)`, 가시 메쉬에 Trigger + `TrapHitbox`
- 진자: `TrapController(Pendulum, pivot)`, 추에 Trigger + `TrapHitbox(knockback 2)`

## 8. UI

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

