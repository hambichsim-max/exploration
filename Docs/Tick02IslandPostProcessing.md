# TICK 02 · 하늘섬 URP 후처리

[TICK 01 하늘섬 비교 씬](../Assets/_Project/Scenes/modeling_main_exploration_route_tick01_lighting.unity)의 기존 Global Volume에 [씬 전용 프로필](../Assets/_Project/Scenes/IslandRoute_Tick02_PostProcessing.asset)을 연결했다. 씬의 변경은 프로필 참조 한 줄이다. 원본 탐험 루트와 Stage1, 조명 방향, 지형, 머티리얼, NPC 배치 및 기본 빌드 씬 목록은 그대로다.

## 기존 Volume

- `Main Camera`는 HDR과 Post Processing이 켜져 있고 Volume Layer Mask는 Default(비트 1)다. 기존 Renderer Index −1를 유지해 PC·Mobile 품질의 기본 Renderer를 사용한다.
- 비교 씬에는 Default 레이어의 활성 Global Volume 1개가 있으며 Priority 0, Weight 1이다. Local Volume 및 중복 씬 Volume은 확인되지 않았다. 기존 `Modeling_GlobalVolumeProfile.asset`에는 Bloom, Lens Distortion, Vignette가 있다. 새 프로필은 이 파일의 복사본이다.
- PC와 Mobile URP Asset은 HDR을 지원하고 품질 기본 프로필로 `SampleSceneProfile.asset`을 사용한다. 여기서 Neutral Tonemapping을 상속한다. 이 기본 스택은 씬에 추가 배치된 Volume이 아니다. SampleSceneProfile의 Motion Blur는 inactive이며 Depth of Field·Motion Blur 씬 오버라이드를 추가하지 않았다.

## 적용 수치

| 항목 | 변경 전 | 적용 후 |
| --- | --- | --- |
| Color Adjustments | 씬 오버라이드 없음 | Contrast **+15**, Saturation **−4** |
| Exposure, Color Filter, Hue Shift | 씬 오버라이드 없음 | 오버라이드 꺼짐 |
| Shadows | 씬 오버라이드 없음 | Vector4 **(0.975, 0.985, 1, 0)** |
| Midtones | 씬 오버라이드 없음 | Vector4 **(1, 1, 1, 0)** |
| Highlights | 씬 오버라이드 없음 | Vector4 **(1, 0.993, 0.970, 0)** |
| SMH 범위 | 기본 스택 | 기본 범위 상속, Shadows 0–0.30 / Highlights 0.55–1 |
| Bloom Threshold / Intensity / Scatter | 0.90 / 0.80 / 0.70 | **1.12 / 0.26 / 0.58** |
| Bloom Tint / High Quality Filtering | 흰색 / 켜짐 | 동일 |
| Vignette Intensity / Smoothness | 0.38 / 0.20 | **0.16 / 0.20**, 검정과 중앙 위치 유지 |
| Lens Distortion Intensity | 0.20 | **0** |
| Tonemapping | 품질 기본 Neutral | 동일, 씬 오버라이드 없음 |

차가운 그림자와 따뜻한 하이라이트의 보정 폭을 작게 잡고 중간톤은 중성으로 유지했다. 밝은 석재와 노을은 함께 비교해야 하므로 노출이나 화면 전체 필터는 적용하지 않았다. HDR에서 Bloom 임계값과 강도를 조정해 약한 하이라이트의 광 번짐을 줄였다. 관문 `TransportGateAmber.mat`에는 `_EMISSION`과 직렬화된 RGB (1.6, 0.688, 0.152)가 있고, 대표 바닥 `Floor_Tile.mat`의 emission은 0이다. Bloom은 픽셀 밝기에 반응하므로 강한 직접광이나 밝은 반사도 영향을 줄 수 있다. Stage1 배관 `M_Dev_Flow.mat`는 별도 씬의 에셋으로 이번 화면 검증 범위에 포함되지 않는다.

## A/B 비교

비교 씬을 열고 Play Mode에서 Hierarchy의 `Main Camera`를 선택한다. Camera Inspector의 **Rendering → Post Processing** 체크를 끈 상태가 A, 켠 상태가 B다. 같은 위치·방향에서 비교하고 Play Mode를 종료하면 저장된 B 설정으로 복귀한다. 이 토글은 카메라 후처리를 비교하며 PC Renderer Feature인 SSAO는 별도로 유지된다.

TICK 01의 후처리까지 다시 비교하려면 Play Mode 또는 저장하지 않을 임시 상태에서 기존 Global Volume의 Profile 슬롯에 `Modeling_GlobalVolumeProfile.asset`을 연결한다. 새 런타임 관리자나 디버그 키 연결은 추가하지 않았다.

## 검증

- **Unity 6000.3.24f1.** 비교 씬을 다시 열고 실제 `Main Camera`의 마스크로 URP Volume 스택을 계산했다. 단일 활성 Global Volume과 전용 프로필, 대비 +15, 채도 −4, Bloom 1.12/0.26, Neutral 톤매핑, Vignette 0.16, Lens Distortion 0을 확인했다.
- **Windows x64 Development Build.** 비교 씬만 포함한 별도 빌드가 성공했다(오류 0, 경고 1). 빌드 데이터에 전용 프로필과 Color Adjustments, Shadows/Midtones/Highlights, Bloom, Vignette의 적용값이 직렬화된 것을 확인했다. 실행은 D3D11 초기화까지 확인했으며 Windows 네트워크 권한 대화 상자에서 중단했다. 권한은 변경하지 않았다.
- **남은 화면 검수.** 시작 플랫폼에서 A/B를 나란히 확인해 의상의 갈색과 붉은색, 밝은 석재의 줄눈, 금색 장식과 캐릭터 윤곽을 비교한다. 관문에서는 중심 발광과 바닥 번짐을 따로 확인한다. NPC, HUD·자막, 대화 컷신과 독립 실행 화면 검수는 완료되지 않았다.
- **빌드 부산물.** Unity가 다시 쓴 공유 URP 및 Player 설정 네 파일을 작업 전 Git 상태로 복원했다. Unity는 빌드 중 기존 작업 트리에 변경으로 잡혀 있던 동적 TMP 글꼴 `NotoSansKR SDF.asset`을 추적본 상태로 재직렬화했다. 이전 동적 아틀라스 바이트는 백업이 없어 복구 여부를 확인할 수 없었다.
