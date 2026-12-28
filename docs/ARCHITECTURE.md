# 아키텍처

## 지역 연결 기반

EP.01~07의 지역 데이터는 독립 실행과 EP.08 통합 실행에서 공유한다. [도시 연결 설계](CITY_PLAN.md)에 지역 좌표·접속점·식별자, 공통 시계와 기후, 지역별 로드·해제 및 기존 코드의 변경 지점을 정리했다. Phase 11.6에서는 교차로 한 곳을 세션 호스트로 두고 북쪽 시험 구간만 활성화한다.

- [CityPlan](../Assets/ProjectRuins/Scripts/Simulation/CityPlan.cs)은 지역 ID, 버전과 접속 단면을 관리한다. EP01은 원래 Seed를 유지하며, NorthTrial은 도시 Seed와 고정 ID로 Seed를 정한다. 접속 조건 검증과 Seed 계산에는 Unity 의존성이 없다.
- [CitySession](../Assets/ProjectRuins/Scripts/Simulation/CitySession.cs)이 시계·기후·도시 Seed를 소유한다. IntersectionWorld가 프레임마다 세션을 한 번 진행하고 시간·기후 변경 때 교차로와 연결부의 표면을 한 번에 갱신한다. 이웃에는 별도 시계, 입력, HUD, 카메라 또는 조명을 생성하지 않는다.
- [NorthRoadView](../Assets/ProjectRuins/Scripts/WorldGeneration/NorthRoadView.cs)는 기존 북쪽 배경 차도 하나를 20m 진입 구간과 그 뒤의 원경으로 교체한다. 연결부가 노후도 맵의 마지막 여유 픽셀을 사용한다. UV0에 종방향 좌표·길이 절반·원래 도로 슬롯을 저장한다. 양끝 3m는 원래 도로 노후도와 보간한다. 기존 양옆 보도는 유지하고 진입 전후 차도와 보도에 BoxCollider 6개를 제공한다. 해제 시 배경을 복원하고 두 메시와 연결부 루트를 해제한다.
- 지역 이동·회전 시 표면 무늬와 접촉 그림자는 지역 기준, 조명과 그림자 투영은 월드 기준으로 계산한다. 식생은 기존 루트 행렬을 인스턴스와 거리 판정에 공통으로 사용한다. CinematicCamera가 촬영 경로의 지역 좌표를 월드로 변환하고 시점을 준비한 뒤 해당 연도를 적용해 저장한다. 구도 고정은 이미 월드 좌표인 카메라를 유지한다.

## 현재 의존성

| 어셈블리 | 책임 | 경계 |
| --- | --- | --- |
| `ProjectRuins.Simulation` | 시계, 교차로 배치와 검증, 노후화 계산 | `noEngineReferences`로 Unity 의존성을 차단한다. |
| `ProjectRuins.Runtime` | 시간 공급, UI 입력, 진단용 형상과 교차로 표현 | Editor 실행 취소 연동은 UNITY_EDITOR 조건으로 제외한다. |
| `ProjectRuins.Editor` | 세 씬 생성과 열기, 모델 등록·검증·미리보기, 교차로 Inspector | Editor에서만 컴파일한다. |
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

## Phase 02 에셋 관리

- `AssetRecord`는 모델을 참조하는 Editor 전용 ScriptableObject다. 출처·권리와 제작 기준을 프리팹 데이터와 분리한다. 프로젝트에 저장된 등록 카드와 모델은 Unity GUID를 통해 연결된다.
- `AssetCatalog`는 요청 시에만 등록 카드를 검색한다. 한 모델을 다시 등록해도 기존 정보를 보존한다. 전체 검사에서 같은 모델의 중복 카드도 보고한다.
- `AssetValidation.Check`는 측정 결과와 오류 목록을 반환한다. Inspector와 전체 검사에서 같은 규칙을 사용한다. 메시와 공유 머티리얼을 읽고 원본을 수정하지 않는다.
- `AssetLabScene`은 저장된 기준 씬과 별도의 임시 미리보기 씬에 같은 비교 환경을 구성한다. 검사용 모델은 `Prefabs/Test`에 두며 Time Lab과 테스트 머티리얼을 공유한다. 편집 중인 씬을 전환하기 전에 Unity 저장 창을 사용한다.

## Phase 03 교차로 생성

1. `IntersectionPlan.Generate(seed)`가 원점 중심의 88m 정사각형을 교차로 중앙, 진입로 4개, 인도와 건물 부지를 포함한 블록 4개로 나눈다. 동쪽 도로와 북동쪽 블록을 기준으로 90도씩 회전한다. 배치 규칙은 v1이다.
2. `Site`는 ID, 종류, X/Z 중심, 폭과 깊이, 90도 단위 회전과 외형 결정값을 담는다. ID는 방향과 용도를 조합한다. 예를 들어 `E-corner`는 동쪽 도로에 면한 모퉁이 상가다. Seed와 ID별 고정 정수 해시에서 배치와 외형 값을 얻는다. 같은 규칙에서 다른 항목의 난수 호출 횟수는 영향을 주지 않는다.
3. `IntersectionPlan.Validate`는 평면 직사각형으로 월드 범위, ID 중복, 같은 층의 배치 간 겹침과 바닥 포함 관계를 검사한다. 차량은 한 도로에, 건물과 거리 소품은 한 블록에 완전히 들어가야 한다. 표면끼리 경계가 닿는 것은 허용한다. 개별 삼각형이나 물리 충돌을 검사하는 기능은 없다.
4. `IntersectionWorld`는 컴포넌트 활성화와 명시적 재생성 시에만 배치를 계산한다. 생성한 89개 `WorldSite`는 현재 배치 정보를 제공한다. 도로·블록 9개와 그 위의 대상 80개다. `StreetGeometry`와 `BlockMesh`가 단순 형상을 대상별 메시로 합치고 색상별로 서브메시를 나눈다. 기본색은 Lab Stone 복제본을 사용한다. 아스팔트·도색·보도·외벽·창문·수관은 씬에 연결된 Street Surface 셰이더로 구별한다. 생성한 재질은 월드 내부에서 공유한다.
5. `LastIntersection.unity`는 월드 설정, 카메라와 조명만 보관한다. 생성한 임시 계층과 메시·재질은 이전 결과를 교체하거나 비활성화할 때 해제한다. 식별자는 `WorldSite.Id`를 사용한다. 재생성 전에 얻은 Unity 오브젝트 참조는 새 배치에 재사용하지 않는다.

## Phase 03.5 교차로 렌더링

`IntersectionLighting`은 씬 생성 시 태양과 환경광, 하늘 재질, 카메라의 URP 설정과 전역 Volume을 연결한다. 기존 씬을 열 때 설정을 덮어쓰지 않는다. 노면 무늬는 월드 좌표를 기준으로 이어지고 창틀과 블라인드는 메시의 UV를 사용한다. 배경은 Morning Sky 셰이더에서 그리므로 배치 ID와 충돌 영역이 생기지 않는다.

## Phase 04 노후화 계산

[DecayModel](../Assets/ProjectRuins/Scripts/Simulation/DecayModel.cs)은 생성 시 불변 초기 상태와 재질별 속도를 보관한다. `Evaluate(year, environment)`는 절대 연도의 `DecayState`를 반환한다. ID별 편차는 기존 배치 해시 함수를 공유하며 손상 종류와 규칙 버전으로 키를 분리한다. [계산 규칙](SIMULATION_RULES.md)을 참고한다.

## Phase 05 교차로 표면

1. `IntersectionWorld.Clock`은 교차로 전용 시계다. Inspector의 시간 명령과 Play 모드의 재생은 같은 시계를 쓴다. 활성화할 때 `TimeChanged`를 구독하고 비활성화할 때 해제한다.
2. `WorldSite`는 생성할 때 대표 재질과 필요한 보조 재질의 모델을 준비한다. 유리, 금속 테두리, 정류장 좌석은 ID에 각각 `/glass`, `/trim`, `/seat`를 붙인다. Inspector는 대표 상태를 읽는다.
3. 생성 직후와 연도 변경 시에만 57개 대상의 상태를 월드 소유의 선형 RGBAFloat 텍스처 한 줄에 쓴다. R은 대표 노후도, G는 금속 부식도, B는 유리 노후도, A는 목재용 노후도다. UV1에 기록한 정수로 조회하며 0번은 가로수를 위해 비워 둔다.
4. [Street Surface](../Assets/ProjectRuins/Shaders/StreetSurface.shader)가 정점에서 상태를 읽고 [SurfaceDecay](../Assets/ProjectRuins/Shaders/SurfaceDecay.hlsl)가 월드 좌표와 재질 종류로 마스크를 계산한다. 연도 탐색 시 메시·재질·텍스처를 교체하지 않는다. Seed 재생성 시에는 이전 자원을 해제하고 현재 연도를 새 배치에 적용한다.

## Phase 05.5 거리 표면

- [StreetDetail](../Assets/ProjectRuins/Shaders/StreetDetail.hlsl)은 0년부터 보이는 포장 이음매, 보수 자국, 맨홀, 보도 줄눈과 점자블록을 월드 좌표로 그린다. 이후 SurfaceDecay가 같은 표면 위에 연도별 변화를 적용한다.
- 도로 메시 하나에 금속 배수구 6개를 합친다. 도로의 G 채널은 배수구 전용 강철 모델(`/grate`)에서 온다. 대표 재질인 아스팔트의 부식도는 0으로 유지한다.
- `_Finish`는 기존 재질 종류와 노후화 경로를 유지한다. `_Detail`은 벽돌·석재·패널·연석·쇼윈도·출입문 유리를 구분한다. 창의 각도와 위치에 따른 실내와 맞은편 건물의 상은 셰이더에서 근사한다. 유리 너머에 별도 모델이나 반사 카메라가 없다.
- 네 상가는 Phase 05의 유리창과 글자 없는 색 띠를 사용한다. 1층과 상층 유리 모두 기존 창 재질을 쓰고, 손상 시 같은 위치에 깨진 개구부를 만든다. 아파트의 출입문과 발코니, 배관은 유지한다.

## Phase 06 식생

- [VegetationPlan](../Assets/ProjectRuins/Scripts/Simulation/VegetationPlan.cs)은 월드를 생성할 때 검증한 배치에서 후보 목록을 만든다. 배치와 덩굴은 같은 `Site.FacadeHeight`를 사용한다. 기존 가로수는 ID로 원래 Transform에 연결한다.
- `IntersectionWorld`는 생성 직후와 시간 변경 이벤트, 월드 기후 입력 시 [VegetationView](../Assets/ProjectRuins/Scripts/WorldGeneration/VegetationView.cs)를 갱신한다. 절대 연도로 다시 계산하고 생성 시 확보한 행렬 배열을 재사용한다.
- [PlantMeshes](../Assets/ProjectRuins/Scripts/WorldGeneration/PlantMeshes.cs)가 식생 v3에서 도입한 일곱 종류별로 근거리와 원거리 메시 총 14개를 만든다. [RuinsVegetation](../Assets/ProjectRuins/Shaders/Resources/RuinsVegetation.shader)은 월드 생성 시 Resources에서 로드하며 씬에 별도 셰이더 참조를 요구하지 않는다.
- Game과 Scene 카메라 렌더링 직전에 거리별 메시를 선택하고 같은 메시를 최대 256개씩 `Graphics.RenderMeshInstanced`에 전달한다. 후보별 GameObject나 Collider는 만들지 않는다. 재생성과 비활성화 시 렌더 콜백을 해제하고 메시와 공유 재질을 정리한다.

## Phase 08 월드 기후

- [ClimateModel](../Assets/ProjectRuins/Scripts/Simulation/ClimateModel.cs)은 Unity에 의존하지 않는 프리셋과 배율을 제공한다. 프리셋과 직접 입력 모두 같은 DecayEnvironment 검증을 거친다.
- IntersectionWorld.SetClimate는 시계를 유지하고 기후가 달라졌을 때만 건물별 전환 연도와 월드 재질의 수분을 갱신한다. 현재 연도를 다시 적용해 구조물 메시·충돌 판정과 표면 상태 텍스처를 먼저 바꾸고 식생을 계산한다.
- 같은 월드의 Seed 재생성은 기후를 유지한다. 프리셋과 수동 입력은 씬에 저장하지 않는다. 날씨 입자나 하늘, 조명 전환은 적용하지 않는다.

## Phase 09 교차로 UI

- 교차로의 IntersectionWorld.Start가 Play 모드에만 [IntersectionHud](../Assets/ProjectRuins/Scripts/UI/IntersectionHud.cs)를 붙인다. UI Toolkit 문서·스타일·테마는 [UI/Resources](../Assets/ProjectRuins/UI/Resources)에서 로드한다. Time Lab과 별도 패널을 사용하며 씬 파일을 변경하지 않는다.
- 화면은 1600×900을 기준으로 확장한다. Windows의 malgun.ttf를 런타임에 TextCore SDF로 읽고 Standard 텍스트 생성기를 사용한다. 폰트 파일은 배포물에 복사하지 않는다.
- IntersectionWorld.ApplyYear에서 기존 표면 순회 중 노후화·금속 부식·붕괴를 합산한다. 식생을 갱신한 뒤 StateChanged를 발행한다. HUD는 이 이벤트와 PlaybackChanged만 구독하고 H·Esc 입력은 설치된 Input System으로 확인한다.
- 식생 분모는 가로수를 제외한 모든 후보 수다. 분자는 거리별 LOD 제출 전 성장 임계값과 지지벽 조건을 통과한 수다. 각 덩굴 구간은 한 항목으로 센다. 노후화·부식은 대상별 대표 재질의 산술평균이다. 건물은 부분 붕괴 이상을 센다.
- 초기 비교는 시계를 일시정지하고 0년으로 이동한다. 비교 중 시간·기후 입력은 잠그며 종료 시 연도와 재생 상태를 되돌린다. 고정 시점 네 개는 기존 Main Camera를 이동한다.

## Phase 10 시네마틱 카메라

- [CinematicCamera](../Assets/ProjectRuins/Scripts/Camera/CinematicCamera.cs)는 교차로 HUD가 소유한다. 고정·자유·드론이 Main Camera를 공유한다. 촬영을 시작하면 시계를 멈추고 연도·배속·재생 상태와 카메라 자세를 보관한다. 종료·취소·비활성화 시 복원한다. Seed나 기후가 바뀌면 촬영을 중단한다.
- [TimelapseShot](../Assets/ProjectRuins/Scripts/Camera/TimelapseShot.cs)은 양 끝을 포함한 프레임 번호로 절대 연도와 위치·회전을 계산한다. 거리 진입은 베지어 곡선, 공중 선회는 원호, 고정은 시작 자세를 사용한다. 1000년 시간 곡선은 진행률의 세제곱이다. 미리보기는 실제 경과 시간에 맞춰 프레임을 선택한다.
- Editor에서만 [IntersectionMovie](../Assets/ProjectRuins/Scripts/Editor/IntersectionMovie.cs)가 출력기를 등록한다. LateUpdate에서 한 프레임씩 시계를 이동하고 카메라를 전용 RenderTexture에 그린다. RGBA32로 읽은 이미지를 UnityEditor.Media.MediaEncoder에 전달한다. 인코더를 닫은 뒤 완료본의 이름을 변경한다. 같은 환경에서 두 촬영의 CSV를 비교하면 압축 전 픽셀 해시까지 대조할 수 있다.

## Phase 11 거리 시설물

- Editor의 [FurnitureBaker](../Assets/ProjectRuins/Scripts/Editor/FurnitureBaker.cs)가 근경과 원경 메시, 재질, LODGroup과 등록 카드를 만든다. 프리팹 루트에 LOD0, 자식에 LOD1을 둔다. 벤치·쓰레기통은 화면 비율 0.08, 나머지는 0.16을 전환 기준으로 사용한다.
- [FurnitureSet](../Assets/ProjectRuins/Scripts/WorldGeneration/FurnitureSet.cs)은 월드 생성 때 EP01의 다섯 모델을 불러온다. 프리팹·메시·슬롯이 누락되면 경고와 함께 해당 종류만 기존 테스트 형상으로 대체한다. WorldSite.Production으로 구분한다.
- 두 메시를 배치별로 복제해 UV1에 같은 노후화 슬롯을 지정하고 월드의 공유 재질을 연결한다. 원본은 수정하지 않는다. 신호등은 방향에 따라 한 가지 신호만 켠다. 정류장은 유리와 목재의 상태를 분리한다. 재생성 시 복제한 메시를 월드와 함께 해제한다.

## Phase 11.1 시범과 11.3 건물 8동 붕괴

1. StructurePlan의 부분 붕괴 연도와 RemainingFloors가 손상 범위를 결정한다. [CollapseSequence](../Assets/ProjectRuins/Scripts/Simulation/CollapseSequence.cs) v3는 건물 가장자리에서 안쪽으로 전파되며 깊이 방향은 Seed가 정한 시작점에서 양쪽으로 퍼진다. 같은 열 안에서는 아래층이 먼저 도착한다. 이 8년 구간은 화면 연출용 창작 규칙이다.
2. [CollapseView](../Assets/ProjectRuins/Scripts/WorldGeneration/CollapseView.cs)는 상가와 아파트 8동에 각각 존재한다. 부분 붕괴 메시를 만들 때 사라질 외벽의 창문·창틀·실외기를 같은 구획과 층의 메시로 보낸다. 측면 창문 간격으로 상가 5열, 아파트 7열을 만든다. 양쪽 측면의 창문 순서는 서로 반대로 대응한다. 천장판은 중심을 기준으로 떨어지고 외벽은 아래쪽 모서리를 축으로 기울어진다. 노후도 슬롯과 팔레트는 건물과 공유하며 생성한 메시는 월드 해제 때 정리한다.
3. 시간 변경 시 초기 위치와 절대 연도에서 낙하·기울기를 다시 구한다. 움직이는 조각은 시각 연출 전용이다. 지지벽 판정과 콜라이더는 즉시 부분 붕괴 상태가 된다. 바닥판이 지지를 잃기 직전 한쪽이 처지고, 낙하 중 각 층 높이를 지날 때 감속했다가 다시 가속한다. 아래층부터 계산한 두 바닥판의 실제 모서리 간격에 따라 벽을 회전하고 옆으로 밀어낸다. 부품의 크기는 고정한다. 각 칸이 내려앉는 시점에 이동 메시를 같은 위치의 잔해로 교체한다. 잔해는 열마다 0.27~0.498m 간격으로 쌓인다. 폐허 단계에서 기초 메시로 교체한다. 실시간 충돌 판정으로 조각의 경로를 결정하지 않는다.
4. TimelapseShot은 촬영 시작 시 방향과 종류로 지정한 건물의 현재 구조 계획을 읽는다. 건물의 로컬 촬영 위치를 배치 방향에 따라 회전시키고 아파트는 더 먼 곳에서 촬영한다. 왕복의 양 끝 프레임을 대칭으로 표본화하고 중앙 두 프레임에 부분 붕괴가 끝난 모습을 담는다.
5. [ImpactMesh](../Assets/ProjectRuins/Scripts/WorldGeneration/ImpactMesh.cs)는 지지가 끊기는 모서리와 잔해가 쌓이는 위치에 먼지와 작은 조각을 배치한다. 건물당 한 메시와 월드 공용 재질을 사용한다. [RuinsImpact](../Assets/ProjectRuins/Shaders/Resources/RuinsImpact.shader)는 월드 연도에서 계산한 경과 시간으로 먼지의 팽창과 소멸, 조각의 포물선 이동과 회전을 계산한다. 원래의 8년 구간 밖에서는 렌더러를 끈다.

## Phase 11.5 원경과 표면

- [StreetHorizon](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetHorizon.cs)은 네 방향의 도로와 보도 바깥에 배경 메시 8개를 생성한다. 원래 노면의 노후도 슬롯과 재질을 이어 쓰며 별도 WorldSite와 충돌체를 추가하지 않는다. 원경 건물은 외벽 폭에 맞춘 창 수를 UV0.z에 담고 셰이더에서 층과 창호를 그린다. 가로수는 기존 원거리 형상을 재사용한다. 월드 해제 시 원경 메시도 함께 정리한다.
- [GroundContact](../Assets/ProjectRuins/Scripts/WorldGeneration/GroundContact.cs)는 고정된 물체의 위치를 1024² 단일 채널 텍스처에 기록한다. 차량 하부와 네 바퀴, 건물 기초, 정류장·가로수·등주 주변의 감쇠를 한 장에 합친다. 이동하는 벤치와 쓰레기통은 제외한다. 88m 구역의 원점과 축을 기준으로 노면에서 읽으며 생성 후 CPU 복사본을 해제한다.
- [StreetDetail](../Assets/ProjectRuins/Shaders/StreetDetail.hlsl)의 반사 방향으로 가상의 맞은편 창과 하늘을 표본화한다. 실제 반대편 건물의 파손이나 움직이는 물체는 반사하지 않는다. 차량 유리는 기존 단일 아틀라스의 높이·명도 마스크를 사용한다.
- 건물·가로수·차량·시설물의 두 LOD는 화면 상대 크기에 따라 URP 디더링으로 교차한다. 전환 폭은 0.14다. 시간 기반 전환을 끄고 셰이더의 색상 패스와 URP 기본 그림자·깊이 패스에서 같은 전환 규칙을 사용한다.

## Phase 11.4 거리의 충격 반응

1. [StreetImpactPlan](../Assets/ProjectRuins/Scripts/Simulation/StreetImpactPlan.cs) v1은 무너지는 외벽의 방향과 층별 충격 시점에서 출발한다. 건물 배치 방향에 맞게 좌표를 돌리고 거리·방향에 따라 약해지는 충격 중 건물별로 가장 강한 것을 선택한다. 다른 건물의 초기 지상 면적을 통과하는 경로는 제외한다. 기후를 바꾸면 새 부분 붕괴 연도를 기준으로 경과 시간을 다시 계산한다.
2. [StreetImpactView](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetImpactView.cs)는 생성 시 주변 물체와 식생 후보별로 영향을 주는 건물을 기록한다. 연도 변경 시 첫 충격과 마지막 충격의 감쇠 진동을 합산한다. 사물 손상은 가장 강한 값으로 남으며 표면 먼지는 마지막 충격 후 24년에 걸쳐 옅어진다. 가로등과 신호등은 밑동을 축으로 기울고 벤치와 쓰레기통은 밀린다. 잡초·어린나무는 인스턴스 행렬의 기울기를 바꾼다.
3. 거리 잔해는 Seed에 따라 선택한 외벽에서 포물선을 그리며 떨어지고 한 번 튀어 안착한다. 초기 배치에서 건물과 물체가 차지하는 자리와 연석 경계를 착지 후보에서 제외한다. 건물마다 추가한 지면 충격 메시가 착지 시점에 분진과 잔파편을 표시한다. 조각 사이의 충돌과 이후 식생 성장은 서로 영향을 주지 않는다.
4. 근거리·원거리 렌더러가 같은 `_StreetImpact` 값을 사용한다. 가로수에는 수평 흔들림과 먼지를, 다른 사물에는 충격 방향·손상·먼지를 전달한다. 효과가 사라지면 속성 블록을 해제한다. 차체와 수관의 정점 변형은 화면용이며 그림자와 충돌 형상은 기존 메시를 따른다. 노후도 맵과 HUD 통계는 기존 기준을 유지한다.

## Phase 11.2 건물과 초기 가로수

- `WorldSite`가 배치 시 LOD0과 LOD1을 한 번 생성한다. 화면 상대 높이 기준값은 가로수 0.14, 건물 0.29다. 연도 변경 시 손상 단계가 바뀌면 두 필터를 함께 갱신한다. 충돌은 기존처럼 근거리 메시를 사용한다. 부분 붕괴와 폐허에서는 양쪽이 같은 메시를 참조한다.
- 붕괴 전 건물은 닫힌 구획을 하나의 메시로 합친다. UV0의 창문 무늬는 창 중심 기준이고 UV1은 노후화 슬롯이다. UV2(Unity Mesh.uv3)는 각 삼각형에 같은 (구획, 층)을 기록한다. X축 음의 방향부터 구획 0, 2층부터 층 1이다. `StreetGeometry.Pivot`은 각 층과 구획의 중심을 계산한다. 붕괴할 때는 이를 기준으로 깊이 방향 위치와 부품별 회전축을 정한다.
- 특수 구획 (-1, 0)은 1층, (-2, 0)은 지붕, (-2, 1)은 옥탑, (-2, 2~4)는 냉각기, (-3, 0~3)은 면별 배관이다. 부분 붕괴에서는 외벽 손상 단계의 창호와 색 띠를 유지한다. 지붕과 옥상 설비는 구획 경계에서 나누고, 배관은 층 경계에서 나눠 살아남은 본체 또는 해당 층에 붙인다.
- 가로수는 두 단계에서 같은 난수 순서로 가지와 잎 위치를 계산한다. 원거리에서는 잔가지를 생략하고 넓은 잎으로 묶는다. 두 단계가 같은 성장 Transform을 사용한다.

## Phase 16 동쪽 상가

`CollapseSequence.Pilot`에만 [ShopFrame](../Assets/ProjectRuins/Scripts/WorldGeneration/ShopFrame.cs)을 사용한다. 정면 14.6m와 깊이 15.6m를 각각 다섯 칸으로 나눈다. 한 층의 격자 교점 36곳에 폭 32cm 기둥을 한 번씩 놓고 두 방향으로 보를 잇는다. 1층 바닥은 0.135m, 2층 바닥은 4.04m다. 이후 층 간격은 3.2m다. 바닥판 두께는 24cm이며 최상층에서는 기존 지붕을 그대로 쓴다.

1층 뒤쪽에는 부속실, 상층에는 중앙 복도 양옆으로 출입구가 있는 방을 둔다. 외벽은 유리 주변만 만들고 창이 깨지면 그 사이로 실내가 보인다. 원거리에는 바닥판과 방 구획을 유지하고 기둥·보·문틀·걸레받이를 생략한다.

정상 상태에서는 부재를 하나의 메시로 합친다. 부분 붕괴에서는 같은 `Room` 함수로 남는 구조와 낙하 부재를 나눠 만든다. 바닥판과 보는 천장에, 기둥과 칸막이는 회전하는 측면에 묶인다. 공유 기둥은 남는 쪽 구획이 소유한다. 잔해는 남은 바닥판 위에 놓고 최종 폐허의 기둥 15개는 기존 교점에 배치한다. 움직이는 부재는 시각 연출용이며 충돌 메시에는 남은 구조만 포함한다. 다른 일곱 동은 기존 생성을 유지한다.

## Phase 11.2 차량

`FurnitureSet`은 EP01/Sedan과 EP01/SUV의 +Z 정면을 도로 배치의 +X 기준에 맞춘다. 두 LOD의 메시 복사본에 UV1.x로 노후도 슬롯을, UV1.y로 Seed에 따른 도색 번호를 저장한다. 차량 8대는 원본 재질별로 월드 안에서 복제본 하나를 공유한다. 두 재질은 같은 노후도 맵을 읽는다. 한 차종의 프리팹이 유효하지 않으면 다른 차종을 쓰며 둘 다 없을 때만 테스트 형상으로 복귀한다.

`StreetSurface`의 차량 경로는 색·법선·금속성·거칠기 맵을 읽는다. 유리와 고무는 별도 재질이 없어 밝기와 높이로 추정한다. 어두운 차체나 실내에 유리 표현이 묻을 수 있다.

## 후속 모듈의 경계

아래는 확장 방향이다. Time Lab 시계와 교차로 시계는 독립적으로 동작한다.

| 모듈 | 입력과 책임 |
| --- | --- |
| World Generator 확장 | 제작 모델을 같은 배치 ID에 연결하고 실제 규격으로 간섭을 다시 검사한다. |
| Asset Pipeline 확장 | 검증을 마친 모델의 제작 프리팹 구성과 LOD 전환, 텍스처 품질을 검토한다. |
| Material 확장 | 제작 에셋의 표면별 상태 연결과 필요한 데칼을 검토한다. |
| Vegetation 확장 | 제작 식생 메시와 잎 윤곽을 개선하고 구조물 손상에 맞춰 덩굴의 지지점을 갱신한다. |
| Structural 확장 | 제작 모델 교체 후 손상 단계별 메시와 콜라이더를 검수한다. |

새로운 공통 설정이 필요하면 ScriptableObject로 편집하고 계산 코드에는 필요한 데이터만 전달한다. 모델 등록, 프리팹 생성과 검증은 Editor에 둔다.

## Phase 17 동쪽 상가의 물리 기반 붕괴

[Blender 제작 스크립트](../tools/Bake-ShopCollapse.py)는 한 구획을 가로 2.92m, 깊이 3.12m, 두께 24cm인 강체 바닥판과 모서리 지지점 네 곳으로 단순화한다. 층 간격은 3.2m다. 바닥판 1~4장에 각각 지지 해제 순서 두 가지를 적용한다. 8개 조합의 판 20장에 직접 낙하 키를 넣지 않는다. Blender가 중력과 판 사이 접촉을 계산한다. 지지점은 자기 층에만 작용하고 해제 시 모든 판의 경로를 벗어난다.

- 60Hz에서 한 프레임당 12회 세부 계산을 한다. 판의 낮은 모서리와 예상 바닥 높이의 차이, 수직 속도 변화를 함께 사용해 첫 접촉 프레임을 추정한다. 판 중심이 쌓인 높이에서 18mm 이내로 접근하면 다음 30Hz 표본에서 잔해로 전환한다. 첫 충격과 안착 순서를 따로 검사해 아래 판이 흔들리는 동안에도 윗판이 닿을 수 있다.
- [저장한 표본](../Assets/ProjectRuins/Scripts/Simulation/ShopMotionData.cs)에는 상대 낙하량, 수평 이동 두 축과 쿼터니언의 벡터 성분이 들어 있다. [ShopMotion](../Assets/ProjectRuins/Scripts/Simulation/ShopMotion.cs)은 표본 사이를 보간해 건물 좌표로 변환한다. 기울기와 좌우 반전은 함께 변환한다.
- [CollapseSequence](../Assets/ProjectRuins/Scripts/Simulation/CollapseSequence.cs) v4의 `ForCell`은 동쪽 상가에서 같은 수직 구획에 같은 표본 세트와 시간 배율을 적용한다. Seed가 붕괴 방향·시작 행·지연·지지 해제 패턴과 깊이 반전을 정한다. 연출 길이는 8년이다. 초기 높이와 잔해 높이에 맞게 낙하 거리를 보정하며, 현재 연도에서 붕괴 시작 연도를 뺀 값만으로 자세를 재계산한다.
- [StreetImpactPlan](../Assets/ProjectRuins/Scripts/Simulation/StreetImpactPlan.cs) v2는 각 층의 첫 충격 시점을 거리 반응에 사용한다. 첫 분진은 기울어진 판의 낮은 모서리에서 시작한다. 유리 반사 높이는 가운데 행의 지붕 변위를 따른다. 화면 속 기둥·보·벽은 기존 구획과 회전축에 연결된다. 나머지 일곱 동은 기존 수식과 충격 시간을 유지한다.
- 한 구획 안의 수직 충돌을 재사용하는 창작 연출이다. 건물 전체의 하중 분포, 옆 구획과의 충돌, 기둥의 실제 파단은 계산하지 않는다. 움직이는 판은 실시간 물리 콜라이더를 추가하지 않는다.

### 동작 표본 다시 만들기

프로젝트 루트에서 Blender 5.2.2 LTS 배치 모드로 실행한다. 아래 명령은 생성 코드만 갱신한다. 플레이하거나 Unity에서 빌드할 때는 Blender가 필요 없다.

```powershell
& 'C:\Program Files\Blender Foundation\Blender 5.2\blender.exe' --background --factory-startup -noaudio --python-exit-code 1 --python tools/Bake-ShopCollapse.py -- Assets/ProjectRuins/Scripts/Simulation/ShopMotionData.cs
```

Blender 버전이나 물리 설정을 바꾸면 계산 결과가 달라질 수 있다. 표본이 달라지면 `CollapseTests`와 [왕복 화면 비교](TEST_PLAN.md)를 다시 실행한다.

## Phase 18 동쪽 상가의 파괴 효과

- [CollapseView](../Assets/ProjectRuins/Scripts/WorldGeneration/CollapseView.cs)는 움직이는 외벽의 재질로 온전한 창, 유리 조각만 남은 창, 뜯겨 나간 벽을 구분한다. 온전한 창은 창틀을 공유하는 두 상태의 메시를 미리 만들어 지지 해제 시각에 유리 부분만 전환한다. 이미 깨진 창에는 벽 균열만 생기고 외벽이 없으면 생략한다.
- [ShopFracture](../Assets/ProjectRuins/Scripts/WorldGeneration/ShopFracture.cs)는 창 모서리의 균열, 작은 낙하 조각과 유리 파편을 만든다. 첫 접촉 때 바닥판에서 가장 낮은 모서리를 구해 콘크리트 파편과 낮게 퍼지는 분진의 원점으로 쓴다. 안착한 최상층 잔해는 충격을 받은 쪽을 낮추고 반대쪽 파단면에 철근을 붙인다.
- 하나의 충격 메시에서 UV0은 정점 오프셋과 종류, UV1은 시작·수명·크기·변형값, UV2는 이동량과 불투명도를 담는다. [RuinsImpact](../Assets/ProjectRuins/Shaders/Resources/RuinsImpact.shader)가 붕괴 시작부터 경과한 연도로 회전과 낙하를 계산한다. 콘크리트는 접촉 높이에서 한 번 튀는 궤적을 쓴다. 주변 물체와 개별 파편의 충돌은 계산하지 않는다. 8년이 되면 효과 렌더러를 끈다.

## Phase 19 식생 v3

- [PlantHabitat](../Assets/ProjectRuins/Scripts/Simulation/PlantHabitat.cs)는 배치 시점에 주변 건물의 높이와 위치로 아침 빛을 추정한다. 그늘과 배수로 주변은 물이 오래 남는다. 덩굴은 벽 방향을 기준으로 한 줄기 전체에 같은 조건을 적용한다. 카메라와 그림자 품질은 분포에 영향을 주지 않는다. 실제 일조량이나 토양 수분을 측정하는 모델은 아니다.
- 기존 위치의 난수 채널을 유지하면서 별도 채널로 종을 정한다. 빛과 보수력에 따라 벼과 풀·톱풀·고사리, 아이비·담쟁이, 자작나무·단풍나무의 출현 비율이 다르다. 기후를 바꾸면 같은 후보의 생장 속도와 정착 여부를 다시 계산한다. 기존 가로수 32그루는 개별 메시와 LODGroup을 유지한다.
- [RuinLayout](../Assets/ProjectRuins/Scripts/Simulation/RuinLayout.cs)은 기둥과 잔해의 바닥 범위를 건물 로컬 좌표로 계산한다. 콘크리트 바닥 위에서 뿌리 주위 약 6cm가 빈 곳을 고르고 50cm 격자당 한 포기, 한 동당 최대 86포기를 둔다. 풀의 생장 시간은 같은 기후의 `StructurePlan.RuinYear`부터 계산한다. 부분 붕괴 단계에서는 기존 벽 지지 규칙만 적용한다.
- 후보별 종과 위치는 월드를 만들 때 정한다. 풀은 22m, 덩굴은 32m, 어린나무는 46m를 넘으면 같은 종의 간략한 메시로 전환한다. 종과 거리별 행렬을 256개씩 묶어 제출한다. 같은 장면을 역탐색할 수 있도록 이전 프레임의 LOD 상태를 사용하지 않는다.

## Phase 20 거리와 원경

- [CornerPlan](../Assets/ProjectRuins/Scripts/Simulation/CornerPlan.cs)은 보도마다 배전함 1대, 볼라드 2개, 난간 1개, 자전거 거치대 1곳의 로컬 위치와 교차로 좌표계의 점유 영역을 계산한다. 기존 89개 배치와 표면 슬롯을 그대로 쓴다. 식생 배치 규칙 v4와 접촉 그림자는 같은 영역을 참조한다. 식물의 난수 채널은 유지한다.
- [StreetFixtures](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetFixtures.cs)는 고정 시설을 보도 메시로 합친다. 생성 시 자전거 전체와 뒷바퀴만 남은 상태를 각각 만든다. `경과 연도 × RustRate`가 `61 + 보도 Variant % 47`에 도달하면 WorldSite가 메시와 재질 목록을 함께 교체한다. 큰 물리 오브젝트나 추가 충돌체는 없다.
- 정류장과 벤치의 소지품은 제작 프리팹의 인스턴스에만 추가한다. 가까운 단계(LOD0)에 포함하고 `경과 연도 × WearRate`가 `3 + 좌석 Variant % 12` 미만일 때만 활성화한다. 두 전환 모두 연도와 기후로 다시 계산한다. 시점 탐색에 쓰는 창작 규칙이다.
- [StreetHorizon](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetHorizon.cs)은 교차로 중심에서 44~124m 구간을 그린다. 도로별 배수구는 50·60·70·80m, 횡단보도 중심은 72m에 고정한다. 북쪽 연결 시 중심 54m를 빼서 44~64m 시험 구간과 64~124m 원경을 만든다. 원경 건물은 보도의 노후도를 참조하고 별도 붕괴나 식생 계산에는 참여하지 않는다.

## Phase 21 시네마틱 연출

- [ImpactTimeline](../Assets/ProjectRuins/Scripts/Simulation/ImpactTimeline.cs)은 촬영 시작 시 출력 프레임별 절대 연도, Seed, 기후와 대상 ID로 연출을 계산한다. 건물 지정 촬영은 한 동, 일반 경로는 여덟 동의 `CollapseSequence.ForCell`을 사용한다. 바닥판이 떨어지기 시작하는 `Release`와 접촉하는 `Impact`를 해당 연도에 처음 도달한 프레임에 표시한다. 같은 프레임에 여러 구획이 부딪히면 강도를 포화시킨다. 왕복 촬영에서 정점의 두 번째 프레임부터는 새로운 충격을 만들지 않는다.
- [StreetSound](../Assets/ProjectRuins/Scripts/Simulation/StreetSound.cs)는 외부 음원 없이 바람과 빗소리, 균열, 저음 충격과 흩어지는 잔해 소리를 합성한다. Seed로 고정한 잡음과 필터, 감쇠를 사용한다. 30fps에서 프레임마다 좌우 각 1,600개 샘플을 배정한다. 전체 48kHz 스테레오 버퍼를 시작할 때 한 번 만들며 10초당 약 3.66MiB다. 미리보기에서는 AudioClip도 생성한다.
- [FilmEffects](../Assets/ProjectRuins/Scripts/Camera/FilmEffects.cs)는 각 프레임의 원래 자세에 감쇠 진동을 더한다. 상하 5.4cm, 피치 0.49°, 롤 0.31° 이내다. 구도 고정은 진동을 무시한다. 별도 URP Volume에서 분진이 올라올 때 노출과 대비, 채도를 낮추고 따뜻한 색을 더한다. 기존 ACES와 공유 프로필은 유지한다. 미리보기는 AudioSource를 사용하며 출력 시각과 세 프레임 넘게 어긋나면 재생 위치를 맞춘다. 종료·중단 시 임시 오브젝트를 해제하고 원래 화각과 뷰포트를 복원한다.
- [IntersectionMovie](../Assets/ProjectRuins/Scripts/Editor/IntersectionMovie.cs)는 렌더링 속도와 무관하게 화면 한 장과 같은 번호의 오디오 구간을 MediaEncoder로 전달한다. 소리를 끄면 오디오 트랙을 만들지 않는다. [EpisodeMedia](../Assets/ProjectRuins/Scripts/Editor/EpisodeMedia.cs)의 가로·세로 편집본에도 동일한 방식으로 연출을 적용한다. `frames.csv`의 effects 비트는 진동 1, 소리 2, 색 보정 4, 세로 8이다. `cues.csv`의 firstSample은 채널별 0부터 시작하는 샘플 번호다.

## Phase 22 재생 비용과 메시 수명

- [Plant.GrowthCurve](../Assets/ProjectRuins/Scripts/Simulation/VegetationPlan.cs)는 식물의 위치와 서식 조건, 기후로 정해지는 생장 속도·적합도와 폐허 전환 연도를 보관한다. [VegetationView](../Assets/ProjectRuins/Scripts/WorldGeneration/VegetationView.cs)는 월드 생성 후 처음 평가할 때와 기후가 바뀔 때만 이 값을 계산한다. 생장량은 절대 연도로 다시 계산한다. 네 기후 값이 모두 0인 경우도 최초 평가와 구분한다.
- [StreetImpactView](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetImpactView.cs)는 건물별로 식물에 충격이 처음 도달하는 시점과 마지막 진동이 끝나는 시점을 기록한다. 모든 건물이 이 구간 밖에 있으면 식물별 충격 탐색을 건너뛴다. 앞뒤로 이동할 때 이전 프레임의 흔들림이 남지 않도록 기울기는 여전히 계산한다.
- [BlockMesh](../Assets/ProjectRuins/Scripts/WorldGeneration/BlockMesh.cs)는 파편 회전 중심을 정점 목록에 먼저 반영하고 서브메시를 모두 등록한 뒤 경계를 한 번 계산한다. 파손 유리 복제와 UV 설정이 끝나면 플레이어에서 렌더링 전용 메시의 CPU 복사본을 해제한다. 건물 8동의 손상 단계별 MeshCollider에 필요한 메시는 남긴다. Editor에서는 형상 검사용 정점과 인덱스에 접근할 수 있다.
