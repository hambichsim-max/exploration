# BELOW THE FLAME · TICK 06 그래픽 최종 보고서

2026-12-06 · Unity 6000.3.24f1 · `art/modeling`

TICK 06에서는 수송 관문 석재에 삽입된 황동 장식의 기본색을 낮춰 자체 발광 띠가 접근 방향의 기준점으로 읽히도록 조정했다. 이번 검증은 씬 직렬화 데이터와 머티리얼 참조를 확인한 수준이다. 실제 화면, 종단 플레이와 신규 성능 캡처는 미검증이다.

## 변경 이력과 파일

| 단계 | 적용 요약 | 주요 파일 |
| --- | --- | --- |
| 00 | 원본 탐험 루트와 당시 빌드 씬의 렌더링 기준 조사 | [GRAPHICS_AUDIT.md](GRAPHICS_AUDIT.md), `modeling_main_exploration_route.unity` |
| 01 | 낮은 각도의 따뜻한 직접광과 청회색 환경광 | `modeling_main_exploration_route_tick01_lighting.unity`, [라이팅 기록](Docs/Tick01IslandLighting.md) |
| 02 | 씬 전용 Volume으로 번짐·왜곡 완화와 명암 보정 | 위 라이팅 씬, `IslandRoute_Tick02_PostProcessing.asset`, [후처리 기록](Docs/Tick02IslandPostProcessing.md) |
| 03 | 타일 명도 변형, 룬 조명 정리, 주거·정비 소품, 씬 전용 베이크 | `modeling_main_exploration_route_tick03_detail.unity`, 동명 베이크 폴더, `Floor_Tick03_Weathered.mat` 및 메타, [디테일 기록](Docs/Tick03IslandDetail.md) |
| 04 | 구름 4개, 깃발 3개, 광장 장식 고리 1개 | `modeling_main_exploration_route_tick04_motion.unity` 및 메타, `Scripts/Visual/IslandEnvironmentMotion.cs` 및 메타, [모션 기록](Docs/Tick04IslandMotion.md) |
| 05 | 체크아웃의 문서·씬 이름과 Git 이력에서 TICK 05로 식별되는 산출물을 확인하지 못했다. 기존 플레이어 횃불·파티클과 Stage1 관문 경보는 씬에서 확인했다. | 별도 단계 파일 미확인 |
| 06 | 관문의 황동 기본색 RGB (0.58, 0.33, 0.075) → (0.42, 0.26, 0.09). 기존 HDR emission RGB (1.6, 0.688, 0.152)와 동일한 URP/Lit 패스를 사용한다. | [TransportGateAmber.mat](Assets/_Project/Scenes/TransportGateAmber.mat), 이 보고서 |

재질 GUID와 참조는 유지했다. TICK 04 및 Stage1은 각각 `Amber_Inlay` 11개와 `Amber_Pier_Inlay` 2개에서 이 재질을 사용한다. TICK 00 원본과 TICK 01~03 비교 씬도 같은 재질을 참조하므로, 역사적 비교 빌드에는 각 기준 커밋의 재질을 함께 사용한다. `Stage1.unity`에 있던 로컬 수정은 작업 범위에서 제외했다. 카메라·씬 배치·충돌체·게임플레이 스크립트의 TICK 06 변경은 0건이다.

## 탐험 동선과 장소별 연출

빌드 인덱스 0은 [Stage1](Assets/_Project/Scenes/Stages/Stage1.unity)이다. [TICK 04 비교 씬](Assets/_Project/Scenes/modeling_main_exploration_route_tick04_motion.unity)은 별도 모델링 검수용이다. 표의 구현 여부는 저장된 배치·컴포넌트 기준이다.

| 이동 순서 | 씬에서 찾은 구성 | 남은 화면 조정 |
| --- | --- | --- |
| 주인공 집 | 두 씬에 집과 시작 구역. TICK 03~04에는 집 측면 벤치와 보관 상자. Stage1에 `Pipe_DeadEnd`·`Pipe_DeadEnd_Cap`과 공급관 계층 | 집 그늘에서 문과 첫 다리가 함께 읽히는지 확인. 연결이 끊긴 배관 끝과 주거지 등불의 대비를 먼저 조정하고 출발점의 발밑 밝기를 검사 |
| 생활 섬 | 두 씬에 주거·가로등·벤치. TICK 04에 주거 깃발, Stage1에 `Pipe_ToLamp`·`Flow_ToLamp`와 장치·우물 계통 | 사람 키 높이에서 따뜻한 등불과 기계 반응을 확인. 대화 표식 주변 움직임이 NPC의 실루엣을 침범하는지 검사 |
| 중앙 광장 | 중앙 조형물과 경로 문양. TICK 04에 광장 깃발 2개와 조형물 고리. Stage1에 광장 장치와 `DLG_PlazaExit` | 출구별 연결교가 조형물의 양쪽에서 구별되는지 확인. 룬을 교차점과 진행 방향에 집중하고 접근 시 고리·조형물의 광량 차이 확인 |
| 정비 구역 | TICK 03~04의 Island 05에 바닥 배관과 작업 상자. Stage1에 임시 `S5_Maintenance`, S5 문과 장치, 공급관 계층 | 경로 옆 배관과 작업 장치가 연결 구조로 읽히는지 확인. 작업 상자나 수직 시설이 계단 정상의 시야를 가리면 먼저 옆으로 이동 |
| 석화 구역 | 두 씬에 `01_Petrified_Rescue_Area`. Stage1은 `S6_PetrifiedPath`, 로엔과 지도, 부서진 석상·짐 및 관련 대화 배치 | 기존 석상과 짐에 시선이 머무르도록 주변 소품의 색과 움직임을 줄이는 안을 검토. 석화 해제 전후 상호작용 표시 확인 |
| 전투 구역 | 두 씬에 `02_Combat_Area`와 입구·중심·출구 마커. Stage1에 `EnemySpawn_01~03`, S9에는 별도의 ShadowGuardian 집행자 배치 | 접근 방향에서 적 출현 쪽과 탈출 방향이 함께 보이는지 확인. 전투 바닥은 비워 두고 적 뒤 배경의 명도를 조정 |
| 하층 수송 관문소 | 비교 씬에 검문소와 수송 아치 및 Anchor·InteractionPoint·ArrivalPoint. Stage1에는 S7 물류 마당, `Bridge_S7_to_S8`, S8 검문소·기록·분배기·하역 레버·경보, `Bridge_S8_to_S9`와 S9 선착장·차단문·탈출 이벤트 | 접근 시 반복 기둥과 입구의 수직 규모, 황동 장식과 경보등의 구분을 확인. 임시 아치·벽체의 마감은 후속 작업 |

비교 씬에서 Stage1의 S6 로엔 진행과 S7~S9 이벤트 체인에 해당하는 전체 배치는 확인되지 않았다. Stage1에서 해당 기능의 배치는 확인했으며 통과 여부는 플레이 검증이 필요하다.

## 카메라 시야와 공간 전환

씬의 카메라 블록을 직접 수정하지 않았다. 기존 Cinemachine 추적과 장애물 회피, Stage1의 대화 카메라를 사용한다. 아래 시점별 검사는 실제 Game 뷰 순회가 필요하다.

| 검사 위치 | 시야를 판정할 기준 | 가림이 재현될 때 우선 조정 |
| --- | --- | --- |
| 집 출구·생활 섬 진입 | 기본 추적 각도에서 다음 다리의 입구 또는 연결 표식이 보이는가 | 집 주변 장식과 등 위치, 다리 시작점의 바닥 문양 |
| `Town_Stairs` 정상 직전과 직후 | 진행하면서 광장 또는 다음 섬이 자연스럽게 드러나는가 | 계단 상단 양옆의 장식 높이와 배치, 기존 건물 모서리 시야 |
| 광장 진입·출구 | 난간이나 주택이 출구를 가리는가. 조형물이 다른 건물과 구별되는가 | 광장 가장자리 소품 위치와 조형물 배경 명암 |
| 석화길→전투 구역→S7 물류 | 위험 방향이 보이며 원경의 선착장까지 한 번에 읽혀 시선이 분산되는가 | 이동선을 벗어난 기존 구조물로 원경의 밝은 면을 단계적으로 노출 |
| S7→S8 및 S8→S9 다리 | 관문과 선착장을 구별하고, 접근 중 경보의 방향을 읽을 수 있는가 | 아치 윤곽과 인레이 대비, 입구 주변 배경 밝기 |

`ZoneEntry`는 플레이어 진입 시 `GameEvents.ZoneEntered`를 발행하며 HUD가 이를 구독한다. 실제 Stage1 배치에서 발행 범위와 재진입을 확인한 뒤 생활→정비 앰비언스 크로스페이드와 석화 구역 장식 모션 감쇠를 연결할 수 있다. 관문 접근은 기존 인레이 머티리얼의 상시 대비를 사용했다. 앰비언스·모션 전환의 신규 연결은 보류했다. 기존 경보와 대화 트리거로 전환 타이밍을 검사한다.

## 렌더링 기준과 성능

- 저장된 PC 기준은 URP 17.3.0 Forward+, SSAO 활성, Render Scale 1, MSAA 1×, 주광 그림자 2048·4 cascades·50m이다. Mobile은 Forward, Scale 0.8, MSAA 1×, 주광 그림자 1024·1 cascade·50m이며 추가 광원 그림자는 비활성이다. 양쪽 SRP Batcher 활성, Dynamic Batching 비활성이다.
- TICK 04는 TICK 03 베이크와 TICK 02 프로필을 참조한다. 주요 씬 오버라이드는 Bloom 1.12/0.26/0.58(Threshold/Intensity/Scatter), Vignette 0.16, Lens Distortion 0, 대비 +15와 채도 −4다. Stage1의 별도 Volume은 Game 뷰에서 유효 스택을 확인한다.
- YAML 본문 집계는 TICK 00 탐험 루트 Light 229개(컴포넌트 활성 229), TICK 04 229개(활성 55, 비활성 174), 현재 Stage1 237개(활성 236, 비활성 1)다. 베이크 광원을 포함한 컴포넌트 활성 플래그이며, 계층 활성·프리팹과 런타임 생성 및 카메라별 실제 조명 비용은 미측정이다. 본문 ParticleSystem은 각각 1/1/0개다. 프리팹과 재생 중 생성되는 파티클은 별도 집계가 필요하다.

| 기록 | 범위와 수치 |
| --- | --- |
| TICK 00 | 동일 조건의 현행 TICK 06과 대응하는 Profiler 기준선 없음 |
| TICK 02→03 과거 실측 | PC Editor Play Mode FHD, 고정 뷰 Draw Calls 중앙값. 집 6,767→6,785, 광장 5,468→5,478, 다리 2,652→2,652, 관문 196→196. 15 업데이트 워밍업 후 30표본 |
| TICK 06 | FPS/프레임 시간, Draw Calls/Batches, SetPass, Tris/Verts, 런타임 활성 Light, 그림자 비용, 파티클 수, GC Alloc, 메모리 모두 신규 실측 없음 |

### 재측정 절차

1. TICK 00 시점의 원본 탐험 루트, TICK 04 비교 씬, 현행 Stage1을 각 기준 커밋에서 준비한다. 루트 간 비교와 Stage1의 성능 평가를 각각 실행한다. 동일한 Unity 버전, 기기·드라이버·Graphics API, PC 품질, 1920×1080, VSync 0, 프레임 제한, 렌더 스케일, 입력과 카메라 위치·회전을 기록한다. Mobile은 대상 기기에서 별도 비교한다.
2. Unity Game 뷰 또는 같은 조건의 Development Player를 Profiler에 연결한다. Deep Profile을 끈 상태에서 집·광장·다리·관문을 동일 시점으로 캡처하고, 캐시와 셰이더가 안정화된 뒤 구간별 10초 이상을 세 차례 저장한다. 정지뷰와 이동·전투·관문 경보 표본을 나눠 프레임 시간 중앙값·P95, Main/Render Thread와 GPU 시간을 기록한다. 과거 TICK 02→03 값을 재현할 때는 15 업데이트와 30표본 조건도 별도로 사용한다.
3. Rendering 모듈에서 Draw Calls, Batches, SetPass, Triangles, Vertices와 Shadow Casters를 기록한다. 같은 프레임을 Frame Debugger에서 열어 주광·추가 그림자 패스, 반복 Renderer와 SSAO 비용 후보를 식별한다. GPU 지원 환경에서는 패스 시간을 함께 기록한다.
4. 시작·전투·경보 시점에 계층에서 활성 Light와 ParticleSystem을 집계한다. Light의 활성 계층·Enabled·모드·그림자를 기록하고 파티클은 활성 컴포넌트 수와 실제 재생 중 수를 남긴다. CPU Profiler에서 GC Alloc bytes/frame, Memory 모듈에서 Total Used/Reserved 및 텍스처·메시 메모리를 같은 구간에서 기록한다.

### 최적화 판정

현행 병목이 재현되지 않아 최적화 설정은 변경하지 않았다. 과거 탐험 씬의 높은 집·광장 Draw Calls는 재측정 우선순위다. Frame Debugger에서 정적 지형·건물의 배칭 실패 원인과 반복 소품의 메시·머티리얼·라이트맵 호환성을 확인한 뒤 Static Batching 또는 GPU Instancing을 개별 A/B한다. 정적 배칭의 메시 메모리 증가도 함께 본다. TICK 04 모션은 기존 단일 LateUpdate와 메시 재사용을 기준으로 CPU·GC를 확인하고, 비용이 재현될 때 화면 밖 갱신과 원거리 장식의 LOD를 검토한다. 그림자 거리·투명 파티클·실시간 광원은 각각 GPU 캡처에서 패스 비용을 확인한 후 한 항목씩 줄여 화면과 비용을 비교한다.

## 최종 플레이 검증과 다음 단계

Unity 6000.3.24f1 배치 실행에서 WMI 초기화 assertion이 기록됐고, 에디터가 종료 코드 1을 반환했다. PlayMode 테스트 결과 XML이나 새 Profiler 캡처는 생성되지 않았다. 이전 단계의 검증 기록은 당시 씬의 결과다.

| 항목 | TICK 06 상태 |
| --- | --- |
| 이동 및 점프 | 미검증. 시작 지점부터 이동·점프·낙하 복구 확인 필요 |
| 다리와 계단 충돌 | 미검증. 다리 접합부, 계단 정상, 난간과 입구 차단 확인 필요 |
| NPC 상호작용과 대화 UI | 미검증. 접근 표식, 대화·초상화, 카메라 복귀 확인 필요 |
| 퀘스트 진행 | 미검증. 광장 장치와 구역 잠금·해제 순서 확인 필요 |
| 화로와 석화 상호작용 | 미검증. 연료·회복, 로엔 해제와 지도 진행 확인 필요 |
| 전투 | 미검증. 스폰, 시야, 회피 동선과 S9 집행자 확인 필요 |
| 수송 관문소 이벤트 | 미검증. S8 기록·분배기 A/B·하역·경보부터 S9 차단문·화물 플랫폼 탈출까지 확인 필요 |

다음 작업은 Stage1의 정상 플레이 동선 캡처와 비교 씬의 고정 시점 캡처다. 관문 인레이는 PC와 Mobile에서 접근 거리별로 경보등·바닥 문양과 함께 확인한다. 저조도에서 인레이 외곽이 사라지거나 HDR 영역이 번지면 기본색과 발광을 따로 A/B한다. 초기 구역은 집 출구와 광장 출구, 후반 구역은 계단 정상과 S8 접근 화면을 우선 검수한 후 재현된 가림과 조명 비용만 조정한다.
