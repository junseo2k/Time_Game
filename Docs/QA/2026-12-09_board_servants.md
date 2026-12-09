# 2026-12-09 접근 판 시종 표시 QA

- 대상: 접근 판 관문(26번째 칸) 양옆 시종 표시, 칠하기·흡수 때 망치 찍기 연출
- verify.ps1: 종료 코드 3 (에디터가 프로젝트를 열고 있음) → Unity MCP EditMode 테스트 48/48 통과 (새 테스트 2개 포함)
- 플레이: 10턴 진행 (판 점검 메뉴 + 게임 화면 클릭)

| 턴 | 확인 | 스크린샷 |
|---|---|---|
| 0 | 흐르는 시종이 26칸 왼쪽에 보임, 마른 시종 없음 | screens/board_servants_t0.png |
| 2 | 말 이동 뒤 23칸이 물로 바뀜 | screens/board_servants_t2a.png |
| 4 | 쉬는 턴에도 칠하기(17칸) 적용 | (임시 캡처, 삭제) |
| 6 | 22칸 칠하기 후 상점 열림 (시종 연출이 끝난 뒤) | screens/board_servants_t6_shop.png |
| 8 | 쉬는 턴: 마른 시종이 26칸 오른쪽에 나타나 23칸 흡수, 상단 "흡수한 물 1" | 화면 확대 확인 |
| 10 | 흡수한 물 3, 시종 둘 유지 | screens/board_servants_t10.png |
| 찍기 | tapFps 1로 늦춰 칸 경계·발 기준선 겹쳐 확인. 시종은 26칸 안, 발이 기준선 위 | screens/board_servants_tap_slow_sheet.png |

## 발견
- 망치 찍기 원본(`boss_branching_tap_s`)은 망치를 1~2px 드는 작은 동작이라, 판 배율(64px 칸)에서는 거의 보이지 않음.
- 상단 "흡수한 물" 숫자가 찍기 전에 먼저 오르던 문제 → 마른 시종 접촉 장 뒤에 오르도록 수정함.

## 미확인
- 말이 26칸에 도착하는 순간 말과 시종이 겹치는 장면 (10턴 안에 관문에 닿지 않음).

## 추가: 접촉 장 타격 효과 (사용자 결정 "가")
- 칠하기 = `FX/fx_servant19_impact_dry`, 흡수 = `FX/fx_servant19_impact_wet`, 대상 칸 발 기준(피벗 32,56), 12fps 5장.
- 컴파일 에러 0, EditMode 48/48 통과.
- tapFps·impactFps 1로 늦춰 확인: 2턴 12칸에 접촉 뒤 효과 3장 재생, 칸 경계 안 → screens/board_servants_impact_sheet.png
- 발견: 효과 원본이 폭 약 10px의 어두운 흙튀김이라 판 위에서 여전히 눈에 잘 안 띔.

## 추가: 판 칸용 pixelfx 효과로 교체 (사용자 결정 "나")
- 새 효과 `water/board-paint`(칠하기), `water/board-drain`(흡수): 위에서 본 64×64 칸, 10장 12fps, 피벗 칸 가운데. 3회 렌더·수정, `check.mjs` 경고 0. 원본 `ArtSource/PixelFX/water/`.
- 게임 시트 `Resources/Art/FX/fx_board_water_paint`·`fx_board_water_drain` (4열 격자). 기존 시종19 효과 대신 사용.
- 가져오기 중 문제: paint 시트에 "Input Outline goes beyond the boundary" 가져오기 기록이 붙어 프레임 검사 테스트가 실패(11 ≠ 10) → 물방울·물결 범위를 줄여(가장자리 여유 6px) 경고 없앰.
- 컴파일 에러 0, EditMode 48/48 통과.
- 느린 재생(tapFps 2·impactFps 3)으로 확인, 값은 14·12로 되돌림:
  - 칠하기: 16칸 안에서 물이 번지고 물결이 퍼짐 → screens/board_fx_paint_sheet.png
  - 흡수(8턴): 16칸 물이 줄며 빨려 듦, 상단 숫자는 접촉 때 0→1 → screens/board_fx_drain_sheet.png

## 추가 2: 판 시종 개편·수위 상승·마른 시종 참전 (12/09 사용자 결정)
- EditMode 50/50 통과(Unity MCP, 에디터가 열려 있어 verify.ps1은 종료 코드 3).
- 느린 재생(tapFps 3·impactFps 3·absorbSeconds 4·floodSeconds 3)으로 확인 후 14·12·1.1·0.8로 되돌리고 씬 저장.

| 확인 | 결과 | 화면 |
|---|---|---|
| 계단식 판 | 1~10칸 아래, 26칸 위, 줄 사이 물 보임 | screens/board_stairs_t0b_crop.png |
| 칠하기 = 돌바닥 균열 → 물 | 균열이 돌바닥 위에 보인 뒤 물 칸으로 바뀜 | screens/board_paint_fix.png |
| 수위 상승(4턴) | 1·2칸 잠김, "수위 2칸" | screens/board_flood_slow.png |
| 흡수(8턴) | 물방울이 칸→시종 포물선, 칸은 마른 바닥, 흡수 0→1, 수위 2→4 | screens/board_absorb_fix.png |
| 결전 참전 | 1턴 흐르는 시종만, 2턴 마른 시종 등장·기록 | screens/duel_join.png |

- 발견: 결전 시작 달이 7/10(남은 장판 + 흡수 + 수위). 즉사기까지 3턴 → 수치 조정 필요(미결).
- 고친 것: 균열이 물 위에 그려짐 → 효과 앞 4장 동안 돌바닥 유지. 흡수 물방울 2px로 안 보임 → 4~6px·꼬리. 잠긴 칸 단색 → 물 타일+수면 선.
- 미확인: 말이 26칸 시종과 겹치는 도착 순간.

## 추가 3: 외부 무료 에셋 반영 (Galmuri 글꼴·Torone BGM·크레딧)
- EditMode 50/50 통과(Unity MCP). 컴파일 에러 0.
- `Tools/외부 에셋/Galmuri 빠진 글자 검사`: 코드·JSON의 한글 469자 중 없는 글자 0.
- 화면: screens/font_galmuri_guides.png (대사·메뉴·크레딧·판·결전·몹 전투, 보조선 50px). 넘침·겹침 없음.
- 생긴 문제: TMP 래스터(RASTER_HINTED) 글꼴은 글자가 통째로 칠해짐 → SDF(48pt·패딩 6)로 다시 만듦.
- 미확인: BGM이 실제로 들리는지(소리는 확인 불가), IMGUI 12px 글자가 1080p 밖 해상도에서 흐려지는지.
