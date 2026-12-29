# PROJECT RUINS · The World After Us

**사람이 떠난 도시에는 1,000년 뒤 무엇이 남을까요?**

Unity로 만든 도시 변화 시뮬레이션입니다. 시간을 되감거나 기후를 바꾸며 정원이 숲으로 번지고 건물이 무너지는 과정을 살펴보세요.

| Windows 64비트 데모 | 실행 파일 | 타임랩스 |
| --- | --- | --- |
| [EP.02 주택가 · v0.3.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.3.0) | **[주택가 ZIP](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Windows-x64.zip)** | [가로 30초](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Landscape-30s.mp4) · [세로 15초](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Vertical-15s.mp4) |
| [EP.01 교차로 · v0.2.0](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.2.0) | **[교차로 ZIP](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Windows-x64.zip)** | [가로 30초](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Landscape-30s.mp4) · [세로 15초](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Vertical-15s.mp4) |

두 지역은 각각 독립 실행됩니다. 원하는 ZIP을 별도 폴더에 모두 풀고 `ProjectRuins.exe`를 실행하세요. Unity 설치나 AI 계정은 필요 없습니다.

## EP.02 · Silent Neighborhood

| 주택가의 첫날 | 같은 자리에서 본 1,000년 후 |
| --- | --- |
| ![붉은 지붕과 울타리가 줄지어 있는 주택가](docs/images/ep02-year-0000.png) | ![정원에서 자란 나무가 집을 가리고 풀이 도로를 덮은 모습](docs/images/ep02-year-1000.png) |

**가로 30초**를 누르면 마당에 남은 의자부터 무너진 지붕까지 차례로 볼 수 있습니다. 직접 살펴보려면 `5`로 지붕을 선택하고 **65년**에서 `2` 건조와 `3` 고온다습을 비교해 보세요.

[주택가 조작법](docs/PLAY_GUIDE.md#주택가에서-시작하기) · [시간과 기후에 따른 변화 비교하기 (ZIP)](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.3.0/ProjectRuins-EP02-Media.zip)

## EP.01 · The Last Intersection

| 교차로의 첫날 | 같은 자리에서 본 1,000년 후 |
| --- | --- |
| ![상가 사이로 횡단보도와 정차한 차들이 보이는 교차로](docs/images/ep01-year-0000.png) | ![건물 잔해와 차도를 덮은 나무와 풀](docs/images/ep01-year-1000.png) |

**타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 후 복원 → 미리보기**를 선택하면 무너진 바닥판이 제자리로 돌아가는 순간까지 볼 수 있습니다.

## AI와 함께 만든 과정

저는 도시가 변하는 순서와 카메라 구도를 기획하고, 플레이 화면을 보며 건물 외관과 붕괴 방식을 결정했습니다. **Codex**와 함께 시간과 기후에 따른 변화를 구현하고, 1,000년에서 0년으로 되감았을 때 처음과 같은 장면이 나오는지 자동으로 검사했습니다.

교차로에 등장하는 차량 두 종은 **Tripo**로 만들고 Blender에서 다듬었습니다. SUV 한 대의 삼각형 수를 약 194만 개에서 근거리 2만 8천 개, 원거리 5,450개로 줄였습니다.

[제작 과정과 시행착오](docs/DEVELOPMENT.md#ai-활용-사례) · [성능 측정](docs/PERFORMANCE.md) · [Unity에서 실행하기](docs/DEVELOPMENT.md#실행-방법)

## 다음 지역

다음은 **EP.03 고속도로**입니다. 장기 목표는 일곱 지역을 하나의 도시로 잇는 것입니다. 현재 Unity 프로젝트에서 [교차로와 주택가를 왕복](docs/PLAY_GUIDE.md#교차로에서-걸어가기)할 수 있습니다.

[개발 로드맵](docs/ROADMAP.md) · [도시 연결 계획](docs/CITY_PLAN.md)
