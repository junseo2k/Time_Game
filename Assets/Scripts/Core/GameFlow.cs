using System;
using UnityEngine;

public enum GameState { ChapterOpening, AdvantageSelect, Board, BoardShop, BoardConfigurationError, MobIntro, MobDuel, Duel, BossVictory, Dead, Cleared }
public enum StartAdvantage { Time }
public enum BoardShopItem { SunStrike, Veil, Relic }
public enum ChapterScene { Rebirth, FirstBossIntro, FirstBossVictory }

// 한 판 흐름: 시작 특성 → 세네트 판 → 전투 칸 턴제 / 관문 결전 → 판 복귀 → 마지막 관문 통과 → 결과
// 패배 또는 시간 0 = 게임 오버 → 다음 날 18:00 새 판 (2026-12-08 전투 전면 턴제)
public class GameFlow : MonoBehaviour
{
    [SerializeField] SenetBoardDefinition[] senetBoards;
    [Tooltip("관문 하나 앞의 전투 칸 수. 시각·스테이지 번호 계산용")]
    [SerializeField] int roomsPerBoss = 2;
    // 시험판 A = 1장 보스 3명
    [SerializeField] int bossCount = 3;
    [SerializeField] int startHour = 18;
    [SerializeField] int nightEndHour = 6;
    [SerializeField] int hoursPerBoss = 1;

    public GameState State { get; private set; }
    public RunState Run { get; private set; } = new();
    public PersistentState Persistent { get; private set; } = new();
    public SenetBoard Board { get; private set; }
    public ServantDuel Duel { get; private set; }
    public MobDuel Mob { get; private set; }
    public TimeWallet RunTime => Run.time;
    // 판 화면이 던지기·이동을 그리는 동안 칸 도착 처리를 미룬다. 화면이 없으면(테스트) 바로 처리
    public bool BoardMoving { get; private set; }
    public bool AnimateBoardMoves { get; set; }
    int boardIndex;
    static CombatBalance.SenetTimeStats TimeStats => CombatBalance.Instance.senetTime;

    public int Stage => Run.stage;
    public int Hour => (startHour + Run.elapsedHours) % 24;
    public int Minute => Run.clockHeld ? 59 : 0;
    public string TimeText => $"{Hour:00}:{Minute:00}";
    // 시계판 위치(시간 단위, 분 포함)
    public float DialHour => Hour + Minute / 60f;
    public int StageCount => (roomsPerBoss + 1) * bossCount;
    public bool IsBossStage => IsBossStageAt(Stage);
    public bool IsBossStageAt(int stage) => stage > 0 && stage % (roomsPerBoss + 1) == 0;
    public int BossIndex => Stage / (roomsPerBoss + 1) - 1;
    public int BoardNumber => boardIndex + 1;

    int NightLength => (nightEndHour - startHour + 24) % 24;

    public event Action<GameState> StateChanged;
    public event Action RunReset;
    bool victoryDialogueStarted;

    public event Action<ChapterScene, Action> ChapterSceneRequested;
    public event Action BossEntered;
    public event Action BossDefeated;
    public event Action BossVictoryPresentationRequested;
    public event Action FirstBossClockTurned;
    // 전투 칸 진입 연출(칼 맞댐). 받는 쪽이 끝나면 CompleteMobIntro를 부른다
    public event Action MobIntroPresentationRequested;

    void Awake()
    {
        if (!GetComponent<FlowDebugUI>()) gameObject.AddComponent<FlowDebugUI>();
    }

    void Start() => BeginRun();

    void BeginRun()
    {
        Run = new RunState { time = new TimeWallet(TimeStats.timeCap, TimeStats.startTime) };
        Board = null;
        Duel = null;
        Mob = null;
        BoardMoving = false;
        boardIndex = 0;
        victoryDialogueStarted = false;
        RunReset?.Invoke();

        SetState(GameState.ChapterOpening);
        RequestChapterScene(ChapterScene.Rebirth, OpenAdvantageSelect);
    }

    void RequestChapterScene(ChapterScene scene, Action complete)
    {
        var expectedRun = Run;
        var expectedState = State;
        void Complete()
        {
            if (Run == expectedRun && State == expectedState) complete();
        }

        if (ChapterSceneRequested == null) Complete();
        else ChapterSceneRequested.Invoke(scene, Complete);
    }

    // 시작 특성: 지금은 시간 하나 (나머지는 이후 추가)
    void OpenAdvantageSelect()
    {
        if (!GetComponent<SenetBoardUI>()) gameObject.AddComponent<SenetBoardUI>();
        SetState(GameState.AdvantageSelect);
    }

    public void ChooseAdvantage(StartAdvantage advantage)
    {
        if (State != GameState.AdvantageSelect) return;
        Run.advantage = advantage;
        if (advantage == StartAdvantage.Time) Run.time.Add(TimeStats.advantageTime);
        StartBoard(0);
    }

    void StartBoard(int index)
    {
        if (!GetComponent<SenetBoardUI>()) gameObject.AddComponent<SenetBoardUI>();
        boardIndex = index;
        var definition = senetBoards != null && index < senetBoards.Length ? senetBoards[index] : null;
        if (!definition || !definition.IsValid || roomsPerBoss < 1 || index >= bossCount)
        {
            Board = null;
            SetState(GameState.BoardConfigurationError);
            return;
        }

        Run.time ??= new TimeWallet(TimeStats.timeCap, TimeStats.startTime);
        Board = definition.CreateBoard(TimeStats, Run.time);
        SetState(GameState.Board);
    }

    bool CanUseBoardCards => State == GameState.Board && Board != null && !BoardMoving
        && !Board.Completed && !Board.ShopPending && !Board.Encounter.HasValue && !Board.HasRemainingMove;

    public void PlayBoardCard(int index)
    {
        if (CanUseBoardCards && !Board.RestPending) Board.Cards.Play(index);
    }

    public void ChooseBoardMatch(int index)
    {
        if (CanUseBoardCards && !Board.RestPending) Board.Cards.ChooseMatch(index);
    }

    public void RevealBoardCard()
    {
        if (CanUseBoardCards && !Board.RestPending) Board.Cards.Reveal();
    }

    public void FinishBoardTurn()
    {
        if (!CanUseBoardCards || (!Board.RestPending && !Board.Cards.Finish())) return;
        Board.AdvanceTurn(Board.Cards.Matches);
        PresentBoardMove();
    }

    void PresentBoardMove()
    {
        BoardMoving = AnimateBoardMoves;
        if (!BoardMoving) ArriveOnBoard();
    }

    // 판 화면이 말 이동과 시종 연출을 끝내고 부른다
    public void CompleteBoardMove()
    {
        if (!BoardMoving) return;
        BoardMoving = false;
        ArriveOnBoard();
    }

    void ArriveOnBoard()
    {
        if (State != GameState.Board) return;
        // 상점이 전투 칸과 겹치면 상점을 먼저 열고, 남은 이동은 두 이벤트가 끝난 뒤 재개한다.
        if (Board.ShopPending) SetState(GameState.BoardShop);
        else BeginBoardEncounter();
        DieIfOutOfTimeOnBoard();
    }

    // 판 위에서 시간 0 = 게임 오버 (2026-12-08). 전투·관문이 시작됐으면 그쪽 규칙을 따른다
    void DieIfOutOfTimeOnBoard()
    {
        if (State == GameState.Board && Board != null && !Board.Completed && !Board.Encounter.HasValue
            && (Run.time.Minutes <= 0 || (!Board.HasRemainingMove && Board.Cards.Exhausted)))
            Die();
    }

    void BeginBoardEncounter()
    {
        var encounter = Board.Encounter;
        if (!encounter.HasValue) return;

        int firstStage = boardIndex * (roomsPerBoss + 1) + 1;
        victoryDialogueStarted = false;
        // ponytail: 20시 이후 관문 결전 규칙이 정해지기 전까지 다른 판의 관문도 일반몹 턴제로 대신한다
        if (encounter == SenetCell.Boss && boardIndex == 0) StartServantDuel(firstStage + roomsPerBoss);
        else StartMobDuel(firstStage);
    }

    public void ContinueAfterBoard()
    {
        if (State != GameState.Board || Board == null || !Board.Completed) return;
        int next = boardIndex + 1;
        if (next < senetBoards.Length && next < bossCount) StartBoard(next);
        else SetState(GameState.Cleared);
    }

    public int BoardShopPrice(BoardShopItem item) =>
        item == BoardShopItem.Relic ? TimeStats.relicPrice : TimeStats.skillBookPrice;

    public bool OwnsBoardItem(BoardShopItem item) => Run.boardItems.Contains(item);

    public bool BuyBoardItem(BoardShopItem item)
    {
        if (State != GameState.BoardShop || OwnsBoardItem(item) || !Run.time.TrySpend(BoardShopPrice(item))) return false;
        Run.boardItems.Add(item);
        return true;
    }

    public void ExitBoardShop()
    {
        if (State != GameState.BoardShop) return;
        Board.CloseShop();
        SetState(GameState.Board);
        ResumeBoardAfterEvent();
    }

    int RelicReduction => OwnsBoardItem(BoardShopItem.Relic) ? TimeStats.relicDamageReduction : 0;

    // 전투 칸: 칼 맞댐 연출 → 일반몹 1:1 턴제. 시간이 흐르는 전투(턴마다 비용)
    void StartMobDuel(int stage)
    {
        if (!GetComponent<MobDuelUI>()) gameObject.AddComponent<MobDuelUI>();
        Run.stage = stage;
        Mob = new MobDuel(CombatBalance.Instance.mobDuel, Run.time,
            OwnsBoardItem(BoardShopItem.SunStrike), OwnsBoardItem(BoardShopItem.Veil), RelicReduction);
        SetState(GameState.MobIntro);
        if (MobIntroPresentationRequested == null) CompleteMobIntro();
        else MobIntroPresentationRequested.Invoke();
    }

    public void CompleteMobIntro()
    {
        if (State != GameState.MobIntro) return;
        SetState(GameState.MobDuel);
        ResolveMob();
    }

    public void MobAttack() => MobAct(() => Mob.Attack(UnityEngine.Random.Range(0, 16)));
    public void MobSunStrike() => MobAct(() => Mob.SunStrike(UnityEngine.Random.Range(0, 16)));
    public void MobVeil() => MobAct(() => Mob.Veil());

    void MobAct(Func<bool> action)
    {
        if (State != GameState.MobDuel || Mob == null || Mob.IsOver || !action()) return;
        ResolveMob();
    }

    void ResolveMob()
    {
        if (Mob == null || State != GameState.MobDuel) return;
        // 보상 아이템은 미정 (2026-12-08). 시간 보상은 없앴다
        if (Mob.Outcome == DuelOutcome.Victory) FinishEncounter();
        else if (Mob.Outcome == DuelOutcome.Defeat) Die();
    }

    // 19시 관문: 턴제 2:1 결전. 이 결전은 턴마다 시간이 줄지 않는다
    void StartServantDuel(int stage)
    {
        if (!GetComponent<ServantDuelUI>()) gameObject.AddComponent<ServantDuelUI>();
        Run.stage = stage;
        Run.clockHeld = true;
        while (Persistent.bossEncounters.Count <= BossIndex) Persistent.bossEncounters.Add(0);
        Persistent.bossEncounters[BossIndex]++;

        var duelStats = CombatBalance.Instance.servantDuel;
        if (Board.Grade == GateGrade.Advantage) Run.time.Add(TimeStats.gateAdvantageTime);
        // 달 = 남은 장판 + 수위에 잠긴 칸. 판에서 흡수한 물은 칸을 말리는 데만 쓰고 달로 치지 않는다 (12/09)
        int startMoon = Board.AbsorbRemainingWater() * duelStats.moonPerWaterTile
            + Board.FloodLevel / duelStats.floodedCellsPerMoon;
        Duel = new ServantDuel(duelStats, Run.time, startMoon, 0,
            OwnsBoardItem(BoardShopItem.SunStrike), OwnsBoardItem(BoardShopItem.Veil), RelicReduction);
        SetState(GameState.Duel);
        BossEntered?.Invoke();
        if (Board.Grade == GateGrade.Penalty) Duel.ServantsTurn(UnityEngine.Random.value);
        ResolveDuel();
    }

    public void DuelAttack(DuelTarget target) =>
        DuelAct(() => Duel.Attack(target, UnityEngine.Random.Range(0, 16)));

    public void DuelSunStrike(DuelTarget target) =>
        DuelAct(() => Duel.SunStrike(target, UnityEngine.Random.Range(0, 16)));

    public void DuelVeil() => DuelAct(() => Duel.Veil());

    void DuelAct(Func<bool> action)
    {
        if (State != GameState.Duel || Duel == null || Duel.IsOver || !action()) return;
        Duel.ServantsTurn(UnityEngine.Random.value);
        ResolveDuel();
    }

    void ResolveDuel()
    {
        if (Duel == null || State != GameState.Duel) return;
        if (Duel.Outcome == DuelOutcome.Victory) WinBossStage();
        else if (Duel.Outcome == DuelOutcome.Defeat) Die();
    }

    void WinBossStage()
    {
        Run.clockHeld = false;
        AdvanceTime(hoursPerBoss);
        SetState(GameState.BossVictory);
        BossDefeated?.Invoke();
        if (BossVictoryPresentationRequested == null)
        {
            NotifyBossClockTurned();
            CompleteBossVictory();
        }
        else BossVictoryPresentationRequested.Invoke();
    }

    public void NotifyBossClockTurned()
    {
        if (State == GameState.BossVictory && BossIndex == 0) FirstBossClockTurned?.Invoke();
    }

    public void CompleteBossVictory()
    {
        if (State != GameState.BossVictory) return;
        if (BossIndex != 0)
        {
            FinishEncounter();
            return;
        }

        if (victoryDialogueStarted) return;
        victoryDialogueStarted = true;
        RequestChapterScene(ChapterScene.FirstBossVictory, FinishEncounter);
    }

    void FinishEncounter()
    {
        Duel = null;
        Mob = null;
        if (Board == null)
        {
            SetState(GameState.Cleared);
            return;
        }

        Board.CompleteEncounter();
        SetState(GameState.Board);
        ResumeBoardAfterEvent();
    }

    void ResumeBoardAfterEvent()
    {
        DieIfOutOfTimeOnBoard();
        if (State != GameState.Board) return;
        if (Board.Encounter.HasValue) BeginBoardEncounter();
        else if (Board.HasRemainingMove)
        {
            Board.ResumeMove();
            PresentBoardMove();
        }
    }

    // 패배·시간 0 = 게임 오버
    void Die()
    {
        BoardMoving = false;
        Persistent.deathCount++;
        SetState(GameState.Dead);
    }

    // 게임 오버·클리어 화면 → 다음 날 18:00 새 판
    public void StartNextCycle()
    {
        if (State != GameState.Dead && State != GameState.Cleared) return;
        Persistent.day++;
        BeginRun();
    }

    // 디버그: 지금 전투를 바로 이긴다
    public void DebugWinEncounter()
    {
        if (State == GameState.MobDuel && Mob != null)
        {
            Mob.DebugDefeat();
            ResolveMob();
        }
        else if (State == GameState.Duel && Duel != null)
        {
            Duel.DebugDefeat();
            ResolveDuel();
        }
    }

    // 06:00에 도달하면 세계 초기화 없이 다음 날 18:00으로 이어진다
    void AdvanceTime(int hours)
    {
        Run.elapsedHours += hours;
        while (Run.elapsedHours >= NightLength)
        {
            Run.elapsedHours -= NightLength;
            Persistent.day++;
        }
    }

    void SetState(GameState next)
    {
        State = next;
        StateChanged?.Invoke(next);
    }
}
