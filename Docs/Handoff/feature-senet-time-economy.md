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
