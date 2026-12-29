# PROJECT RUINS 실행과 조작

[프로젝트 소개](../README.md) · [시각 비교 구도](VISUAL_GUIDE.md) · [검증 기록](TEST_PLAN.md)

[EP.02 주택가 v0.3.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.3.0)과 [EP.01 교차로 v0.2.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.2.0)은 Unity 설치 없이 각각 실행할 수 있다. 두 ZIP은 실행 파일 이름이 같으므로 다른 폴더에 푼다. 소스에서 직접 실행할 때는 Git LFS로 차량 FBX를 먼저 받는다.

## EP.01 — The Last Intersection

**Windows에서 실행하려면** `ProjectRuins-EP01-Windows-x64.zip`의 압축을 모두 풀고 `ProjectRuins.exe`를 실행한다. 0년에서 **10× → 재생**을 누르거나 **타임랩스 → 거리 진입 → 30초 → 미리보기**를 선택한다. [조작 안내](EP01-Windows.txt)와 [최종 영상 촬영표](EP01_RELEASE.md)를 참고한다.

[내부 QA용 Windows 빌드](PERFORMANCE.md)를 만들었다면 `Builds/QA/ProjectRuinsQA.exe`를 인자 없이 실행해 직접 플레이할 수 있다. 실행 파일과 같은 폴더의 데이터와 DLL을 함께 유지한다. 자동 측정은 `-ruinsBenchmark`를 붙여 실행한다.

1. Unity 6000.7.0f1에서 **Tools → Project Ruins → Open or Create Last Intersection**을 선택하거나 [LastIntersection.unity](../Assets/ProjectRuins/Scenes/LastIntersection.unity)를 연다.
2. **Game** 뷰를 16:9로 설정하면 고정 카메라로 교차로가 보인다. **Scene** 뷰에서는 위에서 내려다보거나 거리 가까이 이동할 수 있다. 편집 모드에서도 생성된다.
3. Hierarchy에서 **The Last Intersection**을 선택한다. Inspector의 **World Seed**에 `471`을 입력하고 Enter를 누른다. **Next Seed**는 다음 값으로 이동한다. **Regenerate**는 같은 값으로 다시 만든다.
4. **Reset to 1707**로 기본 배치를 복원한다. 다른 배치를 유지하려면 편집 모드에서 Seed를 변경하고 씬을 저장한다. 생성된 자식의 개별 편집은 재생성할 때 사라진다.
5. **EP.01** 아래의 항목을 선택하면 Inspector에서 ID, 종류, 위치, 배치 크기와 회전을 볼 수 있다.

88 × 88m 안에 상가 4동, 아파트 4동, 차 8대, 신호등 4개, 가로등 16개, 정류장 2곳, 독립 벤치 6개, 쓰레기통 4개, 초기 가로수 32그루가 있다. 도로·횡단보도·인도와 주요 소품의 자리는 고정된다. 건물 위치와 층수, 차량·나무 위치, 색상은 Seed에 따라 달라진다. 신호등·가로등·정류장·벤치·쓰레기통 32곳은 자체 제작 프리팹을 사용한다. 차량은 해치백 4대와 SUV 4대다. 동서 도로의 안쪽과 남북 도로의 바깥쪽에 SUV가 있고 나머지는 해치백이다. 차량은 움직이지 않는다. 상가 네 동은 Phase 05의 3~5층 외형과 글자 없는 색 띠를 사용한다. 건물 8동과 초기 가로수 32그루는 Seed에 맞춰 직접 생성한다. **시점 → 가로수**에서 잎과 뿌리 보호판을, **드론**에서 옥상 설비를 살펴볼 수 있다.

### 거리 시설물 확인

**시점 → 자유 이동**에서 동쪽 상가 앞으로 이동하면 07번 정류장이 보인다. **H**로 UI를 숨기거나 **타임랩스 → 구도 고정**으로 변화를 촬영한다. 이미 열려 있던 씬에서 이전 형상이 보이면 Play를 종료하고 The Last Intersection의 **Regenerate**를 누른다. 개별 시설물의 Inspector에서 제작용 여부를 확인한다. [제작 규격과 등록 카드](ASSET_GUIDE.md)를 참고한다.

기본 Seed `1707`에서 Game 뷰를 1920×1080으로 맞추면 아침 햇빛과 도로 반사, 창호와 보도블록을 같은 구도로 비교할 수 있다. 동쪽 정류장 앞 차량과 상가 유리를 눈높이로 확인하고 **타임랩스 → 거리 진입**에서 가로수와 도로 끝을 살펴본다. 기본 실행에서는 88m 구역 밖의 도로와 건물이 촬영용 배경이다. [조명과 재질 설정](VISUAL_GUIDE.md)은 교차로 씬에만 적용한다.

### Game 뷰에서 교차로 조작하기

Last Intersection 씬을 열고 **Play**를 누른 다음 **Game** 뷰를 클릭한다. 16:9, 1920×1080을 권장한다. 시작할 때 0년에서 멈춰 있다. Windows에 설치된 맑은 고딕을 사용한다.

| 조작 | 동작 |
| --- | --- |
| 아래쪽 연도 버튼·슬라이더 | 0~1000년에서 정수 연도로 이동하고 멈춘다. YEAR는 경과한 연수를 표시한다. |
| 정방향 / 역방향, 재생 / 일시정지 | 방향 버튼을 눌러 전환한다. 끝에 도착하면 반대 방향을 선택해 다시 재생한다. |
| 1×, 5×, 10×, 25×, 100× | 실제 1초에 진행하는 연수다. |
| 기후 | 온대·건조·고온다습·한랭·강풍 해안을 선택하거나 네 슬라이더를 조절한다. 연도 고정 비교는 먼저 일시정지한다. |
| 시점 | 교차로·가로수·모퉁이 상가·횡단보도·자유 이동·드론·북쪽 주택가를 선택한다. Windows v0.2.0에서는 마지막 항목이 북쪽 연결 시험이다. |
| 타임랩스 | 경로와 시간 범위, 길이를 선택해 미리 보거나 Editor에서 MP4로 저장한다. |
| 0년 비교 | 현재 연도와 재생 상태를 기억하고 초기 모습을 보여 준다. 비교 종료를 누르면 복귀한다. |
| UI 숨김 또는 H | 시간 진행을 유지한 채 UI를 숨긴다. Game 뷰에 포커스를 둔 채 H 또는 Esc로 복원한다. |
| 지표 기준 | 식생·노후화·부식·붕괴의 집계 대상을 확인한다. 열린 메뉴는 같은 버튼 또는 Esc로 닫는다. |

식생은 전체 잡초·덩굴 구간·새 나무 후보 중 표시 가능한 비율이다. 가로수와 지표면 피복 면적은 집계하지 않는다. 노후화는 대표 재질 57개의 평균, 부식은 그중 금속 34개의 평균이다. 붕괴는 부분 붕괴 또는 폐허인 건물 수를 전체 8동과 함께 표시한다.

## EP.02 — Silent Neighborhood

[주택가 전용 Windows ZIP](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Windows-x64.zip)을 모두 압축 해제한 뒤 **ProjectRuins.exe**를 실행한다. [Windows 조작표](EP02-Windows.txt)도 함께 들어 있다. [비교 자료 ZIP](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Media.zip)을 풀고 `EP02/Compare.html`을 열면 주택가의 시간과 기후에 따른 차이를 볼 수 있다. 교차로 왕복은 두 지역이 연결된 Unity 프로젝트에서 지원한다.

### 주택가에서 시작하기

1. **Tools → Project Ruins → Open or Create Silent Neighborhood**로 [독립 씬](../Assets/ProjectRuins/Scenes/SilentNeighborhood.unity)을 연다. **Silent Neighborhood**의 Inspector에서 도시 Seed와 연도를 조절할 수 있다.
2. **Play** 후 Game 뷰를 클릭한다. 우클릭 드래그로 시선을 돌리고 **WASD**로 이동한다. **Q/E**로 내려가거나 올라가며 **Shift**로 가속한다.
3. **Space**로 재생·일시정지(기본 25배속), **R**로 방향 전환, **Home**으로 0년에 정지한다. **1** 온대, **2** 건조, **3** 고온다습을 선택해 같은 연도의 식생을 비교한다. 첫 버전의 카메라는 벽을 통과할 수 있다.
4. 하단의 연도 막대를 끌거나 연도 버튼을 눌러 시간을 멈추고 원하는 시점으로 이동한다. **1×, 10×, 25×, 100×**로 속도를 고른다. **H**로 조작 화면을 숨기거나 다시 표시한다.
5. 상단 **거리 · 현관 · 지붕 · 마당**으로 시점을 바꾼다. **가로 30초** 또는 **세로 15초**를 누르면 현재 기후에서 0년부터 1,000년까지 재생한다. 끝까지 보거나 **Esc**로 중단하면 시작 전 시점, 연도와 재생 상태로 돌아온다.

### 주택가 촬영과 Windows 빌드

[촬영 경로](../Assets/ProjectRuins/Scripts/Camera/NeighborhoodShot.cs)는 같은 거리에서 시작하고 끝난다. 가로 기준 첫 5초는 거리 진입, 5~10초는 마당, 10~16초는 현관, 16~23초는 지붕, 마지막 7초는 숲으로 변한 거리다. 세로는 각 구간을 절반으로 줄이고 화각을 넓힌다. 미리보기에서는 현재 기후에 맞춘 바람과 빗소리가 재생된다.

Windows 실행판은 주택가 한 씬과 실시간 미리보기를 담는다. 파일로 저장할 때는 Unity Editor 배치에서 기본 Seed 1707, 온대로 촬영한다. 프로젝트를 닫고 루트에서 PowerShell 7.2 이상으로 다음 명령을 실행한다. 기존 빌드와 ZIP이 있으면 별도로 보관한다.

```powershell
$ErrorActionPreference = 'Stop'
$unity = 'D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe'
$logs = New-Item -ItemType Directory -Path Logs -Force
function Invoke-NeighborhoodEditor([string]$method, [string]$name, [switch]$Quit) {
    if (Test-Path Temp/UnityLockfile) { throw 'Check Unity before running another editor.' }
    $log = Join-Path $logs.FullName "$name.log"
    $argsList = "-batchmode -projectPath `"$PWD`" -executeMethod ProjectRuins.Editor.$method -logFile `"$log`""
    if ($Quit) { $argsList += ' -quit' }
    $process = Start-Process $unity -ArgumentList $argsList -WindowStyle Hidden -Wait -PassThru
    if ($process.ExitCode -ne 0) { throw "Check $log" }
}
Invoke-NeighborhoodEditor IntersectionRelease.BuildNeighborhood EP02-build -Quit
./tools/Package-EP01.ps1 -Episode EP02
./tools/Test-EP01.ps1 -Episode EP02
Invoke-NeighborhoodEditor EpisodeMedia.CaptureNeighborhood EP02-render
$take = Select-String -LiteralPath Logs/EP02-render.log -Pattern '^\[EP02\] Media complete (.+)

기본 Seed `1707`에서 **Silent Neighborhood**의 Inspector를 열고 **World Year**를 바꾼다. **정원 확산**에는 새로 자란 풀 무더기, 덩굴 구간, 나무의 수가 표시된다. 처음부터 심겨 있던 정원 나무 8그루는 집계에서 제외한다.

- 온대 **10년**에는 화단과 담장을 살펴본다. **50년**에는 외벽과 보도에 자라는 식물이 보인다. Game 뷰를 클릭하고 **2 → 3 → 1**을 눌러 건조·고온다습·온대를 비교한다.
- **250년**에는 집 사이와 길가에 자란 나무, 연석을 지나 아스팔트 틈으로 이어지는 풀을 확인한다. **Home**을 누르면 새 식생이 사라지고 기존 나무도 원래 크기로 돌아온다.

### 주택과 마당의 변화

[주택가 독립 씬](../Assets/ProjectRuins/Scenes/SilentNeighborhood.unity)에서 Play를 누르고 Game 뷰를 클릭한다. 숫자 **4, 5, 6**을 누르면 동쪽 두 번째 집(E-2)의 고정된 위치로 이동한다. 이후 자유롭게 움직일 수 있다. 아래는 도시 Seed `1707`, 온대 기준이다. 하단의 연도 버튼으로 시점을 지정하면 쉽게 비교할 수 있다.

| 키 | 구도 | 살펴볼 부분 |
| --- | --- | --- |
| **4** | 현관 | 0년의 유리와 문틀을 확인하고 45년의 깨진 창문과 열린 문, 65년의 내려앉은 차양을 비교한다. |
| **5** | 지붕 | 0년, 65년, 100년 순으로 지붕 가운데가 내려앉고 서까래가 드러나는 모습을 확인한다. 65년에 **2**와 **3**으로 건조와 고온다습을 비교한다. |
| **6** | 마당 | 탁자 위 물뿌리개와 의자를 살펴본다. 20년에는 의자가 기울고 50년에는 탁자와 부서진 나무 조각이 남는다. |

기후를 바꿨다면 **1**로 온대를 복원하고 **Home**으로 0년에 돌아간다. 교차로에서 북쪽으로 들어가도 같은 도시 Seed, 기후와 연도에서 동일한 손상 상태를 볼 수 있다. 숫자 시점 단축키는 독립 씬에서 제공한다.

### 교차로에서 걸어가기

1. LastIntersection 씬에서 Play를 누르고 **시점 → 북쪽 주택가**를 선택한다. 카메라가 경계에서 11m 떨어진 지점에서 북쪽을 바라본다.
2. **W**를 약 3초 누르면 상단에 **EP.02 · 주택가**가 표시된다. 도로 양쪽으로 이동해 8채의 정원을 살펴본다. 연도와 기후는 두 지역이 공유하며 지표와 기존 타임랩스의 대상은 교차로다.
3. 차도나 보도로 돌아와 남쪽으로 이동한다. 경계에서 교차로 안쪽으로 20m 넘게 돌아오면 주택가를 해제한다. 다시 들어가면 현재 조건으로 생성한다. **시점 → 교차로**로 바로 복귀할 수도 있다.

[도시 연결 설계](CITY_PLAN.md) · [테스트 기록](TEST_PLAN.md)

## 카메라 이동과 타임랩스

1. Play 중 Game 뷰에서 **시점 → 자유 이동**을 고르면 현재 위치에서 시작한다. **드론**은 교차로 상공에서 시작해 수평으로 이동한다. 우클릭 드래그로 방향을 바꾸고 WASD로 이동한다. Q는 하강, E는 상승, Shift는 가속이다. 자유 이동에는 건물 충돌 처리가 없다.
2. **타임랩스**에서 **거리 진입**, **공중 선회**, **구도 고정** 또는 아래의 **건물 붕괴**를 고른다. 현재 Seed와 기후를 사용한다. 0 → 1000년은 초반 변화를 천천히 보여 주며 1000 → 0년은 카메라까지 역순으로 재생한다. 0 → 100년은 일정한 속도다.
3. **10초·20초·30초** 중 하나를 고른다. **진동**, **소리**, **색 보정**은 각각 켜고 끌 수 있다. 맨 오른쪽 버튼으로 **가로 16:9**와 **세로 9:16**을 전환한다. Game 뷰를 선택한 비율에 맞추고 **미리보기**를 누른다. 촬영 중 UI가 사라지며 끝나거나 Esc로 중단하면 시점과 화각, 연도, 재생 상태가 돌아온다.
4. Unity Editor에서 **MP4 저장**을 누르고 완료 표시까지 Play를 유지한다. `Recordings` 아래 촬영별 폴더에 30fps `timelapse.mp4`(가로 1920×1080 또는 세로 1080×1920)가 생긴다. 소리를 켜면 48kHz 스테레오가 포함된다. 저장 중에는 소리가 실시간 재생되지 않는다. `frames.csv`는 구도와 연도, `regions.csv`는 지역과 기후, `cues.csv`는 파손·충격·진동과 오디오 샘플 위치를 기록한다. 중단 시 `partial.mp4`가 남을 수 있다. 출력물은 Git에서 제외한다.

**충격 연출 비교**

Windows 데모의 기본 배치와 온대 기후를 유지한 채 **타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 → 10초 → 미리보기**를 선택한다. 바람 사이로 균열음이 들리고 바닥판이 닿으면 낮은 충격음과 짧은 진동이 겹친다. 같은 설정에서 **진동 끔**으로 비교하면 소리와 분진 색 보정만 남는다. **구도 고정**에서는 진동이 자동으로 꺼진다. **붕괴 후 복원**의 복원 구간과 **역재생**은 새 파손음과 진동을 일으키지 않는다. 환경음과 남은 잔향은 이어진다.

### 눈높이에서 거리 보기

기본 Seed 1707에서 Scene 뷰로 동쪽 횡단보도와 모퉁이 상가에 가까이 가면 배수구, 노면 보수 자국, 점자블록과 1층 유리창을 볼 수 있다. [비교 구도와 확인 항목](VISUAL_GUIDE.md)에 카메라 좌표가 있다. Game 뷰의 기본 카메라는 원래 구도를 유지한다.

### 교차로 시간 탐색

**The Last Intersection**을 선택하고 Inspector에서 **World Year**를 움직인다. 0 / 1 / 10 / 25 / 50 / 100 / 1000 버튼으로 바로 이동할 수 있다. 편집 모드와 Play 모드 모두 Game 뷰에서 전체 교차로의 표면과 식생, 건물 형상이 바뀐다. Play 모드에서는 **25 yr/s ▶**로 재생하고 **◀ 25 yr/s**로 되감는다. **Pause** 또는 직접 이동으로 멈춘다.

### 가로수와 외벽 비교

Seed 1713에서 **EP.01 → E-tree-a**를 선택하고 Scene 뷰에서 F를 누른다. 정류장 옆 가로수와 E-corner가 보이는 위치에서 **The Last Intersection → World Year**를 0 → 25 → 100 → 1000 → 0으로 바꾼다. 가로수의 잔가지와 그림자, 창 사이를 타고 오르는 덩굴, 외벽과 함께 사라지는 실외기, 바닥판에 남는 파편을 비교한다. [비교 구도](VISUAL_GUIDE.md)와 [Editor 측정 결과](PERFORMANCE.md)를 기록했다.

### 건물별 붕괴 연출 보기

**사람이 떠난 거리 · Phase 20 · Unity에서 배치 변경**

Unity에서 Seed `1713`과 온대를 선택하고 **시점 → 자유 이동**으로 동쪽 상가 앞 07번 정류장에 다가간다.

- **0년**에 벤치 위의 가방과 컵, 정류장 옆에 잠긴 자전거를 본다. 횡단보도 쪽에는 배전함과 노란 띠가 있는 볼라드가 있다.
- 같은 자리에서 **25년**으로 이동하면 가방과 컵이 사라진다. **1,000년**에는 거치대에 녹슨 뒷바퀴만 남는다. **0년**으로 되돌리면 처음 모습이 복원된다. 작은 소지품은 가까이에서만 보인다.
- **드론**으로 북쪽 길을 따라가면 다음 횡단보도와 가드레일이 보인다. 건물 뒤편에는 주차선과 설비가 놓여 있다. 원경은 배경용이며 탐색할 수 있는 지역은 그대로다.

**빛과 수분에 따른 식생 변화 · Phase 19 · Unity에서 배치 변경**

Unity에서 Seed `1713`을 선택하고 온대로 시작한다. 연도를 고정한 채 **기후 → 건조 → 고온다습 → 온대**를 차례로 선택하면 같은 위치에서 식물의 수와 크기를 비교할 수 있다. 기후는 건물이 무너지는 시기도 바꾼다.

- **25년**에 동쪽 정류장 앞 연석과 상가 외벽을 가까이에서 본다. 길가의 풀잎과 꽃대, 창 사이로 오르는 덩굴의 잎 모양을 살펴본다.
- **100년**에 교차로 중앙에서 어린나무의 길쭉한 수관과 옆으로 퍼지는 수관을 비교한다.
- **1,000년**에 동쪽 상가 터를 위에서 내려다보면 기둥과 잔해 사이로 자란 풀이 보인다. **25년**으로 돌아가면 그 자리에 건물과 덩굴이 다시 보인다.

**동쪽 상가의 연쇄 붕괴와 파편 · Phase 17~18 · Unity에서 배치 변경**

Unity에서 Seed `1716`과 온대를 선택한다. **타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 후 복원 → 20초 → 미리보기**로 45년부터 53년까지 왕복한다. 47~48년에는 바깥쪽 바닥판의 한쪽 끝이 먼저 닿고 판이 기울어졌다가 내려앉는다. 5층인 Seed `471`에서는 64~72년, 반대 방향으로 무너지는 3층 Seed `1707`에서는 72~80년이다. Blender 설치 없이 재생할 수 있다.

균열을 자세히 보려면 자유 이동으로 Seed `1716`의 동쪽 상가 왼쪽 모서리 2층을 가까이서 본다. 온대 45년부터 천천히 재생하면 창 모서리에서 가루가 떨어지고 유리에 금이 간다. 약 45.8년에 유리가 흩어진다. 53년에는 잔해 위로 휜 철근이 드러난다. 45년으로 되감으면 원래 멀쩡했던 창과 이미 깨져 있던 창을 다시 구분할 수 있다.

**동쪽 상가의 내부 보기 · Phase 16 · Unity에서 배치 변경**

Unity에서 Seed `1716`, 온대로 44년에 멈춘다. **시점 → 자유 이동**을 선택하고 동쪽 상가 앞쪽 2층의 깨진 창에 가까이 가면 복도와 문틀이 보인다. 53년으로 옮겨 왼쪽 파단면에서 바닥과 보가 만나는 곳을 살펴본다. 44년으로 돌아가 복원을 확인한다.

Play 중 **타임랩스 → 건물 붕괴 → 방향(동·남·서·북) → 상가 또는 아파트 → 붕괴 후 복원 → 10초 → 미리보기**를 누른다. 처음에는 동쪽 상가가 선택된다. 선택한 건물의 Seed와 기후에 맞춰 부분 붕괴 시점부터 8년을 자동으로 잡는다. **붕괴** 또는 **역재생**만 선택해 한 방향으로 볼 수도 있다. **MP4 저장**과 **Esc**는 다른 경로와 같다.

**거리 반응 보기**  온대에서 Seed 1716의 동쪽 상가를 선택하면 45 → 53 → 45년을 볼 수 있다. 상가 왼쪽 보도에 떨어지는 콘크리트와 분진, 가로수의 흔들림과 가로등의 기울기를 비교한다. 자유 이동으로 교차로 중앙에서 동쪽 정류장을 바라보면 차량과 정류장도 함께 보인다. 흔들림은 잠시 후 멎고, 쌓인 먼지는 서서히 옅어진다. 시설물 변형과 바닥 잔해는 시간을 되돌리면 사라진다.

한 층 안에서도 먼저 내려앉는 곳이 다르다. 벽 이음새에서 소량의 먼지가 새고 바닥판이 기울면서 창틀과 난간이 비틀린다. 층이 내려앉을 때 충격 지점에서 콘크리트 가루와 작은 조각이 튀고 새 잔해가 잠깐 움직이다 멈춘다. 움직이는 부분과 잔해는 시각 연출용이다. 충돌 판정과 덩굴 지지면은 부분 붕괴가 시작될 때 한 번에 바뀐다.

동쪽 상가의 온대 붕괴 구간은 Seed 1716에서 45~53년, Seed 1707에서 72~80년이다. 일반 시간 제어에서도 같은 움직임이 보인다. 1×로 천천히 살펴본다. 높은 배속이나 큰 시간 이동에서는 중간 장면을 건너뛸 수 있다. 상가 4동과 아파트 4동 모두 개별 붕괴를 지원한다.

### 구조물 손상과 붕괴

1. **The Last Intersection → EP.01 → E-corner**를 선택한다. Scene 뷰에서 F를 눌러 가까이 본다.
2. Inspector의 **Glass → Facade → Collapse → Ruins** 버튼으로 그 건물의 유리 파손, 외벽 손상, 부분 붕괴, 폐허 시점으로 이동한다. 연도는 월드 전체에 적용된다. **0**을 누르면 복원된다.
3. 기본 온대, Seed 1713에서는 이 상가의 58년, 60년, 63년, 66년을 비교한다. 위층이 차례로 기울어 떨어지고 바닥판과 기둥, 잔해가 보인다. 벽을 잃은 덩굴도 잘린다. 100년에는 8동 모두 부분 붕괴, 1000년에는 모두 폐허가 된다.

전환 시점은 Seed와 건물 ID, 유형, 층수를 활용하는 창작 규칙이다. 미리 만든 단계별 메시와 MeshCollider를 함께 교체한다. 깨진 유리와 외벽 뒤는 어둡게 표현하며 탐색할 수 있는 실내 공간은 아직 제작하지 않았다. 기후에 따라 Inspector에 표시되는 건물별 손상 연도도 바뀐다.

### 월드 기후와 환경 변화

1. **The Last Intersection → World Year**에서 1년에는 연석, 10년에는 상가 벽, 100년 이후에는 도로 위 어린 나무를 살펴본다. 1000년을 거쳐 25년으로 되돌리면 같은 위치와 크기로 복원된다. 시기와 수량은 Seed와 환경에 따라 다르다.
2. **World Seed**를 1713으로 맞추고 **World Year → 50**을 누른다. **World Climate**에서 **건조 → 고온다습 → 온대**를 선택하며 E-corner 상가의 오른쪽 윗층, 차체의 녹과 도로의 풀을 비교한다. 이 상가의 부분 붕괴는 각각 83년, 42년, 58년에 시작한다.
3. **한랭**과 **강풍 해안**도 비교해 본다. Heat(열), Humidity(습도), Rain(강수), Wind(바람)를 0~1로 직접 조절할 수 있다. **Reset Climate**는 온대(모두 0.5)로 복귀한다. 시계가 재생 중이면 먼저 Pause로 연도를 고정한다. 기후는 같은 월드의 Seed 재생성에서 유지되며 씬에는 저장되지 않는다.
4. **Wear / Rust**는 재질의 노후화·부식 속도, **Glass / Collapse**는 유리 파손과 외벽 손상 이후 구조 변화의 속도 배율이다. 해당 기후가 0년부터 유지됐다고 가정한다. 하늘·조명은 고정하며 비나 눈이 내리는 연출은 포함하지 않는다. [프리셋과 창작 규칙](SIMULATION_RULES.md)을 참고한다.
5. **Weed clumps**는 풀 포기, **Vine sections**는 덩굴 구간, **New trees**는 새 나무 수다. 전체 월드에서 성장해 렌더링 후보가 된 수량이다. 기존 가로수 32그루는 새 나무 집계에서 제외한다.

### 노후화 수치 확인

기본 온대, Seed 1707에서 **EP.01 → E-inner-car**를 선택하고 Inspector의 **World Year**를 10 → 1000 → 10으로 바꾼다. 10년에는 **Wear** 약 11.09%, **Corrosion** 약 14.58%가 표시된다. 상가 `E-corner`는 콘크리트로 계산해 금속 부식도가 0이다.

수치는 선택한 대상의 대표 재질 기준이다. 연도는 교차로 전체가 공유하며 Time Lab과 독립적이다. Seed 재생성 시 현재 연도를 유지한다. 미리보기 연도는 씬에 저장하지 않는다. 가로수는 노후화 대신 성장 규칙을 따른다.

## Asset Lab에서 모델 확인

1. Unity 6000.7.0f1에서 **Tools → Project Ruins → Open or Create Asset Lab**을 선택한다. [AssetLab.unity](../Assets/ProjectRuins/Scenes/AssetLab.unity)는 Play 모드에 들어가지 않고도 Scene 뷰에서 확인할 수 있다.
2. [예제 카드](../Assets/ProjectRuins/Editor/Records/MetricCase.asset)를 선택하고 Inspector에서 **Validate Record**를 누른다. 측정 결과는 X 2m, Y 1.2m, Z 1m다. 주황색 가로 표시는 정면(+Z)이고 피벗은 바닥 중앙이다.
3. 새 모델은 Project 창에서 모델 또는 프리팹을 우클릭한 뒤 **Project Ruins → Register Model**로 등록한다. 카드에 출처·권한·용도·설계 치수를 기록하고 저장한다.
4. **Preview in Asset Lab**을 누르면 임시 씬에서 눈금자, 1m 큐브와 비교할 수 있다. **Tools → Project Ruins → Validate Asset Records**로 전체 카드를 검사한다. 자세한 사용법과 한계는 [에셋 가이드](ASSET_GUIDE.md)를 참고한다.

## Time Lab 실행

1. Unity Hub에서 저장소 루트 폴더를 **6000.7.0f1**로 연다. 기준 버전은 [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt)다.
2. [TimeLab.unity](../Assets/ProjectRuins/Scenes/TimeLab.unity)를 열거나 **Tools → Project Ruins → Open or Create Time Lab**을 선택한다. 메뉴는 기존 씬을 열고 파일이 없을 때만 생성한다.
3. Game 뷰를 16:9, 가급적 1920×1080으로 설정하고 Editor의 **Play**를 누른다. 초기 상태는 0년, 일시정지, 정방향 1년/초다.
4. 화면에서 **100**과 **PLAY**를 누르면 실제 약 10초에 걸쳐 전체 범위를 탐색할 수 있다. 1000년에서 **REVERSE → PLAY**를 누르면 거꾸로 진행한다.

| 조작 | 동작 |
| --- | --- |
| PLAY / PAUSE | 현재 속도로 재생하거나 일시정지한다. 진행 방향의 경계에서 자동으로 멈춘다. |
| REVERSE | 재생 방향만 바꾼다. 정지 중이면 PLAY를 눌러 시작한다. |
| 0.25 / 1 / 5 / 25 / 100 | 실제 1초당 경과 연수의 크기를 선택한다. 현재 방향은 유지된다. |
| 아래 슬라이더 | 즉시 멈추고 해당 연도로 이동한다. |
| JUMP TO → GO 또는 Enter | 연도를 소수점으로 입력한다. 예를 들어 `10.5`를 입력하면 10년 반으로 이동한다. 범위 밖 수치는 0 또는 1000으로 제한하며 잘못된 입력은 주황색으로 표시한다. |

**복원 확인**을 위해 JUMP TO에 `10`, `1000`, `10`을 차례로 입력한다. 첫 번째와 마지막의 주황색 표식 위치와 기둥 높이가 같아야 한다. 525년에는 다섯 기둥이 다 올라오고 여섯 번째 기둥은 상승 폭의 25%만큼 올라온다. Play 모드를 새로 시작하면 0년으로 초기화된다.

## 구현과 테스트

- [SimulationClock](../Assets/ProjectRuins/Scripts/Simulation/SimulationClock.cs)은 순수 C# 시계다. [SimulationDriver](../Assets/ProjectRuins/Scripts/Core/SimulationDriver.cs)가 Unity의 실제 경과 시간을 공급한다.
- [TimeLabControls](../Assets/ProjectRuins/Scripts/UI/TimeLabControls.cs)와 [UI 리소스](../Assets/ProjectRuins/UI)는 UI Toolkit을 사용한다. [TimelineProbe](../Assets/ProjectRuins/Scripts/Environment/TimelineProbe.cs)는 이벤트로 받은 절대 연도에서 형상을 계산한다.
- [Editor 도구](../Assets/ProjectRuins/Scripts/Editor/TimeLabScene.cs)가 Primitive, 공유 URP Lit 재질, 카메라, 조명과 UI 참조를 구성한다. 원본 SampleScene과 Build Settings는 유지한다.
- [IntersectionPlan](../Assets/ProjectRuins/Scripts/Simulation/IntersectionPlan.cs)이 순수 C#으로 배치를 계산하고 [IntersectionWorld](../Assets/ProjectRuins/Scripts/WorldGeneration/IntersectionWorld.cs)가 제작 프리팹과 절차적으로 생성한 모델을 배치한다.
- [자동화 테스트](../Assets/ProjectRuins/Tests/Editor)는 Unity Test Runner의 **EditMode → ProjectRuins.Tests**에서 실행한다. Time Lab과 교차로 통합 테스트는 일시적으로 Play 모드에 진입한다. CLI 실행법과 검증 범위는 [테스트 계획](TEST_PLAN.md)에 있다.

## 초기 개발 환경 기록

| 항목 | Phase 00 확인값 |
| --- | --- |
| 프로젝트와 설치 Editor | `6000.7.0f1` · 리비전 `ea2b73bb28cf` |
| 실행 파일 | 개발 PC의 `D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe` 경로를 사용했다. 다른 PC에서는 해당 설치 경로로 바꾼다. |
| 렌더링 | URP `17.7.0`, Linear, Standalone 기본 품질 PC → `Assets/Settings/PC_RPAsset.asset` |
| 입력·테스트 | Input System `6.7.0`, 내장 UI Toolkit, 기존 의존성 Unity Test Framework `1.9.0`, `com.unity.ext.nunit` `2.1.1` |
| 대상 | 활성 대상 `StandaloneWindows64`. Editor API에서 Windows x64 지원을 확인했다. Phase 12는 내부 QA용 개발 빌드, Phase 13은 개발 옵션을 끈 Windows x64 배포본을 사용했다. |
| CLI | PATH에서 Unity Hub 별칭을 확인했다. `Unity`와 `unity-cli`는 찾지 못해 설치된 Editor의 절대 경로로 직접 배치를 실행했다. |
| 원본 구조 | `Assets/Scenes/SampleScene.unity`, `Assets/Settings`, `Assets/TutorialInfo`, Input Actions, `Packages`, `ProjectSettings`를 보존했다. |

작업 시작 시 브랜치는 `main`이며 `origin/main`을 추적했다. Git 추적 파일은 `.gitattributes`와 `.gitignore`였다. Unity 프로젝트 폴더들은 미추적 상태였고 사용자가 추가한 LFS 규칙이 작업 트리에 있었다. Git LFS 3.5.1과 [에셋 추적 패턴](ASSET_GUIDE.md)을 확인했다. 생성된 IDE 파일 `*.slnx`와 `.vsconfig`를 무시 규칙에 추가했다.

각 Phase를 완료하고 검증한 뒤 해당 단계의 변경을 `[Phase NN] 한글 작업 요약` 형식으로 로컬에 커밋한다. 원격 Push는 사용자가 GitHub Desktop에서 관리한다. `Library/`, `Temp/`, `Logs/`, `UserSettings/`와 빌드 결과는 제외한다.
if (!$take) { throw 'Missing completed take' }
./tools/Test-EP01Media.ps1 -Episode EP02 -Folder $take.Matches[0].Groups[1].Value
```

실행판은 `Builds/ProjectRuins-EP02-Windows-x64.zip`, 영상은 `Recordings/EP02-날짜-시간-식별자` 아래 `Landscape`와 `Vertical`의 `timelapse.mp4`다. [두 지역 성능 측정](PERFORMANCE.md#phase-26--주택가와-교차로)은 두 씬을 포함한 별도 개발 빌드에서 진행한다.

### 정원에서 거리까지

기본 Seed `1707`에서 **Silent Neighborhood**의 Inspector를 열고 **World Year**를 바꾼다. **정원 확산**에는 새로 자란 풀 무더기, 덩굴 구간, 나무의 수가 표시된다. 처음부터 심겨 있던 정원 나무 8그루는 집계에서 제외한다.

- 온대 **10년**에는 화단과 담장을 살펴본다. **50년**에는 외벽과 보도에 자라는 식물이 보인다. Game 뷰를 클릭하고 **2 → 3 → 1**을 눌러 건조·고온다습·온대를 비교한다.
- **250년**에는 집 사이와 길가에 자란 나무, 연석을 지나 아스팔트 틈으로 이어지는 풀을 확인한다. **Home**을 누르면 새 식생이 사라지고 기존 나무도 원래 크기로 돌아온다.

### 주택과 마당의 변화

[주택가 독립 씬](../Assets/ProjectRuins/Scenes/SilentNeighborhood.unity)에서 Play를 누르고 Game 뷰를 클릭한다. 숫자 **4, 5, 6**을 누르면 동쪽 두 번째 집(E-2)의 고정된 위치로 이동한다. 이후 자유롭게 움직일 수 있다. 아래는 도시 Seed `1707`, 온대 기준이다. 일시정지한 뒤 Inspector의 **World Year**로 연도를 지정하면 쉽게 비교할 수 있다.

| 키 | 구도 | 살펴볼 부분 |
| --- | --- | --- |
| **4** | 현관 | 0년의 유리와 문틀을 확인하고 45년의 깨진 창문과 열린 문, 65년의 내려앉은 차양을 비교한다. |
| **5** | 지붕 | 0년, 65년, 100년 순으로 지붕 가운데가 내려앉고 서까래가 드러나는 모습을 확인한다. 65년에 **2**와 **3**으로 건조와 고온다습을 비교한다. |
| **6** | 마당 | 탁자 위 물뿌리개와 의자를 살펴본다. 20년에는 의자가 기울고 50년에는 탁자와 부서진 나무 조각이 남는다. |

기후를 바꿨다면 **1**로 온대를 복원하고 **Home**으로 0년에 돌아간다. 교차로에서 북쪽으로 들어가도 같은 도시 Seed, 기후와 연도에서 동일한 손상 상태를 볼 수 있다. 숫자 시점 단축키는 독립 씬에서 제공한다.

### 교차로에서 걸어가기

1. LastIntersection 씬에서 Play를 누르고 **시점 → 북쪽 주택가**를 선택한다. 카메라가 경계에서 11m 떨어진 지점에서 북쪽을 바라본다.
2. **W**를 약 3초 누르면 상단에 **EP.02 · 주택가**가 표시된다. 도로 양쪽으로 이동해 8채의 정원을 살펴본다. 연도와 기후는 두 지역이 공유하며 지표와 기존 타임랩스의 대상은 교차로다.
3. 차도나 보도로 돌아와 남쪽으로 이동한다. 경계에서 교차로 안쪽으로 20m 넘게 돌아오면 주택가를 해제한다. 다시 들어가면 현재 조건으로 생성한다. **시점 → 교차로**로 바로 복귀할 수도 있다.

[도시 연결 설계](CITY_PLAN.md) · [테스트 기록](TEST_PLAN.md)

## 카메라 이동과 타임랩스

1. Play 중 Game 뷰에서 **시점 → 자유 이동**을 고르면 현재 위치에서 시작한다. **드론**은 교차로 상공에서 시작해 수평으로 이동한다. 우클릭 드래그로 방향을 바꾸고 WASD로 이동한다. Q는 하강, E는 상승, Shift는 가속이다. 자유 이동에는 건물 충돌 처리가 없다.
2. **타임랩스**에서 **거리 진입**, **공중 선회**, **구도 고정** 또는 아래의 **건물 붕괴**를 고른다. 현재 Seed와 기후를 사용한다. 0 → 1000년은 초반 변화를 천천히 보여 주며 1000 → 0년은 카메라까지 역순으로 재생한다. 0 → 100년은 일정한 속도다.
3. **10초·20초·30초** 중 하나를 고른다. **진동**, **소리**, **색 보정**은 각각 켜고 끌 수 있다. 맨 오른쪽 버튼으로 **가로 16:9**와 **세로 9:16**을 전환한다. Game 뷰를 선택한 비율에 맞추고 **미리보기**를 누른다. 촬영 중 UI가 사라지며 끝나거나 Esc로 중단하면 시점과 화각, 연도, 재생 상태가 돌아온다.
4. Unity Editor에서 **MP4 저장**을 누르고 완료 표시까지 Play를 유지한다. `Recordings` 아래 촬영별 폴더에 30fps `timelapse.mp4`(가로 1920×1080 또는 세로 1080×1920)가 생긴다. 소리를 켜면 48kHz 스테레오가 포함된다. 저장 중에는 소리가 실시간 재생되지 않는다. `frames.csv`는 구도와 연도, `regions.csv`는 지역과 기후, `cues.csv`는 파손·충격·진동과 오디오 샘플 위치를 기록한다. 중단 시 `partial.mp4`가 남을 수 있다. 출력물은 Git에서 제외한다.

**충격 연출 비교**

Windows 데모의 기본 배치와 온대 기후를 유지한 채 **타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 → 10초 → 미리보기**를 선택한다. 바람 사이로 균열음이 들리고 바닥판이 닿으면 낮은 충격음과 짧은 진동이 겹친다. 같은 설정에서 **진동 끔**으로 비교하면 소리와 분진 색 보정만 남는다. **구도 고정**에서는 진동이 자동으로 꺼진다. **붕괴 후 복원**의 복원 구간과 **역재생**은 새 파손음과 진동을 일으키지 않는다. 환경음과 남은 잔향은 이어진다.

### 눈높이에서 거리 보기

기본 Seed 1707에서 Scene 뷰로 동쪽 횡단보도와 모퉁이 상가에 가까이 가면 배수구, 노면 보수 자국, 점자블록과 1층 유리창을 볼 수 있다. [비교 구도와 확인 항목](VISUAL_GUIDE.md)에 카메라 좌표가 있다. Game 뷰의 기본 카메라는 원래 구도를 유지한다.

### 교차로 시간 탐색

**The Last Intersection**을 선택하고 Inspector에서 **World Year**를 움직인다. 0 / 1 / 10 / 25 / 50 / 100 / 1000 버튼으로 바로 이동할 수 있다. 편집 모드와 Play 모드 모두 Game 뷰에서 전체 교차로의 표면과 식생, 건물 형상이 바뀐다. Play 모드에서는 **25 yr/s ▶**로 재생하고 **◀ 25 yr/s**로 되감는다. **Pause** 또는 직접 이동으로 멈춘다.

### 가로수와 외벽 비교

Seed 1713에서 **EP.01 → E-tree-a**를 선택하고 Scene 뷰에서 F를 누른다. 정류장 옆 가로수와 E-corner가 보이는 위치에서 **The Last Intersection → World Year**를 0 → 25 → 100 → 1000 → 0으로 바꾼다. 가로수의 잔가지와 그림자, 창 사이를 타고 오르는 덩굴, 외벽과 함께 사라지는 실외기, 바닥판에 남는 파편을 비교한다. [비교 구도](VISUAL_GUIDE.md)와 [Editor 측정 결과](PERFORMANCE.md)를 기록했다.

### 건물별 붕괴 연출 보기

**사람이 떠난 거리 · Phase 20 · Unity에서 배치 변경**

Unity에서 Seed `1713`과 온대를 선택하고 **시점 → 자유 이동**으로 동쪽 상가 앞 07번 정류장에 다가간다.

- **0년**에 벤치 위의 가방과 컵, 정류장 옆에 잠긴 자전거를 본다. 횡단보도 쪽에는 배전함과 노란 띠가 있는 볼라드가 있다.
- 같은 자리에서 **25년**으로 이동하면 가방과 컵이 사라진다. **1,000년**에는 거치대에 녹슨 뒷바퀴만 남는다. **0년**으로 되돌리면 처음 모습이 복원된다. 작은 소지품은 가까이에서만 보인다.
- **드론**으로 북쪽 길을 따라가면 다음 횡단보도와 가드레일이 보인다. 건물 뒤편에는 주차선과 설비가 놓여 있다. 원경은 배경용이며 탐색할 수 있는 지역은 그대로다.

**빛과 수분에 따른 식생 변화 · Phase 19 · Unity에서 배치 변경**

Unity에서 Seed `1713`을 선택하고 온대로 시작한다. 연도를 고정한 채 **기후 → 건조 → 고온다습 → 온대**를 차례로 선택하면 같은 위치에서 식물의 수와 크기를 비교할 수 있다. 기후는 건물이 무너지는 시기도 바꾼다.

- **25년**에 동쪽 정류장 앞 연석과 상가 외벽을 가까이에서 본다. 길가의 풀잎과 꽃대, 창 사이로 오르는 덩굴의 잎 모양을 살펴본다.
- **100년**에 교차로 중앙에서 어린나무의 길쭉한 수관과 옆으로 퍼지는 수관을 비교한다.
- **1,000년**에 동쪽 상가 터를 위에서 내려다보면 기둥과 잔해 사이로 자란 풀이 보인다. **25년**으로 돌아가면 그 자리에 건물과 덩굴이 다시 보인다.

**동쪽 상가의 연쇄 붕괴와 파편 · Phase 17~18 · Unity에서 배치 변경**

Unity에서 Seed `1716`과 온대를 선택한다. **타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 후 복원 → 20초 → 미리보기**로 45년부터 53년까지 왕복한다. 47~48년에는 바깥쪽 바닥판의 한쪽 끝이 먼저 닿고 판이 기울어졌다가 내려앉는다. 5층인 Seed `471`에서는 64~72년, 반대 방향으로 무너지는 3층 Seed `1707`에서는 72~80년이다. Blender 설치 없이 재생할 수 있다.

균열을 자세히 보려면 자유 이동으로 Seed `1716`의 동쪽 상가 왼쪽 모서리 2층을 가까이서 본다. 온대 45년부터 천천히 재생하면 창 모서리에서 가루가 떨어지고 유리에 금이 간다. 약 45.8년에 유리가 흩어진다. 53년에는 잔해 위로 휜 철근이 드러난다. 45년으로 되감으면 원래 멀쩡했던 창과 이미 깨져 있던 창을 다시 구분할 수 있다.

**동쪽 상가의 내부 보기 · Phase 16 · Unity에서 배치 변경**

Unity에서 Seed `1716`, 온대로 44년에 멈춘다. **시점 → 자유 이동**을 선택하고 동쪽 상가 앞쪽 2층의 깨진 창에 가까이 가면 복도와 문틀이 보인다. 53년으로 옮겨 왼쪽 파단면에서 바닥과 보가 만나는 곳을 살펴본다. 44년으로 돌아가 복원을 확인한다.

Play 중 **타임랩스 → 건물 붕괴 → 방향(동·남·서·북) → 상가 또는 아파트 → 붕괴 후 복원 → 10초 → 미리보기**를 누른다. 처음에는 동쪽 상가가 선택된다. 선택한 건물의 Seed와 기후에 맞춰 부분 붕괴 시점부터 8년을 자동으로 잡는다. **붕괴** 또는 **역재생**만 선택해 한 방향으로 볼 수도 있다. **MP4 저장**과 **Esc**는 다른 경로와 같다.

**거리 반응 보기**  온대에서 Seed 1716의 동쪽 상가를 선택하면 45 → 53 → 45년을 볼 수 있다. 상가 왼쪽 보도에 떨어지는 콘크리트와 분진, 가로수의 흔들림과 가로등의 기울기를 비교한다. 자유 이동으로 교차로 중앙에서 동쪽 정류장을 바라보면 차량과 정류장도 함께 보인다. 흔들림은 잠시 후 멎고, 쌓인 먼지는 서서히 옅어진다. 시설물 변형과 바닥 잔해는 시간을 되돌리면 사라진다.

한 층 안에서도 먼저 내려앉는 곳이 다르다. 벽 이음새에서 소량의 먼지가 새고 바닥판이 기울면서 창틀과 난간이 비틀린다. 층이 내려앉을 때 충격 지점에서 콘크리트 가루와 작은 조각이 튀고 새 잔해가 잠깐 움직이다 멈춘다. 움직이는 부분과 잔해는 시각 연출용이다. 충돌 판정과 덩굴 지지면은 부분 붕괴가 시작될 때 한 번에 바뀐다.

동쪽 상가의 온대 붕괴 구간은 Seed 1716에서 45~53년, Seed 1707에서 72~80년이다. 일반 시간 제어에서도 같은 움직임이 보인다. 1×로 천천히 살펴본다. 높은 배속이나 큰 시간 이동에서는 중간 장면을 건너뛸 수 있다. 상가 4동과 아파트 4동 모두 개별 붕괴를 지원한다.

### 구조물 손상과 붕괴

1. **The Last Intersection → EP.01 → E-corner**를 선택한다. Scene 뷰에서 F를 눌러 가까이 본다.
2. Inspector의 **Glass → Facade → Collapse → Ruins** 버튼으로 그 건물의 유리 파손, 외벽 손상, 부분 붕괴, 폐허 시점으로 이동한다. 연도는 월드 전체에 적용된다. **0**을 누르면 복원된다.
3. 기본 온대, Seed 1713에서는 이 상가의 58년, 60년, 63년, 66년을 비교한다. 위층이 차례로 기울어 떨어지고 바닥판과 기둥, 잔해가 보인다. 벽을 잃은 덩굴도 잘린다. 100년에는 8동 모두 부분 붕괴, 1000년에는 모두 폐허가 된다.

전환 시점은 Seed와 건물 ID, 유형, 층수를 활용하는 창작 규칙이다. 미리 만든 단계별 메시와 MeshCollider를 함께 교체한다. 깨진 유리와 외벽 뒤는 어둡게 표현하며 탐색할 수 있는 실내 공간은 아직 제작하지 않았다. 기후에 따라 Inspector에 표시되는 건물별 손상 연도도 바뀐다.

### 월드 기후와 환경 변화

1. **The Last Intersection → World Year**에서 1년에는 연석, 10년에는 상가 벽, 100년 이후에는 도로 위 어린 나무를 살펴본다. 1000년을 거쳐 25년으로 되돌리면 같은 위치와 크기로 복원된다. 시기와 수량은 Seed와 환경에 따라 다르다.
2. **World Seed**를 1713으로 맞추고 **World Year → 50**을 누른다. **World Climate**에서 **건조 → 고온다습 → 온대**를 선택하며 E-corner 상가의 오른쪽 윗층, 차체의 녹과 도로의 풀을 비교한다. 이 상가의 부분 붕괴는 각각 83년, 42년, 58년에 시작한다.
3. **한랭**과 **강풍 해안**도 비교해 본다. Heat(열), Humidity(습도), Rain(강수), Wind(바람)를 0~1로 직접 조절할 수 있다. **Reset Climate**는 온대(모두 0.5)로 복귀한다. 시계가 재생 중이면 먼저 Pause로 연도를 고정한다. 기후는 같은 월드의 Seed 재생성에서 유지되며 씬에는 저장되지 않는다.
4. **Wear / Rust**는 재질의 노후화·부식 속도, **Glass / Collapse**는 유리 파손과 외벽 손상 이후 구조 변화의 속도 배율이다. 해당 기후가 0년부터 유지됐다고 가정한다. 하늘·조명은 고정하며 비나 눈이 내리는 연출은 포함하지 않는다. [프리셋과 창작 규칙](SIMULATION_RULES.md)을 참고한다.
5. **Weed clumps**는 풀 포기, **Vine sections**는 덩굴 구간, **New trees**는 새 나무 수다. 전체 월드에서 성장해 렌더링 후보가 된 수량이다. 기존 가로수 32그루는 새 나무 집계에서 제외한다.

### 노후화 수치 확인

기본 온대, Seed 1707에서 **EP.01 → E-inner-car**를 선택하고 Inspector의 **World Year**를 10 → 1000 → 10으로 바꾼다. 10년에는 **Wear** 약 11.09%, **Corrosion** 약 14.58%가 표시된다. 상가 `E-corner`는 콘크리트로 계산해 금속 부식도가 0이다.

수치는 선택한 대상의 대표 재질 기준이다. 연도는 교차로 전체가 공유하며 Time Lab과 독립적이다. Seed 재생성 시 현재 연도를 유지한다. 미리보기 연도는 씬에 저장하지 않는다. 가로수는 노후화 대신 성장 규칙을 따른다.

## Asset Lab에서 모델 확인

1. Unity 6000.7.0f1에서 **Tools → Project Ruins → Open or Create Asset Lab**을 선택한다. [AssetLab.unity](../Assets/ProjectRuins/Scenes/AssetLab.unity)는 Play 모드에 들어가지 않고도 Scene 뷰에서 확인할 수 있다.
2. [예제 카드](../Assets/ProjectRuins/Editor/Records/MetricCase.asset)를 선택하고 Inspector에서 **Validate Record**를 누른다. 측정 결과는 X 2m, Y 1.2m, Z 1m다. 주황색 가로 표시는 정면(+Z)이고 피벗은 바닥 중앙이다.
3. 새 모델은 Project 창에서 모델 또는 프리팹을 우클릭한 뒤 **Project Ruins → Register Model**로 등록한다. 카드에 출처·권한·용도·설계 치수를 기록하고 저장한다.
4. **Preview in Asset Lab**을 누르면 임시 씬에서 눈금자, 1m 큐브와 비교할 수 있다. **Tools → Project Ruins → Validate Asset Records**로 전체 카드를 검사한다. 자세한 사용법과 한계는 [에셋 가이드](ASSET_GUIDE.md)를 참고한다.

## Time Lab 실행

1. Unity Hub에서 저장소 루트 폴더를 **6000.7.0f1**로 연다. 기준 버전은 [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt)다.
2. [TimeLab.unity](../Assets/ProjectRuins/Scenes/TimeLab.unity)를 열거나 **Tools → Project Ruins → Open or Create Time Lab**을 선택한다. 메뉴는 기존 씬을 열고 파일이 없을 때만 생성한다.
3. Game 뷰를 16:9, 가급적 1920×1080으로 설정하고 Editor의 **Play**를 누른다. 초기 상태는 0년, 일시정지, 정방향 1년/초다.
4. 화면에서 **100**과 **PLAY**를 누르면 실제 약 10초에 걸쳐 전체 범위를 탐색할 수 있다. 1000년에서 **REVERSE → PLAY**를 누르면 거꾸로 진행한다.

| 조작 | 동작 |
| --- | --- |
| PLAY / PAUSE | 현재 속도로 재생하거나 일시정지한다. 진행 방향의 경계에서 자동으로 멈춘다. |
| REVERSE | 재생 방향만 바꾼다. 정지 중이면 PLAY를 눌러 시작한다. |
| 0.25 / 1 / 5 / 25 / 100 | 실제 1초당 경과 연수의 크기를 선택한다. 현재 방향은 유지된다. |
| 아래 슬라이더 | 즉시 멈추고 해당 연도로 이동한다. |
| JUMP TO → GO 또는 Enter | 연도를 소수점으로 입력한다. 예를 들어 `10.5`를 입력하면 10년 반으로 이동한다. 범위 밖 수치는 0 또는 1000으로 제한하며 잘못된 입력은 주황색으로 표시한다. |

**복원 확인**을 위해 JUMP TO에 `10`, `1000`, `10`을 차례로 입력한다. 첫 번째와 마지막의 주황색 표식 위치와 기둥 높이가 같아야 한다. 525년에는 다섯 기둥이 다 올라오고 여섯 번째 기둥은 상승 폭의 25%만큼 올라온다. Play 모드를 새로 시작하면 0년으로 초기화된다.

## 구현과 테스트

- [SimulationClock](../Assets/ProjectRuins/Scripts/Simulation/SimulationClock.cs)은 순수 C# 시계다. [SimulationDriver](../Assets/ProjectRuins/Scripts/Core/SimulationDriver.cs)가 Unity의 실제 경과 시간을 공급한다.
- [TimeLabControls](../Assets/ProjectRuins/Scripts/UI/TimeLabControls.cs)와 [UI 리소스](../Assets/ProjectRuins/UI)는 UI Toolkit을 사용한다. [TimelineProbe](../Assets/ProjectRuins/Scripts/Environment/TimelineProbe.cs)는 이벤트로 받은 절대 연도에서 형상을 계산한다.
- [Editor 도구](../Assets/ProjectRuins/Scripts/Editor/TimeLabScene.cs)가 Primitive, 공유 URP Lit 재질, 카메라, 조명과 UI 참조를 구성한다. 원본 SampleScene과 Build Settings는 유지한다.
- [IntersectionPlan](../Assets/ProjectRuins/Scripts/Simulation/IntersectionPlan.cs)이 순수 C#으로 배치를 계산하고 [IntersectionWorld](../Assets/ProjectRuins/Scripts/WorldGeneration/IntersectionWorld.cs)가 제작 프리팹과 절차적으로 생성한 모델을 배치한다.
- [자동화 테스트](../Assets/ProjectRuins/Tests/Editor)는 Unity Test Runner의 **EditMode → ProjectRuins.Tests**에서 실행한다. Time Lab과 교차로 통합 테스트는 일시적으로 Play 모드에 진입한다. CLI 실행법과 검증 범위는 [테스트 계획](TEST_PLAN.md)에 있다.

## 초기 개발 환경 기록

| 항목 | Phase 00 확인값 |
| --- | --- |
| 프로젝트와 설치 Editor | `6000.7.0f1` · 리비전 `ea2b73bb28cf` |
| 실행 파일 | 개발 PC의 `D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe` 경로를 사용했다. 다른 PC에서는 해당 설치 경로로 바꾼다. |
| 렌더링 | URP `17.7.0`, Linear, Standalone 기본 품질 PC → `Assets/Settings/PC_RPAsset.asset` |
| 입력·테스트 | Input System `6.7.0`, 내장 UI Toolkit, 기존 의존성 Unity Test Framework `1.9.0`, `com.unity.ext.nunit` `2.1.1` |
| 대상 | 활성 대상 `StandaloneWindows64`. Editor API에서 Windows x64 지원을 확인했다. Phase 12는 내부 QA용 개발 빌드, Phase 13은 개발 옵션을 끈 Windows x64 배포본을 사용했다. |
| CLI | PATH에서 Unity Hub 별칭을 확인했다. `Unity`와 `unity-cli`는 찾지 못해 설치된 Editor의 절대 경로로 직접 배치를 실행했다. |
| 원본 구조 | `Assets/Scenes/SampleScene.unity`, `Assets/Settings`, `Assets/TutorialInfo`, Input Actions, `Packages`, `ProjectSettings`를 보존했다. |

작업 시작 시 브랜치는 `main`이며 `origin/main`을 추적했다. Git 추적 파일은 `.gitattributes`와 `.gitignore`였다. Unity 프로젝트 폴더들은 미추적 상태였고 사용자가 추가한 LFS 규칙이 작업 트리에 있었다. Git LFS 3.5.1과 [에셋 추적 패턴](ASSET_GUIDE.md)을 확인했다. 생성된 IDE 파일 `*.slnx`와 `.vsconfig`를 무시 규칙에 추가했다.

각 Phase를 완료하고 검증한 뒤 해당 단계의 변경을 `[Phase NN] 한글 작업 요약` 형식으로 로컬에 커밋한다. 원격 Push는 사용자가 GitHub Desktop에서 관리한다. `Library/`, `Temp/`, `Logs/`, `UserSettings/`와 빌드 결과는 제외한다.
