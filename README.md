# PROJECT RUINS

**The World After Us.** 사람이 사라진 현대 도시가 시간과 기후에 따라 달라지는 과정을 관찰하는 Windows PC 환경 시뮬레이션.

현재 **Phase 02**까지 구현했다. Time Lab에서 0~1000년을 탐색하고 Asset Lab에서 모델의 실제 크기와 방향을 확인할 수 있다. 두 씬은 서로 독립적이다.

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
- [자동화 테스트](Assets/ProjectRuins/Tests/Editor)는 Unity Test Runner의 **EditMode → ProjectRuins.Tests**에서 실행한다. Time Lab 통합 테스트는 일시적으로 Play 모드에 진입한다. 2026-12-16 Phase 02 최종 검증에서 에셋 검사 12건과 기존 20건 모두 통과했다. CLI 실행법과 검증 범위는 [테스트 계획](docs/TEST_PLAN.md)에 있다.

## 환경 확인 기록

| 항목 | Phase 00 확인값 |
| --- | --- |
| 프로젝트와 설치 Editor | `6000.7.0f1` · 리비전 `ea2b73bb28cf` |
| 실행 파일 | `D:\Unity\Editors\6000.7.0f1\Editor\Unity.exe` |
| 렌더링 | URP `17.7.0`, Linear, Standalone 기본 품질 PC → `Assets/Settings/PC_RPAsset.asset` |
| 입력·테스트 | Input System `6.7.0`, 내장 UI Toolkit, 기존 의존성 Unity Test Framework `1.9.0`, `com.unity.ext.nunit` `2.1.1` |
| 대상 | 활성 대상 `StandaloneWindows64`. Editor API에서 Windows x64 지원을 확인했다. 실행 파일 생성과 검증은 Phase 13 범위다. |
| CLI | PATH에서 Unity Hub 별칭을 확인했다. `Unity`와 `unity-cli`는 찾지 못해 설치된 Editor의 절대 경로로 직접 배치를 실행했다. |
| 원본 구조 | `Assets/Scenes/SampleScene.unity`, `Assets/Settings`, `Assets/TutorialInfo`, Input Actions, `Packages`, `ProjectSettings`를 보존했다. |

작업 시작 시 브랜치는 `main`이며 `origin/main`을 추적했다. Git 추적 파일은 `.gitattributes`와 `.gitignore`였다. Unity 프로젝트 폴더들은 미추적 상태였고 사용자가 추가한 LFS 규칙이 작업 트리에 있었다. Git LFS 3.5.1과 [에셋 추적 패턴](docs/ASSET_GUIDE.md)을 확인했다. 생성된 IDE 파일 `*.slnx`와 `.vsconfig`를 무시 규칙에 추가했다.

각 Phase를 완료하고 검증한 뒤 해당 단계의 변경을 `[Phase NN] 한글 작업 요약` 형식으로 로컬에 커밋한다. 원격 Push는 사용자가 GitHub Desktop에서 관리한다. `Library/`, `Temp/`, `Logs/`, `UserSettings/`와 빌드 결과는 제외한다.

## 문서

- [프로젝트 설계](docs/PROJECT_DESIGN.md) · [로드맵과 단계별 완료 조건](docs/ROADMAP.md)
- [아키텍처](docs/ARCHITECTURE.md) · [시뮬레이션 규칙](docs/SIMULATION_RULES.md)
- [에셋 가이드](docs/ASSET_GUIDE.md) · [시각 가이드](docs/VISUAL_GUIDE.md)
- [성능 계획](docs/PERFORMANCE.md) · [테스트 계획 및 결과](docs/TEST_PLAN.md) · [개발 지침](AGENTS.md)

다음 범위는 Phase 03의 첫 교차로 생성이다. 이번 단계에서는 도시 생성, Tripo 요청, 노후화·식생·구조 손상, 최종 그래픽, Windows 배포 빌드를 진행하지 않았다.
