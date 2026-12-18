# EP.01 · The Last Intersection

Windows x64용 교차로 단독판과 UI 없는 영상을 만든다. [Windows 데모 v0.1.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.1.0)에는 Phase 15의 조명과 재질 개선을 반영했다. 아래 스크립트는 로컬에서 빌드와 검증을 수행한다. 업로드와 서명은 별도 작업이다.

배포 전 ZIP을 새 폴더에 풀어 두 번 실행했다. 두 번 모두 Seed 1707에서 재생·역재생, 연도 이동, 기후 비교, 카메라, 붕괴와 복원 검사를 통과했다. 0년과 1,000년의 화면 해시는 서로 달랐고, 같은 연도의 해시는 두 실행에서 일치했다.

## Windows 플레이어

[동봉 안내문](EP01-Windows.txt)에 설치와 조작법이 있다. ZIP 전체를 풀어 `ProjectRuins.exe`를 실행한다. 처음에는 온대, 0년, 일시정지 상태다. 100배속으로 재생하면 10초 동안 천 년을 탐색할 수 있다. 카메라 조작, 시간 이동, 기후 변경, 타임랩스 미리보기를 지원한다.

배포 빌드는 [IntersectionRelease](../Assets/ProjectRuins/Scripts/Editor/IntersectionRelease.cs)에서 제작 프리팹 7종과 식생 인스턴싱 재질을 검사한 뒤 LastIntersection 씬 하나만 포함한다. Windows 기본 전체 화면 설정을 따르며 개발 빌드용 프로파일링 코드와 Editor의 MP4 인코더는 포함하지 않는다. 배포물에는 Unity 런타임, 게임 데이터, 실행에 필요한 DLL, 한국어 안내문이 들어간다.

빌드 중 Unity Analytics 자동 초기화를 끄고 빌드가 끝나면 기존 설정을 복원한다. [배포본 실행 검사](TEST_PLAN.md)에서 Unity 서버의 주소 조회가 실패해도 플레이와 재실행이 가능했다. 네트워크 요청이 전혀 없는 빌드는 보장하지 않는다.

## 재현

Windows x64가 활성화된 별도 프로젝트 복사본에서 실행한다. Git에 저장된 기본 씬은 Seed 1707이다. 로컬에서 다른 Seed를 저장한 경우 플레이어도 해당 Seed로 시작한다. 영상은 1707로 고정한다. PowerShell 7.2 이상과 Unity 6000.7.0f1을 사용한다. 기존 결과물이 있으면 별도 폴더에 보관한다.

```powershell
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$unity = 'D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe'
$logs = New-Item -ItemType Directory -Force -Path (Join-Path $root 'Logs')
function Invoke-EpisodeEditor([string]$method, [string]$name, [switch]$Quit) {
    if (Test-Path 'Temp/UnityLockfile') { throw 'Unity has this project open.' }
    $log = Join-Path $logs.FullName "$name.log"
    $options = "-batchmode -projectPath `"$root`" -executeMethod ProjectRuins.Editor.$method -logFile `"$log`""
    if ($Quit) { $options += ' -quit' }
    $process = Start-Process -FilePath $unity -ArgumentList $options -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Check $log" }
}
Invoke-EpisodeEditor IntersectionRelease.Build EP01-build -Quit
./tools/Package-EP01.ps1
./tools/Test-EP01.ps1
Invoke-EpisodeEditor EpisodeMedia.Capture EP01-render
```

- [패키징](../tools/Package-EP01.ps1)은 새 `Builds/EP01-Windows` 폴더에서 Unity 백업과 디버그 기호를 제외해 `Builds/ProjectRuins-EP01-Windows-x64.zip`과 SHA-256 파일을 만든다.
- [실행 검사](../tools/Test-EP01.ps1)는 ZIP 해시를 검증하고 새 경로에 풀어 같은 실행 파일을 두 번 실행한다. 네트워크 차단은 실행 환경에서 적용한다. 스크립트는 네트워크 설정을 바꾸지 않는다. `-batchmode -ruinsCheck`를 함께 주면 [내장 점검](../Assets/ProjectRuins/Scripts/WorldGeneration/ReleaseCheck.cs)이 UI Toolkit 제출 이벤트와 카메라 렌더링으로 초기 상태, 시점, 재생, 기후, 비교, 붕괴 미리보기와 복귀를 확인한 후 종료한다. 0년과 1000년의 960×540 RGBA 해시가 서로 다르고 각 연도별로 재실행 결과가 같아야 한다. 두 로그는 `Logs/EP01-*-1.log` 및 `-2.log`에서 확인한다.
- [영상 출력](../Assets/ProjectRuins/Scripts/Editor/EpisodeMedia.cs)은 프레임마다 Editor에 제어를 돌려주며 두 편이 모두 끝날 때 직접 종료한다. 이 명령에는 `-quit`을 붙이지 않는다. 결과는 `Recordings/EP01-날짜-시간-식별자` 아래의 `Portfolio`와 `Vertical`에 저장된다. 각 폴더의 `timelapse.mp4`가 완성본이며 `partial.mp4`는 미완성이다.

## 촬영표

두 편 모두 30fps 무음으로 제작한다. Seed 1707, 온대(네 항목 모두 0.5), PC 품질, URP 17.7.0, 아침 조명과 [Phase 11.5 색 보정](VISUAL_GUIDE.md)을 사용한다. 배치·노후도·구조물·기후·거리 반응 규칙은 v1, 식생은 v2, 붕괴는 v3이다. 카메라로 직접 렌더링해 HUD를 제외한다.

| 파일 | 구간 | 촬영 내용 |
| --- | --- | --- |
| Portfolio · 1920×1080 | 0~5초 | 교차로를 바라보며 0년부터 12년까지 천천히 전진 |
| | 5~9초 | 차체 높이에서 부식과 식생 변화 관찰 |
| | 9~17초 | 동쪽 상가에 접근한 뒤 첫 부분 붕괴부터 8년 관찰 |
| | 17~25초 | 교차로 상공을 선회하며 185년까지 변화 관찰 |
| | 25~30초 | 1000년에 첫 프레임과 같은 위치와 시선으로 복귀 |
| Vertical · 1080×1920 | 0~15초 | 한 구도에서 0~1000년을 진행률 t에 따라 50t + 260t³ + 690t¹⁵으로 가속 |

가로 시작과 끝은 (−4, 10, −29)에서 (1, 3.9, 0)을 바라보는 수직 화각 57°다. 세로는 (−1.5, 11, −29)에서 (0.5, 3.2, 0)을 바라보는 76° 고정 구도다. 두 화면비 각각 `Year-0000.png`와 `Year-1000.png`가 전후 비교 컷이다. `frames.csv`에 프레임 번호, 연도, 위치·회전, 화각과 인코딩 전 RGBA 해시를, `regions.csv`에 지역, Seed, 기후와 로컬 카메라 자세를 기록한다.

## 사용 근거

건물, 주변 시설물, 거리 식생은 프로젝트에서 직접 제작했다. 두 차량은 계정 소유자가 생성 당시 유료 구독을 확인했다. [에셋 기록](ASSET_GUIDE.md)에 모델 ID와 Tripo 약관 근거를 남겼다. 모델 원본, 계정 정보 및 결제 자료는 패키지에 넣지 않는다. 영상에는 외부 음원과 글꼴 파일을 사용하지 않았다.
