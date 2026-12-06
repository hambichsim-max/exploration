# Modeling 워크플로

## 브랜치와 씬

- 시작 전에 `git branch --show-current`, `git status --short --branch`로 브랜치와 로컬 작업을 확인한다. 기존 프로젝트 폴더에서 `art/modeling` 브랜치를 사용한다.
- 프로젝트의 분야별 브랜치, 씬 소유권, 티켓별 커밋 규칙은 [CONTRIBUTING.md](../CONTRIBUTING.md)를 따른다. 초기화 작업의 기준은 SIM이 저장된 `107fc48`이다.
- Unity 6000.3.24f1에서 `Assets/_Project/Scenes/Stages/Stage1.unity`를 열어 모델링과 레벨 디자인을 진행한다. 실험용 씬을 복제해 썼다면 결과를 Stage1에 반영하고 복제 씬은 커밋하지 않는다.
- Game View의 검수 해상도는 1920×1080을 사용한다. 출시 해상도, 빌드 씬 목록, 공유 URP 및 Renderer 설정은 개발 담당 범위다.

## 에셋과 라이팅

- 수정 전 에셋 사용처를 확인한다. 공유 FBX, Mesh, Texture, Material, Prefab, Animator Controller, Animation Clip은 재사용하고, 변경이 필요한 에셋만 복제해 Modeling 참조를 교체한다. 원본과 신규 `.meta`를 함께 관리하고 GUID 중복을 확인한다.
- 새 소품은 `Assets/_Project/Art/Props/<소품>/{Models,Materials,Textures}`에 둔다. Stage1의 Lighting Settings·Global Volume·라이트맵은 `Assets/_Project/Scenes/Stages/Stage1/`에 있다.
- Stage1의 Lighting Settings를 확인하고 Generate Lighting을 실행한다. 생성 파일이 `Stages/Stage1/` 폴더에 있고 씬을 다시 열었을 때 라이트맵과 프로브가 연결되는지 확인한다. 바닥 문양 조명과 Central Plaza 회전 조명을 확인한다. SSAO는 공유 URP Renderer Feature에서 관리한다.

## 배치와 검수

- 배치 확정까지 개별 모듈을 유지한다. Blender에서 구역별 메시를 최적화할 때 보이지 않는 내부·하단 면을 필요한 만큼 제거한다. Unity에서 Collider와 Lightmap을 다시 검수하고 원본 Modeling 씬을 보존한다.
- Play Mode에서 이동·회전, 카메라 추적·조작, 바닥·건축물 충돌, 모델·텍스처·머티리얼, 베이크 조명, 회전 조명과 애니메이션을 확인한다. Console의 오류와 누락 참조를 확인한다.
- 씬을 저장한 뒤 diff와 스테이징을 검토한다. 해당 티켓의 씬, 에셋, `.meta`, 문서만 지정해 스테이징하고 프로젝트 규칙에 따라 티켓 단위로 커밋한다. 결과와 커밋 해시를 공유한다. 개발 환경 통합은 검수 후 담당자와 조율한다.

## 초기화 기준 검증

| 항목 | SIM | Modeling |
| --- | ---: | ---: |
| 루트 / 전체 / 활성 GameObject | 10 / 932 / 932 | 10 / 932 / 932 |
| Renderer / Mesh Renderer / Skinned Mesh Renderer | 714 / 709 / 4 | 714 / 709 / 4 |
| Prefab 인스턴스 / Floor 소스 배치 | 706 / 674 | 706 / 674 |
| Collider / Animator | 592 / 1 | 592 / 1 |
| Realtime / Baked / Mixed Light | 14 / 11 / 0 | 14 / 11 / 0 |
| 라이트맵 / 할당 Renderer / Light Probe | 3 / 476 / 218 | 3 / 476 / 218 |
| 누락 Script / 직렬화된 누락 오브젝트 참조 | 0 / 0 | 0 / 0 |

씬의 직렬화 차이는 Lighting Settings와 Global Volume Profile GUID 두 곳이다. 두 전용 에셋은 소스의 설정값을 유지한다. Modeling을 단독으로 다시 열었을 때 기존 베이크의 라이트맵과 Renderer 할당이 유지돼 초기화 시에는 재베이크를 생략했다.

Unity Editor Play Mode에서 가상 키보드와 마우스로 플레이어 이동·회전, Cinemachine 카메라 이동과 Camera Rig 회전, 바닥 접지를 확인했다. Central Plaza의 Point Light 두 개가 이동하고 Animator 상태가 진행했다. FHD 카메라 캡처에서 캐릭터, 건축물, 머티리얼, 바닥 문양과 라이팅을 확인했다.

원본 SIM의 `And so on/PlayerHouse` Mesh Collider는 메시가 비어 있어 해당 콜라이더에 대한 충돌 검증을 통과하지 못했다. 복제에 원본 상태를 유지했다. 모든 건축물의 충돌과 환경 상호작용은 개별 검수하지 않았다. 에디터 시작 중 Unity Search의 인덱싱 예외가 발생해 재생을 재개한 후 검수를 진행했다.
