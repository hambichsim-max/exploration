# Unity 프로젝트 작업 지침

이 지침은 저장소의 Unity 프로젝트 작업에 적용한다. 기존 협업 방식은 [CONTRIBUTING.md](CONTRIBUTING.md)를 따른다. 충돌하는 작업 절차에는 아래 안전 규칙을 우선 적용한다.

## Unity 프로젝트 안전 작업 규칙

1. 작업 전에 `git rev-parse --show-toplevel`, `git branch --show-current`, `git worktree list`, `git status --short --branch`로 프로젝트 루트, 현재 브랜치, 워크트리, Git 상태를 확인한다. `git diff`와 `git diff --cached`로 작업 전 변경을 확인하고 기존 사용자 변경 사항을 보존한다.
2. 씬 수정이 필요하면 대상 씬을 먼저 복제하고 복제본에서 작업과 검수를 진행한다. 검수한 변경만 요청 범위에 맞춰 반영한다. 검수용 복제 씬은 스테이징하지 않는다.
3. 작업 범위 밖의 파일은 수정하지 않는다. `Assets`, `Packages`, `ProjectSettings` 폴더를 통째로 삭제하거나 이동하지 않는다. `git reset --hard`, `git clean`, 전체 파일을 대상으로 하는 `git restore`는 금지한다.
4. `.gitattributes`의 `LightingData.asset` 바이너리 속성을 유지한다. 관련 작업에서는 `git check-attr text -- <경로>`로 `text: unset`을 확인한다.
5. 파일 대량 삭제나 예상하지 못한 변경을 발견하면 즉시 작업을 중단하고 사용자에게 보고한다.
6. 작업 전후의 Git 상태와 작업 트리 및 스테이징 diff를 비교한다. 관련 파일 경로만 명시해 스테이징하고, 실제 Unity 에디터에서 영향 범위를 검수한 후 커밋한다.
7. Push와 Merge는 각각 별도의 사용자 승인을 받은 후에 실행한다. 기존 브랜치 동기화용 `git merge main`과 협업 흐름의 Push·Merge 단계에도 이 규칙을 적용한다.
