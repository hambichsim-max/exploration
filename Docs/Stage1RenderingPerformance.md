# 스테이지1(구 SIM) 렌더링 병목 분석

SIM의 4K Play Mode 병목은 GPU에 집중돼 있다. 1920×1080으로 전환했을 때 Draw Call과 렌더링 Triangles는 거의 일정했고 GPU 프레임 시간은 86.35ms에서 20.58ms로 줄었다. FHD GPU 캡처에서 가장 오래 걸린 개별 패스는 불투명 렌더링 12.18ms였고 SSAO 8.16ms가 뒤를 이었다. FHD를 성능 기준으로 삼고 SSAO 및 실시간 그림자 설정을 다음 비교 대상으로 두는 것이 적절하다.

## 환경과 측정 방법

| 항목 | 값 |
| --- | --- |
| Unity 및 URP | 6000.3.24f1 · URP 17.3.0 |
| CPU · RAM | Intel Core i5-1135G7 @ 2.40GHz · 논리 코어 8 · 16,126 MiB |
| 실제 Graphics Device | Intel Iris Xe 내장 GPU · Direct3D 11, 기능 수준 11.1 · 멀티스레드 렌더링 |
| GPU 메모리 | Unity 보고값 8,063 MiB · 내장 GPU의 공유 가능 메모리로 해석 · 전용 VRAM 실측 없음 |
| Quality 및 Renderer | PC · PC_RPAsset · PC_Renderer Forward+ |
| Game View 및 샘플 | 4K, QHD, FHD, HD · Render Scale 1.0 · MSAA 1× · HDR 파이프라인 및 카메라 활성 |
| 프레임 제한 | VSync 0 · targetFrameRate −1 |
| 배칭 | SRP Batcher 활성 · GPU Resident Drawer 비활성 · 관측 바닥 Static Batch 0 · 공유 바닥 머티리얼의 Enable GPU Instancing 꺼짐 |
| Renderer Feature | Screen Space Ambient Occlusion 활성 · 다운샘플 꺼짐 |
| Global Volume | 가중치 1 · Bloom, Lens Distortion, Vignette 활성 |
| 라이팅 데이터 | Light 64개 · 라이트맵 3개 · Light Probe 218개 |

카메라를 위치 (0.24, 0.9039, −2.66), 회전 단위 쿼터니언으로 고정했다. 각 케이스는 최소 24프레임 및 3초 워밍업 뒤 약 6초를 수집했다. 해상도 순서를 교차해 3회, FHD 기능 A/B 순서를 반대로 바꿔 2회 실행했다. 기능 비교에서는 각 회차의 시작과 끝에 기준 상태를 측정했다. 아래 FPS는 평균 프레임 시간의 역수이며 P95는 nearest-rank 방식이다.

일부 FHD A/B에서 실제 프레임이 약 30ms인데 GPU 타이머가 0.4ms 미만으로 급락했다. 해당 오류가 섞인 회차는 해당 A/B 집계에서 제외하고 원본에는 남겼다. Main Shadows, All Shadows, SSAO, Bloom 및 Lens Distortion은 유효한 비교가 한 회차씩이다. GPU 절감률이 음수인 결과는 OFF에서 시간이 늘어난 관측치다. Bloom·Lens Distortion·Vignette의 변화는 작은 차이와 시간대별 기준 변동 때문에 독립적인 성능 효과로 해석하기 어렵다. 전체 Post-processing OFF는 카메라 Volume 효과를 비활성화했고 Renderer Feature인 SSAO는 유지했다.


## 해상도별 성능

| 해상도 | 회차 | 표본 | FPS | 평균 ms | 중앙 ms | P95 ms | CPU 총 ms | Main ms | Render ms | GPU ms | Main Present 대기 ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 3840×2160 | 3 | 210 | 11.39 | 87.77 | 88.06 | 98.31 | 87.89 | 23.16 | 9.79 | 86.35 | 54.46 |
| 2560×1440 | 3 | 494 | 27.22 | 36.74 | 36.53 | 42.53 | 36.75 | 13.33 | 6.76 | 29.44 | 16.71 |
| 1920×1080 | 3 | 703 | 38.82 | 25.76 | 25.42 | 32.62 | 25.76 | 12.67 | 6.96 | 20.58 | 6.87 |
| 1280×720 | 3 | 926 | 51.17 | 19.54 | 19.56 | 24.60 | 19.54 | 12.33 | 6.79 | 15.18 | 2.13 |

| 가로 픽셀 | Batches Count | Draw Calls Count | SetPass Calls Count | Triangles Count | Shadow Casters Count |
| --- | --- | --- | --- | --- | --- |
| 3840 | 2,526.2 | 2,526.2 | 73.2 | 1,209,146.9 | 1,385.2 |
| 2560 | 2,526.2 | 2,526.2 | 73.0 | 1,209,147.5 | 1,385.2 |
| 1920 | 2,526.1 | 2,526.1 | 73.0 | 1,209,142.7 | 1,385.1 |
| 1280 | 2,526.1 | 2,526.1 | 73.0 | 1,209,145.6 | 1,385.1 |

## 기능별 A/B · 1920×1080

| 테스트 | 유효 회차 | 기준 GPU ms | 변경 GPU ms | GPU 절감률 | 회차별 GPU 절감 ms | Frame ms | Main ms | Render ms | Draw Calls |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Additional Shadows OFF | 2 | 21.93 | 20.26 | 7.58% | +0.46 ~ +2.71 | 25.84 | 11.44 | 5.90 | 2,429.0 |
| Main Shadows OFF | 1 | 21.98 | 19.57 | 10.96% | +2.41 ~ +2.41 | 24.67 | 14.51 | 7.33 | 1,238.2 |
| All Realtime Shadows OFF | 1 | 21.98 | 18.61 | 15.34% | +3.37 ~ +3.37 | 23.91 | 14.65 | 7.09 | 1,141.0 |
| SSAO OFF | 1 | 21.98 | 18.13 | 17.50% | +3.85 ~ +3.85 | 23.40 | 14.31 | 7.35 | 1,965.1 |
| Bloom OFF | 1 | 21.98 | 23.55 | -7.12% | -1.57 ~ -1.57 | 30.35 | 12.82 | 6.61 | 2,526.2 |
| Lens Distortion OFF | 1 | 21.98 | 23.55 | -7.14% | -1.57 ~ -1.57 | 30.21 | 13.44 | 6.67 | 2,526.2 |
| Vignette OFF | 2 | 21.93 | 23.73 | -8.22% | -2.22 ~ -1.39 | 30.53 | 12.66 | 6.38 | 2,526.2 |
| Post-processing OFF | 2 | 21.93 | 22.21 | -1.29% | -0.36 ~ -0.20 | 28.77 | 12.33 | 6.14 | 2,509.2 |
| 바닥 Cast Shadows OFF | 2 | 21.93 | 22.40 | -2.15% | -0.88 ~ -0.08 | 28.52 | 11.85 | 6.01 | 1,335.0 |
| SRP Batcher OFF | 2 | 21.93 | 23.70 | -8.11% | -2.18 ~ -1.39 | 30.43 | 16.53 | 13.30 | 2,526.1 |

- FHD 제어군 1회차 GPU 21.87 ms, Main 10.64 ms, Render 5.15 ms
- FHD 제어군 2회차 GPU 21.98 ms, Main 10.53 ms, Render 5.20 ms

## CPU Profiler Recorder

| 마커 | 단위 | 4K | FHD | HD |
| --- | --- | --- | --- | --- |
| BehaviourUpdate | ms/frame | 0.566 | 0.462 | 0.433 |
| ScriptRunBehaviourUpdate | ms/frame | 미측정 | 미측정 | 미측정 |
| Physics.Simulate | ms/frame | 1.041 | 0.551 | 0.348 |
| Animator.Update | ms/frame | 미측정 | 미측정 | 미측정 |
| GC.Collect | ms/frame | 0.000 | 0.000 | 0.000 |
| GC Allocated In Frame | bytes/frame | 10,030.352 | 9,991.361 | 10,045.755 |
| Gfx.WaitForPresentOnGfxThread | ms/frame | 0.000 | 0.000 | 0.000 |
| Gfx.WaitForGfxCommandsFromMainThread | ms/frame | 16.443 | 7.325 | 7.535 |
| RenderPipelineManager.DoRenderLoop_Internal | ms/frame | 미측정 | 미측정 | 미측정 |
| Camera.Render | ms/frame | 0.016 | 0.008 | 0.006 |

## 메시 비용

594개 렌더러, 메시 24종, 전체 배치 Triangles 262,255. 활성 배치 Triangles 261,411.

### 단일 메시 Tris 상위 20

| 메시 | 에셋 | 단일 Tris | Vertices | 배치 | 총 Tris | Material | SubMesh | Cast | LOD 적용 | Lightmap 적용 | Static Batch | Skinned |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| tripo_node_249c29f9 | Assets/_Project/Art/Characters/Player/Player.fbx | 14836 | 13149 | 1 | 14836 | 1 | 1 | On | 0 | 0 | 0 | 1 |
| Structure | Assets/_Project/Art/Environment/Town/PlayerHouse/PlayerHouse.fbx | 5576 | 9467 | 1 | 5576 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_Base | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_Base.fbx | 4984 | 8038 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_A | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_A.fbx | 4984 | 8039 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_B | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_B.fbx | 4984 | 8040 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_C | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_C.fbx | 4984 | 8039 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| CentralPlaza_Stone | Assets/_Project/Art/Environment/Town/CentralPlaza/CentralPlaza.fbx | 4794 | 7804 | 1 | 4794 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NoticeBoard | Assets/_Project/Art/Environment/Town/NoticeBoard/NoticeBoard.fbx | 4428 | 6518 | 1 | 4428 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Bench | Assets/_Project/Art/Environment/Town/Bench/Bench.fbx | 3871 | 5407 | 6 | 23226 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Streetlight | Assets/_Project/Art/Environment/Town/Streetlight/Streetlight.fbx | 1498 | 2475 | 7 | 10486 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Well_Structure | Assets/_Project/Art/Environment/Town/Well/Well.fbx | 1479 | 2772 | 1 | 1479 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Stairs | Assets/_Project/Art/Environment/Town/Stairs/Stairs.fbx | 1472 | 2666 | 6 | 8832 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Capsule | Library/unity default resources | 832 | 550 | 1 | 832 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_01_Plain | Assets/_Project/Art/Environment/Town/Floor/Floor_Base.fbx | 394 | 615 | 38 | 14972 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_04_ConnectionRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_04_ConnectionRune.fbx | 356 | 686 | 48 | 17088 | 1 | 1 | On | 0 | 48 | 0 | 0 |
| Floor_Tile_02_SmallRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_02_SmallRune.fbx | 328 | 545 | 3 | 984 | 1 | 1 | On | 0 | 3 | 0 | 0 |
| Floor_Tile_03_LargeRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_03_LargeRune.fbx | 288 | 474 | 1 | 288 | 1 | 1 | On | 0 | 1 | 0 | 0 |
| Floor_Tile_01_Plain | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_01_Plain.fbx | 286 | 539 | 469 | 134134 | 1 | 1 | On | 0 | 469 | 0 | 0 |
| NoticeBoard_PaperCenter | Assets/_Project/Art/Environment/Town/NoticeBoard/NoticeBoard.fbx | 104 | 95 | 1 | 104 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| CentralPlaza_CrownStar | Assets/_Project/Art/Environment/Town/CentralPlaza/CentralPlaza.fbx | 86 | 162 | 1 | 86 | 1 | 1 | On | 0 | 0 | 0 | 0 |

### 배치 합계 Tris 상위 20

| 메시 | 에셋 | 단일 Tris | Vertices | 배치 | 총 Tris | Material | SubMesh | Cast | LOD 적용 | Lightmap 적용 | Static Batch | Skinned |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Floor_Tile_01_Plain | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_01_Plain.fbx | 286 | 539 | 469 | 134134 | 1 | 1 | On | 0 | 469 | 0 | 0 |
| Bench | Assets/_Project/Art/Environment/Town/Bench/Bench.fbx | 3871 | 5407 | 6 | 23226 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_04_ConnectionRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_04_ConnectionRune.fbx | 356 | 686 | 48 | 17088 | 1 | 1 | On | 0 | 48 | 0 | 0 |
| Floor_Tile_01_Plain | Assets/_Project/Art/Environment/Town/Floor/Floor_Base.fbx | 394 | 615 | 38 | 14972 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| tripo_node_249c29f9 | Assets/_Project/Art/Characters/Player/Player.fbx | 14836 | 13149 | 1 | 14836 | 1 | 1 | On | 0 | 0 | 0 | 1 |
| Streetlight | Assets/_Project/Art/Environment/Town/Streetlight/Streetlight.fbx | 1498 | 2475 | 7 | 10486 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Stairs | Assets/_Project/Art/Environment/Town/Stairs/Stairs.fbx | 1472 | 2666 | 6 | 8832 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Structure | Assets/_Project/Art/Environment/Town/PlayerHouse/PlayerHouse.fbx | 5576 | 9467 | 1 | 5576 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_Base | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_Base.fbx | 4984 | 8038 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_A | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_A.fbx | 4984 | 8039 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_B | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_B.fbx | 4984 | 8040 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_C | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_C.fbx | 4984 | 8039 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| CentralPlaza_Stone | Assets/_Project/Art/Environment/Town/CentralPlaza/CentralPlaza.fbx | 4794 | 7804 | 1 | 4794 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NoticeBoard | Assets/_Project/Art/Environment/Town/NoticeBoard/NoticeBoard.fbx | 4428 | 6518 | 1 | 4428 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Well_Structure | Assets/_Project/Art/Environment/Town/Well/Well.fbx | 1479 | 2772 | 1 | 1479 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_02_SmallRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_02_SmallRune.fbx | 328 | 545 | 3 | 984 | 1 | 1 | On | 0 | 3 | 0 | 0 |
| Capsule | Library/unity default resources | 832 | 550 | 1 | 832 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_03_LargeRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_03_LargeRune.fbx | 288 | 474 | 1 | 288 | 1 | 1 | On | 0 | 1 | 0 | 0 |
| NoticeBoard_PaperCenter | Assets/_Project/Art/Environment/Town/NoticeBoard/NoticeBoard.fbx | 104 | 95 | 1 | 104 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| CentralPlaza_CrownStar | Assets/_Project/Art/Environment/Town/CentralPlaza/CentralPlaza.fbx | 86 | 162 | 1 | 86 | 1 | 1 | On | 0 | 0 | 0 | 0 |

### Material 및 SubMesh 상위 20

| 메시 | 에셋 | 단일 Tris | Vertices | 배치 | 총 Tris | Material | SubMesh | Cast | LOD 적용 | Lightmap 적용 | Static Batch | Skinned |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| tripo_node_249c29f9 | Assets/_Project/Art/Characters/Player/Player.fbx | 14836 | 13149 | 1 | 14836 | 1 | 1 | On | 0 | 0 | 0 | 1 |
| Structure | Assets/_Project/Art/Environment/Town/PlayerHouse/PlayerHouse.fbx | 5576 | 9467 | 1 | 5576 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_Base | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_Base.fbx | 4984 | 8038 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_A | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_A.fbx | 4984 | 8039 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_B | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_B.fbx | 4984 | 8040 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NPC_House_C | Assets/_Project/Art/Environment/Town/NPCHouse/NPC_House_C.fbx | 4984 | 8039 | 1 | 4984 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| CentralPlaza_Stone | Assets/_Project/Art/Environment/Town/CentralPlaza/CentralPlaza.fbx | 4794 | 7804 | 1 | 4794 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| NoticeBoard | Assets/_Project/Art/Environment/Town/NoticeBoard/NoticeBoard.fbx | 4428 | 6518 | 1 | 4428 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Bench | Assets/_Project/Art/Environment/Town/Bench/Bench.fbx | 3871 | 5407 | 6 | 23226 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Streetlight | Assets/_Project/Art/Environment/Town/Streetlight/Streetlight.fbx | 1498 | 2475 | 7 | 10486 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Well_Structure | Assets/_Project/Art/Environment/Town/Well/Well.fbx | 1479 | 2772 | 1 | 1479 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Stairs | Assets/_Project/Art/Environment/Town/Stairs/Stairs.fbx | 1472 | 2666 | 6 | 8832 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Capsule | Library/unity default resources | 832 | 550 | 1 | 832 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_01_Plain | Assets/_Project/Art/Environment/Town/Floor/Floor_Base.fbx | 394 | 615 | 38 | 14972 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| Floor_Tile_04_ConnectionRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_04_ConnectionRune.fbx | 356 | 686 | 48 | 17088 | 1 | 1 | On | 0 | 48 | 0 | 0 |
| Floor_Tile_02_SmallRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_02_SmallRune.fbx | 328 | 545 | 3 | 984 | 1 | 1 | On | 0 | 3 | 0 | 0 |
| Floor_Tile_03_LargeRune | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_03_LargeRune.fbx | 288 | 474 | 1 | 288 | 1 | 1 | On | 0 | 1 | 0 | 0 |
| Floor_Tile_01_Plain | Assets/_Project/Art/Environment/Town/Floor/Floor_Tile_01_Plain.fbx | 286 | 539 | 469 | 134134 | 1 | 1 | On | 0 | 469 | 0 | 0 |
| NoticeBoard_PaperCenter | Assets/_Project/Art/Environment/Town/NoticeBoard/NoticeBoard.fbx | 104 | 95 | 1 | 104 | 1 | 1 | On | 0 | 0 | 0 | 0 |
| CentralPlaza_CrownStar | Assets/_Project/Art/Environment/Town/CentralPlaza/CentralPlaza.fbx | 86 | 162 | 1 | 86 | 1 | 1 | On | 0 | 0 | 0 | 0 |

## 바닥 렌더러

- lightmap · 1=246, 2=42, 0=233
- cast · On=521
- static_batch · False=521
- batching_static_flag · False=521
- shader · Universal Render Pipeline/Lit=521
- material_instancing · False=521
- property_block · False=521
- receive_shadows · True=521
- Lightmap Scale/Offset 조합 521개

| 메시 | 배치 | Triangles/mesh | Vertices | SubMesh |
| --- | --- | --- | --- | --- |
| Floor_Tile_01_Plain | 469 | 286 | 539 | 1 |
| Floor_Tile_04_ConnectionRune | 48 | 356 | 686 | 1 |
| Floor_Tile_02_SmallRune | 3 | 328 | 545 | 1 |
| Floor_Tile_03_LargeRune | 1 | 288 | 474 | 1 |

| Shared Material | 경로 | 슬롯 |
| --- | --- | --- |
| tripo_node_b0818e4f-9cd8-4887-8ee0-6cd496644079_BaseColor | Assets/_Project/Art/Environment/Town/Floor/Materials/tripo_node_b0818e4f-9cd8-4887-8ee0-6cd496644079_BaseColor.mat | 521 |


## GPU 및 Frame Debugger 캡처

FHD 기준 설정에서 GPU Profiler를 별도로 활성화하고 84프레임의 GPU 마커를 수집했다. 패스별 캡처는 해상도·기능 A/B와 별도 실행이다. 부모 마커와 하위 마커의 실행 범위가 겹칠 수 있으므로 아래 값을 합산해 총 프레임 시간을 계산하지 않는다.

| 마커 | 평균 GPU ms | 평균 CPU ms |
| --- | --- | --- |
| DrawOpaqueObjects | 12.18 | 3.78 |
| SSAO | 8.16 | 0.24 |
| Draw Additional Lights Shadowmap | 2.66 | 0.78 |
| Draw Main Light Shadowmap | 1.89 | 3.10 |
| DrawDepthNormalPrepass | 1.44 | 1.80 |
| Bloom | 1.19 | 0.56 |
| DrawTransparentObjects | 0.013 | 0.18 |
| ExecuteRenderGraph · 상위 마커 | 29.45 | 12.21 |
| 별도 Depth-only Prepass, 전체 Post-processing, Final Blit, Lens Distortion, Vignette | 독립 마커 시간 미측정 | 미측정 |

Frame Debugger는 이벤트 81개를 기록했다. SRPBatch 이벤트에는 여러 드로우가 들어갈 수 있어 이 이벤트 수와 Profiler Draw Calls를 직접 비교할 수 없다. 렌더링 Triangles에는 동일한 메시가 여러 패스에서 다시 그려진 것이 반영된다. 전체 배치 Triangles와 렌더링 카운터의 차이는 메시 파일 자체의 폴리곤 수 증가를 뜻하지 않는다.

4K에서 CPU Total 87.89ms 중 Main Present 대기가 평균 54.46ms이고, 활성 Main/Render Thread 시간은 23.16/9.79ms다. FHD에서 활성 Main/Render Thread는 12.67/6.96ms, GPU는 20.58ms다. 해상도를 낮추면 Present 대기와 GPU 시간이 함께 감소한다. 관측된 스크립트와 물리 마커는 FHD에서 약 0.46ms와 0.55ms였고, 별도 캡처에서 Animators.Update는 0.32ms였다. CPU가 4K의 주 병목이라는 증거는 없으며 HD에서는 CPU 처리 비용도 상대적으로 중요해진다. GC 할당 카운터에는 Editor와 임시 계측 코드의 할당도 포함된다. CPU 프레임·GPU 시간과 스레드 대기를 서로 더하지 않는다. [Unity Frame Timing 카운터](https://docs.unity3d.com/Manual/frame-timing-manager-counter-reference.html)

## 실시간 그림자

| Play Mode 조명 | 타입 · 모드 | Range · Intensity | 그림자 | 해상도 | 후보 Receiver / Caster |
| --- | --- | --- | --- | --- | --- |
| LIGHTING/Directional Light | Directional · Realtime | 10 · 1 | Soft · Strength 1 | 2048, 4 cascades | 592 / 592 |
| SPAWN/PlayerSpawnPoint/Player/Model/mixamorig:Hips/mixamorig:Spine/mixamorig:Spine1/mixamorig:Spine2/mixamorig:LeftShoulder/mixamorig:LeftArm/mixamorig:LeftForeArm/mixamorig:LeftHand/Torch/FlameTip/TorchLight | Point · Realtime | 5 · 4 | Soft · Strength 1 | High 티어 1024 요청, 경고 시 면당 512 | 80 / 80 |

후보 수는 활성 Mesh/Skinned Renderer의 레이어 마스크, Receive Shadows, Cast Shadows 및 Point Light 범위와 AABB의 교차 기준이다. 실제 픽셀, 카메라 가시성, 가림과 캐스케이드에 따라 영향 범위가 달라진다. 아틀라스 경고의 원인은 TorchLight다. Point Light의 큐브 면 6장에 면당 1024를 요청해 2048² 아틀라스에 들어가지 않으면서 URP가 면당 512로 줄였다. Directional Light는 별도 그림자 맵을 사용한다.

## 배칭과 최적화 순서

1. **FHD에서 불투명 패스와 SSAO부터 비교한다.** 4K 대신 FHD를 목표로 삼고 60 FPS가 필요하면 Render Scale과 SSAO Downsample을 개별 측정한다. 불투명 패스에서는 픽셀 비용, 그림자 수신 셰이더, 오버드로를 확인한다. 현재 MSAA는 1×다. Bloom은 1.19ms를 차지하지만 전체 Volume 후처리 OFF에서 반복적인 순이득은 없었다.
2. **실시간 그림자의 품질을 개별 검증한다.** Directional 그림자 거리와 캐스케이드 수를 먼저 비교하고, TorchLight는 동적 연출을 유지하면서 티어별 결과를 평가한다. 후보 80개는 Start 위치 기준이다. 남은 고정 Realtime 조명의 추가 베이크와 아틀라스 확대는 이번 테스트로 개선 근거를 얻지 못했다.
3. **SRP Batcher를 유지하고 배칭 후보는 별도로 비교한다.** SRP Batcher OFF에서 평균 Render Thread 시간이 두 회차 제어군의 약 5.2ms에서 13.30ms로 늘었고 Draw Call은 비슷했다. 바닥 521개는 같은 URP/Lit 공유 머티리얼과 단일 서브메시를 사용하며 PropertyBlock이나 별도 머티리얼 인스턴스가 관측되지 않았다. Lightmap Index 3개와 고유 Scale/Offset 521개는 배치 설계 시 보존해야 한다. GPU Resident Drawer는 Forward+ 및 MeshRenderer 조건을 충족하므로 임시 사본에서 BRG 변형을 보존해 검증할 후보다. 개별 객체의 실제 GRD 적용은 미검증이다. Static Batching은 기하 메모리와 편집성·컬링 영향을 따로 비교한다. 구역별 Mesh Combining은 Lightmap UV와 Atlas 배치를 보존하고 개별 편집 흐름을 유지할 수 있을 때 후순위로 검토한다. [Unity 배칭 선택 가이드](https://docs.unity3d.com/Manual/optimizing-draw-calls-choose-method.html) · [GPU Resident Drawer 객체 조건](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/make-object-compatible-gpu-rendering.html)
4. **모델 최적화는 반복 배치를 우선 검토한다.** 단일 최대는 Player 14,836 Tris다. 배치 합계는 Plain Floor 134,134 Tris가 가장 크고 Bench 23,226과 Connection Rune 17,088이 뒤를 잇는다. 타일 한 장의 폴리곤 수가 낮으므로 모델 일괄 재제작보다 반복 배치, LOD, 차폐가 큰 구역의 Occlusion Culling 검증을 우선한다. 바닥 그림자 OFF는 Draw Calls를 2,526에서 1,335로 줄였지만 두 회차에서 GPU 순이득은 관측되지 않았다. 최적화 대상별 개선율은 후속 테스트에서 측정한다.



## Windows Standalone Development Build

Windows x64 Mono Development Build를 실행해 Intel Iris Xe/D3D11, PC 품질, 동일 카메라 및 1920×1080에서 10.0초 동안 496프레임을 측정했다. 빌드는 오류 없이 완료됐다. GPU 시간이 0으로 반환된 23프레임은 GPU 평균에서 제외했다.

| 환경 | FPS | 평균 Frame ms | 중앙 ms | P95 ms | CPU 총 ms | Main ms | Render ms | GPU ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Unity Editor Play Mode FHD | 38.82 | 25.76 | 25.42 | 32.62 | 25.76 | 12.67 | 6.96 | 20.58 |
| Windows Development Player FHD | 49.53 | 20.19 | 19.73 | 25.19 | 20.15 | 8.49 | 5.02 | 17.91 |

빌드의 Main Present 대기는 11.60ms였다. 플랫폼과 계측 조건이 다른 별도 실행이므로 이 차이를 특정 Unity Editor 오버헤드 하나로 귀속할 수 없다. TorchLight 그림자 아틀라스 해상도 감소 진단은 Standalone에서도 재현됐다. [Standalone 프레임 데이터](../Logs/SimBottleneckStandalone.txt) · [빌드 결과](../Logs/SimBottleneckBuild.txt)

## 복원 검증

Play Mode 테스트를 종료하고 조명, SSAO, 카메라 후처리, SRP Batcher, 바닥의 Cast Shadows, Profiler 및 Frame Debugger 설정을 복원했다. 임시 Game View 프리셋과 계측 소스를 제거했다. Development Build가 다시 직렬화한 URP 및 Player 설정은 시작 전 SHA-256과 일치하는 바이트로 되돌렸다. SIM과 Main 씬, 베이크 데이터, SIM 아트, URP 및 프로젝트 설정 파일 148개의 해시를 대조했다. 검증 대상에 포함된 기존 사용자 수정도 작업 전과 동일하다.


## 원본 데이터

- [프레임별 통계](../Logs/SimBottleneckFrames.csv)
- [렌더러별 메시, 머티리얼, Lightmap 정보](../Logs/SimBottleneckMeshes.csv)
- [Unity 환경 및 실행 기록](../Logs/SimBottleneckEnvironment.txt)
- [GPU 및 CPU 마커](../Logs/SimBottleneckPassCapture.txt)
- [Unity Profiler 캡처](../Logs/SimBottleneckProfiler.raw)
- [Frame Debugger 이벤트](../Logs/SimBottleneckFrameDebugger.tsv)

