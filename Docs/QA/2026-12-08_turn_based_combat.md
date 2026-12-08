# QA 2026-12-08 · 전투 전부 턴제 전환

| 항목 | 결과 |
|---|---|
| `.\verify.ps1` | 종료 코드 3 (Unity 에디터가 프로젝트를 열고 있음) |
| Unity MCP EditMode (대체) | 44/44 통과, 실패 0 |
| 컴파일 | 오류 없음 (강제 새로 고침 후) |

## 화면 (Game 뷰 1280×720, 1920×1080 아님)
| 캡처 | 보조선 | 확인 |
|---|---|---|
| `Screens/turn_01_advantage.png` | - | 시간 특성 하나만 |
| `Screens/turn_02_throw-1.png` | - | 막대기 4개 회전 |
| `Screens/turn_03_walk.png` | `turn_03_walk_guides.png` | 말 달리기, 결과 막대기 2칸, 겹침 없음 |
| `Screens/turn_04_clash.png` | - | 칼 맞댐 연출(pixelfx) |
| `Screens/turn_05_mob_duel-1.png` | `turn_05_mob_duel_guides.png` | 주인공·파수꾼 마주 봄, 넘침 없음 |
| `Screens/turn_06_servant_duel.png` | `turn_06_servant_duel_guides.png` | 주인공 + 시종 2 idle, 넘침 없음 |

## 남은 확인
- 아래쪽 흐린 대화 글은 점검 메뉴로 부활 대사를 건너뛰어 생긴 것(실제 흐름에선 대사 후 진입).
- 19시 결전: 장막 버튼 줄과 기록 사이 빈 칸(기존 배치).
- 파수꾼 idle은 정지 1장(게임에 idle 애니 없음).
