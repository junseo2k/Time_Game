# QA 2026-12-08 · 세네트 시간 경제 · 19시 턴제 결전

브랜치 `feature/senet-time-economy`

## 테스트

| 항목 | 결과 |
|---|---|
| `.\verify.ps1` | 종료 코드 **3** (에디터가 프로젝트를 열고 있음) |
| Unity MCP EditMode 전체 | **64/64 통과** (수정 후 재실행, 0.62초) |
| 콘솔 오류 | 수정 후 0건 |

## 화면 (Game 뷰 1616×909, 보조선: 50px 격자·중앙선·5% 안전 영역)

| 화면 | 파일 | 결과 |
|---|---|---|
| 어드밴티지 선택 | `screens/senet_AdvantageSelect_161931.png`, `_guides` | 가운데, 겹침 없음 |
| 접근 판 | `screens/senet_02_board.png`, `_guides` | 30칸·말·칸 표식 정상, 조작부 잘림 없음 |
| 상점 | `screens/senet_BoardShop_161955.png`, `_guides` | 구매 후 "보유" 표시. 창이 판 가운데 칸(3~8, 12~19)을 가림 |
| 결전 | `screens/senet_04_duel.png`, `_guides` | 안전 영역 안, 겹침 없음. 마른 시종 설명이 2줄로 감김(잘림 없음) |
| 결전 종료 후 | `screens/senet_05_outcome.png` | 결전 창 닫힘 확인. 승패 화면은 에디터 비활성으로 프레임이 멈춰 **화면 미확인** |

## 점검 중 찾아 고친 문제

1. 판 말 그리기 `DivideByZeroException`: `Character_idle/0_east.png`와 같은 이름의 `.aseprite`가 있어 Resources가 스트립이 아닌 텍스처를 줌 → 가로 스트립만 고르도록 수정(`SenetBoardUI.LoadStrip`).
2. 결전 배경이 비침: `Texture2D.blackTexture`는 투명 → 85% 검정으로 수정(`ServantDuelUI`). 판 화면도 같은 코드라 월드가 비치지만 기존 동작이라 그대로 둠.

## 남은 확인

- 1920×1080 고정 해상도 캡처, `verify.ps1` 종료 코드 0.
- 점검 메뉴는 시작 대사를 건너뛰므로 캡처에 첫 대사 상자가 함께 보임(실제 흐름 아님).
