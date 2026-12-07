# Stage 2 상세 기획서: 지하 B1–B6 게임플레이 배치

대상 씬: `Assets/_Project/Scenes/Stages/Stage2.unity` (지하 B1–B6, 바닥 구조는 [UndergroundB1B6Manifest.md](UndergroundB1B6Manifest.md))
작업 브랜치: `level/stage2-gameplay` (Stage2 씬이 아직 main에 없어 `art/modeling`에서 갈라졌다)
티켓: T97–T109 (아래 "틱별 개발 계획")

![Stage 2 배치안](Stage2LevelPlan.png)

그림은 Stage2 씬을 위에서 내려다본 모습이다. 아래(도착)에서 위(하층 도시)로 진행한다.
빨강 칸 = 넓은 곳(전투 + 기믹), 파랑 칸 = 좁은 길·작은 곳(NPC / 기믹). 동그라미 번호는 아래 표와 같다.

## 1. 목표

- Stage 1을 마친 주인공이 **오른손에 횃불을 든 채** 지하 도시로 내려가 B1 → B6를 지나 하층 도시 입구까지 간다.
- **좁은 길과 작은 방에는 NPC나 기믹**을 두어 숨을 고르게 하고, **넓은 곳에서는 몬스터 전투와 기믹**을 함께 풀게 한다.
- 새 시스템은 만들지 않는다. **Stage 1·테스트씬에서 이미 만든 기믹·몬스터·NPC를 모두 다시 쓴다.**
- Stage 1 마을 소품처럼 지하와 색감이 맞지 않는 모델은 **Stage 2 전용 머티리얼 사본**으로 색만 맞춘다 (원본은 그대로).
- 석화된 불상 3종은 **손이 닿지 않는 원경 오브제**로만 둔다.

예상 플레이 시간: 15~20분. 체크포인트 3곳.

## 2. 진행 흐름

| 구역 | z (m) | 성격 | 흐름 |
| --- | --- | --- | --- |
| 도착·대기실 | -3 ~ 10 | 작은 곳 | 석화된 주민 발견 → 꺼진 화로에 불을 옮겨 첫 고대 화로 점화 (체크포인트 1) |
| 둑길·B1 관문 | 11 ~ 36 | 좁은 길 | 둑길 함정 타이밍 통과 → 압력판으로 관문 열기 → 계단참 벽화 |
| B2 하역장 | 36 ~ 60 | 넓은 곳 + 옆 통로 | 수호자 2 전투, 화물 셔틀·밀 상자를 엄폐로 / 옆 통로 생존자 NPC와 기록 게시판 |
| B3 주거구역 | 61 ~ 89 | 좁은 회랑 고리 | NPC 2명의 부탁(심부름) 퀘스트, 연료 없는 구역, 안내 대화 |
| B4 공방 | 91 ~ 117 | 좁은 통로 + 마당 | 횃불로 치는 장치·회전석 → 마당에서 추적자 1 전투 + 분배기 퍼즐 → 문 |
| B5 중앙광장 | 120 ~ 149 | 가장 넓은 곳 | 광장 앞 두 번째 고대 화로 (체크포인트 2) → 대전투 + 압력판·상자 퍼즐 + 함정 |
| B6 하층 입구 | 152 ~ 181 | 넓은 곳 | 계단 앞 체크포인트 3 → 경보등과 처형자 추격 → 비상 셔터 → 구역 복구 → 하층 도시 |

## 3. 배치 목록

번호는 그림의 동그라미와 같다. "가져올 곳"은 복사해 올 원본 오브젝트다.

| # | 구역 | 내용 | 컴포넌트 | 가져올 곳 |
| --- | --- | --- | --- | --- |
| 1 | 대기실 | 석화된 주민 + 대기실 NPC 대화 | `PetrifiedNpc`, `DialogueTrigger` | Stage2 기존 석화 주민, Stage1 NPC 대화 구성 |
| 2 | 대기실 | 꺼진 화로 → 첫 고대 화로 (체크포인트 1, 연료 충전) | `MainHearth`, `HearthLink` | 테스트씬 `Hearth_01` |
| 3 | 둑길 | 함정 타이밍 통과 | `TrapController`, `TrapHitbox` | 테스트씬·GDD 봉인의 회랑 함정 |
| 4 | B1 관문 | 압력판을 밟아 관문 열기 | `PressurePlate`, `PuzzleController`, `Door` | Stage1 `S5_Gate` |
| 5 | 계단참 | 벽화·조작 힌트 | `Mural`, `HintTrigger` | Stage1·테스트씬 벽화 |
| 6 | B2 하역장 | 그림자 수호자 x2 | `EnemyController` (ShadowGuardian) | Stage1 `Executor_1/2`, 테스트씬 `ShadowGuardian` |
| 7 | B2 하역장 | 화물 셔틀, 밀 수 있는 화물로 엄폐 | `CargoShuttle`, `PushableBlock` | Stage1 `S7_CargoShuttle`, `Cargo_Box` |
| 8 | B2 옆 통로 | 생존자 NPC, 불 나눠주기 | `FlameRelease`, `DialogueTrigger` | Stage1 `NPC_Roen` |
| 9 | B2 옆 통로 | 기록 게시판·바닥 쪽지 | `Inspectable`, `QuestItem` | Stage1 `S8_RecordsBoard`, `Notice_FloorPaper_*` |
| 10 | B3 회랑 | NPC 1 부탁 | `NoticeBoardTask`, 퀘스트(`QuestData`) | Stage1 `Island_02_NoticeBoard_01` |
| 11 | B3 회랑 | NPC 2 / 석화 주민 | `PetrifiedNpc`, `DialogueTrigger` | Stage1 NPC (이브·어르신 구성) |
| 12 | B3 바깥 | 앉은 불상 원경 | 렌더러만 | `Prop_PetrifiedBuddha_Seated.fbx` |
| 13 | B3 회랑 | 심부름 물건 | `QuestItem` | Stage1 `Roen_MapCase` |
| 14 | B3 회랑 | 연료가 줄지 않는 구역 | `FuelFreeZone` | Stage1 `Zone_MariFuelFree` |
| 15 | B3 남쪽 | 안내 대화 | `DialogueTrigger` | Stage1 `DLG_*` |
| 16 | B4 통로 | 횃불로 쳐서 돌리는 장치 | `HammerHitTarget`, `RotatingStone` | Stage1 `Well_SpoutGimmick` |
| 17 | B4 통로 | 회전석 | `RotatingStone` | Stage1 `Distributor` |
| 18 | B4 마당 | 불꽃 추적자 x1 | `EnemyController` (FlameStalker) | 테스트씬 `FlameStalker` |
| 19 | B4 마당 | 분배기 퍼즐 | `PuzzleController`, `RotatingStone` x2 | Stage1 `PZ_GateDistributors`, `Distributor_A/B` |
| 20 | B4 북쪽 | 퍼즐을 풀면 열리는 문 | `Door` | Stage1 `S8_CargoBarrier` |
| 21 | B4 북쪽 | 공방 NPC (힌트) | `DialogueTrigger` | Stage1 NPC 구성 |
| 22 | B5 입구 | 두 번째 고대 화로 (체크포인트 2) | `MainHearth` | 테스트씬 `Hearth_01` |
| 23 | B5 광장 | 수호자 x2 + 추적자 x1 | `EnemyController` | 6·18과 같음 |
| 24 | B5 광장 | 압력판 + 상자 퍼즐 | `PressurePlate`, `PushableBlock`, `PuzzleController` | 4·7과 같음 |
| 25 | B5 광장 | 함정 | `TrapController` | 3과 같음 |
| 26 | B5 바깥 | 와불 원경 | 렌더러만 | `Prop_PetrifiedBuddha_Reclining.fbx` |
| 27 | B5→B6 계단 | 계단 앞 대화 / 체크포인트 3 | `CheckpointPoint`, `DialogueTrigger` | Stage1 `CP_S8_Alarm` |
| 28 | B6 입구 | 경보등이 켜지며 추격 시작 | `AlarmLight`, `AlarmFx` | Stage1 `S8_AlarmLight` |
| 29 | B6 홀 | 처형자 추격 | `EnemyController` (ShadowGuardian 설정) | Stage1 `Executor_1/2` |
| 30 | B6 홀 | 비상 셔터 레버 | `Door`, `Inspectable` | Stage1 `S9_EmergencyShutter`, `S8_UnloadLever` |
| 31 | B6 바깥 | 서 있는 불상 x2 원경 | 렌더러만 | `Prop_PetrifiedBuddha_Standing.fbx` |
| 32 | 끝 계단 | 구역 복구 → 하층 도시로 | `ZoneRestoration`, `RestoreObjects`, `ZoneEntry` | Stage1·테스트씬 구성 |

화로 점화 순서 퍼즐(`Brazier`)은 B5 압력판 퍼즐이 너무 쉬우면 24번 자리에 바꿔 넣는다 (예비).

## 4. 주인공 횃불과 애니메이션

**결정: 횃불은 오른손으로 통일한다.**

| 항목 | Stage 1 | Stage 2 지금 | Stage 2 목표 |
| --- | --- | --- | --- |
| 장비 연출 | `PlayerGearRig` 있음. 망치 오른손 + 허리 횃불 → 착지 때 망치를 내려놓고 횃불을 오른손으로 | `PlayerGearRig` 없음 → 앞 씬의 상태(`CarryOver`)를 못 받음 | Stage 1과 같은 `PlayerGearRig`, `startLoadout = TorchInHand` |
| 횃불 위치 | 허리 → 오른손 | **왼손** (`mixamorig:LeftHand/Torch`) | **오른손** 소켓 (Stage 1과 같은 손 위치) |
| 애니메이터 | `Player_Hammer.overrideController` (망치 공격) | `Player.controller` (횃불 공격 `Player_TorchAttack`) | `Player.controller` 유지 |
| 횃불 든 걷기·대기 | - | 없음 (`HoldingTorch` 파라미터 없음) | `HoldingTorch` bool + 상체 레이어(`Player_UpperBody.mask`)로 횃불 든 팔 자세 |

- `PlayerGearRig`는 애니메이터에 `HoldingTorch` bool이 있으면 저절로 켠다. 코드는 바꾸지 않는다.
- 횃불 공격 판정 시점(`FireAttack` 0.27초)은 오른손 기준 모션에 맞춰 다시 확인한다.

## 5. 색감 맞추기 (모델이 안 맞는 것)

Stage 2 팔레트는 어두운 회보라 돌, 낮은 채도, 호박색 불빛이다. Stage 1 마을 소품(화물 상자, 게시판, 셔터, 셔틀, 장치 몸체 등)은 밝고 따뜻해서 튄다.

- 원본 머티리얼은 고치지 않고 `Assets/_Project/Art/Stage2/Materials/S2_*`로 **사본**을 만들어 Stage 2 오브젝트에만 쓴다.
- 기본 규칙: 채도를 40~60%로 낮추고, 색을 회보라(Stage 2 바닥 `Floor_Stone` 색)로 물들인다. 발광(Emission)은 호박색 한 가지로 통일한다.
- 상호작용 대상(밀 수 있는 화물, 레버, 공고)은 Stage 1처럼 금색 띠나 발광으로 구분이 남아야 한다.
- NPC는 옷 색만 낮추고 얼굴·피부는 그대로 둔다.
- 몬스터(수호자, 추적자)는 이미 어두워서 그대로 쓴다. 씬에서 보고 튀면 같은 규칙을 적용한다.

## 6. 불상 원경

- 모델: `Assets/_Project/Art/Props/Statue/Models/Prop_PetrifiedBuddha_{Seated,Standing,Reclining}.fbx`, 머티리얼은 `Art/Props/Statue/Materials/`
- 걸어 다니는 바닥 밖 동굴(그림 보라색 12·26·31)에 **크게(3~6배)** 둔다. 충돌체는 없고, 갈라진 틈의 호박빛만 멀리서 보이게 한다.
- 플레이어가 지나가는 길에서 보이는 각도로 돌린다: B3 회랑, B5 광장, B6 마지막 계단에서 정면.

## 7. 공통 규칙

- 작업은 Stage2를 **복제한 검수 씬**에서 하고, 확인한 변경만 `Stage2.unity`에 옮긴다. 검수 씬은 커밋하지 않는다.
- Stage 1 기믹은 씬 안 오브젝트라서 프리팹이 없다. Stage 1은 건드리지 않고, 복사본으로 `Prefabs/Gimmicks/`에 프리팹을 만들어 Stage 2에 놓는다.
- 몬스터가 있는 구역은 NavMesh를 굽고 순찰 지점을 둔다. 죽으면 `IResettable` 규칙대로 몬스터·함정·미해결 퍼즐이 처음으로 돌아간다.
- 각 틱이 끝나면 Stage2만 플레이해서 그 구역을 직접 지나가 본다 (PlayMode 테스트 묶음은 돌리지 않는다).

## 8. 틱별 개발 계획

한 틱 = 한 커밋. 커밋 제목 끝에 티켓 번호를 붙인다. 순서대로 진행한다.

| 순서 | ID | 작업 | 담당 | 선행 | 완료 기준 |
| --- | --- | --- | --- | --- | --- |
| 1 | T97 | Stage 2 상세 기획서·배치 그림·틱 계획 (이 문서) | 기획 | - | 문서와 그림이 저장소에 있음 |
| 2 | T98 | 횃불 오른손 통일: Stage2 플레이어에 `PlayerGearRig`(TorchInHand), 오른손 소켓, 왼손 횃불 제거. Stage1에서 넘어올 때 그대로 이어지는지 확인 | 개발 | T97 | Stage1 착지 → Stage2 시작 때 오른손 횃불, 공격 불꽃이 횃불 끝에서 터짐 |
| 3 | T99 | 횃불 든 걷기·대기 애니메이션: `Player.controller`에 `HoldingTorch` bool, 상체 레이어 | 모델링 | T98 | 횃불 들고 걸을 때 팔이 횃불을 든 자세, 공격·밀기 동작이 깨지지 않음 |
| 4 | T100 | Stage 2 색감 머티리얼 사본 `S2_*` (화물, 게시판, 셔터, 셔틀, 장치, NPC 옷) | 모델링 | T97 | 원본 머티리얼 변경 없음, 씬에서 소품이 지하 톤에 맞음 |
| 5 | T101 | 기믹 프리팹 뽑기(`Prefabs/Gimmicks/`, Stage1은 그대로) + Stage2 NavMesh 굽기 + 구역 루트·`ZoneEntry` | 개발 | T100 | 프리팹에 Missing 참조 없음, B2·B4·B5·B6 NavMesh 있음 |
| 6 | T102 | 도착·대기실·둑길·B1 (1~5번): 첫 고대 화로, 석화 주민, 둑길 함정, 관문, 벽화 | 개발 | T101 | 화로 점화 시 체크포인트 저장, 압력판으로 관문 열림 |
| 7 | T103 | B2 하역장 (6~9번): 수호자 2, 셔틀·밀 상자, 옆 통로 NPC, 게시판·쪽지 | 개발 | T102 | 전투 후 통과 가능, 죽으면 수호자·상자 원위치 |
| 8 | T104 | B3 주거구역 (10·11·13~15번): NPC 2, 부탁 퀘스트, 연료 없는 구역 | 개발 | T103 | 퀘스트 시작 → 물건 줍기 → 완료가 목표 UI에 뜸 |
| 9 | T105 | B4 공방 (16~21번): 횃불 타격 장치, 회전석, 추적자 1, 분배기 퍼즐, 문, NPC | 개발 | T104 | 분배기를 맞추면 문이 열리고, 추적자는 횃불로 경직 |
| 10 | T106 | B5 중앙광장 (22~25번): 두 번째 화로, 대전투, 압력판·상자 퍼즐, 함정 | 개발 | T105 | 화로가 체크포인트 2, 퍼즐을 풀어야 B6 계단으로 감 |
| 11 | T107 | B6 하층 입구 (27~30·32번): 체크포인트 3, 경보등과 처형자 추격, 비상 셔터, 구역 복구 | 개발 | T106 | 추격 중 죽으면 계단 앞에서 다시 시작, 셔터를 지나 하층 도시 착지 |
| 12 | T108 | 불상 3종 원경 배치 (12·26·31번), 충돌 없음 | 모델링 | T101 | 길에서 보이고 닿지 않음, 걷는 바닥에 그림자·충돌 영향 없음 |
| 13 | T109 | 전체 통과 검수와 수치 조정 (몬스터 수·감지 거리·연료), [Balance.md](Balance.md) 갱신 | 팀 | T102–T108 | 처음부터 끝까지 15~20분, 막히는 곳 없음 |

담당별 브랜치: 개발 틱은 `level/stage2-gameplay`, 모델링 틱(T99·T100·T108)은 `art/modeling`에서 해도 된다.
Push와 main 병합은 각각 승인을 받고 한다.
