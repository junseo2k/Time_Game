# 제1장 대사와 시간 연출 Unity 인계서

`VerticalSlice`에는 18:00 부활, 18:59 첫 보스 등장, 19:00 첫 보스 처치 대사와 장면 전환 코드가 들어 있다. Claude Code는 아래 이벤트에 승인된 아트·효과를 연결하고 플레이 결과를 남긴다. 자막은 기존 UI 스타일로 런타임에 생성된다.

## 씬 연결

`VerticalSlice`의 `GameFlow`에 `ChapterDialogue`가 이미 저장돼 있으면 해당 인스턴스를 사용한다. 없으면 편집 모드에서 하나를 부착해 Inspector의 이벤트를 연결한다. 런타임 자동 부착은 씬에 저장된 인스턴스가 없을 때 사용된다.

| 씬 또는 프리팹 | 오브젝트 경로 | 컴포넌트 | 필드·값·참조 | 확인할 동작 |
|---|---|---|---|---|
| `VerticalSlice` | `GameFlow` | `ChapterDialogue` | `secondsPerLine = 3`. 화면 하단 화자명과 자막은 코드가 생성 | 첫 실행에서 부활 1줄, 등장 2줄, 처치 1줄. Enter는 현재 줄을 넘김 |
| `VerticalSlice` | `GameFlow` → 시작 방 효과 수신기 | `ChapterDialogue` | `rebirthEffect`에 불씨 효과 수신기를 연결. 동적 `Vector3`는 부활 직후 태양신의 월드 위치 | 잿빛 불씨가 태양신 위치로 모임. 첫 자막에 맞춰 시작하고 반복 순환에서도 재생 |
| `VerticalSlice` | `GameFlow` → 19시 보스 방의 벽면 괘종시계 | `ChapterDialogue` | `bossThresholdReached`에 시계 바늘을 18:59에 고정하는 동작 연결. `clockTurned`에 19:00 정각 확정 동작 연결 | 보스 등장에 바늘 떨림 또는 멈춤을 보여주고, 기존 HUD 바늘이 회전을 마칠 때 벽면 시계가 19:00에 맞춰짐 |
| `VerticalSlice` | `GameFlow` → 권능 회수 효과 수신기 | `ChapterDialogue` | `powerRecovered`에 동적 `Vector3, Vector3` 메서드 연결. 인수는 처치 순간 시종 월드 위치, 회수 시작 시 태양신 월드 위치 순서. 방이 바뀌어도 이미 제거된 시종의 Transform 대신 전달된 위치 사용 | 색 복귀와 슬로·확대가 끝난 뒤 황금빛 권능이 시종에서 태양신으로 이동하며 유언이 표시됨 |

타종이나 대형 시각·보스명 타이틀 없이 기존 BGM 정지와 확대를 사용한다. 지하수로의 멈춘 물방울이나 갈라지는 물줄기를 표현할 아트가 준비되면 해당 방 배경에 적용한다. 세 장면의 대사나 게임 진행에 연결할 필요는 없다.

## 플레이 확인

1. 새 플레이 세션에서 18:00 부활 자막이 권능 선택보다 먼저 표시되는지 확인한다. Enter를 눌렀을 때 자막만 넘어가고 권능 선택이 같은 입력으로 눌리지 않아야 한다.
2. 19시 시종 방에서 BGM 정지·HUD 숨김·확대가 기존대로 작동하고, 두 줄을 빠르게 넘겨도 확대와 자막이 모두 끝난 뒤 전투가 시작돼야 한다.
3. 처치 시 **HUD 바늘 이동 → 색 복귀 → 슬로·확대 → 권능 회수와 유언 → 보상** 순서를 확인한다. 다음 일반 방에서 기존 BGM 복귀를 확인한다.
4. 같은 게임 실행 중 이미 본 장면을 다시 만나면 자막만 생략된다. 연결한 효과는 여러 번 호출되므로 이전 효과가 중복으로 남거나 다음 방에 따라가지 않도록 수신기에서 정리한다. 효과는 시작 신호를 받고 자체 재생되며, 대사를 건너뛰거나 생략했을 때도 게임 진행을 기다리게 하지 않는다.
5. 적용한 씬·프리팹, Inspector 참조, 플레이 결과와 남은 아트 작업을 인계서에 남긴다.

## Claude Code 적용 결과 (2026-11-30)

- 대사: `ChapterDialogue.cs` 배열을 `Docs/Story/Dialogue/Ch1_19.md` 2·4·6절로 교체. 부활 5줄, 등장 5줄, 처치 2줄. 시종은 반말, 동기 암시 금지 결정에 맞춤. `/` 줄바꿈 후보는 자막 한 줄씩으로 나눔
- 씬: `VerticalSlice/GameFlow`에 `ChapterDialogue` 부착·저장. `secondsPerLine = 3`(기본값). 이벤트 3종은 비워 둠
- 확인: 플레이 시작 시 부활 첫 줄 "밤이라." 표시. 가장 긴 줄(36pt)도 한 줄에 들어감. 스크린샷 `Captures/dlg_rebirth_1.png`, `Captures/dlg_longest_line.png`
- 문제: 왼쪽 아래 디버그 OnGUI 글자(태양핵·역행·HP)가 자막 패널 위에 겹침. OnGUI는 uGUI보다 위에 그려져 정렬 순서로는 안 가려짐 → 대사 중 디버그 OnGUI 숨김 필요(코드)
- 미확인: Enter 넘김과 권능 선택 입력 충돌, 19시 방 BGM 정지·확대 순서, 처치 연출 순서, 재방문 생략 (플레이 1~4번)
- 남은 아트: 불씨 효과, 19시 방 벽면 괘종시계, 권능 회수 효과와 각 수신 컴포넌트. 대상이 없어 연결하지 않음
- 해결(2026-11-30): `ChapterDialogue.IsShowing`(대사 패널 표시 중) 추가, SunCoreCaster·RewindSystem·PlayerController·AbilityEffects·RunRewards·FlowDebugUI의 OnGUI가 표시 중엔 그리지 않음. 대사 후 디버그 글자 복귀·권능 선택 표시 확인. EditMode 36/36 통과(Unity MCP). 스크린샷 `Captures/dlg_no_debug_overlap.png`, `Captures/dlg_after_debug_back.png`
- 효과 연결(2026-11-30): pixelfx 효과 6종 제작·내보내기(``Assets/Resources/Art/FX/fx_holy_sun_ember_gather``·``fx_holy_power_orb``·``fx_holy_power_arrive``·``fx_ui_wall_clock_1859``·``fx_ui_wall_clock_1900``·``fx_ui_wall_clock_chime``). 원본은 ``ArtSource/PixelFX/``(vendor 폴더는 git 무시라 복사본 보관)
- 수신기: ``UI/ChapterFxReceiver.cs`` 신규, ``VerticalSlice/GameFlow``에 부착. rebirthEffect→PlayRebirth, bossThresholdReached→FreezeClock, clockTurned→TurnClock, powerRecovered→PlayPowerRecovered. 시계는 이벤트 때 현재 방 윗벽(방 중심 + Height/2 − 1.1)에 방의 자식으로 생성, 정렬 2(벽 램프와 같음). 구슬은 실제 시간 0.9초로 호를 그리며 태양신을 따라가고 도착 시 금빛 기둥
- ``RoomManager``에 읽기 전용 ``CurrentRoom``·``CurrentLayout`` 추가(동작 변화 없음)
- 확인: 시작 방에서 이벤트 메서드를 직접 호출해 불씨·시계(18:59→19:00+섬광)·구슬 비행·도착 섬광 화면 확인(``Captures/fx_*.png``). EditMode 36/36 통과
- 미확인: 실제 19시 보스 방에서의 시계 위치·등장 순서, 처치 연출 전체 순서
- 알려진 한계: FxPlayer는 게임 시간으로 재생돼 시간 정지 중에는 효과도 멈춤. 시계는 18:59 이벤트 때 나타남(방 입장 때부터 보이지 않음, 사용자 승인 기본안)
- 19시 보스 방 확인(2026-11-30, DebugStartAt 3): 등장 대사 5줄 정상. 처치 순서 측정 BossVictory 0.00s → ClockTurned 1.01s → powerRecovered 1.76s(대사 시작과 같은 때) → RewardSelect 7.77s, 인계서 3번 순서와 맞음. 스크린샷 ``Captures/boss19_intro.png``, ``Captures/boss19_victory_a.png``
- 문제: 보스 방 높이 18, 카메라 위쪽 한계 y 7.09 → 시계(y 7.9)가 화면 밖. 배치 방식 결정 대기
- 문제: 처치 대사 중 화면 아래 보스 이름·체력바가 자막 패널 뒤로 비쳐 보임(GameUI 정렬 10 < 자막 50, 패널 투명도 0.92)
- 시계 삭제(2026-11-30, 사용자 결정: 시계는 소리로만): 벽면 괘종시계 효과 3종과 원본, ``ChapterFxReceiver``의 FreezeClock·TurnClock, ``RoomManager``에 추가했던 속성 제거. ``bossThresholdReached``·``clockTurned``는 비워 둠 → 시계 소리 자산이 생기면 여기에 연결. 19시 보스 방 등장·처치 다시 돌려 오류 없음, EditMode 36/36 통과
- 부활 연출 교체(2026-11-30): 불씨 모임(``fx_holy_sun_ember_gather``) → **몸 형성**(``fx_holy_sun_body_form``, 2.0초). 재가 사방에서 모여 동쪽 idle 1프레임의 픽셀 자리에 내려앉고, 발→머리 순으로 불씨 색으로 달아올랐다가 원래 색으로 식음. 픽셀 데이터는 ``ArtSource/PixelFX/core/hero-east.js``(``chr_player_idle_e.png`` 첫 프레임에서 추출, 그림이 바뀌면 다시 뽑아야 함). 수신기가 재생 동안 플레이어 SpriteRenderer를 끄고 효과가 사라지면 다시 켬(방 전환·리셋 때도 복구). 매 부활마다 재생. 게임 화면에서 위치·모양 일치, 종료 후 캐릭터 표시 확인, EditMode 36/36
- 부활 방향은 항상 동쪽(2026-11-30 사용자 확인) → 몸 형성 효과는 동쪽 한 방향만 사용
