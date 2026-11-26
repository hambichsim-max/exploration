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

## 브랜치: 분야별 3개

작업은 분야별로 정해진 브랜치에서만 한다. 새 브랜치를 따로 만들지 않는다.

| 브랜치 | 분야 | 여기서 하는 일 (티켓) |
| --- | --- | --- |
| `feat/dev` | 개발 | 코드, 레벨 배치, 버그 수정, 수치 조정, 테스트, 문서 (T36·T37·T38 등) |
| `art/ui` | UI | HUD·게임오버·클리어 화면 그림(T45), 타이틀·스토리 2D 컷·벽화(T44), UI 프리팹 |
| `art/modeling` | 모델링 | 유적·화로 모델(T30), 몬스터·플레이어·NPC 모델과 애니메이션(T31·T34·T56), VFX(T32), 사운드(T33) |

- 기획 결정(T47 엔딩, T48 회상 배치, 대사·자막)은 적용할 분야의 브랜치에 넣는다
  (자막·`Data/Story`는 `art/ui`, 수치·문서는 `feat/dev`)
- 내 분야가 아닌 파일은 고치지 않는다. 필요하면 해당 분야 담당에게 요청한다

```
main ──●──────────────●───────────●──   (항상 동작하는 상태, 직접 push 금지)
        \            /           /
feat/dev ●──T36──T37─●          /       (틱마다 커밋, 묶어서 main에 합침)
art/ui    ●──T45──T44──────────●
art/modeling ●──T30──T31──...
```

## 흐름

1. 작업 전에 내 브랜치를 최신 main으로 맞춘다: `git switch art/ui` → `git merge main`
2. **한 틱 = 한 커밋.** 티켓(틱) 하나를 끝내면 그 티켓만 담아 커밋하고 push한다
   - 한 커밋에 여러 티켓을 섞지 않는다. 한 티켓을 여러 커밋으로 쪼개지 않는다
   - 고치다 남은 실수는 같은 티켓 번호로 `fix:` 커밋을 하나 더한다
3. 몇 개의 틱이 끝나면 main으로 PR을 연다 → 템플릿 체크리스트 확인 → 다른 사람 1명 리뷰
4. **Create a merge commit**으로 합친다 (Squash 금지: 틱 커밋을 그대로 남긴다). 브랜치는 지우지 않는다
5. 합친 뒤 나머지 두 브랜치도 1번대로 main을 받아 둔다

## 커밋 메시지

`종류: 무엇을 했는지 (티켓)` — 한국어·영어 모두 괜찮다. 티켓 번호는 꼭 붙인다.

| 종류 | 용도 |
| --- | --- |
| `feat` | 새 기능 (코드) |
| `fix` | 버그 수정 |
| `art` | 모델·텍스처·애니메이션·2D 컷·UI 그림·VFX·사운드 |
| `level` | 레벨 배치·라이팅 |
| `balance` | 수치 조정 |
| `docs` | 문서만 |
| `chore` | 설정·정리·도구 |

```
feat: 화로 근접 자동 충전 (T50)
art: 그림자 수호자 모델과 걷기·펀치 애니메이션 (T31)
art: HUD 하트·연료바 그림 교체 (T45)
fix: StoryBuilder S3 자막 줄바꿈 오류 (T58)
```

## Unity에서 지킬 것

- **`.meta`는 항상 같이 커밋한다.** 빠지면 다른 PC에서 GUID가 새로 생겨 씬·프리팹 연결이 끊긴다
- **같은 씬을 두 브랜치에서 동시에 고치지 않는다.** `Main.unity`는 `feat/dev`가 맡고, 디자인 브랜치는 프리팹·에셋만 바꾼다. 씬을 꼭 고쳐야 하면 채팅에 먼저 알린다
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

- 진행 상황은 [Docs/Tickets.md](Docs/Tickets.md)에서 관리한다 (담당·상태). 티켓 상태는 그 티켓의 커밋에 함께 바꾼다
- 버그·요청은 GitHub Issues에 템플릿으로 올린다
