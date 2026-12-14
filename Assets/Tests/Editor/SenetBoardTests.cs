using System;
using System.Reflection;
using NUnit.Framework;
using Object = UnityEngine.Object;
using UnityEngine;

public class SenetBoardTests
{
    [Test]
    public void MissingBoardPreventsAutomaticEntryIntoFirstRoom()
    {
        var go = new GameObject("MissingSenetBoard");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            flow.Run.time = new TimeWallet(60, 5);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.AdvantageSelect);
            flow.ChooseAdvantage(StartAdvantage.Time);

            Assert.That(flow.State, Is.EqualTo(GameState.BoardConfigurationError));
            Assert.That(flow.Stage, Is.Zero);
            Assert.That(flow.Board, Is.Null);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void MobVictoryReturnsToTheSameCellWithoutTimeReward()
    {
        var go = new GameObject("SenetMobVictory");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var time = new TimeWallet(60, 20);
            flow.Run.time = time;
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Combat, SenetCell.Boss }, null, time);
            board.AdvanceTurn(1);
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);
            typeof(GameFlow).GetMethod("BeginBoardEncounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);
            Assert.That(flow.State, Is.EqualTo(GameState.MobDuel));
            int before = time.Minutes;
            int deckBefore = board.Cards.DeckCount;
            flow.Run.TakeDamage(2);

            flow.DebugWinEncounter();
            flow.DebugWinEncounter();

            Assert.That(flow.State, Is.EqualTo(GameState.Board));
            Assert.That(flow.Mob, Is.Null);
            Assert.That(time.Minutes, Is.EqualTo(before));
            Assert.That(flow.Run.Health, Is.EqualTo(flow.Run.MaxHealth - 2));
            Assert.That(board.Cards.DeckCount, Is.EqualTo(deckBefore));
            Assert.That(board.Position, Is.EqualTo(1));
            Assert.That(board.CellAt(1), Is.EqualTo(SenetCell.Empty));
            Assert.That(board.Encounter, Is.Null);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void ZeroTimeDoesNotEndTheRunAndAllowsBossEntry()
    {
        var go = new GameObject("SenetOutOfTime");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var time = new TimeWallet(60, 20);
            flow.Run.time = time;
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Combat, SenetCell.Boss }, null, time);
            board.AdvanceTurn(1);
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);
            typeof(GameFlow).GetMethod("BeginBoardEncounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);
            time.Lose(time.Minutes);

            flow.DebugWinEncounter();

            Assert.That(flow.State, Is.EqualTo(GameState.Board));
            Assert.That(board.AdvanceTurn(1), Is.EqualTo(SenetCell.Boss));
            typeof(GameFlow).GetMethod("BeginBoardEncounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);
            Assert.That(flow.State, Is.EqualTo(GameState.Duel));
            Assert.That(time.Minutes, Is.Zero);
            Assert.That(ActionEncounter.FirstBossWarningFor(0), Is.LessThan(ActionEncounter.FirstBossWarningFor(1)));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void FirstBossReturnsToCompletedBoardAfterDialogue()
    {
        var go = new GameObject("SenetBossVictory");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Boss });
            board.AdvanceTurn(1);
            flow.Run.stage = 3;
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.BossVictory);
            Action finishDialogue = null;
            flow.ChapterSceneRequested += (scene, finish) =>
            {
                Assert.That(scene, Is.EqualTo(ChapterScene.FirstBossVictory));
                finishDialogue = finish;
            };

            flow.CompleteBossVictory();
            Assert.That(flow.State, Is.EqualTo(GameState.BossVictory));
            Assert.That(finishDialogue, Is.Not.Null);
            finishDialogue();

            Assert.That(flow.State, Is.EqualTo(GameState.Board));
            Assert.That(board.Completed, Is.True);
        }
        finally { Object.DestroyImmediate(go); }
    }

    static void SetFlowProperty(GameFlow flow, string name, object value)
    {
        typeof(GameFlow).GetProperty(name, BindingFlags.Instance | BindingFlags.Public)
            .GetSetMethod(true).Invoke(flow, new[] { value });
    }

    static CombatBalance.SenetTimeStats QuietStats() => new()
    {
        moveCost = 1,
        waterPaintInterval = 1000,
        absorbStartTurn = 1000,
        floodInterval = 1000,
        shopCell = 1000
    };

    static SenetBoard NewBoard(SenetCell[] cells, CombatBalance.SenetTimeStats stats = null, TimeWallet time = null) =>
        new(cells, stats ?? QuietStats(), time ?? new TimeWallet(60, 30), new System.Random(1));

    [Test]
    public void DefaultDefinitionIsThirtyCellsWithShopAndGate()
    {
        var definition = ScriptableObject.CreateInstance<SenetBoardDefinition>();
        try
        {
            Assert.That(definition.IsValid, Is.True);
            var board = definition.CreateBoard(new CombatBalance.SenetTimeStats(), new TimeWallet(60, 5));
            Assert.That(board.Count, Is.EqualTo(30));
            Assert.That(board.BossIndex, Is.EqualTo(25));
            Assert.That(board.ShopIndex, Is.EqualTo(14));
            Assert.That(board.CellAt(14), Is.EqualTo(SenetCell.Shop));
        }
        finally { Object.DestroyImmediate(definition); }
    }

    [Test]
    public void BoardNeedsExactlyOneGate()
    {
        Assert.That(SenetBoard.HasValidCells(new[] { SenetCell.Empty, SenetCell.Empty }), Is.False);
        Assert.That(SenetBoard.HasValidCells(new[] { SenetCell.Empty, SenetCell.Boss, SenetCell.Boss }), Is.False);
        Assert.That(SenetBoard.HasValidCells(new[] { SenetCell.Empty, SenetCell.Boss, SenetCell.Empty }), Is.True);
    }

    [Test]
    public void FourSticksHaveExpectedDistribution()
    {
        int[] counts = new int[6];
        for (int mask = 0; mask < 16; mask++) counts[SenetBoard.DistanceFor(mask)]++;
        Assert.That(counts, Is.EqualTo(new[] { 0, 4, 6, 4, 1, 1 }));
        Assert.That(SenetBoard.DistanceFor(0), Is.EqualTo(5));
        Assert.That(SenetBoard.DistanceFor(15), Is.EqualTo(4));
    }

    [Test]
    public void TimeWalletKeepsCapAndFloor()
    {
        var time = new TimeWallet(60, 5);
        time.Add(100);
        Assert.That(time.Minutes, Is.EqualTo(60));
        Assert.That(time.TrySpend(61), Is.False);
        time.Lose(100);
        Assert.That(time.Minutes, Is.Zero);
    }

    [Test]
    public void DryAndWaterCellsAllowNormalProgress()
    {
        var time = new TimeWallet(60, 10);
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Dry, SenetCell.Water, SenetCell.Combat, SenetCell.Boss }, time: time);

        Assert.That(board.AdvanceTurn(1), Is.Null);
        Assert.That(time.Minutes, Is.EqualTo(9));

        Assert.That(board.AdvanceTurn(1), Is.Null);
        Assert.That(board.Position, Is.EqualTo(2));
        Assert.That(time.Minutes, Is.EqualTo(8));

        Assert.That(board.AdvanceTurn(1), Is.EqualTo(SenetCell.Combat));
        Assert.That(time.Minutes, Is.EqualTo(7));
        Assert.That(board.AdvanceTurn(1), Is.Null);
        Assert.That(time.Minutes, Is.EqualTo(7));
    }

    [Test]
    public void ShardAndPurifiedPuzzleGrantTimeOnce()
    {
        var stats = QuietStats();
        stats.shardTime = 3;
        stats.puzzleTime = 5;
        var time = new TimeWallet(60, 10);
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.TimeShard, SenetCell.Puzzle, SenetCell.Boss }, stats, time);

        board.AdvanceTurn(1);
        Assert.That(board.LastGain, Is.EqualTo(3));
        Assert.That(board.CellAt(1), Is.EqualTo(SenetCell.Empty));
        board.AdvanceTurn(1);
        Assert.That(board.LastGain, Is.EqualTo(5));
        Assert.That(board.CellAt(2), Is.EqualTo(SenetCell.Empty));
        Assert.That(time.Minutes, Is.EqualTo(10 - 2 + 3 + 5));
    }

    [Test]
    public void FlowingServantPaintsShardAwayThenAbsorbsItIntoDryFloor()
    {
        var stats = QuietStats();
        stats.waterPaintInterval = 1;
        stats.absorbStartTurn = 2;
        stats.absorbPerTurn = 1;
        var board = NewBoard(new[]
        {
            SenetCell.Empty, SenetCell.Puzzle, SenetCell.Puzzle, SenetCell.Puzzle, SenetCell.TimeShard, SenetCell.Boss
        }, stats);

        board.AdvanceTurn(1);
        Assert.That(board.CellAt(4), Is.EqualTo(SenetCell.Water));
        Assert.That(board.PaintedCells, Has.Count.EqualTo(1));
        Assert.That(board.Absorbing, Is.False);

        board.AdvanceTurn(1);
        Assert.That(board.Absorbing, Is.True);
        Assert.That(board.AbsorbedWater, Is.EqualTo(1));
        Assert.That(board.PaintedCells, Is.Empty);
        Assert.That(board.CellAt(4), Is.EqualTo(SenetCell.Dry));
    }

    [Test]
    public void FloodRisesEvenOnTurnsWithoutMatchesAndKeepsShards()
    {
        var stats = QuietStats();
        stats.floodInterval = 2;
        stats.floodStep = 2;
        var board = NewBoard(new[]
        {
            SenetCell.Empty, SenetCell.TimeShard, SenetCell.Puzzle, SenetCell.TimeShard, SenetCell.Puzzle,
            SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss
        }, stats);

        board.AdvanceTurn(0);
        Assert.That(board.FloodLevel, Is.EqualTo(0));
        board.AdvanceTurn(0);
        Assert.That(board.Position, Is.Zero);
        Assert.That(board.Turns, Is.EqualTo(2));
        Assert.That(board.FloodLevel, Is.EqualTo(2));
        Assert.That(board.LastFloodLevel, Is.EqualTo(0));
        Assert.That(board.IsFlooded(1), Is.True);
        Assert.That(board.IsFlooded(2), Is.False);
        Assert.That(board.CellAt(1), Is.EqualTo(SenetCell.TimeShard));
        board.AdvanceTurn(1);
        Assert.That(board.LastGain, Is.EqualTo(stats.shardTime));
        Assert.That(board.CellAt(3), Is.EqualTo(SenetCell.TimeShard));
    }

    [Test]
    public void ServantActionsOfTheTurnAreRecordedForTheBoardScreen()
    {
        var stats = QuietStats();
        stats.waterPaintInterval = 1;
        stats.absorbStartTurn = 2;
        stats.absorbPerTurn = 1;
        var board = NewBoard(new[]
        {
            SenetCell.Empty, SenetCell.Puzzle, SenetCell.Puzzle, SenetCell.Puzzle, SenetCell.TimeShard, SenetCell.Boss
        }, stats);

        board.AdvanceTurn(1);
        Assert.That(board.LastPainted, Is.EqualTo(4));
        Assert.That(board.LastPaintedBefore, Is.EqualTo(SenetCell.TimeShard));
        Assert.That(board.LastAbsorbed, Is.Empty);

        board.AdvanceTurn(1);
        Assert.That(board.LastPainted, Is.EqualTo(-1));
        Assert.That(board.LastAbsorbed, Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void TurnWithoutServantActionClearsTheRecord()
    {
        var stats = QuietStats();
        stats.waterPaintInterval = 1;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Puzzle, SenetCell.Empty, SenetCell.Boss }, stats);

        board.AdvanceTurn(1);
        Assert.That(board.LastPainted, Is.EqualTo(2));

        board.AdvanceTurn(2);
        Assert.That(board.Encounter, Is.EqualTo(SenetCell.Boss));
        Assert.That(board.LastPainted, Is.EqualTo(-1));
        Assert.That(board.LastAbsorbed, Is.Empty);
    }

    [Test]
    public void PaintedTimeShardCanStillBeCollected()
    {
        var stats = QuietStats();
        stats.waterPaintInterval = 1;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Puzzle, SenetCell.TimeShard, SenetCell.Boss }, stats);
        board.AdvanceTurn(1);
        Assert.That(board.PaintedCells, Has.Count.EqualTo(1));
        Assert.That(board.HasPaintedShard(2), Is.True);
        board.AdvanceTurn(1);
        Assert.That(board.LastGain, Is.EqualTo(stats.shardTime));
        Assert.That(board.HasPaintedShard(2), Is.False);
    }

    [Test]
    public void ThreeCellMovePausesAtShopAndPassesCombatWithoutPayingTwice()
    {
        var stats = QuietStats();
        stats.shopCell = 2;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Shop, SenetCell.Combat, SenetCell.Boss }, stats);
        int timeBefore = board.Time.Minutes;

        board.AdvanceTurn(3);
        Assert.That(board.Position, Is.EqualTo(1));
        Assert.That(board.ShopPending, Is.True);
        Assert.That(board.HasRemainingMove, Is.True);
        board.AdvanceTurn(1);
        Assert.That(board.Position, Is.EqualTo(1));

        board.CloseShop();
        board.ResumeMove();
        Assert.That(board.Position, Is.EqualTo(3));
        Assert.That(board.Encounter, Is.EqualTo(SenetCell.Boss));
        Assert.That(board.HasRemainingMove, Is.False);
        Assert.That(board.Turns, Is.EqualTo(1));
        Assert.That(board.Time.Minutes, Is.EqualTo(timeBefore - 1));
    }

    [Test]
    public void PlayingCardsThroughGameFlowEntersAndResumesFromShop()
    {
        var go = new GameObject("CardMoveShop");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var stats = QuietStats();
            stats.shopCell = 2;
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Shop, SenetCell.Empty, SenetCell.Boss }, stats);
            flow.Run.time = board.Time;
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);

            for (int turn = 0; turn < 10 && flow.State == GameState.Board; turn++)
            {
                flow.PlayBoardCard(0);
                PickMatch(flow);
                flow.RevealBoardCard();
                PickMatch(flow);
                flow.FinishBoardTurn();
            }

            Assert.That(flow.State, Is.EqualTo(GameState.BoardShop));
            Assert.That(board.Position, Is.EqualTo(1));
            int distance = board.LastDistance;
            int turns = board.Turns;
            int deckBefore = board.Cards.DeckCount;
            Assert.That(deckBefore, Is.EqualTo(33 - 4 * turns));
            int time = board.Time.Minutes;

            flow.ExitBoardShop();

            Assert.That(flow.State, Is.EqualTo(GameState.Board));
            Assert.That(board.Position, Is.EqualTo(distance));
            Assert.That(board.Turns, Is.EqualTo(turns));
            Assert.That(board.Time.Minutes, Is.EqualTo(time));
            Assert.That(board.Cards.Hand.Count, Is.EqualTo(6));
            Assert.That(board.Cards.DeckCount, Is.EqualTo(deckBefore));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void CardPresentationGatesInputAndConsumesEachBossBeatOnce()
    {
        var go = new GameObject("CardPresentation");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss });
            flow.Run.time = board.Time;
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);
            flow.SetBoardCardAnimation(true);

            flow.PlayBoardCard(0);
            var play = flow.BoardCardMotion;
            Assert.That(play.Source, Is.EqualTo(TimeCardMotionSource.Hand));
            flow.RevealBoardCard();
            flow.FinishBoardTurn();
            Assert.That(board.Cards.Revealed, Is.Null);
            Assert.That(board.Turns, Is.Zero);
            flow.CompleteBoardCardMotion(play);
            PickMatch(flow);
            if (flow.BoardCardMotion != null) flow.CompleteBoardCardMotion(flow.BoardCardMotion);

            flow.RevealBoardCard();
            if (flow.BoardCardMotion.CollectionOnly)
                flow.CompleteBoardCardMotion(flow.BoardCardMotion);
            var reveal = flow.BoardCardMotion;
            Assert.That(reveal.Source, Is.EqualTo(TimeCardMotionSource.Deck));
            flow.CompleteBoardCardMotion(play);
            Assert.That(flow.BoardCardMotion, Is.SameAs(reveal));
            flow.CompleteBoardCardMotion(reveal);
            PickMatch(flow);
            if (flow.BoardCardMotion?.IsBoss == false) flow.CompleteBoardCardMotion(flow.BoardCardMotion);

            flow.FinishBoardTurn();
            Assert.That(board.Turns, Is.Zero);
            var firstBossCard = flow.BoardCardMotion;
            Assert.That(firstBossCard.IsBoss, Is.True);
            flow.PlayBoardCard(0);
            Assert.That(board.Cards.Hand.Count, Is.EqualTo(6));
            flow.CompleteBoardCardMotion(firstBossCard);
            var secondBossCard = flow.BoardCardMotion;
            Assert.That(secondBossCard.IsBoss, Is.True);
            Assert.That(secondBossCard, Is.Not.SameAs(firstBossCard));
            flow.CompleteBoardCardMotion(firstBossCard);
            Assert.That(flow.BoardCardMotion, Is.SameAs(secondBossCard));
            flow.CompleteBoardCardMotion(secondBossCard);
            if (flow.BoardCardMotion != null) flow.CompleteBoardCardMotion(flow.BoardCardMotion);

            Assert.That(flow.BoardCardMotion, Is.Null);
            Assert.That(board.Turns, Is.Zero);
            int timeBefore = board.Time.Minutes;
            int points = board.Cards.Points;
            flow.FinishBoardTurn();
            flow.FinishBoardTurn();
            Assert.That(board.Turns, Is.EqualTo(1));
            Assert.That(board.Time.Minutes, Is.EqualTo(timeBefore + points * CombatBalance.Instance.senetTime.cardTimePerPoint - 1));
            Assert.That(board.Cards.DeckCount, Is.EqualTo(29));
        }
        finally { Object.DestroyImmediate(go); }
    }

    static void PickMatch(GameFlow flow)
    {
        var cards = flow.Board.Cards;
        for (int i = 0; i < cards.Table.Count; i++)
        {
            if (!cards.CanMatch(i)) continue;
            flow.ChooseBoardMatch(i);
            return;
        }
    }

    [Test]
    public void PassingCombatEntersGateDirectlyThroughGameFlow()
    {
        var go = new GameObject("CardMoveCombatGate");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var stats = QuietStats();
            stats.floodInterval = 1;
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Combat, SenetCell.Boss }, stats);
            flow.Run.time = board.Time;
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);
            board.AdvanceTurn(2);
            typeof(GameFlow).GetMethod("BeginBoardEncounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);

            Assert.That(board.Position, Is.EqualTo(2));
            Assert.That(flow.State, Is.EqualTo(GameState.Duel));
            Assert.That(board.FloodLevel, Is.GreaterThan(0));
            Assert.That(go.GetComponentInChildren<ActionEncounter>(), Is.Not.Null);
            Assert.That(board.Cards.DeckCount, Is.EqualTo(33));
            Assert.That(board.Turns, Is.EqualTo(1));
            Assert.That(board.HasRemainingMove, Is.False);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void ExactGateWithinLimitIsAdvantage()
    {
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Empty, SenetCell.Boss });
        Assert.That(board.AdvanceTurn(2), Is.EqualTo(SenetCell.Boss));
        Assert.That(board.Grade, Is.EqualTo(GateGrade.Advantage));
    }

    [Test]
    public void OvershootingGateStopsAtGateWithNormalGrade()
    {
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Boss, SenetCell.Empty });
        Assert.That(board.AdvanceTurn(2), Is.EqualTo(SenetCell.Boss));
        Assert.That(board.Position, Is.EqualTo(1));
        Assert.That(board.HasRemainingMove, Is.False);
        Assert.That(board.Grade, Is.EqualTo(GateGrade.Normal));
    }

    [Test]
    public void ReachingGateAfterTheLimitIsPenalty()
    {
        var stats = QuietStats();
        stats.gateTurnLimit = 1;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss }, stats);
        Assert.That(board.AdvanceTurn(1), Is.Null);
        Assert.That(board.AdvanceTurn(2), Is.EqualTo(SenetCell.Boss));
        Assert.That(board.Grade, Is.EqualTo(GateGrade.Penalty));
    }

    [Test]
    public void ChoosingTimeAdvantageAddsTwentyMinutes()
    {
        var go = new GameObject("SenetAdvantage");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            flow.Run.time = new TimeWallet(60, 5);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.AdvantageSelect);

            flow.ChooseAdvantage(StartAdvantage.Time);

            Assert.That(flow.Run.time.Minutes, Is.EqualTo(5 + CombatBalance.Instance.senetTime.advantageTime));
            Assert.That(flow.Run.advantage, Is.EqualTo(StartAdvantage.Time));
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void ShopSellsEachItemOnceForTime()
    {
        var go = new GameObject("SenetShop");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var stats = CombatBalance.Instance.senetTime;
            flow.Run.time = new TimeWallet(60, 30);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.BoardShop);

            int price = flow.BoardShopPrice(BoardShopItem.SunStrike);
            Assert.That(price, Is.EqualTo(stats.skillBookPrice));
            Assert.That(flow.BuyBoardItem(BoardShopItem.SunStrike), Is.True);
            Assert.That(flow.Run.time.Minutes, Is.EqualTo(30 - price));
            Assert.That(flow.BuyBoardItem(BoardShopItem.SunStrike), Is.False);
            Assert.That(flow.OwnsBoardItem(BoardShopItem.SunStrike), Is.True);
        }
        finally { Object.DestroyImmediate(go); }
    }
}
