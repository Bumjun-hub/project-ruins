# PROJECT RUINS 제작 기록

[프로젝트 소개와 다운로드](../README.md) · [AI 활용 사례](#ai-활용-사례) · [구현과 검증](#구현과-검증) · [실행 방법](#실행-방법) · [향후 계획](#향후-계획)

이 문서는 EP.01과 EP.02의 제작 과정과 단계별 검증 결과를 정리합니다. 시간과 기후에 따른 도시 변화는 창작을 위해 설계한 규칙입니다. README의 각 지역 전후 화면은 Seed 1707, 온대, 같은 카메라와 아침 조명으로 촬영했습니다.

## EP.02 · Silent Neighborhood

[Windows 데모 v0.3.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.3.0)에서는 주택 8채의 정원에서 시작한 식생이 울타리와 보도를 넘어 도로로 번집니다. [가로 영상](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Landscape-30s.mp4)의 **5~10초**에는 마당의 의자가 기울고, **16~23초**에는 지붕이 꺼지면서 서까래가 드러납니다.

처음 촬영했을 때는 나무가 마당 가구와 겹치고 잎이 지붕을 가렸습니다. 식생이 자랄 수 있는 자리에서 포장된 마당을 빼고 카메라 위치를 조정했습니다. [검증 기록](TEST_PLAN.md#phase-25--ep02-주택-손상과-생활-흔적)과 [두 지역의 성능 비교](PERFORMANCE.md#phase-26--주택가와-교차로)에서 결과를 볼 수 있습니다.

## EP.01 · The Last Intersection

[Windows 데모 v0.2.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.2.0)에서는 88 × 88m 교차로의 상가 4동, 아파트 4동, 차량 8대와 가로수 32그루가 시간에 따라 변합니다. 같은 거리에서 온대·건조·고온다습·한랭·강풍 해안을 비교할 수 있습니다.

[가로 30초 영상](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Landscape-30s.mp4)의 **9~17초**에는 동쪽 상가의 바닥판이 차례로 내려앉습니다. [세로 15초 영상](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Vertical-15s.mp4)은 한자리에서 교차로의 1,000년을 보여줍니다.

## AI 활용 사례

### 역할과 작업 방식

| 담당 | 실제로 맡은 일 |
| --- | --- |
| **본인 · 기획과 디렉팅** | 도시의 변화와 촬영이라는 주제를 정하고, 결과물을 보며 건물 외관·붕괴 방식·지역 연결 방향을 결정했습니다. 유료 모델은 생성할 대상과 설정을 건별로 승인했습니다. |
| **Codex** | 요구사항을 개발 단계와 검증 항목으로 정리하고 C#·HLSL 코드, Unity Editor 도구, 자동 테스트와 빌드 스크립트를 작성했습니다. 촬영 결과와 로그를 대조하고 수정 이력을 Git에 기록했습니다. |
| **Tripo Studio · MCP** | 텍스트 프롬프트로 소형차와 SUV를 한 대씩 생성하고 FBX로 내보냈습니다. 두 모델을 각각 네 곳에 배치했습니다. |
| **Blender · Unity** | Blender에서 차량 치수·축·피벗과 거리별 메시를 정리했습니다. Unity에서 재질과 노후화를 연결하고 실제 플레이 화면을 검증했습니다. |

### 1. 생성한 차가 요청과 다를 때

첫 프롬프트에서 4도어 세단을 요청하고 차체·유리·바퀴의 재질을 구분해 달라고 했습니다. 실제 결과는 해치백에 가깝고 재질도 하나였습니다. 이 차를 소형차로 채택하고, 셰이더에서 어두운 상단 영역을 유리로 추정해 차체의 녹과 유리 오염을 다르게 표현했습니다. 파일과 등록 카드에는 최초 이름인 `Sedan`이 남아 있습니다.

첫 차량의 크레딧 사용량을 검토한 뒤, SUV는 생성 전에 **H3.5, 2K, 조명 제거, PBR**을 선택하고 불필요한 추가 옵션을 껐습니다. 화면의 예상 비용과 실제 차감액을 구분하고, 재생성은 별도 승인 대상으로 정했습니다. 생성 단계의 삼각형 상한과 게임에서 사용할 메시 예산도 따로 관리했습니다.

| SUV 제작 단계 | 삼각형 수 | 용도 |
| --- | ---: | --- |
| Tripo 생성 원본 | 1,940,180 | 실루엣과 세부 형태 확인 |
| Blender 가공 후 근거리 | 28,000 | 차체와 바퀴를 가까이서 관찰 |
| Blender 가공 후 원거리 | 5,450 | 교차로 전경과 드론 촬영 |

SUV를 요청할 때는 초기 상태와 시간에 따라 바뀌어야 할 부분을 구분했습니다. 녹과 식생을 모델에 미리 넣으면 0년으로 되돌렸을 때도 남기 때문입니다.

> No logos, text, plate numbers, people, scenery, ground plane, baked shadows, rust or vegetation.
>
> — SUV 생성 프롬프트 중 일부

[차량별 프롬프트 원문·사용 근거·비용 관리 기준](ASSET_GUIDE.md) · [차량 표면 셰이더](../Assets/ProjectRuins/Shaders/StreetSurface.shader)

### 2. 더 화려한 시안을 되돌린 이유

동쪽 상가에 매장 세 곳과 간판을 넣고, 이후 9층 업무 빌딩으로도 바꿔 봤습니다. 제가 원한 첫 장면은 특정 매장보다 **교차로 전체가 먼저 보이는 거리**였습니다. 네 상가를 간판 문구가 없는 3~5층 외관으로 복원하고, 커피점과 서점은 별도 건물로 만들 때 다시 검토하기로 했습니다.

외관을 확정한 뒤에는 같은 카메라로 촬영해 재질만 바꿨을 때의 차이를 비교했습니다. 아래 두 화면은 모두 동쪽 상가의 **37년째** 모습입니다.

| Phase 14 · 기존 외벽과 금속 띠 | Phase 15 · 기공, 도장 벗겨짐과 산화 |
| --- | --- |
| ![기존 상가 외벽의 흐린 얼룩과 금속 띠](images/shop-phase14.png) | ![같은 위치에서 콘크리트와 금속 부식의 질감이 구분되는 모습](images/shop-phase15.png) |

[외관 변경 이력](ROADMAP.md) · [동일 구도 촬영 기준](VISUAL_GUIDE.md) · [1K 표면 텍스처 생성 코드](../Assets/ProjectRuins/Scripts/Editor/SurfaceGrain.cs)

### 3. 붕괴 장면을 어떻게 검증했나

“건물이 더 현실적으로 무너졌으면 좋겠다”는 피드백을 **어느 구획이 먼저 내려앉는지, 아래층에 닿을 때 속도가 바뀌는지, 되감으면 같은 위치로 돌아오는지**로 나눴습니다. 한 동에서 시작해 8동에 적용하고, 창문 구획별 낙하와 외벽 회전, 충격 직후의 분진과 잔해 움직임을 차례로 추가했습니다.

동쪽 상가의 기둥·보·바닥판을 분리한 뒤 Blender에서 대표 구획의 낙하와 충돌을 미리 계산해 적용했습니다. Unity에서는 연도에 해당하는 위치와 기울기를 읽어 파편, 분진, 카메라 진동과 충격음의 시점을 맞췄습니다. 나머지 일곱 동은 기존 층별 붕괴 방식을 유지합니다.

![동쪽 상가의 바닥판이 기울며 충돌 지점에서 먼지가 퍼지는 장면](images/ep01-collapse.png)

[초기 버전과 비교하기](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Media.zip) · ZIP을 모두 풀고 `EP01/Compare.html`에서 붕괴 장면을 선택한 뒤 경계선을 움직여 보세요.

거리 반응을 추가한 첫 왕복 촬영 테스트에서는 대응하는 프레임 150쌍 중 145쌍의 화면 해시가 달랐습니다. 검증 과정에서 월드 중복 생성을 피하고 씬 준비 후 한 프레임을 기다리도록 고쳤습니다. 동쪽 상가를 **45 → 53 → 45년**으로 다시 촬영했을 때 150쌍의 인코딩 전 화면 해시가 모두 일치했습니다. [검증 기록](TEST_PLAN.md)에는 실패 원인과 수정 후 촬영 조건을 함께 남겼습니다.

[붕괴 순서 계산](../Assets/ProjectRuins/Scripts/Simulation/CollapseSequence.cs) · [층별 움직임](../Assets/ProjectRuins/Scripts/WorldGeneration/CollapseView.cs)

## 구현과 검증

**초기 상태, Seed, 대상 ID, 연도, 기후와 규칙 버전**에서 해당 시점의 상태를 계산합니다. 그래서 55년으로 바로 이동한 결과와 1,000년을 거쳐 55년으로 돌아온 결과가 같습니다.

| 기능 | 구현 |
| --- | --- |
| 시간과 기후 | [순수 C# 시계](../Assets/ProjectRuins/Scripts/Simulation/SimulationClock.cs)가 연도 변경을 알리고, [기후 규칙](../Assets/ProjectRuins/Scripts/Simulation/ClimateModel.cs)이 노후화·부식·손상 속도를 조절합니다. |
| 도시와 식생 | [배치 계산](../Assets/ProjectRuins/Scripts/Simulation/IntersectionPlan.cs)과 [Unity 월드 생성](../Assets/ProjectRuins/Scripts/WorldGeneration/IntersectionWorld.cs)을 분리했습니다. 식생은 GPU 인스턴싱과 거리별 모델을 사용합니다. |
| 재질과 조명 | URP와 HLSL로 [균열·녹·이끼](../Assets/ProjectRuins/Shaders/SurfaceDecay.hlsl)를 표현합니다. [건물별 높이 데이터](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetLightMap.cs)로 붕괴 전후의 유리 반사를 근사합니다. |
| 촬영 | [카메라 경로](../Assets/ProjectRuins/Scripts/Camera/CinematicCamera.cs)와 연도를 함께 제어합니다. [Editor 촬영 도구](../Assets/ProjectRuins/Scripts/Editor/EpisodeMedia.cs)는 UI 없는 영상과 프레임별 촬영 조건을 저장합니다. |

**화면과 숫자를 함께 확인했습니다.** Phase 12의 첫 Windows 개발 빌드에서는 식생 지표가 56%여도 도로의 풀이 보이지 않았습니다. GPU 인스턴싱 재질을 빌드에 포함한 뒤 실제 화면을 확인하고, 그 상태에서 최적화 전후를 측정했습니다.

| 검증 환경 | 관찰한 결과 |
| --- | --- |
| Phase 12 · Windows 개발 빌드 | 1,000년 고정 전경의 식생 제출 시간은 1.027 → 0.135ms로 줄었고 GPU 시간은 3.73 → 4.31ms로 늘었습니다. |
| Phase 13 · Windows 단독판 | 네트워크가 제한된 환경에서 두 번 실행해 조작과 화면 복원을 확인했습니다. Unity 서버 주소 조회 실패가 기록됐지만 플레이는 가능했습니다. |
| Phase 15 · Unity Editor | 17개 구도의 전후 이미지 34장을 비교했습니다. 재질 개선 후 1,000년 전경의 평균 프레임 간격은 9.62 → 10.27ms로, Editor 전체 할당량은 약 8MiB 늘었습니다. |
| Phase 22 · Windows 개발 빌드 | 100배속에서 식생 계산 시간이 평균 1.63 → 0.70ms로 줄었습니다. 최적화 전후 다섯 구도의 화면을 대조해 픽셀이 일치하는지 확인했습니다. |
| Phase 22 · 최종 검증 | Unity 자동 테스트 140건을 모두 통과했습니다. 배포 ZIP을 새로 풀고 두 번 실행해 같은 연도의 화면이 일치하는지 확인했습니다. |

측정 기준은 RTX 3060 Ti 8GB, 1920×1080입니다. Phase 22의 전용 GPU 메모리 최고 표본은 410.7MiB에서 537.5MiB로 늘었습니다. [측정 조건과 전체 결과](PERFORMANCE.md) · [테스트 계획과 실행 기록](TEST_PLAN.md)

## 실행 방법

1. Git LFS를 설치하고 저장소 루트에서 `git lfs pull`로 차량 FBX를 받습니다.
2. Unity Hub에서 프로젝트를 [Unity 6000.7.0f1](../ProjectSettings/ProjectVersion.txt)로 엽니다. [패키지 설정](../Packages/manifest.json)은 URP 17.7.0, Input System 6.7.0을 사용합니다.
3. 주택가는 **Tools → Project Ruins → Open or Create Silent Neighborhood**에서 [독립 씬](PLAY_GUIDE.md#주택가에서-시작하기)을 엽니다. 교차로는 **Tools → Project Ruins → Open or Create Last Intersection**에서 [교차로 씬](../Assets/ProjectRuins/Scenes/LastIntersection.unity)을 엽니다. 기본 Seed는 `1707`입니다.
4. **Play**를 누르고 **Game** 뷰에서 원하는 장면을 선택합니다. 아래는 교차로에서 시작할 때의 조작입니다.

| 보고 싶은 장면 | 조작 |
| --- | --- |
| 30초 동안 흐르는 도시의 천 년 | **타임랩스 → 거리 진입 → 0 → 1000년 → 30초 → 미리보기** |
| 동쪽 상가의 붕괴와 복원 | **타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 후 복원 → 10초 → 미리보기** |
| 같은 해의 기후 차이 | **55년**에서 일시정지하고 **기후 → 건조 → 고온다습 → 온대**를 선택합니다. |
| 북쪽 주택가 | **시점 → 북쪽 주택가**에서 `W`로 진입하고 `S`로 돌아옵니다. [독립 씬 조작법](PLAY_GUIDE.md#주택가에서-시작하기)도 확인할 수 있습니다. |

[상세 조작법 · Time Lab · Asset Lab](PLAY_GUIDE.md) · [Windows 빌드와 영상 제작](EP01_RELEASE.md) · [자동 테스트](../Assets/ProjectRuins/Tests/Editor)

## 향후 계획

### 일곱 지역을 하나의 도시로 · EP.03~08

EP.01~07은 각각 독립적으로 플레이하고 촬영할 수 있게 제작합니다. 새 지역을 만들 때마다 기존 지역과 연결해 보고, EP.08에서는 여섯 구간을 양방향으로 이동하면서 같은 시간과 기후를 공유하도록 설계했습니다.

| 에피소드 | 지역과 연결 계획 | 관찰할 변화 |
| --- | --- | --- |
| EP.03 · Forgotten Highway | 교차로 남쪽 고속도로 | 도로 침식과 교량 붕괴 |
| EP.04 · Empty Mall | 교차로 동쪽 쇼핑몰 | 지붕 손상과 실내 식생 |
| EP.05 · The Last Station | 교차로 서쪽 기차역 | 열차 부식과 철로를 뒤덮는 식생 |
| EP.06 · Sunken City | 해안도시 독립판과 북쪽 임시 접속로 | 수위 변화와 침수 |
| EP.07 · Industrial Graveyard | 고속도로와 해안도시를 잇는 공업단지 | 철골 구조물 붕괴 |
| EP.08 · The World After Us | 일곱 지역 통합판과 기존 독립판 유지 | 같은 조건에서 지역별 변화 비교와 연속 촬영 |

앞으로는 각 단계에서 **제작 의도, AI에 전달한 요청, 채택하거나 보류한 이유, 같은 조건에서 찍은 전후 화면**을 함께 기록할 계획입니다. 유료 생성은 옵션과 예상 비용을 확인하고, 실제 사용량이 확인된 경우에만 비용 기록에 반영합니다.

[전체 개발 로드맵](ROADMAP.md) · [도시 연결 설계도](CITY_PLAN.md) · [프로젝트 설계](PROJECT_DESIGN.md) · [아키텍처](ARCHITECTURE.md) · [시뮬레이션 규칙](SIMULATION_RULES.md)
