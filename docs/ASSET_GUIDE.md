# 에셋 제작과 등록

## 현재 자산

Time Lab에서 쓰는 모델은 Unity Cube Primitive다. `Lab Stone`, `Lab Porcelain`, `Lab Graphite`, `Lab Copper`는 프로젝트에서 만든 URP Lit 테스트 머티리얼이다. 테스트 씬 밖에서 제작용 모델로 간주하지 않는다. EP.01의 제작용 시설물은 아래에서 별도 관리한다.

## EP.01 자체 제작 표면 데이터

2026-12-18 [SurfaceGrain.cs](../Assets/ProjectRuins/Scripts/Editor/SurfaceGrain.cs)의 고정 해시와 주기적 셀 거리, 다중 크기 노이즈로 [RuinsSurface.png](../Assets/ProjectRuins/Shaders/Resources/RuinsSurface.png)를 제작했다. 외부 이미지나 생성 서비스를 사용하지 않았다. 프로젝트 영상과 실행 파일에 사용할 수 있다.

- 1024×1024 선형 RGBA 데이터다. R은 아스팔트 골재 높이, G는 시멘트 기공을 포함한 높이, B는 골재 색 편차, A는 표면에 쌓이는 오염의 불균일도를 나타낸다. 알파를 투명도로 처리하지 않는다.
- Unity에서 **Tools → Project Ruins → Rebuild Surface Grain**을 실행하면 기존 PNG를 덮어쓰고 임포트 설정을 다시 적용한다. 반복, 삼선형 필터, 이방성 4, 밉맵, 무압축, 읽기 비활성 상태를 유지한다. PNG와 메타 파일을 함께 관리한다. 실행 중에는 이미 만들어진 한 장을 공유한다.

## EP.01 자체 제작 거리 시설물

2026-12-17, PROJECT RUINS에서 [StreetFurniture.cs](../Assets/ProjectRuins/Scripts/Editor/StreetFurniture.cs)로 작성한 v1 형상과 프로젝트의 Street Surface 재질을 사용한다. 외부 모델·텍스처·로고를 사용하지 않았다. 정류장 아이콘과 노선도는 프로젝트용 도형이다. 실행 파일·촬영 영상 사용 근거는 [등록 카드](../Assets/ProjectRuins/Editor/Records)에 기록한다.

| 카드 | 수량 | X × Y × Z (m) | 삼각형 LOD0 → LOD1 |
| --- | ---: | --- | ---: |
| Lamp | 16 | 0.40 × 7.088 × 1.30 | 308 → 60 |
| Signal | 4 | 0.50 × 4.49 × 0.66 | 428 → 84 |
| Shelter | 2 | 5.40 × 2.834 × 2.10 | 1116 → 264 |
| Bench | 6 | 2.20 × 0.955 × 0.685 | 360 → 120 |
| Bin | 4 | 0.66 × 1.068 × 0.66 | 552 → 60 |

프리팹은 +Z 정면, 바닥 중앙 피벗, 스케일 1이다. 정류장 안의 좌석은 정류장 메시에 포함한다. UV0는 미터 단위 면 투영이며 중첩을 허용한다. UV1은 노후도 조회용이다. 시설물은 관찰용으로 콜라이더가 없다.

[프리팹](../Assets/ProjectRuins/Prefabs/Production/Resources/EP01)은 그대로 사용한다. 형상을 수정할 때만 **Tools → Project Ruins → Rebuild Street Furniture**를 실행한다. 같은 경로의 메시·프리팹과 카드 규격·출처를 다시 쓰므로 수동 수정이 있으면 먼저 확인한다. 공유 머티리얼은 누락된 것만 만든다. 재생성 후 **Validate Asset Records**와 EditMode 테스트를 실행한다.

## Asset Lab에서 확인하기

**Tools → Project Ruins → Open or Create Asset Lab**에서 저장된 씬을 연다. 파일이 없으면 Editor가 새 씬을 만든다. 기본 샘플은 `Assets/ProjectRuins/Prefabs/Test/MetricCase.prefab`이다. 프로젝트에서 만든 Unity Primitive 조합이며 외부 모델이 필요 없다.

| 기준 | 읽는 방법 |
| --- | --- |
| 바닥 | 한 칸이 1m다. 그리드와 바닥은 깜빡임 방지를 위해 Y=0보다 약간 아래에 있다. |
| 큐브와 자 | 흰색 큐브 한 변은 1m다. 높이 2m의 자에서 짧은 눈금은 10cm, 주황색 눈금은 50cm 간격이다. |
| 축 | 빨강 +X, 초록 +Y, 파랑 +Z다. 각각 1m 길이이며 끝에 굵은 표시가 있다. 축 원점은 모델 앞쪽으로 옮겨 두었다. |
| 샘플 | 가로 2m, 높이 1.2m, 깊이 1m다. 주황색 가로 표시가 있는 쪽이 +Z다. 피벗은 바닥 중앙이다. |

## 등록과 검사

1. Project 창에서 가져온 모델 또는 프리팹의 최상위 파일을 우클릭해 **Project Ruins → Register Model**을 선택한다. 같은 모델을 다시 등록하면 기존 카드를 연다. 이름이 같은 별도 모델은 별도 카드를 만든다.
2. 카드는 `Assets/ProjectRuins/Editor/Records`에 저장한다. 카드의 `.meta` GUID를 식별자로 사용한다. 파일을 이동할 때 메타 파일을 함께 유지한다. `Prefabs/Test` 아래 모델은 Test로 시작하며 Production 지정을 검사가 거부한다. 다른 모델은 Production으로 시작한다. 이 분류가 사용 허가를 의미하지 않는다.
3. Inspector에서 Purpose에 용도, Source에 제작자·원본 ID·출처, Rights에 사용 범위와 근거를 입력한다. Expected Size에는 측정값과 비교할 설계 치수를 X·Y·Z 순서로 미터 단위로 입력한다. Pivot은 Ground Center(바닥 중앙) 또는 Center(전체 중심)다. 변경 후 저장한다.
4. **Validate Record**를 누르면 측정 크기와 렌더러·콜라이더·LOD 그룹 수, 발견한 문제가 표시된다. 모델을 고친 뒤 다시 검사한다. 전체 검사는 **Tools → Project Ruins → Validate Asset Records**를 사용한다. Console의 오류를 클릭하면 카드를 찾을 수 있다.
5. **Preview in Asset Lab**은 새 임시 씬에 원본 모델을 연결하고 선택한다. 기존 씬이 수정됐다면 Unity의 저장 창을 먼저 확인한다. Scene 뷰에서 F로 확대하고 Pivot 모드로 원점과 실제 정면을 확인한다. 큰 모델은 Scene 뷰에서 축소한다. 비교를 마치면 임시 씬을 저장하지 않고 원하는 씬을 다시 연다.

### 검사 기준과 한계

- 루트 스케일은 (1, 1, 1), 회전은 기본값이 기준이다. 루트 위치를 제외하고 비활성 자식을 포함해 MeshRenderer와 SkinnedMeshRenderer의 메시 경계 상자 여덟 꼭짓점을 변환한다. 전체 크기와 피벗의 축별 허용 오차는 1cm다.
- 회전한 비정형 메시, 변형된 스킨, 여러 LOD와 숨겨진 부품의 합산 경계는 실제 보이는 표면보다 클 수 있다. 기준 수치는 제작 사양에서 가져온다. 메시 자체의 정면, 라이선스 유효성, 텍스처 품질과 LOD 전환은 사람이 확인한다.
- 누락된 모델·스크립트·메시·MeshCollider 메시·머티리얼·셰이더, 슬롯과 서브메시 수 차이, URP 태그를 검사한다. 커스텀 셰이더는 URP에서 동작해도 태그가 다르면 보고될 수 있다. 콜라이더는 수량을 표시한다. 제작 모델은 UV0 유무와 LOD 전환값 순서, 렌더러 참조 누락과 외부 참조도 검사한다. 검사기는 원본을 자동 수정하지 않는다.

## Phase 11.1 건물 모델 분리 기준

- EP.01 동쪽 상가의 배치 영역은 16 × 17m, 본체는 14.6 × 15.6m다. 로컬 X축을 따라 2.92m씩 다섯 구획으로 나눈다. 건물 루트는 바닥 중앙, 거리 쪽은 로컬 −Z다. 층 간격은 3.2m이며 상층 시작 높이는 3.8m다.
- 기초·잔존 골조·손상 후 잔해와 떨어지는 부분을 분리한다. 이동 부품은 구획 번호와 층 번호로 식별한다. 바닥판·외벽·창틀과 부착물은 같은 중심 피벗을 쓰고, 경계에 걸친 배관·옥상 설비는 별도 부품으로 준비한다. 절단면도 모델링한다.
- 재질별 슬롯과 UV0를 유지하고 노후화 조회용 UV1을 확보한다. 각 LOD에 같은 구획 ID와 피벗을 사용한다. 한쪽이 내려앉을 때 외벽이 중복되거나 부착물만 공중에 남지 않는지 확인한다. 단계별 충돌용 형상은 시각 메시와 구분한다.
- 이 기준은 향후 통합 사양이다. 외부 모델의 생성·반입은 승인과 권리 확인 후 진행한다.

## Phase 11.2 자체 제작 건물과 가로수

| 구분 | 수량과 규격 | 제작 원본 |
| --- | --- | --- |
| 상가 | 4동, 부지 16 × 17m, 3~5층, 전면 5구획 | [StreetGeometry](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetGeometry.cs) |
| 아파트 | 4동, 부지 11 × 23m, 5~7층, 전면 3구획 | 같은 건물 생성기의 아파트 창호·난간·배관 |
| 초기 가로수 | 32그루, 성장 전 3.6 × 3.6m, 직립형·둥근형·꽃병형 | [StreetTree](../Assets/ProjectRuins/Scripts/WorldGeneration/StreetTree.cs) |

프로젝트에서 직접 작성한 메시 생성 코드와 기존 재질을 사용한다. 외부 모델·텍스처 사용이나 추가 생성 비용은 없다. 고정 프리팹 등록 대신 배치 ID와 Seed로 재생성하며, 각 오브젝트의 LOD Group에서 두 단계를 비교한다. 나중에 자라는 어린 나무는 별도 식생 시스템이 관리한다.

## Tripo 차량 두 종의 영상·Windows 사용 근거

2026-12-18 사용자가 두 모델을 만들 때도 Tripo Studio Pro 3,000크레딧 요금제를 구독 중이었다고 확인했다. 연결된 개인 계정에서 세단과 SUV의 모델 ID와 생성 작업 ID를 대조했다. 두 모델은 2026-12-17 한국 시각 각각 12시 00분과 12시 21분에 텍스트로 생성됐다. 구독 근거는 계정 소유자의 확인이다. MCP로는 모델과 생성 시각을 확인했고 결제 내역은 수집하지 않았다.

[Tripo 약관 제5.2조](https://www.tripo3d.ai/terms)와 [공식 라이선스 안내](https://studio.tripo3d.ai/sitehost-legal/legal-center/)에 따르면 유료 구독 중 또는 유료 이용권으로 생성한 콘텐츠는 상업 영상과 게임에 사용·배포할 수 있다. 무료 생성물도 상업적 사용이 가능하며 다른 사람에게도 같은 이용이 허용된다. 제3자 권리와 관련 법령은 별도로 적용된다. 두 모델은 2026-11-13 개정 약관 제5.2.2조를 근거로 EP.01 수익화 영상과 Windows 실행 파일에 사용한다. 제5.2.3조에 따른 공개 여부는 다른 이용자의 권한 등에 영향을 준다. 두 모델의 공개 설정은 변경하지 않았다.

## EP01-CAR-01 반입 기록

2026-12-17에 Tripo Studio 사용자 계정에서 Smart Mesh Nexus-v2.0-20260801로 생성했다. 삼각형 목표 20,000, 대칭, Standard 2K, PBR을 켰고 조명 제거는 지정하지 않았다. 생성 작업 ID는 `01a281ed-b595-751e-9390-7e931cfde10d`, 모델 ID는 `01a281f2-02bd-75cf-8402-8780eb20539f`다. 사용 근거는 위 차량 공통 기록을 참고한다.

> One original unbranded modern four-door compact sedan for a realistic contemporary East Asian city street. Complete stationary vehicle, 4.50 m long, 1.86 m wide including mirrors, 1.48 m tall. Clean factory condition, muted warm silver painted steel, dark tinted windows, black rubber tires, alloy wheels, clear headlights, red tail lamps, subtle panel gaps, side mirrors and door handles. Four grounded wheels facing straight. Distinct body, glazing, wheels and lamp surfaces with separate material regions. Low-poly game-ready exterior, clean UVs, realistic PBR, neutral even lighting, no baked shadows. Ground-center pivot, Y up, front toward positive Z. No branding, text, license numbers, people, scenery, ground plane, damage, rust or vegetation.

실제 결과는 옆창이 열린 해치백에 가깝고 재질은 하나다. 등록 이름은 Sedan으로 유지한다. Blender에서 바닥 중심 피벗, +Z 전방, 폭 1.86m × 높이 1.48m × 길이 4.50m로 맞췄다. 근거리 20,245개와 원거리 4,655개 삼각형을 사용한다.

## EP01-CAR-02 반입 기록

2026-12-17 사용자 승인으로 Tripo Studio 계정에서 각진 5도어 SUV 한 대를 생성하고 FBX로 한 번 내보냈다. HD H3.5 일반 메시 상한 2,000,000, Standard 2K, 조명 제거, PBR을 사용했다. 생성 작업 ID는 `01a28203-88ea-72b2-88d7-fe00ddd96ba6`, 모델 ID는 `01a28205-2a85-7598-96b2-a8e6eef7bf0b`다. 사용 근거는 위 차량 공통 기록을 참고한다. MCP 조회에는 공개 설정이 표시되지 않았다.

> One original unbranded boxy five-door compact SUV for a realistic modern East Asian city. Tall flat roof with slim black roof rails, upright rear hatch, squared wheel arches, dark lower cladding, short overhangs, rectangular headlamps, vertical red tail lights. Neutral pearl silver paint, all windows fully closed with continuous dark tinted glass, black rubber tires, alloy wheels, two side mirrors. Four straight wheels touching the ground. Separate visible paint, glass, rubber and lamp surfaces. Width 1.89 m including mirrors, height 1.74 m, length 4.55 m. Ground-center pivot, Y up, front +Z. Clean intact factory condition, realistic 2K PBR, even neutral light. No logos, text, plate numbers, people, scenery, ground plane, baked shadows, rust or vegetation.

Blender에서 삼각형 1,940,180개를 근거리용 28,000개, 원거리용 5,450개로 줄였다. 바닥 중앙 피벗, +Z 전방, 폭 1.89m × 높이 1.74m × 길이 4.55m로 맞췄다. 두 단계는 2K 컬러·노멀·금속성·거칠기 맵을 공유한다. 충돌체는 추가하지 않았다. 차량은 월드에서 움직이지 않고 색상과 부식 정도만 바뀐다.

## Tripo MCP 생성 기본값

2026-12-17 사용자가 지정한 H3.5 설정을 적용한다. 생성 전 제작 목록과 실제 프롬프트를 공유한다. 공개 범위는 별도로 확인한다. [요금표](https://www.tripo3d.ai/product-doc/studio/getting-started/pricing-credits)의 비공개 관련 안내와 최신 약관의 표현에 차이가 있다. 향후 생성 시 공유 전용 상태로 임의 생성하지 않는다. EP01-CAR-01과 EP01-CAR-02 각각에 대한 크레딧 사용 허가는 이후 생성이나 재시도에 적용되지 않는다.

| 설정 | 값 |
| --- | --- |
| 모델 | HD H3.5 (`v3.5-20261108`), 일반 지오메트리, 삼각형 상한 2,000,000 |
| 텍스처 | 사용, 2K Standard, 조명 제거 켜기, PBR 켜기 |
| 추가 옵션 | 울트라 메시, 파트 보완, 부분별 생성, 4K·8K 끄기 |
| 비용 기준 | 사용자 Studio 캡처의 45크레딧은 참고값이다. 계정별 요금과 지원 옵션을 확인하고 불일치 또는 금액 불확실 시 사용자에게 먼저 알린다. 다른 모델로 임의 변경하지 않는다. |

MCP에 파트 보완 스위치가 없으면 별도 보완 작업을 요청하지 않는다. 생성 상한과 게임용 메시 예산은 분리한다. 원본은 프로젝트 밖에 보존하고, Blender에서 실루엣·바퀴·UV를 확인한 다음 Unity용 LOD를 따로 만든다.

## 제작 요청 전

단순 구조는 Unity 또는 Blender로 만든다. 복잡한 모델만 Tripo 후보로 검토한다. 크레딧을 사용하기 전에 다음 항목과 에셋별 프롬프트를 사용자에게 전달한다.

| 기록할 항목 | 작성 기준 |
| --- | --- |
| ID와 사용처 | 이름, 씬, 배치 횟수, 카메라와의 최소 거리 |
| 규격 | 실제 가로·높이·깊이(m), 정면, 지면과 피벗 |
| 외형 | 사실적인 현대 도시의 정상 상태, 재질, 꼭 읽혀야 하는 실루엣과 디테일 |
| 예산 | 목표 삼각형 수 범위, 텍스처 맵과 해상도, LOD와 콜라이더 |
| 변화 | 재질로 처리할 부분, 분리 메시, 필요한 손상 단계와 재사용 방법 |
| 권리 | 출처, 제작자, 생성일, 원본 식별자, 라이선스 근거와 배포·영상 사용 범위 |

프롬프트는 단일 오브젝트의 용도, 실제 크기, 중립 조명, 깨끗한 초기 상태, PBR 재질, 필요한 분리 부위와 제외 대상을 명시한다. 구체적인 대상이 결정되면 작성한다. 같은 물체의 연도별 복제 생성은 피한다. 자동 생성 API나 유료 요청을 임의로 실행하지 않는다.

## Unity 반입 점검

1. 원본과 중간 작업 파일은 프로젝트 밖에 보관한다. Blender에서 중복 면·법선·UV를 확인하고 회전과 스케일을 정리한다.
2. Unity에서 1 unit을 1m로 맞춘다. +Y 위, +Z 정면을 기준으로 확인한다. 중심점과 지면 접촉은 기준 큐브와 비교한다.
3. 기본 해상도는 1K~2K다. 4K는 주요 근접 자산에서 효과와 예산을 검토한 뒤에만 쓴다. 알베도, 노멀, 마스크의 가져오기 설정과 URP Lit 표현을 확인한다.
4. 재사용 머티리얼을 우선한다. 거리별 LOD 전환과 필요 최소한의 콜라이더를 확인한다. 제작 프리팹은 테스트 형상과 분리한다.
5. 사용 권한과 출처를 기록하고 누락된 참조를 검사한다. 파일 크기와 `git check-attr filter -- <경로>` 결과를 확인한다. 메타 파일도 함께 관리한다.

현재 LFS 패턴은 소문자 확장자 `.fbx`, `.glb`, `.blend`, `.psd`, `.tga`, `.exr`, `.hdr`이다. 다른 형식을 자동으로 추적한다고 가정하지 않는다.
