# TICK 04-A · 환경 소품과 금빛 햇살

대상은 `modeling_main_exploration_route_tick04_motion.unity`의 중앙 광장이다. Unity 6000.3.24f1과 URP 17.3.0에서 작업했다.

## 기존 소품 조사

| 소품 | 확인한 구조와 적용 범위 |
| --- | --- |
| 깃발 | 집의 깃발은 `PlayerHouse/Structure` 메시에 포함되어 있다. TICK 04의 독립 깃발 천 3개는 기존 정점 변형과 위상을 사용한다. |
| 가로등 | 기둥과 등갓은 한 메시다. 경로 가로등의 래퍼에 BoxCollider가 있고 `Lantern_Light`는 별도 Light다. 가로등 모델이나 조명에는 모션을 배치하지 않았다. |
| 신성 조형물 | `CentralPlaza_CrownStar`와 `CentralPlaza_Stone`은 각각 MeshCollider를 갖는다. 현재 회전 장식은 TICK 04에서 크라운 위에 따로 올린 고리다. |
| 우물 | 대상 씬에서 배치를 찾지 못했다. Stage1의 우물 모델은 `Well_Structure`이며, 손잡이 퍼즐은 별도 장치 모델을 사용한다. |
| 분배기·기계 | 대상 씬에서 분배기와 작동 기계 배치를 찾지 못했다. Stage1의 `Device_Body`와 `Device_Handle`은 퍼즐에서 사용하는 부품이다. 대상 씬 정비 구역의 상자 두 개와 바닥 배관은 독립 렌더러이며, 접지된 소품으로 그대로 두었다. |
| 수레 | 대상 씬에서 수레 배치를 찾지 못했다. |

## 광장과 Inspector

`T04-A Plaza Sunlight` 루트 아래에 두 프리팹을 각각 한 번 배치했다. 루트를 끄면 같은 카메라에서 적용 전후를 비교할 수 있다.

| 항목 | Inspector 설정 |
| --- | --- |
| `EnvironmentalPropMotion` | Rotate, Sway, Bob을 각각 켜고 끈다. 회전축과 °/s, 흔들림 축·최대 각도·초당 사이클, 오르내림 거리·초당 사이클을 조절한다. Randomize Phase 또는 고정 Phase(0–1)를 선택한다. 대상은 독립적인 시각 전용 자식이다. 컴포넌트 비활성화 시 기본 로컬 자세로 돌아온다. 광장에는 이 컴포넌트의 새 인스턴스를 배치하지 않았다. |
| `GoldenDustMotes` | Particle System의 Main, Emission, Shape, Velocity over Lifetime, Noise, Color over Lifetime에서 최대 수, 크기, 밀도, 범위, 낙하, 흔들림, 페이드를 조절한다. 기본 상한 36개, 방출률 3.5개/초, 수명 5–9초다. 안정적인 입자별 난수로 일부 빌보드의 광점 반경만 변한다. 색은 머티리얼의 Tint에서 조절한다. |
| `GoldenLightShaft` | Length, Width, Opacity, Pulse Amount, Pulse Cycles Per Second를 조절한다. 기본 길이 5.5, 폭 1.45, 불투명도 0.065, 맥동 주기 약 15초다. 루트가 광선 상단에 해당한다. 방향은 루트 Transform의 회전으로, 색은 머티리얼의 Tint로 조절한다. |

## 성능과 에디터 확인

파티클 빌보드 Renderer 1개와 빛줄기 Quad Renderer 2개가 각각 단일 URP 투명 패스를 쓴다. 두 Quad가 겹치는 방향과 카메라가 가까운 경우 픽셀 오버드로우가 증가할 수 있다. 실제 렌더 이벤트 수는 카메라 가시성과 렌더링 조건에 따라 확인한다.

- Unity Play Mode에서 `PC_RPAsset`과 Direct3D 11로 광장 효과를 렌더링했다. 셰이더가 지원됐으며, Unity의 셰이더 오류 검사 결과는 0건이었다. 광장 그룹에서 프리팹 인스턴스 2개, 렌더러 3개, Collider 0개와 그림자 비활성화를 확인했다.
- 0.5초 간격의 Unity 입자 시뮬레이션 42개 표본에서 최대 27개를 관측했다. 연속 두 표본에서 추적한 입자 22개가 모두 하강했다. Collision 모듈은 꺼져 있다.
- 같은 960×540 광장 카메라에서 URP Transparent Overdraw를 켜고 효과 전후를 비교했다. 빛줄기의 메시가 화면 왼쪽의 연속된 띠를 덮고, 입자 빌보드는 작은 점으로 흩어져 있었다. 알파가 낮은 가장자리도 메시의 픽셀 처리 범위에 포함된다.
- 그래픽 배치 실행에서 연속 렌더 프레임 계측을 완료하지 못했다. Draw Calls 변화량과 GPU 프레임 시간은 미측정이다.

### 에디터에서 확인할 항목

- 같은 카메라와 해상도에서 루트를 토글하고 Frame Debugger의 투명 패스에서 광장 효과의 렌더 이벤트를 비교한다.
- Rendering Debugger의 Overdraw 뷰에서 광장 진입로와 광선 가까이에서 겹침을 확인한다. 낮은 방향에서 화면을 크게 덮거나 석상 및 바닥과 교차하는 구간을 확인한다.
- 대상 기기에서는 고정 카메라에서 같은 해상도로 워밍업 후 GPU 프레임 시간을 비교한다. Game View에서 금빛 페이드, 약한 좌우 흔들림과 일부 광점만 크기가 변화하는지 확인한다. 공용 모션을 적용할 때는 시각 자식의 피벗과 각 기능별 Inspector 설정을 확인한다.

## 생성 파일

- `Assets/_Project/Scripts/Visual/EnvironmentalPropMotion.cs`
- `Assets/_Project/Scripts/Visual/GoldenLightShaft.cs`
- `Assets/_Project/Art/Environment/Sky/GoldenSunlight.shader`
- `Assets/_Project/Art/Environment/Sky/GoldenDustMotes.mat`
- `Assets/_Project/Art/Environment/Sky/GoldenLightShaft.mat`
- `Assets/_Project/Prefabs/Environment/GoldenDustMotes.prefab`
- `Assets/_Project/Prefabs/Environment/GoldenLightShaft.prefab`

Unity가 에셋 및 프리팹 폴더의 `.meta`를 생성했다. 씬 변경은 광장 파일럿 루트와 두 프리팹 인스턴스에 한정했다. 주광원, Skybox, Lightmap, Bloom 설정은 원본 씬과 같다.
