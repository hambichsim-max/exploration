# 협업 규칙

개발·디자인·기획이 한 저장소에서 일한다. 규칙은 "main은 언제나 열면 돌아간다" 하나를 지키기 위한 것이다.

## 처음 한 번

1. [Git LFS](https://git-lfs.com) 설치 (GitHub Desktop 사용자는 이미 포함)
2. 저장소를 받은 뒤 프로젝트 폴더에서 실행:

   ```powershell
   powershell -ExecutionPolicy Bypass -File Tools/setup-git.ps1
   ```

   - Git LFS 훅 설치, 씬·프리팹 병합에 **Unity Smart Merge**(UnityYAMLMerge) 등록 (이 저장소에만)
3. Unity는 **6000.3.24f1** 로 연다. 다른 버전으로 열면 ProjectSettings가 바뀌어 모두에게 퍼진다

## 흐름

```
main ──●───────────●──────────●──   (항상 동작하는 상태, 직접 push 금지)
        \         /          /
         feat/...●          /       (짧게: 하루~이틀 안에 PR)
                  art/...●●
```

1. 최신 main에서 브랜치를 만든다
2. 작업하고 자주 커밋한다
3. PR을 연다 → 템플릿 체크리스트 확인 → 다른 사람 1명 리뷰
4. **Squash and merge**로 합치고 브랜치는 지운다

## 브랜치 이름

`종류/짧은-설명` (영어 소문자, 하이픈)

| 종류 | 용도 | 예 |
| --- | --- | --- |
| `feat/` | 새 기능 (코드) | `feat/supply-reset-on-death` |
| `fix/` | 버그 수정 | `fix/stalker-stuck-on-door` |
| `art/` | 모델·텍스처·애니메이션·2D 컷·VFX·사운드 교체 | `art/shadow-guardian-model` |
| `level/` | 레벨 배치·라이팅 | `level/corridor-lighting` |
| `balance/` | 수치 조정 | `balance/fuel-budget` |
| `docs/` | 문서만 | `docs/story-ending-e1` |
| `chore/` | 설정·정리·도구 | `chore/repo-conventions` |

## 커밋 메시지

`종류: 무엇을 했는지` — 한국어·영어 모두 괜찮다. 종류는 브랜치 표와 같다.

```
feat: 사망 시 보급품 초기화, 체크포인트 이후 주운 보급품만 재생성
fix: 닫힌 문 앞에서 불꽃 추적자가 멈추는 문제
art: 그림자 수호자 모델과 Idle·Chase 애니메이션
```

티켓이 있으면 끝에 번호를 붙인다: `art: 유적 바닥 타일 (T30)`

## Unity에서 지킬 것

- **`.meta`는 항상 같이 커밋한다.** 빠지면 다른 PC에서 GUID가 새로 생겨 씬·프리팹 연결이 끊긴다
- **같은 씬을 두 사람이 동시에 고치지 않는다.** `Main.unity`를 고칠 때는 PR이나 채팅에 먼저 알린다
  - 가능하면 씬 대신 **프리팹**을 고친다 (HUD·StoryUI·몬스터·소품). 프리팹은 따로 병합된다
- 그림·모델·사운드는 **같은 파일 이름으로 덮어쓰면** 기존 연결이 유지된다 (예: `Art/Story/*.png`)
- 바이너리(png, psd, fbx, wav, ttf 등)는 Git LFS로 올라간다 (`.gitattributes`). 바이너리는 병합되지 않으니 같은 파일을 동시에 고치지 않는다
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`는 커밋하지 않는다 (`.gitignore`)
- 우리 에셋은 모두 `Assets/_Project/` 아래에 둔다. 에셋 스토어·외부 패키지는 그 밖에
- 빌더 메뉴(`BelowTheFlame > …`)는 없는 것만 만든다. "덮어쓰기" 메뉴는 손으로 고친 배치를 지우니 주의

## 개발 코드

- PR 전에 Test Runner → PlayMode → Run All이 모두 통과해야 한다
- 기능을 바꾸면 테스트를 추가하거나 고친다 (`Assets/_Project/Tests/PlayMode`)
- 수치는 코드에 박지 않고 `FireConfig`·`EnemyConfig` 같은 ScriptableObject나 인스펙터 값으로 둔다

## 작업 관리

- 진행 상황은 [Docs/Tickets.md](Docs/Tickets.md)에서 관리한다 (담당·상태). 작업을 끝낸 PR에서 상태를 함께 바꾼다
- 버그·요청은 GitHub Issues에 템플릿으로 올린다
