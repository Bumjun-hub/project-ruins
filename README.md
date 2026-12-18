# PROJECT RUINS

**The World After Us.** 사람이 사라진 현대 도시가 시간과 기후에 따라 달라지는 과정을 관찰하는 Windows PC 환경 시뮬레이션.

**Phase 15**에서 [노면·외벽·유리와 금속 재질](docs/VISUAL_GUIDE.md)을 개선했다. Phase 14의 아침빛과 건물 반사를 유지하면서 도색, 녹과 보도 줄눈의 이끼를 가까이서 비교할 수 있다. 새 화면은 Unity에서 확인한다. 기존 [Windows 배포본과 영상](docs/EP01_RELEASE.md)은 Phase 13 버전이다. 교차로 북쪽의 20m 임시 도로를 자유롭게 오갈 수 있다. 상가와 아파트 8동의 층별 붕괴와 주변 거리의 변화를 재생할 수 있다. 첫 교차로에서 Seed별 배치를 비교하고, Time Lab에서 시간을 탐색하고, Asset Lab에서 모델 규격을 검사할 수 있다. 세 씬은 독립적이다.

EP.01~07은 독립적으로 플레이하고 촬영할 수 있는 지역으로 만들고, EP.08에서 하나의 도시로 연결할 계획이다. 현재는 EP.01을 개발 중이다. [에피소드 로드맵](docs/ROADMAP.md)과 [도시 배치 및 연결 설계](docs/CITY_PLAN.md)를 참고한다.

## EP.01 — The Last Intersection

**Windows에서 바로 플레이**하려면 `ProjectRuins-EP01-Windows-x64.zip`의 압축을 모두 풀고 `ProjectRuins.exe`를 실행한다. 0년에서 **10× → 재생**을 누르거나 **타임랩스 → 거리 진입 → 30초 → 미리보기**를 선택한다. [조작 안내](docs/EP01-Windows.txt)와 [최종 영상 촬영표](docs/EP01_RELEASE.md)를 참고한다.

[내부 QA용 Windows 빌드](docs/PERFORMANCE.md)를 만들었다면 `Builds/QA/ProjectRuinsQA.exe`를 인자 없이 실행해 직접 플레이할 수 있다. 실행 파일과 같은 폴더의 데이터와 DLL을 함께 유지한다. 자동 측정은 `-ruinsBenchmark`를 붙여 실행한다.

1. Unity 6000.7.0f1에서 **Tools → Project Ruins → Open or Create Last Intersection**을 선택하거나 [LastIntersection.unity](Assets/ProjectRuins/Scenes/LastIntersection.unity)를 연다.
2. **Game** 뷰를 16:9로 설정하면 고정 카메라로 교차로가 보인다. **Scene** 뷰에서는 위에서 내려다보거나 거리 가까이 이동할 수 있다. 편집 모드에서도 생성된다.
3. Hierarchy에서 **The Last Intersection**을 선택한다. Inspector의 **World Seed**에 `471`을 입력하고 Enter를 누른다. **Next Seed**는 다음 값으로 이동한다. **Regenerate**는 같은 값으로 다시 만든다.
4. **Reset to 1707**로 기본 배치를 복원한다. 다른 배치를 유지하려면 편집 모드에서 Seed를 변경하고 씬을 저장한다. 생성된 자식의 개별 편집은 재생성할 때 사라진다.
5. **EP.01** 아래의 항목을 선택하면 Inspector에서 ID, 종류, 위치, 배치 크기와 회전을 볼 수 있다.

88 × 88m 안에 상가 4동, 아파트 4동, 차 8대, 신호등 4개, 가로등 16개, 정류장 2곳, 독립 벤치 6개, 쓰레기통 4개, 초기 가로수 32그루가 있다. 도로·횡단보도·인도와 주요 소품의 자리는 고정된다. 건물 위치와 층수, 차량·나무 위치, 색상은 Seed에 따라 달라진다. 신호등·가로등·정류장·벤치·쓰레기통 32곳은 자체 제작 프리팹을 사용한다. 차량은 해치백 4대와 SUV 4대다. 동서 도로의 안쪽과 남북 도로의 바깥쪽에 SUV가 있고 나머지는 해치백이다. 차량은 움직이지 않는다. 상가 네 동은 Phase 05의 3~5층 외형과 글자 없는 색 띠를 사용한다. 건물 8동과 초기 가로수 32그루는 Seed에 맞춰 직접 생성한다. **시점 → 가로수**에서 잎과 뿌리 보호판을, **드론**에서 옥상 설비를 살펴볼 수 있다.

### 거리 시설물 확인

**시점 → 자유 이동**에서 동쪽 상가 앞으로 이동하면 07번 정류장이 보인다. **H**로 UI를 숨기거나 **타임랩스 → 구도 고정**으로 변화를 촬영한다. 이미 열려 있던 씬에서 이전 형상이 보이면 Play를 종료하고 The Last Intersection의 **Regenerate**를 누른다. 개별 시설물의 Inspector에서 제작용 여부를 확인한다. [제작 규격과 등록 카드](docs/ASSET_GUIDE.md)를 참고한다.

기본 Seed `1707`에서 Game 뷰를 1920×1080으로 맞추면 아침 햇빛과 도로 반사, 창호와 보도블록을 같은 구도로 비교할 수 있다. 동쪽 정류장 앞 차량과 상가 유리를 눈높이로 확인하고 **타임랩스 → 거리 진입**에서 가로수와 도로 끝을 살펴본다. 기본 실행에서는 88m 구역 밖의 도로와 건물이 촬영용 배경이다. [조명과 재질 설정](docs/VISUAL_GUIDE.md)은 교차로 씬에만 적용한다.

### Game 뷰에서 교차로 조작하기

Last Intersection 씬을 열고 **Play**를 누른 다음 **Game** 뷰를 클릭한다. 16:9, 1920×1080을 권장한다. 시작할 때 0년에서 멈춰 있다. Windows에 설치된 맑은 고딕을 사용한다.

| 조작 | 동작 |
| --- | --- |
| 아래쪽 연도 버튼·슬라이더 | 0~1000년에서 정수 연도로 이동하고 멈춘다. YEAR는 경과한 연수를 표시한다. |
| 정방향 / 역방향, 재생 / 일시정지 | 방향 버튼을 눌러 전환한다. 끝에 도착하면 반대 방향을 선택해 다시 재생한다. |
| 1×, 5×, 10×, 25×, 100× | 실제 1초에 진행하는 연수다. |
| 기후 | 온대·건조·고온다습·한랭·강풍 해안을 선택하거나 네 슬라이더를 조절한다. 연도 고정 비교는 먼저 일시정지한다. |
| 시점 | 교차로·가로수·모퉁이 상가·횡단보도·자유 이동·드론·북쪽 연결 시험을 선택한다. |
| 타임랩스 | 경로와 시간 범위, 길이를 선택해 미리 보거나 Editor에서 MP4로 저장한다. |
| 0년 비교 | 현재 연도와 재생 상태를 기억하고 초기 모습을 보여 준다. 비교 종료를 누르면 복귀한다. |
| UI 숨김 또는 H | 시간 진행을 유지한 채 UI를 숨긴다. Game 뷰에 포커스를 둔 채 H 또는 Esc로 복원한다. |
| 지표 기준 | 식생·노후화·부식·붕괴의 집계 대상을 확인한다. 열린 메뉴는 같은 버튼 또는 Esc로 닫는다. |

식생은 전체 잡초·덩굴 구간·새 나무 후보 중 표시 가능한 비율이다. 가로수와 지표면 피복 면적은 집계하지 않는다. 노후화는 대표 재질 57개의 평균, 부식은 그중 금속 34개의 평균이다. 붕괴는 부분 붕괴 또는 폐허인 건물 수를 전체 8동과 함께 표시한다.

### 북쪽 연결 시험

1. LastIntersection 씬에서 Play를 누르고 **시점 → 북쪽 연결 시험**을 선택한다. 카메라가 경계에서 11m 떨어진 지점에서 북쪽을 바라본다.
2. **W**를 약 3초 누르면 교차로에서 임시 도로로 넘어간다. 상단 시점 버튼이 **북쪽 · 임시 도로**로 바뀐다. 온대와 건조 기후를 바꾸거나 시간을 앞뒤로 움직여 노면을 비교한다.
3. 처음 바라본 방향을 유지한 채 **S**로 돌아온다. 경계에서 교차로 안쪽으로 20m 넘게 돌아오면 **EP.01 · 연결 해제**가 표시된다. 해제된 상태에서 연도를 바꾸고 다시 **W**로 진입하면 현재 조건을 바로 적용한다. **시점 → 교차로**로 시험을 종료한다.

북쪽 도로는 주택가 접속을 검증하는 임시 구간이다. EP.02의 건물과 다른 방향의 연결은 추후 제작한다. [도시 연결 설계](docs/CITY_PLAN.md)에 접속 규격과 배치를 기록했다.

### 카메라 이동과 타임랩스

1. Play 중 Game 뷰에서 **시점 → 자유 이동**을 고르면 현재 위치에서 시작한다. **드론**은 교차로 상공에서 시작해 수평으로 이동한다. 우클릭 드래그로 방향을 바꾸고 WASD로 이동한다. Q는 하강, E는 상승, Shift는 가속이다. 자유 이동에는 건물 충돌 처리가 없다.
2. **타임랩스**에서 **거리 진입**, **공중 선회**, **구도 고정** 또는 아래의 **건물 붕괴**를 고른다. 현재 Seed와 기후를 사용한다. 0 → 1000년은 초반 변화를 천천히 보여 주며 1000 → 0년은 카메라까지 역순으로 재생한다. 0 → 100년은 일정한 속도다.
3. **10초·20초·30초** 중 길이를 선택하고 **미리보기**로 확인한다. 저장 구도를 맞추려면 Game 뷰를 16:9로 설정한다. 촬영 중에는 UI가 숨겨진다. 끝나거나 Esc로 중단하면 원래 연도와 시점, 재생 상태로 돌아온다.
4. Unity Editor에서 **MP4 저장**을 누르고 완료 표시까지 Play를 유지한다. 프레임마다 렌더링하므로 실제 저장 시간은 영상 길이와 다를 수 있다. 프로젝트의 `Recordings` 아래 촬영별 폴더에 1920×1080, 30 fps 무음 `timelapse.mp4`와 조건·프레임 기록 `frames.csv`, 지역 ID·버전·지역 Seed·기후·연도와 지역 기준 카메라 위치 및 회전 기록 `regions.csv`가 생긴다. 중단하면 미완성 `partial.mp4`가 남을 수 있다. 출력 폴더는 Git에서 제외한다.

### 눈높이에서 거리 보기

기본 Seed 1707에서 Scene 뷰로 동쪽 횡단보도와 모퉁이 상가에 가까이 가면 배수구, 노면 보수 자국, 점자블록과 1층 유리창을 볼 수 있다. [비교 구도와 확인 항목](docs/VISUAL_GUIDE.md)에 카메라 좌표가 있다. Game 뷰의 기본 카메라는 원래 구도를 유지한다.

### 교차로 시간 탐색

**The Last Intersection**을 선택하고 Inspector에서 **World Year**를 움직인다. 0 / 1 / 10 / 25 / 50 / 100 / 1000 버튼으로 바로 이동할 수 있다. 편집 모드와 Play 모드 모두 Game 뷰에서 전체 교차로의 표면과 식생, 건물 형상이 바뀐다. Play 모드에서는 **25 yr/s ▶**로 재생하고 **◀ 25 yr/s**로 되감는다. **Pause** 또는 직접 이동으로 멈춘다.

### 가로수와 외벽 비교

Seed 1713에서 **EP.01 → E-tree-a**를 선택하고 Scene 뷰에서 F를 누른다. 정류장 옆 가로수와 E-corner가 보이는 위치에서 **The Last Intersection → World Year**를 0 → 25 → 100 → 1000 → 0으로 바꾼다. 가로수의 잔가지와 그림자, 창 사이를 타고 오르는 덩굴, 외벽과 함께 사라지는 실외기, 바닥판에 남는 파편을 비교한다. [비교 구도](docs/VISUAL_GUIDE.md)와 [Editor 측정 결과](docs/PERFORMANCE.md)를 기록했다.

### 건물별 붕괴 연출 보기

Play 중 **타임랩스 → 건물 붕괴 → 방향(동·남·서·북) → 상가 또는 아파트 → 붕괴 후 복원 → 10초 → 미리보기**를 누른다. 처음에는 동쪽 상가가 선택된다. 선택한 건물의 Seed와 기후에 맞춰 부분 붕괴 시점부터 8년을 자동으로 잡는다. **붕괴** 또는 **역재생**만 선택해 한 방향으로 볼 수도 있다. **MP4 저장**과 **Esc**는 다른 경로와 같다.

**거리 반응 보기**  온대에서 Seed 1716의 동쪽 상가를 선택하면 45 → 53 → 45년을 볼 수 있다. 상가 왼쪽 보도에 떨어지는 콘크리트와 분진, 가로수의 흔들림과 가로등의 기울기를 비교한다. 자유 이동으로 교차로 중앙에서 동쪽 정류장을 바라보면 차량과 정류장도 함께 보인다. 흔들림은 잠시 후 멎고, 쌓인 먼지는 서서히 옅어진다. 시설물 변형과 바닥 잔해는 시간을 되돌리면 사라진다.

한 층 안에서도 먼저 내려앉는 곳이 다르다. 벽 이음새에서 소량의 먼지가 새고 바닥판이 기울면서 창틀과 난간이 비틀린다. 층이 내려앉을 때 충격 지점에서 콘크리트 가루와 작은 조각이 튀고 새 잔해가 잠깐 움직이다 멈춘다. 움직이는 부분과 잔해는 시각 연출용이다. 충돌 판정과 덩굴 지지면은 부분 붕괴가 시작될 때 한 번에 바뀐다.

온대에서 Seed 1716은 45~53년, Seed 1707은 72~80년에 해당한다. 일반 시간 제어에서도 같은 움직임이 보인다. 1×로 천천히 살펴본다. 높은 배속이나 큰 시간 이동에서는 중간 장면을 건너뛸 수 있다. 시범 대상은 한 동이며 나머지 일곱 동은 기존 단계별 전환을 유지한다.

### 구조물 손상과 붕괴

1. **The Last Intersection → EP.01 → E-corner**를 선택한다. Scene 뷰에서 F를 눌러 가까이 본다.
2. Inspector의 **Glass → Facade → Collapse → Ruins** 버튼으로 그 건물의 유리 파손, 외벽 손상, 부분 붕괴, 폐허 시점으로 이동한다. 연도는 월드 전체에 적용된다. **0**을 누르면 복원된다.
3. 기본 온대, Seed 1713에서는 이 상가의 58년, 60년, 63년, 66년을 비교한다. 위층이 차례로 기울어 떨어지고 바닥판과 기둥, 잔해가 보인다. 벽을 잃은 덩굴도 잘린다. 100년에는 8동 모두 부분 붕괴, 1000년에는 모두 폐허가 된다.

전환 시점은 Seed와 건물 ID, 유형, 층수를 활용하는 창작 규칙이다. 미리 만든 단계별 메시와 MeshCollider를 함께 교체한다. 깨진 유리와 외벽 뒤는 어둡게 표현하며 건물 내부로 들어갈 수 없다. 기후에 따라 Inspector에 표시되는 건물별 손상 연도도 바뀐다.

### 월드 기후와 환경 변화

1. **The Last Intersection → World Year**에서 1년에는 연석, 10년에는 상가 벽, 100년 이후에는 도로 위 어린 나무를 살펴본다. 1000년을 거쳐 25년으로 되돌리면 같은 위치와 크기로 복원된다. 시기와 수량은 Seed와 환경에 따라 다르다.
2. **World Seed**를 1713으로 맞추고 **World Year → 50**을 누른다. **World Climate**에서 **건조 → 고온다습 → 온대**를 선택하며 E-corner 상가의 오른쪽 윗층, 차체의 녹과 도로의 풀을 비교한다. 이 상가의 부분 붕괴는 각각 83년, 42년, 58년에 시작한다.
3. **한랭**과 **강풍 해안**도 비교해 본다. Heat(열), Humidity(습도), Rain(강수), Wind(바람)를 0~1로 직접 조절할 수 있다. **Reset Climate**는 온대(모두 0.5)로 복귀한다. 시계가 재생 중이면 먼저 Pause로 연도를 고정한다. 기후는 같은 월드의 Seed 재생성에서 유지되며 씬에는 저장되지 않는다.
4. **Wear / Rust**는 재질의 노후화·부식 속도, **Glass / Collapse**는 유리 파손과 외벽 손상 이후 구조 변화의 속도 배율이다. 해당 기후가 0년부터 유지됐다고 가정한다. 하늘·조명은 고정하며 비나 눈이 내리는 연출은 포함하지 않는다. [프리셋과 창작 규칙](docs/SIMULATION_RULES.md)을 참고한다.
5. **Weed clumps**는 풀 포기, **Vine sections**는 덩굴 구간, **New trees**는 새 나무 수다. 전체 월드에서 성장해 렌더링 후보가 된 수량이다. 기존 가로수 32그루는 새 나무 집계에서 제외한다.

### 노후화 수치 확인

기본 온대, Seed 1707에서 **EP.01 → E-inner-car**를 선택하고 Inspector의 **World Year**를 10 → 1000 → 10으로 바꾼다. 10년에는 **Wear** 약 11.09%, **Corrosion** 약 14.58%가 표시된다. 상가 `E-corner`는 콘크리트로 계산해 금속 부식도가 0이다.

수치는 선택한 대상의 대표 재질 기준이다. 연도는 교차로 전체가 공유하며 Time Lab과 독립적이다. Seed 재생성 시 현재 연도를 유지한다. 미리보기 연도는 씬에 저장하지 않는다. 가로수는 노후화 대신 성장 규칙을 따른다.

## Asset Lab에서 모델 확인

1. Unity 6000.7.0f1에서 **Tools → Project Ruins → Open or Create Asset Lab**을 선택한다. [AssetLab.unity](Assets/ProjectRuins/Scenes/AssetLab.unity)는 Play 모드에 들어가지 않고도 Scene 뷰에서 확인할 수 있다.
2. [예제 카드](Assets/ProjectRuins/Editor/Records/MetricCase.asset)를 선택하고 Inspector에서 **Validate Record**를 누른다. 측정 결과는 X 2m, Y 1.2m, Z 1m다. 주황색 가로 표시는 정면(+Z)이고 피벗은 바닥 중앙이다.
3. 새 모델은 Project 창에서 모델 또는 프리팹을 우클릭한 뒤 **Project Ruins → Register Model**로 등록한다. 카드에 출처·권한·용도·설계 치수를 기록하고 저장한다.
4. **Preview in Asset Lab**을 누르면 임시 씬에서 눈금자, 1m 큐브와 비교할 수 있다. **Tools → Project Ruins → Validate Asset Records**로 전체 카드를 검사한다. 자세한 사용법과 한계는 [에셋 가이드](docs/ASSET_GUIDE.md)를 참고한다.

## Time Lab 실행

1. Unity Hub에서 `D:\Development\project-ruins`를 **6000.7.0f1**로 연다. 기준 버전은 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)다.
2. [TimeLab.unity](Assets/ProjectRuins/Scenes/TimeLab.unity)를 열거나 **Tools → Project Ruins → Open or Create Time Lab**을 선택한다. 메뉴는 기존 씬을 열고 파일이 없을 때만 생성한다.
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

## 구현 현황

- [SimulationClock](Assets/ProjectRuins/Scripts/Simulation/SimulationClock.cs)은 순수 C# 시계다. [SimulationDriver](Assets/ProjectRuins/Scripts/Core/SimulationDriver.cs)가 Unity의 실제 경과 시간을 공급한다.
- [TimeLabControls](Assets/ProjectRuins/Scripts/UI/TimeLabControls.cs)와 [UI 리소스](Assets/ProjectRuins/UI)는 UI Toolkit을 사용한다. [TimelineProbe](Assets/ProjectRuins/Scripts/Environment/TimelineProbe.cs)는 이벤트로 받은 절대 연도에서 형상을 계산한다.
- [Editor 도구](Assets/ProjectRuins/Scripts/Editor/TimeLabScene.cs)가 Primitive, 공유 URP Lit 재질, 카메라, 조명과 UI 참조를 구성한다. 원본 SampleScene과 Build Settings는 유지한다.
- [IntersectionPlan](Assets/ProjectRuins/Scripts/Simulation/IntersectionPlan.cs)이 순수 C#으로 배치를 계산하고 [IntersectionWorld](Assets/ProjectRuins/Scripts/WorldGeneration/IntersectionWorld.cs)가 제작 프리팹과 절차적으로 생성한 모델을 배치한다.
- [자동화 테스트](Assets/ProjectRuins/Tests/Editor)는 Unity Test Runner의 **EditMode → ProjectRuins.Tests**에서 실행한다. Time Lab과 교차로 통합 테스트는 일시적으로 Play 모드에 진입한다. CLI 실행법과 검증 범위는 [테스트 계획](docs/TEST_PLAN.md)에 있다.

## 환경 확인 기록

| 항목 | Phase 00 확인값 |
| --- | --- |
| 프로젝트와 설치 Editor | `6000.7.0f1` · 리비전 `ea2b73bb28cf` |
| 실행 파일 | `D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe` |
| 렌더링 | URP `17.7.0`, Linear, Standalone 기본 품질 PC → `Assets/Settings/PC_RPAsset.asset` |
| 입력·테스트 | Input System `6.7.0`, 내장 UI Toolkit, 기존 의존성 Unity Test Framework `1.9.0`, `com.unity.ext.nunit` `2.1.1` |
| 대상 | 활성 대상 `StandaloneWindows64`. Editor API에서 Windows x64 지원을 확인했다. Phase 12는 내부 QA용 개발 빌드를 사용한다. Phase 13은 개발 옵션을 끈 Windows x64 배포본을 별도로 만든다. |
| CLI | PATH에서 Unity Hub 별칭을 확인했다. `Unity`와 `unity-cli`는 찾지 못해 설치된 Editor의 절대 경로로 직접 배치를 실행했다. |
| 원본 구조 | `Assets/Scenes/SampleScene.unity`, `Assets/Settings`, `Assets/TutorialInfo`, Input Actions, `Packages`, `ProjectSettings`를 보존했다. |

작업 시작 시 브랜치는 `main`이며 `origin/main`을 추적했다. Git 추적 파일은 `.gitattributes`와 `.gitignore`였다. Unity 프로젝트 폴더들은 미추적 상태였고 사용자가 추가한 LFS 규칙이 작업 트리에 있었다. Git LFS 3.5.1과 [에셋 추적 패턴](docs/ASSET_GUIDE.md)을 확인했다. 생성된 IDE 파일 `*.slnx`와 `.vsconfig`를 무시 규칙에 추가했다.

각 Phase를 완료하고 검증한 뒤 해당 단계의 변경을 `[Phase NN] 한글 작업 요약` 형식으로 로컬에 커밋한다. 원격 Push는 사용자가 GitHub Desktop에서 관리한다. `Library/`, `Temp/`, `Logs/`, `UserSettings/`와 빌드 결과는 제외한다.

## 문서

- [프로젝트 설계](docs/PROJECT_DESIGN.md) · [로드맵과 단계별 완료 조건](docs/ROADMAP.md)
- [아키텍처](docs/ARCHITECTURE.md) · [시뮬레이션 규칙](docs/SIMULATION_RULES.md)
- [에셋 가이드](docs/ASSET_GUIDE.md) · [시각 가이드](docs/VISUAL_GUIDE.md)
- [성능 측정 및 결과](docs/PERFORMANCE.md) · [테스트 계획 및 결과](docs/TEST_PLAN.md) · [개발 지침](AGENTS.md)

Phase 11의 외부 모델 검수·통합은 승인된 모델과 권리 자료가 준비될 때 진행한다.
