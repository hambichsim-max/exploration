# 개발 티켓 (D1~D14)

하루 8시간 × 14일 = 112시간. 원본 14일 로드맵 기준. 밀리면 P1부터 뺀다(T23 → T19 → T17).
"코드" 열은 이 레포에 뼈대가 이미 있는 티켓이다.

| ID | 일차 | 작업 | h | 우선 | 선행 | 코드 |
| --- | --- | --- | --- | --- | --- | --- |
| T01 | D1 | 프로젝트 셋업 (Unity 6 URP, Input System, Cinemachine, AI Navigation) | 1 | P0 | - | |
| T02 | D1 | GameManager: 게임 상태, 틱 순서, GameTime | 2 | P0 | T01 | ✓ |
| T03 | D1 | PlayerController 이동·달리기·점프 | 3 | P0 | T02 | ✓ |
| T04 | D1 | 3인칭 카메라 (Cinemachine, 3.5m, -30~55°, FOV 65, 충돌) | 2 | P0 | T03 | |
| T05 | D2 | FireController (Fuel·FlameMode·ReserveFuel, 소화) | 4 | P0 | T02 | ✓ |
| T06 | D2 | 횃불 조명 (Point Light 보간, 파티클, 최소 환경광) | 3 | P0 | T05 | 일부 |
| T07 | D2 | F3 디버그 HUD | 1 | P0 | T05 | ✓ |
| T08 | D3 | FireAttack (3.5m·70°, 내적+Raycast, 12, 0.8초) | 3 | P0 | T05 | ✓ |
| T09 | D3 | PlayerHealth (체력 3, 무적 1.2초) | 2 | P0 | T03 | ✓ |
| T10 | D3 | FuelPickup + R 보급 + 재점화 지점 | 3 | P0 | T05 | ✓ |
| T11 | D4 | PlayerInteraction (Raycast E, 중앙 안내) | 2 | P0 | T03 | ✓ |
| T12 | D4 | 돌 블록 잡기·밀기·당기기 (Rigidbody) | 4 | P0 | T11 | ✓ |
| T13 | D4 | PressurePlate + PuzzleController + 문 | 2 | P0 | T12 | ✓ |
| T14 | D5 | EnemyController 공통 FSM + NavMeshAgent | 5 | P0 | T02 | ✓ |
| T15 | D5 | 감지 0.2초 (거리+Raycast, 마지막 위치) | 3 | P0 | T14 | ✓ |
| T16 | D6 | 그림자 수호자 EnemyConfig | 3 | P0 | T15 | 에셋 |
| T17 | D6 | 불꽃 추적자 EnemyConfig | 3 | P1 | T15 | 에셋 |
| T18 | D6 | 경직 0.7초·넉백 + 소화 규칙 (8m, +20%) | 2 | P0 | T14 | ✓ |
| T19 | D7 | RotatingStone (0~3, 보간, 문양 발광) | 3 | P1 | T11 | ✓ |
| T20 | D7 | Brazier 점화 순서 퍼즐 | 3 | P0 | T08 | ✓ |
| T21 | D7 | 퍼즐 검증 (연속 입력, 감지 대상, 초기화) | 2 | P0 | T19 | |
| T22 | D8 | 가시 발판 | 3 | P0 | T09 | ✓ |
| T23 | D8 | 진자 함정 | 3 | P1 | T09 | ✓ |
| T24 | D8 | 함정 경고 연출 (바닥 발광·기계음) | 2 | P0 | T22 | |
| T25 | D9 | 4구역 그레이박스 + NavMesh 베이크 | 6 | P0 | T13 | |
| T26 | D9 | 구역 연결, 재점화 지점·보급품 배치 | 2 | P0 | T25 | |
| T27 | D10 | 체크포인트 저장·복원 | 3 | P0 | T26 | ✓ |
| T28 | D10 | HUD, 일시정지, 게임오버, 클리어 화면 | 4 | P0 | T27 | 스크립트 |
| T29 | D10 | 처음부터 엔딩까지 통과 확인 | 1 | P0 | T28 | |
| T30 | D11 | 로우폴리 유적 타일·머티리얼·Emission 문양 | 5 | P0 | T29 | |
| T31 | D11 | 몬스터 모델 + 상태별 애니메이션 | 3 | P0 | T16 | |
| T32 | D12 | VFX (화염 충격, 경직, 소화) | 3 | P0 | T08 | |
| T33 | D12 | 사운드 | 3 | P0 | T29 | |
| T34 | D12 | 플레이어 애니메이션, 공격 시 카메라 반응 | 2 | P0 | T04 | |
| T35 | D13 | 검증 기준 10항목 테스트 (Checklist.md) | 3 | P0 | T29 | |
| T36 | D13 | 밸런싱 (연료 예산, 몬스터 수치) | 3 | P0 | T35 | |
| T37 | D13 | 버그 수정 | 2 | P0 | T35 | |
| T38 | D14 | 최종 빌드 | 2 | P0 | T37 | |
| T39 | D14 | 시연 리허설 | 2 | P0 | T38 | |
| T40 | D14 | 발표 자료 | 4 | P0 | T38 | |
