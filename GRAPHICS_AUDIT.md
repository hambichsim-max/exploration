# BELOW THE FLAME · TICK 00 그래픽 감사

2026-12-05 · `art/modeling` 작업 트리 기준

빌드 인덱스 0은 **`Stage1.unity`**, 부유 섬 8개와 수송 관문을 갖춘 분석 대상은 **`modeling_main_exploration_route.unity`**다. 후자는 현재 빌드 목록에 없다. `modeling.unity`는 문서에 지정된 모델링 작업 씬이고, `Dev-test/TestScene.unity`는 빌드 인덱스 1의 통합 테스트 씬이다. Unity Game 뷰와 새 Profiler 캡처는 확인하지 못했다. 아래 수치는 직렬화된 설정과 에셋 참조에 근거하며, 과거 실측과 화면 가설은 구분했다. 에디터에서 현재 열려 있는 씬과 런타임 오버라이드는 미확인이다.

## 1. 프로젝트 환경

- **Unity 6000.3.24f1**, 리비전 `4e7b9b5b6244`. **URP 17.3.0**, Cinemachine 3.1.8, Linear 컬러 공간. 근거는 `ProjectVersion.txt`, 패키지 manifest 및 lock, `ProjectSettings.asset`.
- Graphics 기본값과 저장된 Current Quality 1은 PC다. Standalone 기본값도 PC이며 Android·iPhone·WebGL 기본값은 Mobile(0)이다. Mobile은 Standalone에서, PC는 Android 및 iPhone에서 제외된다. 씬 카메라의 Renderer Index −1은 활성 URP Asset의 기본 Renderer 0을 따른다.

| 설정 | PC | Mobile |
| --- | --- | --- |
| 활성화 경로 | `PC_RPAsset.asset` → `PC_Renderer.asset`, Forward+ | `Mobile_RPAsset.asset` → `Mobile_Renderer.asset`, Forward |
| 카메라 텍스처 | Depth·Opaque 생성 지원, Opaque Downsampling 원시값 1 | 두 텍스처의 URP 기본 요청 꺼짐 |
| Renderer Feature | 활성 SSAO, Intensity 0.4, Radius 0.3, Downsample 꺼짐 | 없음 |
| HDR / MSAA / Render Scale | HDR 지원 / 1×(MSAA 꺼짐) / 1.0 | HDR 지원 / 1×(MSAA 꺼짐) / 0.8 |
| 주광원 그림자 | 2048, 4 cascades, 50m, Soft 지원 | 1024, 1 cascade, 50m, Soft 미지원 |
| 추가 광원 | Per Pixel, 저장된 오브젝트당 한도 4, 그림자 지원, 2048 아틀라스 | Per Pixel, 오브젝트당 한도 4, 추가 그림자 미지원 |
| 배칭 | SRP Batcher 켜짐, Dynamic Batching 및 GPU Resident Drawer 꺼짐 | 동일 |
| Quality 기타 | LOD Bias 2, Anisotropic 2, Skin Weights 4, Distance Shadowmask | LOD Bias 1, Anisotropic 1, Skin Weights 2, Shadowmask |

양쪽 VSync 0, Quality AA 0, 최대 LOD 레벨 0, mip streaming 꺼짐, 실시간 Reflection Probe 갱신 꺼짐이다. Quality 파일의 공통 그림자 거리 40 및 cascade 2와 별도로, 위 표에는 URP가 사용하는 에셋의 거리와 cascade 수를 기재했다. Forward+의 광원 선택을 Forward의 오브젝트당 4등 제한과 동일하게 해석하면 안 된다. HDR 지원과 카메라 HDR은 HDR 내부 렌더링 설정이며 디스플레이 HDR 출력은 실측하지 않았다.

### 카메라와 Volume

- 두 씬에 물리 Camera는 각 1개다. `Main Camera`는 원근, 직렬화 FOV 65°, near/far 0.1/5000, 전체 레이어 컬링 마스크, HDR 허용, MSAA 허용, 후처리 켜짐, Volume 레이어 Default다. 실제 MSAA는 URP Asset의 1× 설정을 따른다. Cinemachine Brain이 활성 가상 카메라의 렌즈와 자세를 적용한다.
- `PlayerFollowCamera`는 `CinemachineThirdPersonFollow`로 CameraRig 추적, 거리 2.5, FOV 65°. 장애물 회피가 켜져 있고 마스크 256, 반경 0.2다. `CameraRig.cs`는 입력 yaw/pitch, 기본 pitch 범위 −30°~55°, 포커스 전환 및 반동을 처리한다. Stage1의 `DialogueVCam`은 우선순위 50으로 `DialogueCamera`가 제어하고 Brain 기본 블렌드는 0.5초다. 탐험 루트에 저장된 가상 카메라는 Follow 1개다.
- 각 씬에 Global Volume 1개, enabled, priority 0, weight 1. Stage1은 `Stage1/Stage1_GlobalVolume.asset`, 탐험 루트는 `modeling/Modeling_GlobalVolumeProfile.asset`을 참조한다. 양쪽 씬 프로필의 활성 오버라이드는 Bloom threshold 0.9, intensity 0.8, scatter 0.7, 흰 tint 및 High Quality Filtering, Lens Distortion 0.2, 검정 Vignette intensity 0.38 및 smoothness 0.2다.
- 두 RP Asset의 `m_VolumeProfile`은 별도의 `Assets/Settings/SampleSceneProfile.asset`이다. 여기에는 Tonemapping 및 기타 항목도 있다. 씬 프로필에 색보정 블록이 없다는 사실만으로 실제 Volume 스택의 톤매핑을 판단할 수 없다. 카메라 Volume Debugger에서 기본값과 override 합성 결과를 확인한다.

### 하늘, 베이크, 광원

| 항목 | 빌드 Stage1 | 탐험 루트 |
| --- | --- | --- |
| 하늘과 환경광 | `Sky_PurpleGold.mat` 기반 Skybox ambient, intensity 1 | 같은 Skybox와 별도로 Gradient ambient. Sky RGB (0.82, 0.65, 0.51), Equator (0.55, 0.38, 0.32), Ground (0.35, 0.24, 0.20) |
| 거리 및 반사 | Fog 꺼짐, 기본 반사 Skybox 128, intensity 1, bounce 1, Sun 명시 참조 없음 | 동일 |
| Lighting Settings | `Stage1/Stage1_LightingSettings.lighting`(내부명 `SIM_LightingSettings`) | `ModelingIslandWarmLighting.lighting` |
| 베이크 설정 | Baked GI 켜짐, Realtime GI 꺼짐, 16 texels/unit, 최대 1024, directional lightmaps, Shadowmask 모드, baked AO 꺼짐, 2 bounces | 같은 핵심값. 두 씬 모두 씬 YAML에 보이는 내장 호환 필드보다 연결된 Lighting Settings 자산을 기준으로 봐야 함 |
| 조명 데이터 | 전용 `Stage1/LightingData.asset`, 컬러·방향 라이트맵 3쌍, `Floor Light Probes` 218점 | 전용 `modeling_main_exploration_route/LightingData.asset`, 컬러·방향 라이트맵 4쌍, `Island_Ambient_Probes` 134점 |
| Reflection Probe | 베이크 폴더에 `ReflectionProbe-0.exr` 존재 | 전용 베이크 폴더에도 같은 이름의 EXR 존재 |
| 주광원 | Directional 실시간, intensity 1, RGB (1, 0.957, 0.839), Soft Shadow | 동일 |
| 추가 Light | 씬 본문 Light 30개 중 Directional 1, Realtime Point 18(컴포넌트 비활성 1 포함), Baked Point 11. 본문에서 추가 Point 그림자 없음 | 씬 본문 Light 229개 중 Baked Point 227(룬 203, 랜턴 계열 24), Realtime Point 1(TorchLight), Realtime Directional 1. Realtime 2개 Soft Shadow |

`Sky_PurpleGold.mat`은 내장 파노라마 Skybox의 위경도 매핑과 `Sky_PurpleGold.png`, 노출 1, 회전 0°, 따뜻한 tint RGB (0.755, 0.714, 0.530)을 사용한다. `Sky_BlueClouds.png`도 있지만 두 씬의 Skybox가 직접 참조한 텍스처는 PurpleGold다. URP의 Probe 시스템은 양쪽 모두 기존 Light Probe 방식이다. Reflection EXR 존재만으로 활성 Reflection Probe, 박스 영역 또는 실제 렌더러 샘플링은 확인할 수 없다. 프리팹이 제공하는 Light와 활성 계층까지 합산한 값은 Inspector에서 다시 확인한다. Stage1 과거 Play Mode 캡처는 전체 Light 64개와 실시간 그림자인 Directional 및 플레이어 TorchLight를 기록했다. 이 64개는 위 씬 본문 집계와 범위가 다르다.

## 2. 현재 씬의 그래픽 구성

씬 YAML에서 직접 지정된 슬롯과 PrefabInstance 오버라이드를 추적했다. FBX 내장 머티리얼, 실제 Renderer 활성 상태 및 베이크 할당은 Unity Importer/Play Mode에서 추가 확인이 필요하다. 아래의 배치 수는 모델 소스 인스턴스 수이며 활성 렌더러 수나 드로우콜 수가 아니다.

| 요소 | 탐험 루트 구성 | Stage1 및 확인 범위 |
| --- | --- | --- |
| 섬과 지형 | `Island_01`~`08`, `Floating_Island_Cliffs`(02~08), `Floating_Island_Volumes`(01~08의 Middle/Lower Rocks) 계층. 바닥은 FBX 인스턴스 및 MeshRenderer, 루트 후반부의 일부 암반·구조는 기본 메시와 `M_Dev_Stone.mat`을 사용. 지형 높이는 개별 바닥과 절벽 자식 좌표에 들어 있으며 섬 그룹 원점만 비교하면 높이 차이가 숨는다. Terrain 컴포넌트는 씬 본문에 없음 | Stage1은 마을 바닥과 광장 중심. 모델링 루트의 절벽·섬 하부 전체가 빌드에 포함된 것으로 볼 수 없음 |
| 다리·계단·난간 | `bridge.fbx` 인스턴스 6, 직접 MeshRenderer 중에도 bridge 메시 2개. `bridge_T.mat` 슬롯은 URP/Lit, emission 0, instancing off. `Stairs.fbx` 인스턴스 7 및 직접 메시 1. 다리·계단에 별도 난간 셰이더 오버라이드는 확인되지 않아 FBX 내장 슬롯 및 Collider 경계를 Importer에서 대조해야 함 | Stage1 `Stairs.fbx` 6, 투명 `StairSideBlocker_Left/Right` 존재. 가시 구조와 충돌용 차단기를 구분해 보존 |
| 바닥 및 신성 문양 | Plain FBX 1,429, Floor_Base 262, SmallRune 176. Plain·SmallRune 인스턴스에서 `Floor_Tile.mat` 공통 오버라이드. 직접 MeshRenderer 슬롯에도 Floor_Tile 369, `Floor_Alt_BaseColor.mat` 57 확인. 두 머티리얼은 URP/Lit, emission RGB 0, GPU Instancing off. 별도의 Baked Rune Point 203개는 intensity 0.3, range 4, RGB 약 (0.743, 0.740, 0.330), 그림자 없음 | Plain 527, Floor_Base 114, ConnectionRune 55, SmallRune 3, LargeRune 1. 룬 모양, 재질, 별도 Light를 각각 평가. 연결/경로 문양은 레벨 안내 역할을 확인 후 조정 |
| 건물·가로등 | PlayerHouse와 NPC_House FBX 변형, `Streetlight.fbx` 19. 등 외형과 별도의 `Lantern_Light` 계열은 Baked Point, intensity 0.5, range 5.04, 룬과 같은 계열 색, 그림자 없음. 집과 램프 FBX 슬롯의 최종 머티리얼/셰이더는 Importer 확인 대상 | 가로등 7, NPC 주택 변형, 우물·게시판·벤치. 광장 `PlazaDevices`와 등·가이드 조명의 연결도 유지 |
| 플레이어·NPC | `Player.fbx`, Mari, Elder 모델 인스턴스. Player·Mari·Elder의 외부 자산은 URP/Lit. 스킨드 메시 슬롯, 애니메이션과 Probe 수신 상태는 Importer에서 확인. TorchLight는 Realtime Point, RGB (1, 0.62, 0.30), range 5, intensity 2, Soft. `FlameParticles` 1개, loop/play on awake, `M_Flame.mat` | 과거 Stage1 캡처 플레이어는 SkinnedMeshRenderer 및 TorchLight, 현재 씬에 `IdleBreath` 연결, Mari/Elder/Evan FBX와 대화 구성. 현재 Stage1 씬 본문에는 ParticleSystem 블록이 없으므로 프리팹 및 런타임 FX는 별도 집계 |
| 하늘·구름 | 파노라마 텍스처가 배경을 구성. 별도 구름 Renderer, 레이어 이동 또는 구름 파티클은 확인되지 않음 | 같은 Skybox. 전경·중경 사이의 깊이 단서는 카메라 캡처에서 검증 |
| 신성 배관 | 이 탐험 루트에서 Stage1의 Pipe/Flow 모델 소스 묶음이 확인되지 않음. 장치와 배관은 Stage1에서 우선 조사 | `PipeLine`, `Pipe_ToLamp`, `Flow_ToLamp`, 막다른 분기·캡. `Prop_Pipe*`·`Prop_FlowWindow` FBX. FlowWindow 2개는 URP/Lit `M_Dev_Flow.mat` 오버라이드, 직렬화 emission RGB (2.5, 1.75, 0.5). 키워드·실제 Bloom과 주변 표면 기여는 별도 확인. Device_Body/Handle, 출수구, 물줄기, 퀘스트 연결 존재 |
| 수송 관문·랜드마크 | `01_Petrified_Rescue_Area` → `02_Combat_Area` → `03_Checkpoint_Gate` → `04_Transport_Gate`. `Checkpoint.fbx`, `Checkpoint_Arch_Placeholder`, `Transport_Arch_Placeholder`(Plinth·Pier·Arch 부품), Wing Wall, Transport Lantern. 일부 직접 슬롯 `M_Dev_Stone` 및 `TransportGateAmber.mat`(13 슬롯, URP/Lit, _EMISSION, RGB 1.6/0.688/0.152). `TransportGate_Anchor`, InteractionPoint, ArrivalPoint는 배치 기준이며 상호작용 구현 여부는 미검증 | `CentralPlaza`, 게시판, 우물, 주택, `S5_Gate (임시)`에 Door 컴포넌트. 탐험 루트의 수송 관문과 별개 |

## 3. 유지해야 할 기능과 리소스

- Stage1 시작 씬, 통합 테스트 씬, 플레이어 스폰·카메라 추적·장애물 회피·대화 블렌드, 캐릭터 Rig/Avatar와 Animator. 카메라나 조명 수정 후 HUD·자막·캐릭터 가독성을 함께 확인한다.
- 이동·낙하 복구, 다리/계단/난간 Collider, 경로 타일의 연결, 구역 진입 및 게이트 상호작용 지점. 수송 랜드마크를 교체하더라도 Anchor·InteractionPoint·ArrivalPoint의 좌표 의미를 유지한다.
- 대화, 공고, 퀘스트와 퍼즐, 광장 장치, 우물/출수구/물줄기, 장치 및 철문의 콜라이더와 이벤트. 횃불·PickupGlow·InteractMarker처럼 피드백을 전달하는 발광은 배경 장식보다 먼저 검수한다.
- 공유 FBX·머티리얼·텍스처 GUID, 라이트맵 UV2와 베이크 참조, Light Probe 분포. 초기 `modeling.unity`가 Stage1 베이크 데이터를 공유할 수 있다는 워크플로 문서의 주의를 적용한다. 베이크 대상의 소유 경로와 씬 참조를 확인한 뒤 해당 씬 전용 데이터로 생성한다.

## 4. 향후 수정 파일 후보

| 범위 | 후보와 변경 목적 |
| --- | --- |
| 씬과 후처리 | `Assets/_Project/Scenes/modeling_main_exploration_route.unity`, `modeling/Modeling_GlobalVolumeProfile.asset`의 루트 전용 복제본. 실제 빌드 반영 시에만 `Stages/Stage1.unity`와 `Stages/Stage1/Stage1_GlobalVolume.asset` 검토 |
| 환경광 및 베이크 | `ModelingIslandWarmLighting.lighting`의 씬 전용 변형, 탐험 루트 전용 `LightingData.asset` 및 생성 라이트맵/프로브, `Art/Environment/Sky/Sky_PurpleGold.mat`의 변형 |
| 표면과 길 안내 | `Art/Environment/Town/Floor/Materials/{Floor_Tile,Floor_Alt_BaseColor}.mat`, `Art/ModelingWorkspace/bridge/Materials/bridge_T.mat`, 광장·주택 FBX의 외부 머티리얼 후보 |
| 장치와 관문 | `Assets/_Project/Scenes/TransportGateAmber.mat`, `Art/Materials/Dev/M_Dev_Flow.mat`, `Art/ModelingWorkspace/{Device,Props}`의 장식 메시 및 공유 재질 변형 |
| 성능과 모션 | `Assets/Settings/{PC_RPAsset,Mobile_RPAsset,PC_Renderer,Mobile_Renderer}.asset`은 품질 기준 변경에 한해 검토. 동작은 기존 `Scripts/Visual` 구성을 참고해 표시용 자식에 적용하고 Stage1의 상태·애니메이션 전환과 대조 |

## 5. 문제별 원인 가설과 판별 기준

| 증상 | 확인한 근거와 가설 | 후속 판별과 개선 방향 |
| --- | --- | --- |
| A · 분홍색/황토색 | 두 씬의 따뜻한 파노라마 tint 및 주광원, 탐험 루트의 갈색 Gradient와 황색 포인트 조명이 겹친다. 색 기울기의 후보다. 화면 전체의 바이어스와 Unity 오류 마젠타는 서로 다른 진단이 필요하다. | 고정 노출·카메라로 Skybox tint, Gradient, 후처리 및 베이크의 변경을 하나씩 A/B. 특정 메시만 선명한 마젠타면 Console·Frame Debugger에서 셰이더/패스 상태 확인 |
| B · 건물과 바닥 대비 | 베이크 AO 꺼짐, 두 씬의 밝은 주광원과 반복 표면, 루트의 따뜻한 환경광과 룬 보조광. PC는 SSAO가 있지만 Mobile은 없다. 이 조합에서 접지/재질 대비가 약해질 가능성 | 흐린 표면과 접합부를 따로 캡처. 재질 명도·거칠기와 주광원 각도를 먼저 비교하고 베이크 AO 또는 SSAO는 독립 검증 |
| C · 타일과 문양 반복 | Plain 1,429와 SmallRune 176 및 공통 타일 재질, 균일한 룬 Baked Point 203. 기하와 조명이 같은 간격을 강조할 수 있음 | 규칙을 구역별로 나누고 룬을 방향 지시·경계·랜드마크에 집중. plain 변형을 소수의 공유 머티리얼로 유지 |
| D · 높이·거리감 | 섬 하부 기하와 높이 차는 존재하지만 Fog가 꺼져 있고 하늘은 고정 파노라마. 같은 깊이 단서로 읽힐 수 있음 | 다리와 관문 접근에서 실루엣·가림·이동 시 시차를 확인. 중경 구름과 원경 안개의 대비, 하부 밝기를 따로 조정 |
| E · 신성 발광의 분리 | 관문 Amber emission 및 Bloom이 있고, 룬은 별도 베이크 조명에 의존한다. Stage1 배관 Flow는 강한 emission 값과 별도로 적용 키워드 검증이 필요하다. Bloom 자체는 이웃 표면을 조명하지 않음 | 발광면/Bloom/접촉 광을 독립 캡처. 실제 발광 적용을 확인한 뒤 저비용 베이크 광 또는 제한된 무그림자 조명으로 접촉 표현 시험 |
| F · 원경 위계 | 체크포인트와 수송 관문에 유사한 석조 모듈이 반복되고 경로 룬/램프 색도 공유된다. Fog가 없어 전 구간이 비슷한 선명도로 보일 가능성 | 첫 진입·다리 중간·마지막 접근에서 실루엣과 가장 밝은 지점을 비교. 수송 관문에 독립 실루엣과 국소 강조, 원경에 더 낮은 대비 |
| G · 환경 움직임 | 탐험 루트에서 확인한 지속 파티클은 횃불이며 구름·장식 움직임 연결은 확인되지 않았다. Stage1에는 광장 회전 조명과 캐릭터 IdleBreath 등이 있다 | 경로의 정지 구간마다 10초 캡처. 약한 구름 시차와 장치 발광 흐름을 각각 시험하고 동작을 장식 자식에 한정 |

## 6. TICK 01~06 권장 구현 방식

| TICK | 권장 작업과 완료 기준 |
| --- | --- |
| 01 · 기준 캡처와 팔레트 | Stage1 빌드 경로와 탐험 루트의 목표를 구분하고 스폰·광장·다리·체크포인트·수송 관문 위치를 고정 캡처한다. 동일 FHD 해상도와 PC/Mobile 품질에서 Volume 스택 및 렌더링 기준을 기록하고 Skybox·환경광·후처리를 개별 A/B한다. |
| 02 · 형태와 재질 대비 | 바닥·건물 명도와 거칠기, 주광원 방향, 접촉 그림자를 비교한다. 공통 에셋을 복제해 테스트하고 재베이크 뒤 UV·캐릭터 Probe·이동/충돌을 확인한다. |
| 03 · 타일과 신성 장치 | 바닥 배치는 경로·광장·경계를 기준으로 재구성하고 문양을 목적지에 집중한다. 관문 및 배관에서 core·Bloom·표면 광을 순서대로 맞추고 퀘스트 신호의 구별 여부를 확인한다. |
| 04 · 섬 깊이와 랜드마크 | 섬 하부 실루엣과 구름 시차에 저비용 변형을 적용하고 거리 안개를 비교한다. 주 통과 지점에서 체크포인트와 수송 관문을 구별할 수 있는지 확인한다. |
| 05 · 환경 모션 | 가벼운 구름 이동, 소수의 장식과 emission 흐름을 추가한다. 기존 FX·대화 카메라와 간섭 및 멀리서의 업데이트 비용을 검증한다. |
| 06 · 성능 및 통합 | 동일 카메라와 장치에서 PC와 Mobile을 재측정하고 필요 시 SSAO 다운샘플·그림자 티어·LOD·배칭을 한 번에 하나씩 비교한다. 이동·퀘스트·임시 게이트·대화, 라이트맵/프로브, 빌드 엔트리, Console 회귀를 검수한다. 탐험 루트의 출시 편입 여부는 빌드 목록을 바꾸기 전에 확정한다. |

## 7. 예상 위험과 성능 이슈

- **기존 계측.** [Stage1 렌더링 병목 분석](Docs/Stage1RenderingPerformance.md)은 Intel Iris Xe/D3D11 기준 4K GPU 86.35ms, FHD 20.58ms, FHD Standalone 17.91ms를 기록했다. 별도 FHD 패스 캡처에서 Opaque 12.18ms, SSAO 8.16ms, 추가 그림자 2.66ms, 주 그림자 1.89ms, Bloom 1.19ms였다. 캡처가 다르고 부모·자식 구간이 겹칠 수 있으므로 합산하지 않는다. 일부 타이머 표본이 무효였고 현재 모델링 루트에 그대로 적용할 수 없다.
- **배칭 및 지오메트리.** PlayerSettings의 `m_BuildTargetBatching` 배열은 비어 있어 플랫폼별 Static Batching 실효 상태를 YAML만으로 확정하지 않았다. Stage1 과거 측정의 바닥 521개는 Static Batch 0, Batching Static 0, Instancing 0이었다. 탐험 루트의 직접 GameObject 블록 423개가 static flag 1(Contribute GI)이며, 이 값은 Static Batching 적용을 보장하지 않는다. 해당 씬에서 직접 직렬화된 MeshRenderer 508개는 Cast/Receive Shadows 켜짐, ReceiveGI Lightmaps로 저장됐다. 여기에 FBX 인스턴스 비용이 추가된다. 현재 확인한 두 씬의 직접 YAML에 LODGroup이 없으며 모델별 LOD와 실제 배칭은 Frame Debugger에서 확인한다. SRP Batcher 적용, GPU Instancing, Static Batching은 별개이며 라이트맵 atlas/index/ST 보존과 컬링 단위를 함께 비교한다.
- **조명과 그림자.** 루트의 227 Baked Point는 베이크 시간과 베이크 데이터에 영향을 준다. 모두 Realtime으로 전환하면 조명 평가 비용이 증가한다. PC의 Torch Point 그림자는 큐브 면 6개를 사용한다. Stage1 과거 캡처에서 2048 아틀라스 안에 요청된 1024 면을 다 넣지 못해 512로 축소됐다. 손전등을 이동시키며 Range, 티어와 캐스터 수, Console 경고를 확인한다. 캐스케이드·거리·캐스터를 바꾸면 인접 섬 그림자와 동적 캐릭터 접지에도 영향이 있다.
- **성능 관리 코드와 환경 모션.** 버전 관리된 `Tools/`와 프로젝트 스크립트에서 상시 해상도·Quality 자동 조절이나 런타임 StaticBatching/Instanced Draw를 수행하는 전용 매니저는 확인하지 못했다. RP Asset의 Adaptive Performance 플래그만으로 런타임 제어가 동작하는 것은 확인되지 않았다. 기존 `PointLightOrbitController`는 Stage1에서 광원 회전(40°/s), `IdleBreath`는 NPC, `PickupGlow`는 emission PropertyBlock, `FxPlayer`/`FxCue`는 이벤트 FX를 담당한다. 파이프 상태와 상호작용 표식을 테스트에 포함하고 구름·입자를 추가할 경우 큰 반투명 면의 overdraw, 깊이/컬러 복사 및 Fill Rate를 측정한다.
- **베이크와 재현성.** 라이트맵 재생성은 색과 메모리, 캐릭터 프로브 보간을 바꾼다. 큰 결합 메시는 컬링과 구역 편집에 영향을 준다. 두 씬 모두 Occlusion Culling Data 참조가 비어 있으므로 가림 최적화는 실제 경로에서 효과를 측정한다. FHD 고정 뷰에서 평균/P95 프레임 시간, CPU Main/Render 및 GPU, Draw/SetPass/Triangles, Shadow Casters, 투명 패스, 라이트맵 메모리를 기록하고 Windows 플레이어와 실제 Mobile 기기에서 확인한다.

주요 근거는 [빌드 설정](ProjectSettings/EditorBuildSettings.asset), [Quality 설정](ProjectSettings/QualitySettings.asset), [Graphics 설정](ProjectSettings/GraphicsSettings.asset), [Stage1 씬](Assets/_Project/Scenes/Stages/Stage1.unity), [하늘섬 탐험 루트](Assets/_Project/Scenes/modeling_main_exploration_route.unity), [모델링 워크플로](Docs/ModelingWorkflow.md)다.
