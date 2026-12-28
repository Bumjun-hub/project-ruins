# PROJECT RUINS · The World After Us

**사람이 떠난 교차로에 1,000년이 흐르면 무엇이 남을까요?**

시간을 앞뒤로 돌리며 차에 녹이 슬고, 건물이 무너지고, 도로를 숲이 덮는 모습을 살펴보는 3D 시뮬레이션입니다. 기후를 바꿔 같은 거리가 어떻게 달라지는지도 비교할 수 있습니다.

**[Windows 64비트 데모 다운로드 (ZIP)](https://github.com/Bumjun-hub/project-ruins/releases/download/v0.1.0/ProjectRuins-EP01-Windows-x64.zip)** · [릴리스 안내](https://github.com/Bumjun-hub/project-ruins/releases/tag/v0.1.0)

## 10초 만에 1,000년 보기

1. ZIP 파일의 압축을 모두 풀고 `ProjectRuins.exe`를 실행하세요. Unity 설치는 필요 없습니다.
2. 화면 아래에서 **100× → 재생**을 누르세요. 연도 슬라이더로 원하는 순간에 멈출 수 있습니다.
3. 건물 한 동이 무너지는 과정을 자세히 보려면 **타임랩스 → 건물 붕괴 → 미리보기**를 선택하세요.

`Alt + Enter` 전체 화면 전환 · `H` 화면 정보 숨기기 · `Alt + F4` 종료 · [조작 가이드](docs/PLAY_GUIDE.md)

| EP.01 · 0년 | 같은 교차로 · 1,000년 후 |
| --- | --- |
| ![횡단보도와 상가, 정차한 차량이 보이는 초기 교차로](docs/images/ep01-year-0000.png) | ![상가가 무너지고 차도까지 나무와 풀이 자란 교차로](docs/images/ep01-year-1000.png) |

## AI를 어떻게 활용했나요?

저는 장면을 기획하고 결과를 보며 건물 외관과 붕괴 방식을 결정했습니다. **Codex**와 함께 Unity에서 시간 변화와 되감기를 구현하고 자동 테스트를 만들었습니다. **Tripo**로 생성한 차량은 Blender에서 게임용으로 다듬었습니다. 플레이할 때는 AI 계정이 필요 없습니다.

[차량 제작과 붕괴 검증 과정](docs/DEVELOPMENT.md) · [Unity에서 실행하기](docs/DEVELOPMENT.md#실행-방법)

## 다음 계획

위 데모는 **EP.01 교차로 v0.1.0**입니다. 최신 소스에서는 정류장에 남은 가방과 컵이 사라지고, 자전거는 녹슨 바퀴만 남습니다. 동쪽 상가가 층마다 무너진 뒤에는 잔해 사이로 풀이 자랍니다. [타임랩스](docs/PLAY_GUIDE.md)에서는 건물이 무너지는 순간에 맞춰 카메라가 흔들리고 충격음이 들립니다. [최신 Windows 빌드와 영상](docs/EP01_RELEASE.md)은 로컬 검증을 마쳤습니다. 장기적으로는 일곱 지역을 하나의 도시로 연결할 계획입니다.

[개발 로드맵](docs/ROADMAP.md) · [도시 연결 계획](docs/CITY_PLAN.md)
