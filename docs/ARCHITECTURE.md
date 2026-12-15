# 아키텍처

## 현재 의존성

| 어셈블리 | 책임 | 경계 |
| --- | --- | --- |
| `ProjectRuins.Simulation` | `SimulationClock`의 시간, 속도, 상태 전환 및 이벤트 | `noEngineReferences`로 Unity 의존성을 차단한다. |
| `ProjectRuins.Runtime` | 시간 공급, UI 입력, 진단용 형상 표현 | Simulation과 Unity 런타임만 참조한다. |
| `ProjectRuins.Editor` | Time Lab 씬과 공유 에셋 생성 및 열기 | Editor에서만 컴파일한다. |
| `ProjectRuins.Tests` | 순수 C# NUnit 테스트와 저장한 씬의 Play 모드 검증 | Editor의 Test Runner에서 실행한다. |

`Assets/ProjectRuins/Scripts`의 어셈블리 정의가 런타임 기본값이다. `Simulation`과 `Editor` 폴더는 자체 어셈블리로 분리했다. 재사용하기 위해 렌더러를 시간 계산에 전달할 필요가 없다.

## 런타임 흐름

1. `SimulationDriver` 한 인스턴스가 시계를 소유한다. 재생 중에만 `Update`에서 `Time.unscaledDeltaTime`을 전달한다. Unity 전역 `timeScale`은 변경하지 않는다.
2. `TimeLabControls`는 같은 오브젝트의 UIDocument에서 UI Toolkit 요소를 가져와 명령을 전달한다. `TimeChanged`가 연도와 슬라이더를, `PlaybackChanged`가 속도, 방향, 재생 상태와 버튼 가용성을 갱신한다. 값 표시에는 `SetValueWithoutNotify`를 사용해 UI 입력이 다시 시계로 돌아가는 일을 막는다.
3. `TimelineProbe`는 Inspector로 연결한 시계를 구독한다. 연도를 전체 구간으로 나눈 비율로 커서 위치와 기둥별 높이를 다시 계산한다. 비활성화할 때 구독을 해제하고 활성화할 때 즉시 현재 상태를 읽는다.
4. 이동과 경계 처리의 기준은 [시뮬레이션 규칙](SIMULATION_RULES.md)이다. 뷰는 이벤트 처리 중 시간 명령을 재귀 호출하지 않는다.

테스트 모형의 기둥 10개는 각각 100년을 나타낸다. 0부터 센 기둥 번호가 i일 때 높이는 `0.55 + 2.1 × clamp(year / 100 - i, 0, 1)`이다. 주황색 커서는 로컬 X 좌표 -5에서 +5로 이동한다. 이 값은 환경의 피해량이나 식생량에 사용하지 않는다.

## 씬 생성과 보존

`TimeLabScene.OpenOrCreate`는 저장된 씬이 있으면 열고, 없을 때만 Unity Editor API로 씬과 필요한 전용 폴더·공유 머티리얼·PanelSettings를 생성한다. 템플릿의 SampleScene과 Build Settings는 유지된다. 기존 씬에 생성기 수정 사항이 자동으로 적용되지는 않는다. 작업한 씬을 덮어쓰기 전에 변경점을 검토한다.

## 후속 모듈의 경계

아래는 확장 방향이다. 이번 단계의 런타임에는 시간과 테스트 표현만 들어 있다.

| 모듈 | 입력과 책임 |
| --- | --- |
| World Generator | Seed에서 교차로 배치, 초기 상태, 오브젝트별 안정적인 ID를 만든다. |
| Asset Pipeline | Editor에서 실제 규격과 출처를 확인한 모델을 프리팹과 연결한다. |
| Climate | 기온, 습도, 강수량, 바람과 프리셋을 계산용 데이터로 공급한다. |
| Decay | 초기 상태, 재질, 기후, 규칙 버전과 절대 연도로 손상 정도를 계산한다. |
| Material | 상태를 URP 재질, 셰이더 파라미터, 필요한 데칼로 변환한다. |
| Vegetation | 안정적인 위치 후보와 기후에서 성장과 분포를 계산하고 인스턴싱 및 LOD를 적용한다. |
| Structural | 손상 임계값을 메시·유리·외벽 단계로 연결한다. |
| Cinematic / UI | 관찰 시점과 시간 명령을 제어하고 실제 상태를 표시한다. |

새로운 공통 설정이 필요하면 ScriptableObject로 편집하고 계산 코드에는 필요한 데이터만 전달한다. 모델 등록, 프리팹 생성과 검증은 Editor에 둔다.
