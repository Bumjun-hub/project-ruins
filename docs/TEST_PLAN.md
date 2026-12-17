# 테스트 계획과 검증 기록

## Unity에서 다시 실행

1. [README](../README.md)의 버전으로 프로젝트를 열고 작업 중인 씬을 저장한다.
2. Unity Test Runner의 **EditMode**에서 `ProjectRuins.Tests`를 실행한다. `SimulationClockTests`는 순수 C# 계산을 검증한다. `TimeLabTests`는 Play 모드로 전환한 뒤 저장된 씬을 불러온다. `AssetLabTests`는 저장된 예제와 별도 미리보기 씬을 사용한다.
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
$common = "-batchmode -projectPath `"$project`""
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
if ($result.result -ne 'Passed' -or [int]$result.passed -lt 62) { throw 'Check the test result XML.' }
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

## Phase 02 검증 기록

2026-12-16 KST, 원본 프로젝트가 열려 있어 Assets·Packages·ProjectSettings를 별도로 복사한 프로젝트에서 동일 버전의 Unity Editor를 실행했다. 최종 그래픽 사용 배치에서 **32건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 결과 XML은 로컬 `Logs/P02-verified.xml`에 있다. 원본과 검증본의 `Assets/ProjectRuins` 파일 78개는 같은 해시였다.

| 대상 | 확인한 동작 |
| --- | --- |
| AssetLabTests 12건 | 기존 카드 재사용, 저장 씬과 원점 배치, 테스트 자산 구분, 누락된 출처·권리·모델, 잘못된 치수 네 가지, 크기·피벗, 루트 스케일·회전, 비활성 자식의 누락 메시·재질, 슬롯 수와 셰이더 검사 |
| 기존 20건 | 순수 시계 19건, Time Lab 통합 1건 |
| 시각 검수 | 임시 미리보기 씬 생성을 확인했다. 1920×1080 Play 모드에서 상자와 축 표시의 겹침을 수정하고 결과를 `Logs/P02-AssetLab.png`로 확인했다. 캡처용 코드는 검증본에만 사용했다. |

일반 카드의 치수·피벗 허용 오차는 축별 1cm다. 정해진 예제의 치수 테스트는 부동소수점 오차를 고려해 벡터 거리 0.01mm 미만을 요구한다.

### 재검증

1. 예제 카드에서 **Validate Record**를 눌러 측정 크기 (2, 1.2, 1)m, 렌더러 8개, 콜라이더 1개를 확인한다. 실제 외부 모델, 라이선스 근거 및 Inspector 마우스 조작은 이번 자동화 검증에 포함되지 않았다.
2. **Tools → Project Ruins → Validate Asset Records**로 전체 검사한다. CLI에서는 위 PowerShell 예제의 `-executeMethod` 대상에 `ProjectRuins.Editor.AssetCatalog.ValidateAll`을 사용한다. 배치에서는 카드가 없거나 오류가 있으면 실패한다.
3. 저장 씬이 없다면 `ProjectRuins.Editor.AssetLabScene.OpenOrCreate`로 생성할 수 있다. 기존 씬이 있으면 그대로 연다.

## Phase 03 검증 기록

2026-12-16 KST, Unity 6000.7.0f1에서 그래픽을 켠 최종 배치 결과는 **40건 통과, 실패 0건, 건너뜀 0건**이다. 기존 32건과 [IntersectionTests](../Assets/ProjectRuins/Tests/Editor/IntersectionTests.cs) 8건을 포함한다. 원본 프로젝트가 열려 있어 별도 프로젝트로 검증했고 `Assets/ProjectRuins`의 파일 95개가 원본과 같은 해시였다.

| 대상 | 확인한 범위 |
| --- | --- |
| 배치 재현성 | Seed 0, 1707, 32비트 정수의 최솟값과 최댓값에서 재생성 일치. 다른 Seed에서 같은 ID 집합과 위치 변화 확인 |
| 초기 배치 | 종류별 수량, 전체 바닥 면적, -128~127의 256개 Seed에서 월드 범위·배치 간섭·바닥 포함·차량 정지선 이격 확인 |
| 잘못된 입력 | ID 중복, 범위 초과, 도로 밖 차량, 기존 신호등과 겹친 나무를 거부하는지 확인 |
| Play 모드 | 저장한 씬에서 1707 → -1 → 1707로 재생성. 매회 89개 항목, 위치, 렌더러의 수평 범위·지면 접촉, 재질과 셰이더 참조 확인 |
| 별도 Editor 확인 | 1707 → 471 → Undo → Redo → 저장하지 않고 다시 열기. 원래 Seed와 89개 배치 복원 확인 |

로컬 결과는 `Logs/P03-final.xml`과 `Logs/P03-undo.log`에 있다. `Logs/P03-Street.png`는 실제 기본 카메라, `Logs/P03-Map.png`는 전체 배치 검수용으로 안개를 끄고 직교 카메라로 찍은 화면이다. 캡처 도구는 임시 검증 프로젝트에서만 사용했다.

재확인은 [README](../README.md)의 교차로 실행 순서를 따른다. CLI로 씬을 열 때는 위 예제의 `-executeMethod` 대상에 `ProjectRuins.Editor.IntersectionScene.OpenOrCreate`를 사용한다. 검사한 평면 간섭은 테스트 형상의 배치 기준이다. 제작 모델을 붙이면 실제 경계와 콜라이더를 다시 확인한다. 이번 단계에서 성능은 측정하지 않았다.

## Phase 03.5 검증 기록

Unity 6000.7.0f1에서 그래픽을 켠 별도 프로젝트로 **44건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 원본과 검증본의 `Assets/ProjectRuins` 파일 110개가 모두 같은 해시였다. [추가 테스트 4건](../Assets/ProjectRuins/Tests/Editor/IntersectionLightingTests.cs)은 두 셰이더의 임포트, 후처리 프로필, Play 모드에서 Seed 471로 재생성한 뒤의 조명과 재질 연결을 검사한다.

기본 Seed 1707에서 [시각 가이드](VISUAL_GUIDE.md)의 구도로 이전 화면과 아침 화면을 비교했다. 로컬 파일은 `Logs/P03-Street.png`, `Logs/P035-Street.png`, `Logs/P035-final.xml`이다. 캡처용 도구는 최종 테스트에서 제외했다. Windows 빌드와 GPU 프레임 시간, 메모리 사용량은 검증하지 않았다.

## Phase 04 검증 기록

2026-12-16 KST, Unity 6000.7.0f1에서 그래픽을 켠 별도 프로젝트로 **52건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 원본과 검증본의 `Assets/ProjectRuins` 파일 114개가 모두 같은 해시였다. 결과 XML은 로컬 `Logs/P04-final.xml`에 있다.

[DecayTests](../Assets/ProjectRuins/Tests/Editor/DecayTests.cs) 8건에서 기준 차량 수치, 57개 배치의 10→1000→10년 복원과 순서 독립성, 초기 손상과 연도 경계, 여섯 재질의 0~1000년 정수 연도별 범위와 단조성, Seed·ID 편차, 내구성과 녹 방지 차이, 환경 변경과 복원, 잘못된 입력 거부를 검증했다.

Inspector 슬라이더는 수동 조작하지 않았다. [실행 방법](../README.md)에 따라 차량과 상가를 선택해 수치와 단위를 확인한다. 가로수에는 슬라이더가 없어야 한다. 표면과 시계의 실시간 연동은 후속 검증 범위다.

## Phase 05 검증 기록

2026-12-16 KST, Unity 6000.7.0f1의 그래픽 활성화 배치에서 **54건 통과, 실패 0건, 건너뜀 0건**이다. 원본과 검증용 프로젝트의 `Assets/ProjectRuins` 파일 116개 해시가 일치했다. 로컬 결과는 `Logs/P05-verified.xml`에 있다.

[교차로 통합 테스트](../Assets/ProjectRuins/Tests/Editor/IntersectionLightingTests.cs)에서 57개 대상의 상태와 텍스처 값, 가로수용 0번 칸, 역재생, 재질과 텍스처 공유, Seed 변경과 비활성화 후 복원을 검증했다. 초기 검증에서 발견한 텍스처 인덱스 오차를 수정하고 전체 테스트를 다시 실행했다.

별도 캡처 도구로 Play 모드에서 [고정 구도](VISUAL_GUIDE.md)를 1920×1080으로 촬영했다. 0년과 50년은 각각 1000년을 거쳐 되돌린 PNG와 SHA-256이 일치했다. 세 시점의 해시는 서로 달랐다. 로컬 결과는 `Logs/P05-street-0.png`, `Logs/P05-street-50.png`, `Logs/P05-street-1000.png`와 `Logs/P05-compare.html`이다. 캡처 도구는 최종 테스트와 커밋에서 제외했다.

Inspector 버튼과 슬라이더의 마우스 조작, Windows 빌드와 프레임 비용은 검증하지 않았다.

## Phase 05.5 검증 기록

2026-12-16 KST, 그래픽을 켠 Unity 6000.7.0f1 배치에서 **55건 통과, 실패 0건, 건너뜀 0건**이다. 검증용 프로젝트와 원본의 `Assets/ProjectRuins` 파일 118개 해시가 일치했다. [교차로 테스트](../Assets/ProjectRuins/Tests/Editor/IntersectionLightingTests.cs)에서 두 Seed의 배수구 위치와 금속 재질, 쇼윈도·출입문·상층 유리 구분, 배수구 부식과 아스팔트 상태 분리를 확인했다.

`6492c51`과 개선본에서 [네 구도](VISUAL_GUIDE.md)의 1080p 이미지를 촬영했다. 0·50·1000년은 구도마다 서로 달랐다. 0년으로 돌아온 이미지는 두 버전의 네 구도에서 각각 처음 찍은 PNG와 SHA-256이 일치했다. [프레임 간격과 할당량](PERFORMANCE.md)을 별도로 기록했다.

로컬 결과는 `Logs/P055-final.xml`, `Logs/P055-compare.html`과 같은 폴더의 `P055-base-*.png`, `P055-street-*.png`다. 캡처 도구는 검증본에서만 사용하고 최종 테스트 전에 제외했다. 비교 화면의 선택 동작과 24개 파일 연결은 스크립트로 검사했다. 브라우저 수동 조작과 Windows 빌드는 확인하지 않았다.

## Phase 06 검증 기록

2026-12-17 KST, Unity 6000.7.0f1 그래픽 활성화 배치에서 두 번 각각 **62건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 검증 복사본의 첫 실행은 로컬 Seed 1713 씬을 사용했고 원본과 프로젝트 파일 129개 해시가 일치했다. 두 번째 실행은 복사본에서만 기준 커밋 `78cf2db`의 Seed 1707 씬으로 교체했다. 결과 XML은 로컬 `Logs/P06-verified.xml`, `Logs/P06-default.xml`이다.

[VegetationTests](../Assets/ProjectRuins/Tests/Editor/VegetationTests.cs)에서 Seed 경계, 후보 키와 순서 독립성, 위치·성장 범위, 기후 반응과 덩굴 연결, 실제 카메라에서 인스턴싱 지원과 제출 수, 거리별 메시 선택, 재생성 및 시간 복원을 확인했다. 기존 씬 테스트는 저장한 Seed에 대응하는 전체 배치를 대조한다.

별도 촬영에서 1713의 전경·상가·횡단보도와 1707의 전경 모두 1000년에서 되돌린 25년과 0년 PNG의 SHA-256이 원래와 일치했다. 1713의 전경 50년에서 습도와 강수를 함께 바꾼 결과는 다음과 같다.

| 환경 | 풀 포기 | 덩굴 구간 | 새 나무 |
| --- | ---: | ---: | ---: |
| 건조 0.08 | 543 | 206 | 1 |
| 기본 0.5 | 3160 | 2006 | 11 |
| 습윤 0.95 | 5080 | 4037 | 26 |

기본 환경 복원 후 PNG도 원래 기본 환경과 일치했다. `Logs/P06-compare.html`은 로컬 `P06-final-*.png`를 사용한다. 선택 로직과 27개 이미지 참조를 스크립트로 검증했다. 캡처 도구는 검증 복사본에서만 실행했다. Inspector와 브라우저의 수동 조작, Windows 빌드 및 GPU 프레임 시간은 검증하지 않았다.

## Phase 07 검증 기록

2026-12-17 KST, Unity 6000.7.0f1 그래픽 활성화 배치에서 로컬 Seed 1713과 기준 커밋 2b2474c의 Seed 1707 씬으로 각각 **67건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 첫 실행의 ProjectRuins 파일 135개는 원본과 해시가 일치했다. 두 번째 실행에서는 복사본의 씬만 바꿨다. 결과는 로컬 Logs/P07-verified.xml, Logs/P07-default.xml에 있다.

- StructureTests에서 건물 8동의 네 전환점 직전·경계·직후와 역탐색을 검사했다. 같은 단계의 메시 재사용, MeshCollider와 표시 메시의 동일성, 무너진 쪽의 충돌 높이 감소와 복원, 지지벽이 사라진 덩굴 제거 및 재생성도 확인했다.
- Seed 1713의 100년에는 덩굴 2124구간, 1000년에는 0구간이었다. 전경·상가 눈높이·모퉁이 상가에서 1000년을 거쳐 100년과 0년으로 복귀한 PNG 6개가 각 기준 파일과 SHA-256까지 일치했다. 0년 전경과 상가 눈높이는 Phase 06 캡처와도 일치했다.
- 검증 복사본에서만 촬영했다. 로컬 Logs/P07-compare.html의 선택 로직과 24개 이미지 경로를 스크립트로 검사했다. 브라우저와 Inspector 직접 조작, Windows 빌드, GPU 성능은 확인하지 않았다. StreetSurface 셰이더의 기존 Surface 열거형 Inspector 표시 경고가 남아 있다.

## Phase 07.5 검증 기록

2026-12-17 KST, Unity 6000.7.0f1 그래픽 활성화 배치에서 로컬 Seed 1713과 기준 커밋 54266fe의 Seed 1707 씬으로 각각 **70건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 첫 실행 때 ProjectRuins 파일 139개의 해시가 원본과 일치했다. 결과는 로컬 Logs/P075-verify.xml과 Logs/P075-default.xml에 있다.

- StreetDetailTests는 덩굴 줄기의 창 사이 벽 기준 편차, 32개 수관의 높이 차이, 양면 잎 재질과 재생성 정점 일치, 연도별 건물 경계와 폐허 바닥 접촉면을 검사한다. StreetFinish 열거형으로 표면 종류를 연결한 뒤 기존 Inspector 열거형 경고는 최종 로그에 나타나지 않았다.
- 가로수 앞·모퉁이 상가·상가 눈높이·전경의 0·25·100·1000년을 비교했다. 개선 전후 각각 네 구도 모두 1000년을 거쳐 복귀한 0년 이미지가 최초 0년과 SHA-256까지 일치했다. 100년의 덩굴 구간은 경로 변경으로 2124개에서 2079개가 됐다.
- 검증 복사본에서 촬영했다. 로컬 Logs/P075-compare.html의 선택 로직과 이미지 32개 경로를 스크립트로 확인했다. [프레임 간격과 메모리](PERFORMANCE.md)는 Editor 측정치다. 브라우저와 Inspector 직접 조작, Windows 빌드와 개별 잎 전체의 관통 여부는 확인하지 않았다.

## Phase 08 검증 기록

2026-12-17 KST, Unity 6000.7.0f1 그래픽 활성화 배치에서 Seed 1713과 기준 커밋 7e88fcd의 Seed 1707 씬으로 각각 **74건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 첫 검증 복사본의 ProjectRuins 파일 143개는 원본과 해시가 일치했다. 결과는 로컬 Logs/P08-verify.xml, Logs/P08-default.xml에 있다.

[ClimateTests](../Assets/ProjectRuins/Tests/Editor/ClimateTests.cs)는 프리셋과 온대 기준 배율, 4개 입력의 극단값 16가지 조합에서 손상 순서와 경계, 정지 상태에서 같은 연도의 표면 텍스처·금속 부속·유리·식생·메시와 콜라이더, 기후 복원·역탐색·재생성을 확인한다.

Seed 1713, 50년, 기존 아침 조명과 1920×1080에서 캡처한 값이다. 잡초·덩굴·새 나무는 월드 전체 렌더링 후보 수, 부분 붕괴는 총 8동 중 집계다. 부식도는 E-inner-car 대표 재질의 창작 지표다.

| 기후 | 잡초 | 덩굴 구간 | 새 나무 | 부분 붕괴 | E-corner 붕괴 연도 | 차량 부식도 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 온대 | 3160 | 1910 | 11 | 2 | 58 | 54.51% |
| 건조 | 344 | 110 | 1 | 0 | 83 | 14.04% |
| 고온다습 | 4490 | 2767 | 16 | 6 | 42 | 81.85% |
| 한랭 | 1142 | 656 | 2 | 0 | 71 | 35.31% |
| 강풍 해안 | 4537 | 2803 | 16 | 6 | 40 | 75.26% |

전경·모퉁이 상가·가로수 앞·상가 눈높이 네 구도에서 위 순서로 기후를 바꾸고 온대로 돌아간 PNG가 각 최초 온대 컷과 SHA-256까지 일치했다. 촬영 도구는 복사본에만 두었다. 로컬 Logs/P08-compare.html의 선택 로직과 이미지 20개 경로는 스크립트로 검증했다. 브라우저와 Inspector 버튼 직접 조작, Windows 빌드와 성능 측정은 실행하지 않았다.

## Phase 09 검증 기록

2026-12-17 KST, Unity 6000.7.0f1 그래픽 활성화 배치에서 로컬 Seed 1713과 기준 커밋 bc6363b의 Seed 1707 씬으로 각각 **77건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 첫 복사본의 ProjectRuins 파일 154개가 원본과 해시까지 일치했다. 결과는 로컬 Logs/P09-complete.xml과 Logs/P09-default.xml에 있다.

- [IntersectionHudTests](../Assets/ProjectRuins/Tests/Editor/IntersectionHudTests.cs)에서 버튼 제출과 슬라이더 입력, 재생·정지와 역방향 배속, 0·1000년 경계, 초기 비교 전후의 시간과 재생 상태, 시점 네 곳과 복원, 기후·Seed 변경을 검증했다. 기후와 연도 변경 후 네 지표를 식생 후보와 개별 WorldSite 상태에서 따로 집계해 대조했다.
- 포커스가 없는 배치 Editor에서 가상 H 입력이 게임에 전달되지 않았다. 키보드 테스트 동안만 입력 전달 및 백그라운드 설정을 변경한 뒤 finally에서 복원했다. 가상 H와 Esc로 UI를 숨기고 복귀하는 동안 시간이 진행됐다.
- 1920×1080 RenderTexture에서 초기 한글 렌더링 문제가 확인돼 Windows 맑은 고딕 SDF와 Standard 텍스트 생성기를 적용했다. 최종 기후·시점·비교 화면에서 한글과 버튼 배치를 확인했다. Seed 1713, 50년, 고온다습에서 식생 60%(7273/12092), 노후화 54%, 금속 부식 84%, 붕괴 6/8이 표시됐다. UI를 숨긴 모퉁이 상가 PNG는 같은 조건의 Phase 08 원본과 SHA-256이 일치했다.
- 캡처 도구는 검증 복사본에만 두었다. 로컬 Logs/P09-gallery.html의 화면 선택 로직과 PNG 8개 경로를 확인했다. 브라우저 직접 조작, 실제 마우스와 물리 키보드, Windows 빌드 및 성능은 검증하지 않았다.

## Phase 10 검증 기록

2026-12-17 KST, Unity 6000.7.0f1 그래픽 활성화 배치로 별도 복사본에서 검증했다. 로컬 Seed 1713과 기준 커밋 580f223의 Seed 1707 씬에서 각각 **83건 통과, 실패 0건, 건너뜀 0건**이다. 로컬 씬 검사 후 ProjectRuins 파일 163개의 해시를 원본과 대조했다. 결과는 Logs/P10-checked.xml과 Logs/P10-baseline.xml에 있다.

- [CinematicTests](../Assets/ProjectRuins/Tests/Editor/CinematicTests.cs)는 세 경로의 정방향과 역방향 300프레임, 고정 자세와 시간 경계, 드론 수평 이동과 자유 이동 범위를 검증한다. IntersectionHudTests에서는 시점 선택, 초기 비교 중 촬영 잠금, 느린 프레임에서 첫 장면과 마지막 장면 표시, 재생 상태 복귀, 미리보기 중 UI 숨김과 가상 Esc 취소를 검사한다.
- 복사본의 임시 테스트에서 Play 모드의 타임랩스 버튼을 호출했다. Seed 1713, 온대, 0 → 1000년, 10초로 거리 진입을 두 번 저장했다. 두 frames.csv의 300개 연도·위치·회전·화각·RGBA 해시와 두 MP4의 SHA-256이 각각 일치했다. 이 결과는 같은 장비와 설정에서 비교한 기록이다.
- Unity VideoPlayer로 거리 진입과 공중 선회 MP4를 다시 열어 1920×1080, 30 fps, 300프레임을 확인했다. 중간 장면에서 UI가 보이지 않고 영상 방향이 정상임을 확인했다. 거리 진입은 끝부분에 구역 경계가 보여 폐허를 향해 더 깊이 내려다보도록 조정했다.
- 물리 키보드와 마우스 조작, Windows 빌드, 다른 GPU에서의 재현성, 성능 측정은 실행하지 않았다. 자유 이동은 지형과 건물 충돌을 처리하지 않는다.

## Phase 11 자체 제작 거리 시설물 검증

2026-12-17 KST, Unity 6000.7.0f1 그래픽 배치에서 Seed 1713과 2e646f9의 기본 씬 Seed 1707로 각각 **89건 통과, 실패 0건, 건너뜀 0건**을 확인했다. 검증 복사본의 ProjectRuins 파일 239개는 로컬 씬 테스트 후 원본과 해시가 일치했다. 결과는 Logs/P11-verified.xml과 Logs/P11-baseline.xml에 있다.

- 등록 카드 6개(제작 5종과 MetricCase) 오류 0건. [FurnitureTests](../Assets/ProjectRuins/Tests/Editor/FurnitureTests.cs)로 배치 32개, 지면 접촉, UV 면적, 근경·원경 삼각형 수와 상태 슬롯, 신호 방향, 정류장 유리 노후화와 50→1000→50년 복원을 검증했다.
- PC 품질, 기존 아침 조명과 온대, Seed 1713, 노후화 v1, 1920×1080, 0·50년을 동일 구도에서 촬영했다. 전경은 기본 카메라, 나머지는 수직 화각 43°로 정류장 (18,1.68,5)→(24,1.48,10), 벤치 (6.8,1.3,13.7)→(10,0.69,15), 신호등 (15,2.8,6)→(9,3.9,9), 쓰레기통 (30,1.5,6)→(27.4,1,9)을 사용했다. 07번 표지 상단이 가려져 13cm 내리고 재확인했다. 비교 페이지와 PNG 20개는 로컬 Logs/P11-compare.html 옆에 있다.
- 50년 전경의 Editor 프레임 간격 중앙값은 교체 전 7.70ms, 후 7.72ms다. 정류장은 4.58→5.24ms, 벤치는 5.02→7.83ms다. 각 13회 측정했다. 전경의 Unity 전체 할당량은 726→646MiB였다. 최초 임포트와 재실행의 캐시가 다르고 Editor 전체가 포함되므로 시설물만의 비용이나 빌드 성능으로 해석하지 않는다.
- 외부 모델은 승인 대기 중이다. 이동 중 LOD 전환의 육안 검수와 Windows 빌드, 정식 Profiler 측정은 남아 있다.

## Phase 11.1 동쪽 상가 붕괴 검증

2026-12-17 KST, Unity 6000.7.0f1 그래픽 배치의 별도 복사본에서 검증했다. 초기 구도로 로컬 Seed 1716과 기준 커밋 eb9247e의 Seed 1707 씬 각각 95건이 통과했다. 오른쪽 붕괴를 가리던 가로수를 피해 카메라를 옮기고 HUD 테스트를 추가했다. 최종 로컬 씬에서 **프로젝트 테스트 96건과 임시 촬영 테스트 1건 통과, 실패·건너뜀 0건**이다. ProjectRuins 원본 파일 245개와 복사본의 해시를 대조했다. 결과는 Logs/C11-release.xml에 있다.

- [CollapseTests](../Assets/ProjectRuins/Tests/Editor/CollapseTests.cs)는 낙하 순서와 입력 경계, 네 Seed와 기후 프리셋 다섯 개의 정방향·역방향·왕복 표본, 연도·기후 복원 후 메시와 자세, HUD 경로 전환과 미리보기를 검사한다.
- 임시 테스트에서 타임랩스 버튼을 조작해 온대, 상가 붕괴, 붕괴 후 복원, 10초로 두 번 촬영했다. Seed 1716은 45→53→45년, Seed 1707은 72→80→72년이다. 각 1920×1080 30fps MP4의 frames.csv에서 i와 299−i의 연도·위치·회전·화각·인코딩 전 RGBA 해시가 150쌍 모두 일치했다. 촬영 뒤 50년으로 복귀했다.
- 기존 CinematicCamera.OpenWriter의 Unity 수명 관리 경고 UAL0010·UAL0013은 변경 전에도 발생했다. 다른 기기, Windows 빌드와 성능은 검증하지 않았다. 움직이는 조각과 잔해의 겹침은 허용하며 실제 충돌을 계산하지 않는다.

## Phase 11.2 첫 차량 검증

2026-12-17 Unity 6000.7.0f1 별도 복사본에서 ProjectRuins.Tests 99건이 모두 통과했다. 원본과 복사본의 Assets/ProjectRuins 파일 269개 해시가 일치했다. 등록 정보와 배치 한도, 건물 구역 누락, 차량의 두 LOD와 PBR 맵, 8대의 진행 방향과 재질 공유, 노후도 슬롯과 50→1000→50년 복원을 확인했다.

Seed 1716에서 교체 전후 1920×1080 화면을 기록했다. 동쪽 안쪽 차량의 정면 구도에서 0년과 50년의 차체 부식을 비교했다. 옆창은 열려 있고 헤드램프에 일부 녹이 묻어 보인다. 실측 성능, Windows 빌드, 배포 권한 증빙, H3.5 동일 프롬프트 비교는 미확인이다.

## Phase 11.2 SUV 추가 검증

2026-12-17 Unity 6000.7.0f1 별도 복사본에서 ProjectRuins.Tests 100건이 모두 통과했다. Assets/ProjectRuins의 파일 288개가 원본과 일치했다. 각 도로에 차종별 1대씩 총 8대, 재질 2개, 두 LOD의 PBR 텍스처와 진행 방향, 노후도 맵 공유 및 시간 복원을 확인했다.

Seed 1716의 동쪽 안쪽 SUV를 1920×1080으로 촬영했다. 두 LOD 모두 법선을 65도 기준으로 다시 계산해 옆유리의 각진 반사를 줄였다. 0년과 50년에는 지붕과 문 부식이 달라진다. 그릴과 후면에 생성된 문양이 남아 있다. Windows 빌드와 실측 성능, 모델 공개 상태와 배포 권한 증빙은 미확인이다.

## Phase 11.2 동쪽 상가 매장과 외관 (이전 시안)

2026-12-17 Unity 6000.7.0f1 별도 복사본에서 ProjectRuins.Tests 101건이 모두 통과했다. Assets/ProjectRuins의 290개 파일이 원본과 일치했다. 동쪽 상가 3·4·5층에서 손상 단계별 투명 유리 20→16→12→8→0장, 0년 복원 시 메시와 콜라이더 일치, 정점 수 65,535 미만을 확인했다.

Seed 1716, 1920×1080에서 변경 전후 같은 구도로 0년과 50년, 붕괴 시작 1년 뒤를 기록했다. 1층 양면의 한글 간판, 유리 너머 집기, 차양과 상층 외벽을 확인했다. 실내는 외부 관찰용이며 간판과 옥상 설비의 독립 낙하 연출, Windows 빌드, 실측 성능은 이번 검증 범위에 포함되지 않는다.

## Phase 11.2 동쪽 9층 업무 빌딩 (이전 시안)

2026-12-17 Unity 6000.7.0f1 복사본에서 프로젝트 테스트 102개와 임시 촬영 검사 1개가 통과했다. 원본 Assets/ProjectRuins 파일 290개의 해시가 복사본과 일치했다. 위의 커피점·서점·국수집 기록은 커밋 `bdc56ba` 당시의 결과다.

배치 v2에서 E-corner는 9층이다. Seed 1700~1749에서 수직 화각 57°, 16:9 붕괴 구도의 정면 하단과 옥상 난간, 옥탑 기준점이 화면 안에 있는지 검사했다. 양쪽 붕괴 방향에서 로비의 통유리 20→16→12→8→0장과 복원, 상층부의 시점 이동 및 기후 변경, 충돌 메시 일치를 검증했다. Seed 1716의 전경과 로비, 붕괴 타임랩스 도중과 마지막 프레임을 1920×1080으로 기록했다. Windows 빌드와 성능 측정은 진행하지 않았다.

## Phase 11.2 기존 건물 복원 (중간 시안)

커밋 `e074c3f`와 Assets, Packages, ProjectSettings를 비교했다. 기존 사용자 변경이 있는 LastIntersection.unity 외에는 차이가 없고 해당 씬의 복원 전후 SHA-256도 일치했다. 네 상가가 다시 같은 1층 쇼윈도와 간판 생성 규칙을 사용한다. 복원 기준 버전의 Unity 테스트 100건 통과 기록과 Seed 1716의 동쪽 4층 상가 촬영 기록을 확인했다. 이번 복원에서 Unity 테스트는 다시 실행하지 않았다.

## Phase 11.2 네 상가의 Phase 05 외형 복원

2026-12-17 Unity 6000.7.0f1 복사본에서 프로젝트 테스트 100건과 임시 비교·촬영 2건을 모두 통과했다. 프로젝트의 Assets/ProjectRuins 파일 288개가 검증본과 일치했다.

Seed 1707·1713·1716·471에서 상가 네 동의 초기 형상을 `6492c51`의 건물 생성 코드와 대조했다. 정점 위치, 삼각형 인덱스와 재질별 배치가 일치했다. 아파트 네 동은 다섯 손상 단계에서 변경 직전 `0d365fa`와 일치했다. 현재 셰이더와 노후화·붕괴 규칙은 유지했다. Seed 1716에서 네 방향을 1920×1080으로 촬영했고 0→100→0년 전후 교차로 전경 PNG의 SHA-256이 같았다. Windows 빌드는 실행하지 않았다.

## Phase 11.2 건물 구획과 가로수 LOD

2026-12-17 Unity 6000.7.0f1 복사본에서 프로젝트 테스트 100건과 임시 촬영 1건이 모두 통과했다. 촬영 코드를 제외한 Assets/ProjectRuins 파일 288개가 원본과 일치했다.

- 가로수 32그루의 근거리 높이가 서로 다르고 원거리 정점 수는 각각 근거리의 절반 미만이다. Seed 재생성 후 첫 나무의 정점이 동일했다.
- 건물 8동을 0 → 15 → 25 → 35 → 100 → 1000 → 0년으로 탐색했다. 붕괴 전 두 LOD의 구획 목록, 삼각형 경계와 노후화 슬롯, 붕괴 후 공통 메시와 복원 시 참조를 검사했다. 이번에 본체를 분할해 이전 복원 시점과 정점 배열은 다르다.
- Seed 1716에서 1920×1080으로 가로수 두 단계와 옥상, 상가 손상 과정을 촬영했다. 근접 화면에서 발견한 줄기 마디 틈은 단면을 맞춘 뒤 재촬영해 확인했다. 이동 중 LOD 전환, Windows 빌드와 실제 성능은 별도 확인 대상이다.

## Phase 11.3 제작 건물 붕괴

2026-12-17 Unity 6000.7.0f1 별도 복사본에서 프로젝트 테스트 101건과 촬영 검증 1건이 모두 통과했다. 임시 촬영 도구를 제외하고 Assets/ProjectRuins 파일 288개의 SHA-256이 원본과 일치했다.

- Seed 1707·1713·1716·−1의 기후 프리셋별 8동에 대해 300프레임 정방향·역방향과 왕복 시점, 카메라 표본을 대조했다.
- Seed 1716의 8동에서 붕괴 직전과 시작 시 유리 인덱스 수, 이동 부품 수와 노후화 슬롯, 잔해 구획 경계와 바닥 높이, 폐허 전환과 중간 연도 복원을 검사했다. HUD에서 서쪽 아파트를 선택해 기후별 시작 연도를 확인했다.
- 동·남쪽 상가와 동·서쪽 아파트를 각 4시점에서 촬영했다. 서쪽 아파트 95→103→95년 MP4(1920×1080, 30fps, 10초)의 frames.csv에서 대칭인 150쌍의 연도·카메라·화각·인코딩 전 RGBA 해시가 모두 일치했다.
- 높은 아파트 구도에서 화면 하단에 보이는 지면 경계와 빈 원경은 Phase 11.5에서 보완한다. Windows 빌드와 하드웨어 성능 측정은 실행하지 않았다.

## Phase 11.3 붕괴 연출 보완 v2

2026-12-17 Unity 6000.7.0f1 복사본에서 프로젝트 테스트 102건과 임시 촬영 검증 1건을 통과했다. Assets/ProjectRuins 파일 288개의 SHA-256이 원본과 일치했다.

- 8동의 깊이별 낙하 시차, 아래층부터의 안착 순서, 창호 수와 부품 크기 유지, 잔해의 구획 경계와 층별 높이, 복원 시 위치·회전을 검사했다.
- Seed 1716의 동·남쪽 상가와 동·서쪽 아파트를 각 8시점에서 촬영했다. 첫 촬영에서 보인 계단 모양의 지붕과 규칙적인 잔해는 전파 시차와 파단면을 수정해 재촬영했다.
- 서쪽 아파트의 95→103→95년 왕복 MP4를 동일 구도와 1920×1080, 30fps, 10초로 다시 생성했다. 대칭 프레임 150쌍의 연도, 카메라, 화각과 인코딩 전 화면 해시가 일치했다. 동적 충돌, 분진 효과, Windows 빌드와 실기 성능은 이번 검증 범위에서 제외했다.

## Phase 11.3 붕괴 연출 보완 v3

2026-12-17 Unity 6000.7.0f1 복사본에서 프로젝트 테스트 104건과 임시 촬영 검증 1건을 통과했다. 임시 도구를 제외한 Assets/ProjectRuins 파일 292개의 SHA-256이 원본과 일치했다.

- 층별 감속과 충격 시점, 새 잔해의 안착, 충격 셰이더의 컴파일과 표시 기간, 역탐색 시 경과 시간과 위치 복원을 검사했다.
- Seed 1716 서쪽 아파트를 1920×1080, 30fps로 촬영했다. 95→103→95년 기본 구도 10초에서 150쌍의 대칭 프레임은 연도·카메라·화각·인코딩 전 RGBA 해시가 모두 일치했다. 별도 촬영용 낮은 구도에서는 95→103년 6초, 180프레임을 기록했다.
- 첫 촬영에서 먼지가 일렬로 뭉친 부분을 확인하고 농도와 흩어지는 방향을 조정해 재촬영했다. 주변 사물의 충격 반응, Windows 빌드, 성능 측정은 미실행이다.

## 지역 연결 검증 계획

아래 항목은 [도시 연결 설계](CITY_PLAN.md)의 향후 인수 조건이다. 현재 EP.01 테스트와 구분한다.

| 단계 | 검증 시나리오와 통과 기준 |
| --- | --- |
| 11.6 | 북쪽 임시 도로를 왕복한다. 이동·회전한 지역에서도 노면·차선·인도와 충돌체가 맞고 중복 도로나 원경이 보이지 않는다. 의도적으로 어긋난 접속점과 중복 ID는 검증 과정에서 검출한다. |
| 11.6 | Seed 1707과 1716에서 단독 실행과 시험 연결의 배치 ID·식생·붕괴 시점·고정 구도를 비교한다. 지역을 추가해도 재생 속도가 바뀌지 않고 입력과 HUD가 한 번씩만 동작한다. |
| EP.02 | 교차로를 벗어나 해제한 뒤 주택가에서 연도와 기후를 변경한다. 돌아와서 같은 조건으로 직접 실행한 교차로와 비교한다. 0→100→1000→0년과 로딩 중 역재생을 포함한다. |
| EP.03~07 | 새 연결을 양방향으로 통과하고 로드 순서를 바꾼다. 경계에서 반복 왕복하거나 이웃 로드가 지연돼도 빈 공간, 중복 렌더링, 해제 후 이벤트 누적이 없어야 한다. |
| EP.08 | 일곱 지역 전부에 도달하고 여섯 연결 구간을 양방향으로 검증한다. 지상 이동과 드론·타임랩스 경로에서 누락 프레임과 경계 전환을 점검한다. Windows 오프라인 재실행과 HDD 로드 지연, 프레임 시간, RAM·VRAM 사용량을 [성능 계획](PERFORMANCE.md)에 따라 기록한다. |

## 이후 단계의 검증

| 도입 단계 | 필수 시나리오 |
| --- | --- |
| 11~13 | 실제 모델 참조와 권리 기록, [Profiler 측정](PERFORMANCE.md), Windows 빌드·오프라인 실행·재실행, 촬영물 검수 |

그래픽 개선 단계의 전후 비교는 [로드맵](ROADMAP.md)의 11.5 기준을 따른다. 후속 검증은 아직 실행하지 않았다.
