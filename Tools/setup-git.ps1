# 저장소를 받은 뒤 한 번 실행한다:  powershell -ExecutionPolicy Bypass -File Tools/setup-git.ps1
# 1) Git LFS 훅 설치  2) Unity Smart Merge(UnityYAMLMerge)를 씬·프리팹 병합 도구로 등록 (이 저장소에만)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

git lfs install --local | Out-Null
Write-Host "Git LFS: OK"

$version = (Select-String -Path 'ProjectSettings/ProjectVersion.txt' -Pattern '^m_EditorVersion:\s*(\S+)').Matches[0].Groups[1].Value
$candidates = @(
    "C:\Program Files\Unity\Hub\Editor\$version\Editor\Data\Tools\UnityYAMLMerge.exe",
    "C:\Program Files\Unity $version\Editor\Data\Tools\UnityYAMLMerge.exe"
)
$merge = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $merge) {
    Write-Warning "Unity $version 의 UnityYAMLMerge.exe를 찾지 못했습니다. Unity Hub로 $version 을 설치한 뒤 다시 실행하세요."
    Write-Warning "설정하지 않아도 작업은 되지만, 씬·프리팹 충돌 시 일반 텍스트 병합이 됩니다."
    exit 0
}

$m = $merge -replace '\\', '/'
git config --local merge.unityyamlmerge.name "Unity SmartMerge"
# 경로에 공백이 있어 따옴표로 감싼다. Windows PowerShell 5.1은 네이티브 인자 안의 큰따옴표를 지우므로 \" 로 넘긴다
$q = if ($PSVersionTable.PSVersion.Major -ge 7) { '"' } else { '\"' }
git config --local merge.unityyamlmerge.driver ($q + $m + $q + ' merge -p %O %B %A %A')
git config --local merge.unityyamlmerge.recursive binary
Write-Host "Unity Smart Merge: $merge"
Write-Host "완료"
