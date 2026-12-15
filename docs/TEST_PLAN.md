# 테스트 계획과 검증 기록

## Unity에서 다시 실행

1. [README](../README.md)의 버전으로 프로젝트를 열고 작업 중인 씬을 저장한다.
2. Unity Test Runner의 **EditMode**에서 `ProjectRuins.Tests`를 실행한다. `SimulationClockTests`는 순수 C# 계산을 검증한다. `TimeLabTests`는 EditMode에서 시작해 Play 모드로 전환한 뒤 저장된 씬을 불러온다.
3. 컴파일 오류, 실패한 테스트와 누락된 참조를 확인한다. 콘솔 메시지와 결과 XML을 함께 본다. 통합 테스트는 실제 마우스 조작을 대신해 UI Toolkit 이벤트와 컨트롤 값을 사용한다.

## PowerShell 배치 실행

프로젝트 루트에서 실행한다. 아래 예시는 현재 설치 경로에 맞춘 것이다. Editor가 실행 중이거나 프로젝트 잠금이 남아 있으면 자동으로 중지한다. 잠금 파일을 강제로 지우지 않는다.

```powershell
$editor = 'D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe'
$project = (Get-Location).Path
if (!(Test-Path -LiteralPath $editor) -or !(Test-Path 'ProjectSettings/ProjectVersion.txt')) {
    throw 'Check the Unity executable and project root.'
}
if ((Get-Process -Name Unity -ErrorAction SilentlyContinue) -or (Test-Path 'Temp/UnityLockfile')) {
    throw 'Close Unity before running a batch.'
}
$logs = Join-Path $project 'Logs'
New-Item -Path $logs -ItemType Directory -Force | Out-Null
$common = "-batchmode -nographics -projectPath `"$project`""
$open = "$common -quit -executeMethod ProjectRuins.Editor.TimeLabScene.OpenOrCreate -logFile `"$logs\Ruins-open.log`""
$run = Start-Process -FilePath $editor -ArgumentList $open -WindowStyle Hidden -PassThru -Wait
if ($run.ExitCode -ne 0) { throw "Scene check failed. See $logs\Ruins-open.log" }

$xml = Join-Path $logs 'Ruins-tests.xml'
$tests = "$common -runTests -testPlatform EditMode -assemblyNames ProjectRuins.Tests -testResults `"$xml`" -logFile `"$logs\Ruins-tests.log`""
$started = Get-Date
$run = Start-Process -FilePath $editor -ArgumentList $tests -WindowStyle Hidden -PassThru -Wait
if ($run.ExitCode -ne 0 -or !(Test-Path $xml) -or (Get-Item $xml).LastWriteTime -lt $started) {
    throw "Test run failed. See $logs\Ruins-tests.log"
}
$result = ([xml](Get-Content -LiteralPath $xml -Raw -Encoding UTF8)).'test-run'
$result | Format-List result,total,passed,failed,skipped,inconclusive
if ($result.result -ne 'Passed' -or [int]$result.passed -lt 20) { throw 'Check the test result XML.' }
```

설치된 Editor의 `Manual/EditorCommandLineArguments.html`과 `Manual/test-framework/reference-command-line.html`에서 명령 지원을 확인했다. 테스트 실행에는 `-quit`를 붙이지 않는다. Test Runner가 결과를 기록한 뒤 종료한다. GPU를 사용하는 실행은 `-nographics`를 제외한다. 로그와 결과 XML은 Git에서 제외한다.

## Phase 00~01 검증 기록

2026-12-16 KST, Windows, Unity 6000.7.0f1, URP 17.7.0에서 확인했다. C# 컴파일과 Editor 배치가 정상 종료됐다. 그래픽 미사용 실행과 RTX 3060 Ti를 사용한 실행에서 각각 20건 통과, 실패·건너뜀 0건을 확인했다. 로컬 결과는 각각 `Logs/Ruins-tests.xml`, `Logs/Ruins-final.xml`에 있다.

| 구분 | 확인 방법과 결과 |
| --- | --- |
| 환경 | 설치 실행 파일과 프로젝트의 버전·리비전 일치. PC 품질의 URP 에셋과 LFS 필터, 무시 규칙 확인 |
| 씬 | Editor API로 Time Lab을 생성·저장하고 별도 Editor 실행에서 다시 로드했다. OpenOrCreate 재실행 전후에 씬 해시가 일치했다. |
| 시계 | NUnit 19건 통과. 초기값, 경계·초과, 비유한 입력, 잘못된 간격과 속도, 일시정지·재개, 정·역배속, 경계 정지와 중복 이벤트 방지 |
| 씬 통합 | 1건 통과. Play 모드에서 슬라이더, GO와 Enter, 잘못된 입력, 방향·배속과 재생 버튼, 10→1000→10년 복원, 이벤트 재구독, 525년 부분 상승, 씬 재로드 후 0년 초기화 |
| 화면 | 원래 패널과 카메라를 1920×1080 RenderTexture에 연결하여 0·525·1000년의 모형과 UI를 검수했다. 로컬 캡처는 `Logs/Ruins-lab0.png`, `Logs/Ruins-lab525.png`, `Logs/Ruins-lab1000.png`다. 캡처용 코드는 검수 뒤 제거했다. |
| 수동 확인 | 사용자가 실제 Game 뷰에서 슬라이더 드래그, 숫자 입력과 키보드 포커스, 화면 크기에 따른 판독성을 확인할 수 있다. |

### 실행 로그에서 확인한 사항

- 배치 시작 시 라이선스 클라이언트 검증과 액세스 토큰 갱신 메시지가 있었다. 이어서 권한 조회와 라이선스 갱신이 성공했고 컴파일과 테스트가 완료됐다.
- `Native extension for WindowsStandalone target not found` 메시지가 있었다. `Logs/Ruins-open.log`에 기록된 활성 대상은 `StandaloneWindows64`이며 `BuildPipeline.IsBuildTargetSupported`가 Windows x64에 대해 true를 반환했다. 실제 빌드 가능 여부와 실행은 빌드 단계에서 검증한다.
- 검수 중 임시로 복제한 UI 패널의 캡처에서 글자가 깨졌다. 원래 씬 패널로 다시 캡처한 세 시점에서 글자와 조작부가 올바르게 표시됐다. 복제 패널은 프로젝트에 포함하지 않았다.

## 이후 단계의 검증

| 도입 단계 | 필수 시나리오 |
| --- | --- |
| 02~03 | 누락·오류 에셋 진단, 피벗과 단위, 씬 저장·재실행, 같은 Seed의 배치 및 ID 재현, 다른 Seed의 분포 |
| 04~05 | 재질과 개체별 편차, 수치 범위, 임의 순서로 이동해도 같은 상태와 표면이 복원되는지 확인 |
| 06~08 | 식생·구조 단계와 기후 변경의 영향, 같은 기후로 돌아온 뒤 재현, LOD와 콜라이더 점검 |
| 09~10 | 실제 집계와 UI 대조, 초기 비교, 카메라 경로와 촬영 재현, UI 숨김 |
| 11~13 | 실제 모델 참조와 권리 기록, [Profiler 측정](PERFORMANCE.md), Windows 빌드·오프라인 실행·재실행, 촬영물 검수 |

후속 검증은 아직 실행하지 않았다. Phase 01의 시간 테스트로 기후·노후화나 성능을 보증하지 않는다.
