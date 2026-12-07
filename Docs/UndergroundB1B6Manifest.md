# Stage 2 지하 바닥 배치

`modeling_underground_B1_B6.unity`는 기존 B1–B6 순서와 접속 열을 사용한다. 바닥 배치는 `BelowTheFlame > Underground > Generate B1–B6` 메뉴에서 다시 생성할 수 있다. Unity 에디터는 검수용 복제 씬에서 작업하고 계단과 왕복 경로 검증을 통과한 뒤 결과를 저장한다.

| 에셋 | 실제 경로 |
| --- | --- |
| 일반 | `Assets/_Project/Art/Stage2/Floor/Floor_Plain.fbx` |
| 석재 | `Assets/_Project/Art/Stage2/Floor/Floor_Stone.fbx` |
| 마름모 | `Assets/_Project/Art/Stage2/Floor/Floor_Diamond.fbx` |
| 금속 테두리 | `Assets/_Project/Art/Stage2/Floor/Floor_MetalTrim.fbx` |

원본 FBX, 임포트 머티리얼, BaseColor 텍스처를 사용한다. 인스턴스의 렌더러 경계를 기준으로 각 타일을 1 × 0.24 × 1 m 셀에 맞춘다. 윗면 기준 높이에 1 m 간격으로 BoxCollider를 맞댄다. 모델 모서리의 요철과 베벨은 원본 메시 형태를 따른다. 랜덤 시드는 202602이며 상하좌우로 같은 모델을 연속 배치하지 않는다.

기존 층간 단차는 1.0875 m이며 계단 수평 길이는 2.8 m다. 기존 외곽 파라펫은 늘어난 경계에 맞춰 이동하거나 길이를 조정하고, B6 이중 아치는 기존 구역 안에서 이동한다.

| 구역 | X × Z (m) | 타일 |
| --- | --- | ---: |
| B1 | 15 × 28.8 | 322 |
| B2 | 15 × 27.0 | 309 |
| B3 | 15 × 27.0 | 281 |
| B4 | 15 × 26.0 | 288 |
| B5 | 15 × 29.0 | 351 |
| B6 | 15 × 28.8 | 342 |
| 전체 | 15 × 180.6 | 1,893 |

B1과 B6 치수에는 내부 계단과 끝단 참이 포함된다. 전체 치수에는 층간 계단도 포함된다. 플레이어 프리팹과 같은 월드 규격의 CharacterController로 계단 방향별 통과 14건과 전체 왕복 2건을 검수했다. 검수 통계는 `Logs/UndergroundReview/stage2-floor-results.txt`에 저장된다.
