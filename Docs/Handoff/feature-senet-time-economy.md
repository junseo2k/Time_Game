# feature/senet-time-economy

## 2026-12-08 · Claude Code

### 한 일
- 12/07~12/08 회의 결정을 문서에 반영: `SenetBoardBossDesign.md`(확정·기본값 정리), `MainStory.md` 2.4 "시간 뒤틀림", `SenetBoardPivot_Handoff.md` 피로도 폐지 표시, `Bosses/01_Branching.md` 0절 턴제 결전.
- 시간 경제 구현: 시간 지갑(상한 60·시작 5분), 시작 어드밴티지 3종, 던질 때마다 1분, 시간 조각·퍼즐 정화·전투 승리 보상, 피로도 제거.
- 접근 판: 30칸 판(`SenetBoard_Ch1_19.asset`, 씬 GameFlow에 연결), 15칸 상점(스킬북 2·유물 1), 흐르는 시종 물 장판, 8턴부터 마른 시종 흡수, 26칸 진입 등급 3단계.
- 결전 수치 조정: 시종 체력 20·15 → 10·8 (12/08 사용자 결정, CombatBalance.cs 기본값과 asset 둘 다).
- 19시 2:1 턴제 결전(`ServantDuel`): 막대기 피해, 달 즉사기, 갈망 가중 물 빼앗기, 3턴 잠금, 태양 일격·빛의 장막, 유물 피해 감소. 승리 시 기존 보스 처치 흐름, 패배 시 기존 사망 흐름.
- 임시 화면(OnGUI): 어드밴티지 선택, 상점, 결전. 판 말 그리기 예외 수정(같은 이름 .aseprite 때문에 스트립이 아닌 텍스처를 받던 문제).
- 점검 메뉴 Tools/세네트 점검 1~7.

### 남은 일
- `verify.ps1` 종료 코드 0 확인(에디터가 열려 있어 3). MCP EditMode는 64/64 통과.
- 1920×1080 고정 해상도 캡처(이번 캡처는 Game 뷰 1616×909).
- 결전 승패 직후 화면 캡처(에디터 비활성으로 프레임이 멈춰 미확인).
- 기획 미결: 일반몹 전투 형식, 퍼즐 실제 형태, 행동 선택지, 결전 연출·상점 아트, 20시 이후 보스 결전 규칙, 기본값 수치 조정.

### 바꾼 파일
- 새 파일: `Assets/Scripts/Progression/TimeWallet.cs`, `Assets/Scripts/Combat/ServantDuel.cs`, `Assets/Scripts/UI/ServantDuelUI.cs`, `Assets/Scripts/Editor/SenetFlowDebugMenu.cs`, `Assets/Tests/Editor/ServantDuelTests.cs`, `Assets/Data/Progression/SenetBoard_Ch1_19.asset`, `Docs/Design/SenetBoardBossDesign.md`, `Docs/QA/2026-12-08_senet_time_economy.md`
- 수정: `Assets/Scripts/Data/CombatBalance.cs`, `Assets/Scripts/Data/SenetBoardDefinition.cs`, `Assets/Scripts/Progression/SenetBoard.cs`, `Assets/Scripts/Progression/RunState.cs`, `Assets/Scripts/Core/GameFlow.cs`, `Assets/Scripts/UI/SenetBoardUI.cs`, `Assets/Tests/Editor/SenetBoardTests.cs`, `Assets/Scenes/VerticalSlice.unity`, `Docs/Design/MainStory.md`, `Docs/Design/SenetBoardPivot_Handoff.md`, `Docs/Bosses/01_Branching.md`

## 2026-12-08 (2) · Claude Code

### 한 일
- 실시간 전투 코드 삭제(Player·Enemy 폴더, 역행·회복 샘·방 구성·상점 통로·HUD·성장·태양핵 등)와 관련 테스트 삭제. 씬의 빈 스크립트 정리.
- 일반몹 턴제(`MobDuel`): ServantDuel 구조에 몹 수치만(`CombatBalance.mobDuel`, 체력 6·공격 2), 턴당 1분, 시간 0·패배 = 게임 오버, 승리 보상 미정. 19시 결전은 턴당 시간 안 줄어듦.
- 전투 칸 진입 연출: pixelfx `impacts/sword-clash` → `Resources/Art/FX/fx_sword_clash`.
- 전투 화면: 주인공 idle(동쪽)과 파수꾼(서쪽) 마주 봄. 19시 결전에 주인공 + 시종 idle 2(물빛·마른빛).
- 접근 판: 막대기 PixelLab 2회(나무·칠한 면, 회전 8장), 던지기 → 결과 → 칸마다 달리기 애니.
- 시작 특성 화면은 시간 하나만. 게임 오버 화면(`ResultUI`).
- 문서: AGENTS.md 조작·태양핵 줄 삭제, `SolarCoreSpec.md`·`SolarCoreTestGuide.md` 삭제.

### 남은 일
- `verify.ps1` 종료 코드 0 확인(에디터 열림 → 3). MCP EditMode 44/44 통과.
- 1920×1080 캡처. 파수꾼 idle 애니. 승리 보상 아이템. 20시 이후 관문(지금은 일반몹 결전으로 대신함).
- 기획 문서 본문(GameDesign·VerticalSliceA·CombatDecisions)의 실시간 전투 서술은 그대로임.

### 바꾼 파일
- 새 파일: `Assets/Scripts/Combat/MobDuel.cs`, `Assets/Scripts/UI/MobDuelUI.cs`, `Assets/Scripts/UI/OnGuiArt.cs`, `Assets/Scripts/Editor/MissingScriptCleaner.cs`, `Assets/Tests/Editor/MobDuelTests.cs`, `Assets/Resources/Art/FX/fx_sword_clash.*`, `Assets/Resources/Art/obj_senet_stick_*.png`, `ArtSource/PixelFX/impacts/sword-clash.js`, `ArtSource/PixelLab/Senet_Sticks/`, `Docs/QA/2026-12-08_turn_based_combat.md`
- 수정: `GameFlow.cs`, `ServantDuel.cs`, `CombatBalance.cs`, `SenetBoard.cs`, `RunState.cs`, `SoundPlayer.cs`, `FxPlayer.cs`, `ServantDuelUI.cs`, `SenetBoardUI.cs`, `FlowDebugUI.cs`, `ResultUI.cs`, `ChapterDialogue.cs`, `GameUI.cs`, `UIWiring.cs`, `SceneWiring.cs`, `SenetFlowDebugMenu.cs`, `ClockTests.cs`, `SenetBoardTests.cs`, `VerticalSlice.unity`, `AGENTS.md`
- 삭제: 실시간 전투 스크립트·테스트(위 "한 일"), `Docs/Design/SolarCoreSpec.md`, `Docs/Test/SolarCoreTestGuide.md`

## 2026-12-09 · Claude Code

### 한 일
- 접근 판에 19시 시종 표시: 26번째 칸(관문) 왼쪽 = 흐르는 시종(물빛), 오른쪽 = 마른 시종(마른빛, 8턴부터). 결전 화면과 같은 색 입히기.
- 행동한 턴에만 망치 찍기(`boss_branching_tap_s`, 14fps, 접촉 f8)를 재생한다. 대상 칸은 접촉 장에서 바뀌고, 순서는 말 이동 → 흐르는 시종 → 마른 시종. 쉬는 턴에도 재생하고, 재생 중에는 던지기 버튼을 막는다.
- `SenetBoard`에 이번 턴 기록(LastPainted·LastPaintedBefore·LastAbsorbed)만 추가. 규칙·수치 변경 없음. 테스트 2개 추가.
- QA: `Docs/QA/2026-12-09_board_servants.md`

### 남은 일
- 망치 찍기가 판 크기에서 거의 안 보임 → 사용자 결정 "가"로 접촉 장에 대상 칸 타격 효과(dry/wet) 추가함. 효과도 10px 흙튀김이라 안 보여 → 사용자 결정 "나"로 판 칸용 pixelfx 효과 2종(`fx_board_water_paint`·`fx_board_water_drain`) 새로 만들어 교체, 칸 안 재생 확인.
- 26칸 도착 순간 말·시종 겹침 화면 미확인.

### 바꾼 파일
- 수정: `Assets/Scripts/Progression/SenetBoard.cs`, `Assets/Scripts/UI/SenetBoardUI.cs`, `Assets/Tests/Editor/SenetBoardTests.cs`
- 새 파일: `Docs/QA/2026-12-09_board_servants.md`, `Docs/QA/screens/board_servants_*.png`·`board_fx_*_sheet.png`, `Assets/Resources/Art/FX/fx_board_water_{paint,drain}.png·.json`, `ArtSource/PixelFX/water/board-{paint,drain}.js`

## 2026-12-09 (2) 판 시종 개편·수위 상승·결전 참전
- 한 일: 마른 시종을 판에서 빼고 결전 2턴째 참전(`ServantDuel.Round/DryJoined/CanTarget`, `dryJoinTurn`). 판 흡수는 흐르는 시종(8턴부터, 흡수 칸 → 마른 바닥, `AbsorbedWater` → 달). 수로 특성 수위 상승(`floodInterval 4`·`floodStep 2`·`floodedCellsPerMoon 2`). 판 화면 계단식(칸 번호↑ = 높음), 96px 시종 승인본(`boss_servant19_idle_s96`·`tap_s96`), 칠하기 효과에 돌바닥 균열·돌 조각, 흡수 물방울 포물선, 잠긴 칸 물 덮기. 기획서 4·5-1·7절 갱신. `dryArrivalTurn`·`dryAbsorbPerTurn`은 `FormerlySerializedAs`로 새 이름에 이어짐.
- 결전 시작 달 7/10 → 사용자 결정으로 판에서 흡수한 물을 달에서 뺌(약 4 시작).
- 남은 일: 초원 시작 화면(보류), 26칸 도착 겹침 화면 확인, 에셋 구매 검토.
- 바꾼 파일: `SenetBoard.cs`, `ServantDuel.cs`, `GameFlow.cs`, `CombatBalance.cs`, `SenetBoardUI.cs`, `ServantDuelUI.cs`, `SenetFlowDebugMenu.cs`, `SenetBoardTests.cs`, `ServantDuelTests.cs`, `VerticalSlice.unity`, `Resources/Art/boss_servant19_{idle,tap}_s96.png`, `Resources/Art/FX/fx_board_water_paint.*`, `Tools/pixelfx/vendor/src/fx/water/board-paint.js`(+ArtSource 사본), `Docs/Design/SenetBoardBossDesign.md`

## 2026-12-09 (3) 외부 무료 에셋 반영
- 한 일: 후보 에셋 무료분을 `ArtSource/AssetCandidates/`(git 제외, README에 라이선스)에 받음. Galmuri11을 TMP(`Resources/Fonts/Galmuri11 SDF`)·IMGUI(`OnGuiArt.UsePixelFont`) 전체 글꼴로 교체. Torone 루프를 BGM으로(시작 선택=story, 판·상점=exploration-1, 몹 전투=combat, 결전=기존대로 멈춤). 메인 메뉴에 크레딧 버튼·패널(CC BY 표기). 가져오기 설정은 `Tools/외부 에셋` 메뉴.
- 남은 일: 째깍 BGM이 생기면 Torone 임시곡 교체, UI 틀(9-slice) 적용 여부, 아이콘 구매 여부.
- 바꾼 파일: `GameUI.cs`, `OnGuiArt.cs`, `SenetBoardUI.cs`, `ServantDuelUI.cs`, `MobDuelUI.cs`, `FlowDebugUI.cs`, `SoundPlayer.cs`, `MainMenuUI.cs`, `MenuPanels.cs`, `Editor/ExternalAssetSetup.cs`(새), `Resources/Fonts/Galmuri11.ttf`·`Galmuri11 SDF.asset`·`Galmuri_OFL.txt`, `Resources/Audio/bgm_{start,board,ch1}.ogg`, `.gitignore`

## 2026-12-13 전투 모션 인계
- 한 일: 96px 시종 서쪽 시트 2장(대기·자루 찍기, 자루 찍기는 승인 전 후보)을 `Assets/Resources/Art/`에 넣음. 전투 화면 모션 연결 인계서 `Docs/Handoff/duel-motions.md` 작성. 같은 날 앞서 `DuelBeatPlayer`·`MobDuelUI`·`ServantDuelUI`에 발 줄 수정과 다가가 때리기(EditMode 72/72, 커밋 안 함)
- 남은 일: Codex 구현 → Claude 화면 확인. 서쪽 자루 찍기 승인
- 바꾼 파일: `Assets/Resources/Art/boss_servant19_{idle,tap}_w96.png`, `Docs/Handoff/duel-motions.md`, UI 3개
