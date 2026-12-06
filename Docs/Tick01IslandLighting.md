# TICK 01 · 하늘섬 라이팅 및 명암

[라이팅 비교 씬](../Assets/_Project/Scenes/modeling_main_exploration_route_tick01_lighting.unity)을 단독으로 열어 [원본 탐험 루트](../Assets/_Project/Scenes/modeling_main_exploration_route.unity)와 비교한다. 새 씬 GUID를 발급했고 원본, 빌드 씬 목록 및 공유 에셋은 수정하지 않았다. 복구는 원본 씬을 다시 여는 것으로 가능하다.

## 적용 전후

| 설정 | 원본 | TICK 01 |
| --- | --- | --- |
| Directional 회전 (X, Y, Z) | (50°, −30°, 0°) | (28°, −38°, 0°) |
| 직접광 RGB / Intensity | (1.000, 0.957, 0.839) / 1.00 | (1.000, 0.930, 0.800) / 1.05 |
| 모드 / 그림자 유형 / Strength | Realtime / Soft / 0.38 | Realtime / Soft / 0.78 |
| Environment Sun Source | 자동 선택 | 기존 Directional Light 명시 |
| Environment Lighting | Gradient, intensity 1 | Gradient, intensity 1 |
| Sky ambient RGB | (0.82, 0.65, 0.51) | (0.60, 0.66, 0.77) |
| Equator ambient RGB | (0.55, 0.38, 0.32) | (0.36, 0.42, 0.54) |
| Ground ambient RGB | (0.35, 0.24, 0.20) | (0.24, 0.29, 0.38) |
| Skybox | `Sky_PurpleGold.mat` | 동일 GUID와 머티리얼 |

낮은 입사각으로 계단과 난간의 수직면에 측광을 주고, 직접광의 색은 연한 금빛 범위로 잡았다. 그림자는 강도 0.78에서 잔여 직접광과 청회색 환경광이 남도록 설정했다. 실제 지형에 드리우는 그림자 길이와 캐릭터 밝기는 화면 비교가 필요하다.

### 그림자 구성

| 항목 | PC | Mobile |
| --- | --- | --- |
| 주광 그림자 해상도 | 2048 | 1024 |
| 거리 / Cascades | 50m / 4 | 50m / 1 |
| Soft Shadows | 지원 | 미지원 |
| 적용 Bias / Normal Bias | 0.1 / 0.5 | 1 / 1 |

주광에 URP 설정 사용이 켜져 있다. Light 자체에 저장된 Bias 0.05, Normal Bias 0.4, Near Plane 0.2와 기본 해상도 지정은 유지했다. Mobile의 높은 Bias와 단일 Cascade는 계단 코와 캐릭터 발 접지의 별도 확인 대상이다. 거리·해상도·Cascade 수를 올리지 않았으며 그림자를 드리우는 광원을 추가하지 않았다.

### 베이크와 원본 데이터

두 씬에서 `ModelingIslandWarmLighting.lighting`, Baked GI 활성, Realtime GI 비활성, directional lightmaps, Shadowmask, 16 texels/unit, 최대 1024 설정을 유지했다. 원본 베이크 폴더에는 `LightingData.asset`, 컬러·방향 라이트맵 4쌍과 Reflection Probe EXR 1개가 있다. 씬의 Light Probe Group은 134점이다.

비교 씬은 초기 비교를 위해 원본 Lighting Data GUID를 유지한다. Unity Lighting 창에서 비교 씬에 기존 베이크 라이트맵 4개(1024² 2개, 256² 2개)가 표시되는 것을 확인했다. 개별 Renderer 할당과 베이크된 Probe 샘플링은 별도 확인 대상이다. 원본에 구워진 간접광은 이번의 청회색 Gradient를 아직 반영하지 않는다. 신규 베이크는 수행하지 않았다. 확정 작업에서는 비교 씬을 단독으로 열고 그 씬의 Lighting Data 참조만 분리한 뒤 새 베이크를 생성한다. 공유 데이터를 지우는 **Clear Baked Data**는 사용하지 않는다. 완료 후 비교 씬 전용 베이크 경로, 라이트맵 할당, Probe 수 및 Reflection Probe 샘플링을 확인한다.

## 검증 및 에디터 확인 목록

정적 비교에서 변경은 RenderSettings, 기존 Directional Light, 해당 Transform의 세 블록에 국한된다. 기존 오브젝트·콜라이더·스크립트, 추가 광원, Skybox와 Volume 참조는 원본과 동일하다. 씬에 저장된 Light는 Realtime Directional 1개, Realtime Torch Point 1개, Baked Point 227개다. Bloom, 환경 애니메이션, 바닥재 및 VFX 변경은 없다.

실행 중인 Unity 6000.3.24f1에서 원본 Game 뷰와 비교 씬의 FHD Play Mode를 확인했다. 비교 씬에서 W 입력에 플레이어와 추적 카메라가 반응했고, 시작 위치에서 캐릭터 실루엣과 금색 깃발 무늬를 구별할 수 있었다. 하늘과 베이크된 주변 표면에는 따뜻한 색이 여전히 강하게 보였다. 두 뷰에서 추가 Point Light의 2048² 그림자 아틀라스 해상도 축소 메시지가 표시됐다. 입력과 화면 확인은 시작 구역에 한정했다. 상호작용, 전체 경로 및 그림자 깜빡임은 아래 기준으로 검수한다.

| 구역 | 확인 항목 |
| --- | --- |
| 플레이어 시작 석조 플랫폼 | 발과 바닥 사이의 접지 그림자, 캐릭터의 광원 반대쪽 실루엣, 밝은 석재 고광의 디테일 |
| 다리·계단·난간 | 이동과 충돌 경로, 계단 코와 난간의 접지, 카메라 회전 중 acne·깜빡임·그림자 뜸 및 Cascade 전환 |
| 광장 중앙 장치 | 금색 장식이 흰색으로 뭉개지는지, 장치 조명과 태양광이 겹치는 면의 디테일, 기존 상호작용 |
| 먼 건물·관문 | 50m 근처 페이드, 건물 정면과 측면의 명도차, 그림자 밖에서도 유지되는 랜드마크 가독성 |
| 플레이어와 기존 상호작용 | 이동, 낙하 복구, 카메라 장애물 회피, 횃불·NPC 등 비교 씬에서 제공하는 상호작용. Lighting 창 및 Frame Debugger에서 Skybox, 주광 중복, 베이크 할당 확인 |
