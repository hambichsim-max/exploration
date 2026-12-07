# B1–B6 지하 레벨 에셋 매니페스트

설계도 이미지가 첨부되지 않아 지시서의 층별 평면 설명을 그리드로 옮겼다. Unity 단위는 m다. 아래 모델과 머티리얼의 상대 경로는 `Assets/_Project/Art/` 기준이다.

| 용도 | 에셋 | Unity에서 측정한 규격 및 배치 |
| --- | --- | --- |
| 일반 바닥, 소형·대형 문양, 접속 문양 | `Environment/Town/Floor/Models/Floor_Tile_01_Plain.fbx`, `Floor_Tile_02_SmallRune.fbx`, `Floor_Tile_03_LargeRune.fbx`, `Floor_Tile_04_ConnectionRune.fbx` | 1.00 × 0.20 × 1.00. Pivot은 바닥 중심이며 각 축 1.00 간격으로 배치한다. FBX 기본 머티리얼을 보존하고 각 타일에 독립 BoxCollider를 둔다. |
| 계단과 내장 측면 난간 | `Environment/Town/Stairs/Models/Stairs.fbx` | 임포트 경계 1.00 × 0.664 × 0.883. 로컬 +X 하강, 상단 보행면 Y 0.435, 실측 단 높이 약 0.062, 단 깊이 약 0.12. 씬에서는 폭 3.00, 수평 길이 2.60, 접속면 차 1.088, 단 높이 약 0.155. FBX 기본 머티리얼과 메시를 사용하고 인스턴스에 MeshCollider를 추가한다. |
| 노출된 가장자리의 낮은 석재 벽체 | `Materials/Props/M_Prop_StoneWarmDark.mat` | 높이 0.86, 두께 0.08. 타일의 노출된 변에 배치하며 계단 입구를 비운다. |
| B6 이중 아치 | `Props/Arch/Models/Prop_ArchPier.fbx`, `Prop_ArchVoussoir.fbx`, `Prop_ArchKeystone.fbx` | 모듈 원본 경계 1 × 1 × 1, 피벗 중심. 내장 석재·금속 머티리얼을 보존하고 모듈마다 BoxCollider를 둔다. |

`Player_Torch.prefab`의 CharacterController는 Inspector 기준 높이 2.00, 반지름 0.40, 중심 Y 0.10, Step Offset 0.30, Slope Limit 45°다. 검수는 비례 가이드의 월드 스케일 0.80을 적용했다. 가이드에 기록된 시각 모델 신장은 1.481 m다.

`BelowTheFlame > Underground > Generate B1–B6` 메뉴에서 생성한다. 타일 그리드와 계단 접속 열은 `UndergroundBuilder.cs`에 있다. 검수 이미지와 통계는 `Logs/UndergroundReview/`에 저장된다. 설계도 입수 후 외곽과 내부 계단 위치를 대조하고 세부 난간 모듈이 필요한 부분을 확정할 수 있다.
