using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameState { AbilitySelect, Playing, Dead, Cleared, RewardSelect, Shop, Growth, PowerSelect, BossVictory, ChapterOpening, BossIntro, Board, BoardConfigurationError, AdvantageSelect, BoardShop, Duel }
public enum StartAdvantage { Time, Purify, Discount }
public enum BoardShopItem { SunStrike, Veil, Relic }
public enum ChapterScene { Rebirth, FirstBossIntro, FirstBossVictory }
public enum StartingPower { Rewind, Stop, Accelerate }

// 한 판 흐름: 세네트 판 → 전투 → 판 복귀 / 마지막 관문 통과 → 결과 → 영구 성장 → 다음 순환
// 사망 → 영구 성장 → 다음 순환 18:00. 규칙: Docs/SliceA/VerticalSliceA.md 4·10장
[RequireComponent(typeof(StartAbilityPool), typeof(RunRewards))]
public class GameFlow : MonoBehaviour
{
    // 자동 생성하지 않는다: 씬에 GameFlow가 저장돼 있어야 게임 씬으로 본다(GameScene)
    [SerializeField] StartAbilityPool abilityPool;
    [SerializeField] int roomsPerBoss = 2;
    [SerializeField] SenetBoardDefinition[] senetBoards;
    // 시험판 A = 1장 보스 3명
    [SerializeField] int bossCount = 3;
    [SerializeField] int startHour = 18;
    [SerializeField] int nightEndHour = 6;
    [SerializeField] int hoursPerBoss = 1;
    [SerializeField] float rebirthDelay = 2f;

    public GameState State { get; private set; }
    public RunState Run { get; private set; } = new();
    public PersistentState Persistent { get; private set; } = new();
    public RunRewards Rewards { get; private set; }
    public SenetBoard Board { get; private set; }
    public ServantDuel Duel { get; private set; }
    public TimeWallet RunTime => Run.time;
    int boardIndex;
    static CombatBalance.SenetTimeStats TimeStats => CombatBalance.Instance.senetTime;

    public int Stage => Run.stage;
    public StartAbilityDef SelectedAbility => Run.selectedAbility;
    public IReadOnlyList<StartAbilityDef> Choices => Run.choices;
    public IReadOnlyList<RewardOffer> Offers => Run.offers;
    public int Hour => (startHour + Run.elapsedHours) % 24;
    public int Minute => Run.clockHeld ? 59 : 0;
    public string TimeText => $"{Hour:00}:{Minute:00}";
    // 시계판 위치(시간 단위, 분 포함)
    public float DialHour => Hour + Minute / 60f;
    public int StageCount => (roomsPerBoss + 1) * bossCount;
    public bool IsBossStage => IsBossStageAt(Stage);
    public bool IsBossStageAt(int stage) => stage > 0 && stage % (roomsPerBoss + 1) == 0;
    public int BossIndex => Stage / (roomsPerBoss + 1) - 1;

    int NightLength => (nightEndHour - startHour + 24) % 24;
    int deathFrame = -1;
    int stockedShopStage = -1;

    public event Action<GameState> StateChanged;
    public event Action<int> StageChanged;
    public event Action<StartAbilityDef> AbilitySelected;
    public event Action RunReset;
    bool introDialogueDone, introPresentationDone, victoryDialogueStarted;

    public event Action<ChapterScene, Action> ChapterSceneRequested;
    public event Action BossEntered;
    public event Action BossIntroPresentationRequested;
    public event Action BossDefeated;
    public event Action BossVictoryPresentationRequested;
    public event Action FirstBossClockTurned;

    void Awake()
    {
        if (!abilityPool) abilityPool = GetComponent<StartAbilityPool>();
        if (!abilityPool) abilityPool = gameObject.AddComponent<StartAbilityPool>();
        Rewards = GetComponent<RunRewards>();
        if (!Rewards) Rewards = gameObject.AddComponent<RunRewards>();
        Persistent = SaveData.Load();
        if (!GetComponent<FlowDebugUI>()) gameObject.AddComponent<FlowDebugUI>();
    }

    void Start() => BeginRun();

    // 새 RunState = 특성·유물·G 초기화. 기억 조각·영구 성장은 Persistent에 유지
    void BeginRun(int debugStage = 0)
    {
        Run = new RunState { time = new TimeWallet(TimeStats.timeCap, TimeStats.startTime) };
        Board = null;
        Duel = null;
        boardIndex = 0;
        stockedShopStage = -1;
        introDialogueDone = introPresentationDone = victoryDialogueStarted = false;
        RunReset?.Invoke();
        Rewards.NotifyChanged();
        if (debugStage > 0)
        {
            Run.startingPower = StartingPower.Rewind;
            StartCombatStage(debugStage);
            return;
        }

        EnterStage(0);
        SetState(GameState.ChapterOpening);
        RequestChapterScene(ChapterScene.Rebirth, () => SetState(GameState.PowerSelect));
    }

    void StartCombatStage(int stage)
    {
        EnterStage(stage);
        bool firstBoss = IsBossStage && BossIndex == 0;
        introDialogueDone = false;
        introPresentationDone = false;
        SetState(firstBoss ? GameState.BossIntro : GameState.Playing);
        if (!IsBossStage) return;

        BossEntered?.Invoke();
        if (BossIntroPresentationRequested == null) CompleteBossIntroPresentation();
        else BossIntroPresentationRequested.Invoke();

        if (firstBoss)
            RequestChapterScene(ChapterScene.FirstBossIntro, () =>
            {
                introDialogueDone = true;
                TryStartBossCombat();
            });
    }

    public void CompleteBossIntroPresentation()
    {
        introPresentationDone = true;
        TryStartBossCombat();
    }

    void TryStartBossCombat()
    {
        if (State == GameState.BossIntro && introDialogueDone && introPresentationDone)
            SetState(GameState.Playing);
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

    public void ChooseStartingPower(StartingPower power)
    {
        if (State != GameState.PowerSelect || TimeControl.IsStopped || power != StartingPower.Rewind) return;
        Run.startingPower = power;
        Run.rewardMessage = "시작 특성";
        Run.offers = Rewards.DrawTraits(false);
        Run.offerVersion++;
        if (Run.offers.Count == 0) OpenAdvantageSelect();
        else SetState(GameState.RewardSelect);
    }

    // 디버그: 새 판으로 지정 스테이지부터 시작. 사망·보상·상점 화면 중에도 동작
    public void DebugStartAt(int stage)
    {
        StopAllCoroutines();
        BeginRun(Mathf.Clamp(stage, 1, StageCount));
    }

    public void SelectAbility(int index)
    {
        if (State != GameState.AbilitySelect || index < 0 || index >= Run.choices.Count) return;
        Run.selectedAbility = Run.choices[index];
        AbilitySelected?.Invoke(Run.selectedAbility);
        OpenAdvantageSelect();
    }

    // 일반 방: 출구 진입 시, 보스 방: 보스 처치 시 호출
    public void ClearStage()
    {
        if (State != GameState.Playing) return;
        RewindSpawned.ClearAll();
        bool boss = IsBossStage;
        Run.gold += boss ? Rewards.BossGold : Rewards.NormalGold;

        if (boss)
        {
            WinBossStage();
            return;
        }
        if (Board != null) Run.time?.Add(TimeStats.combatWinTime);
        FinishEncounter();
    }

    void WinBossStage()
    {
        // ponytail: 최종 보스(06시의 시종) 처치 후 05:59 유지 예외는 본편 12보스 때 추가
        Run.clockHeld = false;
        AdvanceTime(hoursPerBoss);
        Rewards.AddShards(Rewards.BossShards);
        var relic = Rewards.DrawRelic();
        if (relic != null) Rewards.AddRelic(relic.id);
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

    public void ChooseReward(int index)
    {
        if (State != GameState.RewardSelect || index < 0 || index >= Run.offers.Count) return;
        Rewards.ChooseTrait(Run.offers[index].trait);
        OpenAdvantageSelect();
    }

    void FinishEncounter()
    {
        if (Board == null)
        {
            SetState(GameState.Cleared);
            return;
        }

        Duel = null;
        Board.CompleteEncounter();
        SetState(GameState.Board);
    }

    // 시작 어드밴티지: 시간 / 정화 효율 / 상점 할인 중 하나 (SenetBoardBossDesign 3절)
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
        Board.PurifyBoost = Run.advantage == StartAdvantage.Purify;
        SetState(GameState.Board);
    }

    public int BoardNumber => boardIndex + 1;

    public void TakeBoardTurn()
    {
        if (State != GameState.Board || Board == null || Board.Completed || Board.Encounter.HasValue) return;
        int faceMask = Board.RestPending ? 0 : UnityEngine.Random.Range(0, 16);
        Board.TakeTurn(faceMask);
        // 15칸 상점은 지나가기만 해도 들른다. 같은 턴의 전투·관문은 상점을 나온 뒤에 시작
        if (Board.ShopPending) SetState(GameState.BoardShop);
        else BeginBoardEncounter();
    }

    void BeginBoardEncounter()
    {
        var encounter = Board.Encounter;
        if (!encounter.HasValue) return;

        int firstStage = boardIndex * (roomsPerBoss + 1) + 1;
        int stage = encounter == SenetCell.Boss ? firstStage + roomsPerBoss : firstStage;
        stockedShopStage = -1;
        victoryDialogueStarted = false;
        if (encounter == SenetCell.Boss && boardIndex == 0) StartServantDuel(stage);
        else StartCombatStage(stage);
    }

    public void ContinueAfterBoard()
    {
        if (State != GameState.Board || Board == null || !Board.Completed) return;
        int next = boardIndex + 1;
        if (next < senetBoards.Length && next < bossCount) StartBoard(next);
        else SetState(GameState.Cleared);
    }

    public int BoardShopPrice(BoardShopItem item)
    {
        int price = item == BoardShopItem.Relic ? TimeStats.relicPrice : TimeStats.skillBookPrice;
        if (Run.advantage != StartAdvantage.Discount) return price;
        return Mathf.Max(1, Mathf.CeilToInt(price * (1f - TimeStats.shopDiscount)));
    }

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
        BeginBoardEncounter();
    }

    // 19시 관문: 실시간 보스 방 대신 턴제 2:1 결전. 방을 만들지 않으려고 StageChanged를 보내지 않는다
    void StartServantDuel(int stage)
    {
        if (!GetComponent<ServantDuelUI>()) gameObject.AddComponent<ServantDuelUI>();
        Run.stage = stage;
        Run.clockHeld = true;
        while (Persistent.bossEncounters.Count <= BossIndex) Persistent.bossEncounters.Add(0);
        Persistent.bossEncounters[BossIndex]++;

        var duelStats = CombatBalance.Instance.servantDuel;
        if (Board.Grade == GateGrade.Advantage) Run.time.Add(TimeStats.gateAdvantageTime);
        int startMoon = Board.AbsorbRemainingWater() * duelStats.moonPerWaterTile;
        Duel = new ServantDuel(duelStats, Run.time, startMoon, Board.DryWater,
            OwnsBoardItem(BoardShopItem.SunStrike), OwnsBoardItem(BoardShopItem.Veil),
            OwnsBoardItem(BoardShopItem.Relic) ? TimeStats.relicDamageReduction : 0);
        SetState(GameState.Duel);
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
        if (Duel.Outcome == DuelOutcome.Victory)
        {
            Run.gold += Rewards.BossGold;
            WinBossStage();
        }
        else if (Duel.Outcome == DuelOutcome.Defeat) Die();
    }

    // 숨겨진 시간의 통로: 시간이 정지된 공간 (스테이지 진행 정지)
    public void EnterShop()
    {
        if (State != GameState.Playing) return;
        if (stockedShopStage != Stage)
        {
            Rewards.StockShop();
            stockedShopStage = Stage;
        }
        SetState(GameState.Shop);
    }

    public void ExitShop()
    {
        if (State == GameState.Shop) SetState(GameState.Playing);
    }

    public void PlayerDied()
    {
        if (State != GameState.Playing) return;
        Die();
    }

    void Die()
    {
        deathFrame = Time.frameCount;
        Persistent.deathCount++;
        Persistent.lastDeathBoss = IsBossStage ? BossIndex + 1 : 0;
        SetState(GameState.Dead);
        StartCoroutine(OpenGrowthAfterDeath());
    }

    // 사망과 같은 프레임의 역행 입력은 역행 우선 (CombatDecisions 8장)
    public bool DiedThisFrame => State == GameState.Dead && deathFrame == Time.frameCount;

    public void CancelDeath()
    {
        if (!DiedThisFrame) return;
        StopAllCoroutines();
        Persistent.deathCount--;
        Persistent.lastDeathBoss = -1;
        SetState(GameState.Playing);
    }

    // 결과 화면(클리어) → 영구 성장
    public void OpenGrowth()
    {
        if (State == GameState.Cleared) SetState(GameState.Growth);
    }

    // 영구 성장 화면 → 다음 순환 18:00
    public void StartNextCycle()
    {
        if (State != GameState.Growth) return;
        Persistent.day++;
        BeginRun();
    }

    void EnterStage(int stage)
    {
        Run.stage = stage;
        Run.clockHeld = IsBossStage;
        if (IsBossStage)
        {
            while (Persistent.bossEncounters.Count <= BossIndex) Persistent.bossEncounters.Add(0);
            Persistent.bossEncounters[BossIndex]++;
        }
        StageChanged?.Invoke(stage);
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

    // 유지 상태까지 초기화하고 1일째부터 (결과 화면에서는 더 이상 호출하지 않음)
    public void RestartGame()
    {
        StopAllCoroutines();
        Persistent = new PersistentState();
        BeginRun();
    }

    IEnumerator OpenGrowthAfterDeath()
    {
        var overlay = FindAnyObjectByType<RebirthOverlay>();
        yield return new WaitForSeconds(rebirthDelay + (overlay ? overlay.DeathPause : 1f));
        SetState(GameState.Growth);
    }

    void SetState(GameState next)
    {
        State = next;
        StateChanged?.Invoke(next);
    }
}
