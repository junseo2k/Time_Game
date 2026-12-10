# 시간패 카드 아트 인계

Claude Code는 PixelLab로 시간패 아트를 제작하고 Unity에서 임포트와 표시를 확인합니다. 인게임에서 시간대와 번호는 UI가 표시하므로 이미지에 글자를 넣지 않습니다.

| 대상 | 수량과 식별자 | 이미지 안내 |
| --- | --- | --- |
| 시간패 | 18시부터 다음 날 05시까지 시간대별 4장. `hour_18_1`…`hour_23_4`, `hour_00_1`…`hour_05_4` | 같은 시간대 네 장은 테두리나 주조색을 공유하고 중앙 실루엣을 다르게 그립니다. |
| 특수 패 | `joker_1`, `joker_2` | 시간패와 구별되는 테두리를 사용하고 두 장의 실루엣을 구분합니다. |

- 파일 위치는 `Assets/Resources/Art/TimeCards/<식별자>.png`입니다. 32×48px 세로형 PNG를 권장합니다. Texture Type은 Default, Filter Mode는 Point, Compression은 None으로 설정합니다.
- `VerticalSlice` 씬에서 `GameFlow`가 있는 오브젝트의 `SenetBoardUI`가 이 경로에서 텍스처를 불러옵니다. 기존 컴포넌트와 자동 추가 경로에 그대로 연결됩니다. Inspector에서 연결할 참조 필드는 없습니다.
- 플레이 모드에서 손패, 바닥패, 먹은 패에서 그림과 시간대·번호를 확인합니다. 같은 시간대에 바닥패 후보가 두 장이면 둘 다 선택되는지, 가로 스크롤 후에도 패를 누를 수 있는지 확인합니다.

## 2026-12-09 Claude Code 적용 결과

**한 일**
- 시간패 50장(12시간대×4 + 특수 2) 제작. 가운데 그림 26×42는 PixelLab pixflux(작은 풍경, lineless·basic shading)로, 32×48 테두리(시간대별 주조색, 특수는 금테 4px)는 직접 합성. 생성 58회(시안 8 포함).
- 임포트: 기존 `PixelArtImporter`가 `Resources/Art/` 아래를 Point·무압축으로 자동 설정(Texture Type은 Sprite — `Resources.Load<Texture2D>`로 읽힘).
- `SenetBoardUI.DrawCardRow`를 세로 카드에 맞춤: 카드 64×96(2배), 시간대·번호는 그림 아래 22px 칸. 줄 높이 `CardRowHeight`(134), 카드 패널 높이 214 → 316.
- `SenetFlowDebugMenu`에 "9-1 바닥패 후보 둘인 패 내고 멈춤" 추가(화면 점검용).
- EditMode 56/56 통과(verify.ps1 종료 코드 0, Unity MCP 재실행도 통과). 화면: Docs/QA/Screens/timecards_panel_grid.png (격자 보조선, 겹침·넘침 없음).

**남은 일**
- 화면 미확인: 바닥패 후보 두 장 동시 선택 표시(3턴 동안 후보 둘인 손패가 안 나옴), 가로 스크롤 후 클릭, 먹은 패 보기.
- 다시 볼 그림: hour_00_4(열쇠 옆에 글자 모양), hour_19_1·19_2(밝은 청록 물·초록), hour_03_3·03_4·04_2(무엇인지 안 읽힘 / 사진 같은 잎).

**바꾼 파일**
- Assets/Resources/Art/TimeCards/*.png (50장)
- Assets/Scripts/UI/SenetBoardUI.cs
- Assets/Scripts/Editor/SenetFlowDebugMenu.cs

## 2026-12-09 Claude Code 6장 재생성

**한 일**
- 6장 재생성(생성 6회, 같은 시간대 그림을 색 강제 입력으로 사용). hour_00_4(글자 없앰), hour_19_1·19_2(청록 없앰), hour_03_4(왕관이 읽힘) 교체.

**남은 일**
- hour_03_3(사슬이 점선으로만 나옴), hour_04_2(연두 배경·잎 실루엣으로 그림체 어긋남) 재생성 실패 → 기존 그림 유지, 처리 방법 결정 대기.
- 화면 미확인 항목은 위 항목 그대로.

**바꾼 파일**
- Assets/Resources/Art/TimeCards/hour_00_4.png, hour_19_1.png, hour_19_2.png, hour_03_4.png

## 2026-12-09 Claude Code 소재 변경 재생성
- hour_03_3 사슬 → 꺼진 화로(남은 불씨·연기), hour_04_2 이슬 → 닫힌 꽃봉오리로 소재를 바꿔 교체(생성 2회). 둘 다 알아볼 수 있음.
- 이번 교체 후 게임 화면은 다시 확인하지 못함(그림 파일만 바뀜). 나머지 화면 미확인 항목은 위와 같음.
- 바꾼 파일: Assets/Resources/Art/TimeCards/hour_03_3.png, hour_04_2.png

## 2026-12-10 화면 확인
- 후보 두 장 상황(01시 · 2를 냄 → 바닥패 01시 · 1, 01시 · 4)에서 두 장 모두 선택 가능 표시. 교체한 그림 6장 모두 화면에서 정상. 보조선 이미지: Docs/QA/Screens/timecards_two_matches_grid.png
- 아직 못 본 것: 후보를 실제로 눌러 고르는 동작, 가로 스크롤 후 클릭(바닥패가 6장이라 스크롤이 생기지 않음), 먹은 패 보기. 마우스 입력을 줄 도구가 없었음.
