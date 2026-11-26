# 고대 화로 시스템 (T49~T60)

후속 기능 명세서 v0.6 「Fire & World Restoration System」을 지금 프로젝트에 붙인 기록이다.
T49 분석 결과, 결정 사항, 티켓별 구현 위치를 한 곳에 둔다.

## T49 기존 시스템 연결 분석

| 확인 항목 | 현재 구현 | 결론 |
| --- | --- | --- |
| 연료 소유자 | `FireController` 하나만 `Fuel`을 바꾼다 (`SetFuel`) | 화로는 연료를 직접 바꾸지 않고 `FireController`에 충전을 **요청**한다 |
| 연료 최대치 | `FireConfig.maxFuel = 100` (에셋 값) | 충전 속도도 `FireConfig`에 둔다 (`hearthRechargeRate = 20`) |
| 재점화 처리 | `EnsureMinimumFuel(50)`: 50까지 채우고 꺼진 불 재점화 | 충전 중 연료가 0보다 커지면 같은 방식으로 재점화 |
| 기존 화로 타입 | `Brazier` = 퍼즐 화로 (화염 충격으로 점화, 순서 퍼즐) / `Checkpoint` = 재점화 지점 | 메인 화로(`MainHearth`)는 새 타입. `Brazier`는 건드리지 않는다 |
| 체크포인트 | `Checkpoint` 5곳. 들어갈 때마다 저장 + 체력 회복 + 연료 50 | **화로로 교체** (결정 1). 구역 이름 표시와 회상 트리거는 `ZoneEntry`로 남긴다 |
| 사망 복구 범위 | `RestartFromCheckpoint`: 위치·체력·연료 50·보급품, `IResettable`(몬스터·함정·미해결 퍼즐) | 화로·구역 복구는 `IResettable`이 아니므로 사망 후에도 유지된다 |
| 저장 범위 | `GameManager` 세션 메모리 (`solvedPuzzles`) | 화로 활성화·구역 복구도 같은 곳에 세션 단위로 둔다 (영구 저장 없음) |
| 이벤트 | `GameEvents` 정적 C# 이벤트 + 레벨 연결은 `UnityEvent` | 같은 방식: `HearthActivated`, `RechargeStarted/Stopped`, `ZoneRestored` 추가 |
| 상호작용 | `IInteractable` (E, 카메라 중앙 Raycast) | 메인 화로가 구현 |

## 결정 사항 (2026-11-26)

1. **기존 재점화 지점은 메인 화로로 교체**: 체크포인트는 화로를 처음 활성화할 때만 바뀐다. 첫 화로 전에는 시작 위치에서 부활.
2. **구역 출구 문은 화로 점화 후 열린다**: 퍼즐 해결 → 화로 봉인 해제 → E로 점화 → 구역 복구 + 문 열림.
   (봉인의 회랑 중간 문 `Door_3a`는 지금처럼 석판 퍼즐로 열린다)
3. **봉인의 회랑 화로 조건은 석판 + 화로 순서 퍼즐 둘 다** (AND).
4. **최종 제단은 퍼즐 해결 후 E로 점화**: 점화 → 첫 불씨 → H4 → E1 → 클리어.
5. 범위: T49~T60 전부. NPC는 플레이어 모델을 돌 재질로 재사용, 대사는 초안, Windows 빌드(QA-15)는 T38로 미룸.
6. 명세 권장값 그대로: 점화 E 상호작용, 점화 비용 0, 연료 0에서도 점화 가능, 충전 초당 20, 반경 4m, 점화 연출 2초.

## 데이터 소유자

| 데이터 | 소유 | 다른 시스템 |
| --- | --- | --- |
| 연료, 불 단계, 충전 중 여부 | `FireController` | 화로 → `SetRechargeSource`, HUD |
| 화로 상태 | `MainHearth` (활성화 기록은 `GameManager`) | 충전, 체크포인트, 구역 복구 |
| 최근 부활 지점 | `GameManager` (`SetRespawn`) | 사망 복귀 |
| 구역 복구 여부 | `ZoneRestoration` (기록은 `GameManager`) | NPC, 환경 |
| 퍼즐 완료 | `PuzzleController` → `GameManager` | 화로 활성화 조건 |

## 화로 배치 (T54)

| ID | 구역 | 위치 | 조건 (AND) | 활성화하면 |
| --- | --- | --- | --- | --- |
| HEARTH_00 | 입구 | 튜토리얼 화로 옆 | `zone1_brazier` | 체크포인트, 충전, `Door_1` |
| HEARTH_01 | 석재 보관실 | 압력판 뒤 | `zone2_plates` | 체크포인트, 조명 + 석화 NPC, `Door_2` |
| HEARTH_02 | 봉인의 회랑 | 화로 퍼즐 옆 | `zone3_stones`, `zone3_braziers` | 체크포인트, 기계장치 + 발광 문양, `Door_3b` |
| HEARTH_03 | 최종 제단 | 제단 | `zone4_altar` | 첫 불씨 → H4 → E1 → 클리어 |

## 구현 위치

| 티켓 | 코드·에셋 |
| --- | --- |
| T50 | `FireController.SetRechargeSource`, `FireConfig.hearthRechargeRate` |
| T51 | `MainHearth` (상태, E 상호작용, `onActivated`), `GameManager.MarkHearthActivated` |
| T52 | `GameManager.SetRespawn / LatestCheckpointId`, `ZoneEntry` (예전 `Checkpoint`) |
| T53 | `ZoneRestoration`, `RestorationTarget`, `RestoreObjects` |
| T54 | `LevelGrayboxBuilder` (`Hearth`, `Restoration`), `StoryBuilder.WireLevel` (엔딩 → 제단 화로) |
| T55 | `HUDView` (충전 색·▲, `HearthNotice`), `HUD.prefab` |
| T56 | `PetrifiedNpc`, `Story_NPC1.asset`, `M_Petrified` |
| T57 | `RestoreObjects` 대상: 식물(`M_PlantRestored`), 기계 톱니, 문양 띠·고리 |
| T58 | `Story_*.asset` 자막, 화로 안내 문구, [Story2D.md](Story2D.md) 용어 표 |
| T59 | `Tests/PlayMode/HearthTests.cs` |
| T60 | `HearthLink`, `M_HearthLink` |

## 검증 (T59)

| QA | 테스트 |
| --- | --- |
| QA-01 미활성 화로 충전 없음 | `QA01_DormantHearth_NoRecharge` |
| QA-02 최초 점화 / QA-06 중복 없음 / QA-09 퍼즐 화로 정상 | `QA02_QA06_FirstIgnition_Once` |
| QA-03 충전 / QA-04 이탈 시 정지 / 범위 중첩 | `QA03_QA04_Recharge_InRange_StopsOutside` |
| QA-05 연료 0 재점화 | `QA05_FuelZero_RelightsAndCapsAt100`, `C01`, `C09` |
| QA-07 최신 체크포인트 | `QA07_Death_RespawnsAtLatestHearth`, `C08` |
| QA-08 복구 유지 (T53 완료 판정) | `QA08_ZoneRestoration_PersistsAfterDeath` |
| QA-10 NPC 해방 | `QA10_Npc_RevivesOnce_AndTalks` |
| QA-11 환경 복구 | `QA11_Environment_DifferentPerZone_NoDuplicate` |
| QA-12 최종 제단 / QA-14 전체 진행 | `QA12_QA14_AllHearths_ToClear`, `T29c` |
| QA-13 화염 공격 | `QA13_FlameAttack_CostStillApplies_WhileRecharging`, `C02`, `C04` |
| QA-15 Windows 빌드 | T38 최종 빌드에서 확인 |
| T55 알림 1회, T60 연결 | `T55_ActivationNotice_ShownOnce`, `T60_Link_VisibleOnlyWhenBothActive` |

화로 반경 안(안전 구역)에서는 연료가 가득 차도 시간당 소모가 멈춘다 (충전·소모가 매 프레임 번갈아 일어나지 않도록).

## 알려진 한계

- 입구에서 튜토리얼 화로를 켜기 전에 연료를 모두 쓰고 보급품도 없으면 진행할 수 없다
  (입구에는 몬스터가 없어 사망 복귀도 없음). 입구 보급품 1개로 막고 있다.
- 활성화·복구 상태는 세션 안에서만 유지된다 (새 게임 = 씬 다시 불러오기).
