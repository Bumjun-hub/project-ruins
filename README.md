# PROJECT RUINS · The World After Us

**사람이 떠난 교차로에 1,000년이 흐르면 무엇이 남을까요?**

EP.01에서는 시간을 앞뒤로 돌려 건물이 무너지고 도로가 숲으로 바뀌는 과정을 살펴볼 수 있습니다. 같은 해에 기후를 바꿔 건조한 거리와 비가 많은 거리를 비교해 보세요.

**[Windows 64비트 데모 v0.2.0 (ZIP)](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Windows-x64.zip)** · [가로 30초 (MP4)](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Landscape-30s.mp4) · [세로 15초 (MP4)](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.2.0/ProjectRuins-EP01-Vertical-15s.mp4) · [릴리스 안내](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.2.0)

| EP.01 · 교차로의 첫날 | 같은 자리에서 본 1,000년 후 |
| --- | --- |
| ![상가 사이로 횡단보도와 정차한 차들이 보이는 교차로](docs/images/ep01-year-0000.png) | ![건물 잔해와 차도를 덮은 나무와 풀](docs/images/ep01-year-1000.png) |

## 직접 둘러보기

ZIP을 모두 풀고 `ProjectRuins.exe`를 실행하세요. Unity 설치나 AI 계정은 필요 없습니다.

- **10초 만에 1,000년 보기** — 화면 아래에서 **100× → 재생**을 누르세요.
- **무너진 건물 되감기** — **타임랩스 → 건물 붕괴 → 동 → 상가 → 붕괴 후 복원 → 미리보기**를 선택하세요. 진동과 소리는 따로 끌 수 있습니다.

`Alt + Enter` 전체 화면 · `H` 화면 정보 · `Esc` 미리보기 종료 · [전체 조작법](docs/PLAY_GUIDE.md)

## AI와 함께 만든 과정

저는 도시가 변하는 순서와 카메라 구도를 기획하고, 플레이 화면을 보며 건물 외관과 붕괴 방식을 결정했습니다. **Codex**와 함께 Unity에서 시간 변화와 되감기를 구현하고, 같은 장면으로 돌아왔을 때 화면이 일치하는지 자동으로 검사했습니다.

**Tripo**로 만든 차량 두 종은 Blender에서 게임용으로 다듬었습니다. SUV 한 대의 삼각형 수를 약 194만 개에서 근거리 2만 8천 개, 원거리 5,450개로 줄였습니다.

[제작 과정과 시행착오](docs/DEVELOPMENT.md#ai-활용-사례) · [성능 측정](docs/PERFORMANCE.md) · [Unity에서 실행하기](docs/DEVELOPMENT.md#실행-방법)

## 개발 중인 지역

[EP.02 주택가](docs/PLAY_GUIDE.md#주택가에서-시작하기)는 Unity에서 열거나 [Windows 독립판으로 빌드](docs/PLAY_GUIDE.md#주택가-촬영과-windows-빌드)할 수 있습니다. 교차로 북쪽으로 들어가 정원에서 자란 덩굴이 주택 외벽을 타고 오르고 보도에 나무가 들어서는 모습을 살펴보세요. Windows v0.2.0은 EP.01까지 담고 있습니다.

주택가 독립 씬에서 [숫자 4·5·6](docs/PLAY_GUIDE.md#주택과-마당의-변화)을 누르면 현관과 지붕, 마당을 가까이에서 볼 수 있습니다. 상단의 **가로 30초** 또는 **세로 15초**를 누르면 1,000년의 변화를 따라갑니다. 장기 목표는 일곱 지역을 하나의 도시로 연결하는 것입니다.

[개발 로드맵](docs/ROADMAP.md) · [도시 연결 계획](docs/CITY_PLAN.md)
