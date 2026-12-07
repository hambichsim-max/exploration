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

작업은 분야별로 정해진 브랜치에서 한다. **세 분야에 들어가지 않는 작업만** 새 브랜치를 만든다 (아래 "그 밖의 작업").

| 브랜치 | 분야 | 여기서 하는 일 (티켓) |
| --- | --- | --- |
| `feat/dev` | 개발 | 코드, 레벨 배치, 버그 수정, 수치 조정, 테스트, 문서 (T36·T37·T38 등) |
| `art/ui` | UI | HUD·게임오버·클리어 화면 그림(T45), 타이틀·스토리 2D 컷·벽화(T44), UI 프리팹 |
| `art/modeling` | 모델링 | 유적·화로 모델(T30), 몬스터·플레이어·NPC 모델과 애니메이션(T31·T34·T56) |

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

### 그 밖의 작업: 새 브랜치

세 분야 어디에도 맞지 않는 작업(VFX, 사운드, 저장소 설정·도구, 빌드, 발표 자료 등)은 최신 main에서 새 브랜치를 만든다.

- 이름: `종류/짧은-설명` (영어 소문자, 하이픈, 종류는 아래 커밋 표와 같다). 예: `art/vfx` (T32), `art/sound` (T33), `chore/build-script`, `docs/presentation`
- 커밋 규칙은 같다 (한 틱 = 한 커밋)
- 끝나면 PR → **Create a merge commit**으로 합치고, 이 브랜치는 **지운다** (분야 브랜치 3개만 계속 남긴다)
- 애매하면 먼저 채팅에 물어보고 분야 브랜치로 갈지 정한다

## 흐름

1. 작업 전에 내 브랜치를 최신 main으로 맞춘다: `git switch art/ui` → `git merge main`
2. **한 틱 = 한 커밋.** 티켓(틱) 하나를 끝내면 그 티켓만 담아 커밋하고 push한다
   - 한 커밋에 여러 티켓을 섞지 않는다. 한 티켓을 여러 커밋으로 쪼개지 않는다
   - 고치다 남은 실수는 같은 티켓 번호로 `fix:` 커밋을 하나 더한다
3. 몇 개의 틱이 끝나면 main으로 PR을 연다 → 템플릿 체크리스트 확인 → 다른 사람 1명 리뷰
4. **Create a merge commit**으로 합친다 (Squash 금지: 틱 커밋을 그대로 남긴다). 브랜치는 지우지 않는다
5. 합친 뒤 나머지 두 브랜치도 1번대로 main을 받아 둔다

## AI 에이전트(Codex·Claude) 작업

AI 에이전트도 사람과 같은 규칙을 따른다. 맡긴 사람의 분야 브랜치에서만 일한다.

- **시작 전**: 작업 트리와 원격 브랜치를 확인하고, 커밋되지 않은 로컬 변경은 지우지 말고 보존한다. 내 분야 브랜치로 `git switch` 한 뒤 `git merge main`으로 최신 main을 받는다. 충돌이 나면 멈추고, 충돌한 파일과 원인을 보고한다
- **범위**: 맡은 티켓과 내 분야 파일만 고친다 (위 브랜치 표). 다른 분야가 필요하면 담당자에게 대상 오브젝트와 필요한 변경을 전달한다. 예: 모델링 에이전트가 씬 배치를 바꿔야 하면 개발 담당에게 요청한다
- **일괄 커밋 금지**: "로컬 변경 일괄 반영"처럼 여러 분야·티켓을 한 커밋에 담지 않는다. 한 틱 = 한 커밋, 분야가 다르면 브랜치도 다르다
- **커밋하지 않는 것**: `.vscode/`, `*.slnx`, `*.csproj`, Unity가 저절로 다시 쓴 파일(TMP 폰트 에셋의 아틀라스 변경 등)은 의도한 변경이 아니면 되돌린다
- **에셋 교체**: 기존 에셋을 바꾸기 전에 구조와 씬·프리팹 참조를 확인하고, 파일 경로·이름·GUID(`.meta`)를 유지한다
  - 모델링: 로우폴리 스타일·실루엣, 피벗·스케일·축, 폴리곤·본 수, Rig·Avatar와 Mixamo 호환, Animator·Material·Animation 참조를 점검한다
- **마무리**: Unity에서 Import와 참조(Missing 없음)를 확인하고, 내 티켓 상태만 갱신해 티켓 단위로 커밋·push한다. PR 본문에 티켓 목록과 결과를 적는다. 승인과 main 병합은 맡긴 사람이 정한다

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
- **같은 씬을 두 브랜치에서 동시에 고치지 않는다.** 모든 씬은 `feat/dev`가 맡고, 디자인 브랜치는 프리팹·에셋만 바꾼다. 씬을 꼭 고쳐야 하면 채팅에 먼저 알린다
  - 가능하면 씬 대신 **프리팹**을 고친다 (HUD·StoryUI·몬스터·소품). 프리팹은 따로 병합된다
- 그림·모델·사운드는 **같은 파일 이름으로 덮어쓰면** 기존 연결이 유지된다 (예: `Art/Story/*.png`)
- 바이너리(png, psd, fbx, wav, ttf 등)는 Git LFS로 올라간다 (`.gitattributes`). 바이너리는 병합되지 않으니 같은 파일을 동시에 고치지 않는다
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`는 커밋하지 않는다 (`.gitignore`)
- 우리 에셋은 모두 `Assets/_Project/` 아래에 둔다. 에셋 스토어·외부 패키지는 그 밖에
- 파일·폴더를 옮기거나 이름을 바꿀 때는 **Unity 프로젝트 창에서** 하거나, Unity를 닫고 `.meta`와 함께 옮긴다

## Unity 프로젝트 안전 작업 규칙

아래 규칙은 Unity 프로젝트 작업에 적용한다. 기존 협업 흐름 또는 AI 작업 지침과 충돌하면 아래 규칙을 우선한다.

1. 작업 전에 `git rev-parse --show-toplevel`, `git branch --show-current`, `git worktree list`, `git status --short --branch`로 프로젝트 루트, 현재 브랜치, 워크트리, Git 상태를 확인한다. `git diff`와 `git diff --cached`로 작업 전 변경을 확인하고 기존 사용자 변경 사항을 보존한다.
2. 씬 수정이 필요하면 대상 씬을 먼저 복제하고 복제본에서 작업과 검수를 진행한다. 검수한 변경만 요청 범위에 맞춰 반영한다. 검수용 복제 씬은 스테이징하지 않는다.
3. 작업 범위 밖의 파일은 수정하지 않는다. `Assets`, `Packages`, `ProjectSettings` 폴더를 통째로 삭제하거나 이동하지 않는다. `git reset --hard`, `git clean`, 전체 파일을 대상으로 하는 `git restore`는 금지한다.
4. `.gitattributes`의 `LightingData.asset` 바이너리 속성을 유지한다. 관련 작업에서는 `git check-attr text -- <경로>`로 `text: unset`을 확인한다.
5. 파일 대량 삭제나 예상하지 못한 변경을 발견하면 즉시 작업을 중단하고 사용자에게 보고한다.
6. 작업 전후의 Git 상태와 작업 트리 및 스테이징 diff를 비교한다. 관련 파일 경로만 명시해 스테이징하고, 실제 Unity 에디터에서 영향 범위를 검수한 후 커밋한다.
7. Push와 Merge는 각각 별도의 사용자 승인을 받은 후에 실행한다. 기존 브랜치 동기화용 `git merge main`과 협업 흐름의 Push·Merge 단계에도 이 규칙을 적용한다.

## 씬과 스테이지

스테이지는 브랜치가 아니라 **씬 파일**로 나눈다. 씬이 나뉘어 있으면 동시에 작업해도 충돌이 적다.

| 위치 | 용도 |
| --- | --- |
| `Scenes/Stages/StageN.unity` | 실제 게임 스테이지 (Build Settings에 순서대로 등록) |
| `Scenes/Stages/StageN/` | 그 스테이지의 라이트맵·LightingSettings·Volume 프로필 (Unity가 씬 이름으로 만든다) |
| `Scenes/Dev-test/` | 테스트 씬 `TestScene.unity` 하나만 둔다 (그레이박스 통합 씬, PlayMode 테스트가 사용) |

- 씬은 실제 스테이지와 `TestScene` 외에 늘리지 않는다. 실험용 씬(`modeling_*` 등)은 커밋하지 않고, 남길 결과는 스테이지 씬에 반영한다
- 새 스테이지는 `StageN.unity`로 만들고 `Stages/` 아래에 둔다. 이름에 사람 이름·임시 이름(`sim`, `test2`)을 쓰지 않는다
- 스테이지 씬을 옮기거나 이름을 바꾸면 Build Settings와 테스트·빌더 코드의 경로 상수도 같이 고친다

## 폴더 구조와 이름

```
Assets/_Project/
  Art/
    Characters/<이름>/    캐릭터·몬스터·NPC (art/modeling)
      Models/             <이름>.fbx, <이름>@<클립>.fbx, 무기 fbx
      Animations/         .controller, .overrideController, .anim, .mask
      Materials/  Textures/
    Environment/<지역>/<소품>/{Models,Materials,Textures}  배경 (art/modeling)  예: Environment/Town/Well/Models/Well.fbx
    Environment/Sky/{Materials,Textures}  스카이박스 (art/modeling)
    Props/<소품>/{Models,Materials,Textures}  레벨 소품: Bridge, Checkpoint, Device, Common(배관·철문 등 Prop_*) (art/modeling)
    Materials/            공용 머티리얼: Dev/(그레이박스 M_Dev_*), Fx/(연출), Murals/(벽화), Outline/(외곽선), Environment/(스테이지 공용)
    Shaders/              .shader 파일만
    Story/                스토리 2D 컷 (art/ui)
    UI/                   HUD·대화창 등 UI 스프라이트 (art/ui)
  Data/                   ScriptableObject: Config/(FireConfig), Enemies/(EnemyConfig), Dialogue/, Quests/, Story/
  Fonts/ Prefabs/ Resources/ Scripts/ Editor/ Tests/   (feat/dev, Prefabs/UI는 art/ui)
  Scenes/  Stages/Stage1.unity + Stages/Stage1/(라이트맵·라이팅·볼륨·NavMesh), Dev-test/TestScene.unity  (feat/dev)
```

- 한 폴더에는 한 종류의 파일만 둔다 (모델은 `Models/`, 텍스처는 `Textures/` …). `Unsorted`·`Workspace` 같은 임시 폴더를 만들지 않는다
- 폴더·파일 이름은 **영어 PascalCase**, 공백·한글·숫자 접두어(`0. UI`)를 쓰지 않는다. 예: `NoticeBoard/Models/NoticeBoard.fbx`, `NoticeBoard_BaseColor.png`
- 텍스처는 `<모델>_<채널>.png` (`BaseColor`, `Normal`, `Metallic`, `Roughness`), 머티리얼은 `<모델>.mat` 또는 `M_<용도>.mat`
- 생성 도구가 붙인 이름(`tripo_node_…`, `New Material`)은 가져온 뒤 바로 위 규칙으로 바꾼다
- 빌더 메뉴(`BelowTheFlame > …`)는 없는 것만 만든다. "덮어쓰기" 메뉴는 손으로 고친 배치를 지우니 주의

## 개발 코드

- PR 전에 Test Runner → PlayMode → Run All이 모두 통과해야 한다
- 기능을 바꾸면 테스트를 추가하거나 고친다 (`Assets/_Project/Tests/PlayMode`)
- 수치는 코드에 박지 않고 `FireConfig`·`EnemyConfig` 같은 ScriptableObject나 인스펙터 값으로 둔다

## 작업 관리

- 진행 상황은 [Docs/Tickets.md](Docs/Tickets.md)에서 관리한다 (담당·상태). 티켓 상태는 그 티켓의 커밋에 함께 바꾼다
- 버그·요청은 GitHub Issues에 템플릿으로 올린다
