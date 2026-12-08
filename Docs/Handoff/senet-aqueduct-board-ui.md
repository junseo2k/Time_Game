# 세네트 지하수로 판 화면 — Claude Code 인계

2026-12-07 · Codex → Claude Code

## 작업 상태

[SenetBoardUI.cs](../../Assets/Scripts/UI/SenetBoardUI.cs)의 회색 칸을 지하수로 타일로 교체했습니다. [승인 시안](../Design/senet_aqueduct_mock.png)은 실제 표시 크기의 2배 확대본입니다. 비교할 때는 타일 크기의 절댓값보다 배치, 물 간격, 말과 발판의 비율을 확인해 주세요.

- 실제 표시 크기는 32px 타일을 2배 확대한 64px입니다. 기본 칸 간격은 12px입니다.
- 1~10번은 왼쪽에서 오른쪽, 11~20번은 오른쪽에서 왼쪽, 21~30번은 왼쪽에서 오른쪽으로 이어집니다. 31번 관문은 셋째 줄 오른쪽 바깥입니다.
- 물 배경과 물 칸은 물 타일의 16번째 칸을 사용합니다. 일반·전투 칸은 바닥 타일, 마른 칸은 바닥과 마른 타일의 16번째 칸, 관문은 벽 타일을 사용합니다. 붉은 사각형은 전투 칸 임시 표식입니다.
- 현재 칸의 말은 첫째·셋째 줄에서 `Character_idle/0_east`, 둘째 줄에서 `Character_idle/4_west`를 재생합니다. 던지기·휴식·계속 버튼과 칸 번호, 막대기 결과, 피로도 표시는 기존 판 상태에 연결돼 있습니다.

## 에디터 설정

| 씬 또는 프리팹 | 오브젝트 경로 | 컴포넌트 | 필드·값·참조 | 확인할 동작 |
|---|---|---|---|---|
| `VerticalSlice` | `GameFlow` | `GameFlow` | `Senet Boards > Element 0`에 `Assets/Data/Progression/SenetBoard_Test31.asset`이 연결돼 있는지 확인 | 시작 특성을 고르면 1/31칸, 피로도 0으로 판에 진입 |
| `VerticalSlice` | `GameFlow` | `SenetBoardUI` | Inspector에서 조절할 수 있도록 씬 오브젝트에 부착. `Display Scale = 2`, `Cell Gap = 12`. 그림은 `Resources/Art`에서 자동 로드 | 64px 발판, 12px 물 간격, 칸 번호와 버튼 표시 |

`SenetBoardUI`는 씬에 해당 컴포넌트가 없으면 첫 판 진입 시 기본값으로 자동 생성됩니다. 씬에 이미 부착되어 있으면 그 인스턴스의 Inspector 값이 적용됩니다.

## 플레이 모드 확인 및 캡처

1. Unity Game 뷰를 고정 해상도 **1920×1080**으로 설정합니다. `VerticalSlice`를 실행해 시작 특성을 선택한 뒤, 첫째 줄 1번 칸에 말이 있는 전체 화면을 캡처합니다.
2. 던지기 후 말이 표시된 결과에 해당하는 칸으로 옮겨지는지 확인합니다. 마른 칸에서는 한 턴 쉬고, 전투 칸에서는 기존 전투를 끝낸 뒤 같은 칸으로 돌아옵니다.
3. 11~20번 중 한 칸에서 서쪽을 보는 말과 발 위치가 보이도록 전체 화면을 캡처합니다. 두 캡처에서 31번 관문과 조작부까지 잘림 없이 보이는지 확인합니다.
4. 시안과 비교해 물 간격, 마른 칸의 덮임, 전투 표식, 관문 위치, 말의 크기와 발 위치를 확인합니다. 결과에 스크린샷 경로와 발견한 차이를 적어 주세요.

## 코드 검증 상태

- Unity MCP에서 `SenetBoardTests` **6/6 통과**.
- 전체 EditMode 실행에서는 `ComboTests.DirectionChangeWaitsUntilOneShotEnds`가 파괴된 `UnityEngine.Sprite` 참조로 실패했습니다.
- `verify.ps1`은 Unity 에디터가 프로젝트를 열고 있어 종료 코드 `3`을 반환했습니다. 종료 코드 `0` 확인이 남아 있습니다.
- 플레이 모드 스크린샷과 시안 비교는 Claude Code 담당입니다.
