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
            board.TakeTurn(1);
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);
            typeof(GameFlow).GetMethod("BeginBoardEncounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);
            Assert.That(flow.State, Is.EqualTo(GameState.MobDuel));
            int before = time.Minutes;

            flow.DebugWinEncounter();
            flow.DebugWinEncounter();

            Assert.That(flow.State, Is.EqualTo(GameState.Board));
            Assert.That(flow.Mob, Is.Null);
            Assert.That(time.Minutes, Is.EqualTo(before));
            Assert.That(board.Position, Is.EqualTo(1));
            Assert.That(board.Encounter, Is.Null);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void WinningWithNoTimeLeftEndsTheRunOnTheBoard()
    {
        var go = new GameObject("SenetOutOfTime");
        try
        {
            var flow = go.AddComponent<GameFlow>();
            var time = new TimeWallet(60, 20);
            flow.Run.time = time;
            var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Combat, SenetCell.Boss }, null, time);
            board.TakeTurn(1);
            SetFlowProperty(flow, nameof(GameFlow.Board), board);
            SetFlowProperty(flow, nameof(GameFlow.State), GameState.Board);
            typeof(GameFlow).GetMethod("BeginBoardEncounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(flow, null);
            time.Lose(time.Minutes);

            flow.DebugWinEncounter();

            Assert.That(flow.State, Is.EqualTo(GameState.Dead));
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
            board.TakeTurn(1);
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
    public void EveryThrowAndDryRestCostsFixedTime()
    {
        var time = new TimeWallet(60, 10);
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Dry, SenetCell.Combat, SenetCell.Boss }, time: time);

        Assert.That(board.TakeTurn(1), Is.Null);
        Assert.That(board.RestPending, Is.True);
        Assert.That(time.Minutes, Is.EqualTo(9));

        Assert.That(board.TakeTurn(0), Is.Null);
        Assert.That(board.Position, Is.EqualTo(1));
        Assert.That(time.Minutes, Is.EqualTo(8));

        Assert.That(board.TakeTurn(1), Is.EqualTo(SenetCell.Combat));
        Assert.That(time.Minutes, Is.EqualTo(7));
        Assert.That(board.TakeTurn(1), Is.Null);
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

        board.TakeTurn(1);
        Assert.That(board.LastGain, Is.EqualTo(3));
        Assert.That(board.CellAt(1), Is.EqualTo(SenetCell.Empty));
        board.TakeTurn(1);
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

        board.TakeTurn(1);
        Assert.That(board.CellAt(4), Is.EqualTo(SenetCell.Water));
        Assert.That(board.PaintedCells, Has.Count.EqualTo(1));
        Assert.That(board.Absorbing, Is.False);

        board.TakeTurn(1);
        Assert.That(board.Absorbing, Is.True);
        Assert.That(board.AbsorbedWater, Is.EqualTo(1));
        Assert.That(board.PaintedCells, Is.Empty);
        Assert.That(board.CellAt(4), Is.EqualTo(SenetCell.Dry));
    }

    [Test]
    public void FloodRisesFromTheFirstCellAndWashesShardsAway()
    {
        var stats = QuietStats();
        stats.floodInterval = 2;
        stats.floodStep = 2;
        var board = NewBoard(new[]
        {
            SenetCell.Empty, SenetCell.TimeShard, SenetCell.Puzzle, SenetCell.TimeShard, SenetCell.Puzzle,
            SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss
        }, stats);

        board.TakeTurn(3);
        Assert.That(board.FloodLevel, Is.EqualTo(0));
        board.TakeTurn(3);
        Assert.That(board.FloodLevel, Is.EqualTo(2));
        Assert.That(board.LastFloodLevel, Is.EqualTo(0));
        Assert.That(board.IsFlooded(1), Is.True);
        Assert.That(board.IsFlooded(2), Is.False);
        Assert.That(board.CellAt(1), Is.EqualTo(SenetCell.Empty), "잠긴 시간 조각은 사라짐");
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

        board.TakeTurn(1);
        Assert.That(board.LastPainted, Is.EqualTo(4));
        Assert.That(board.LastPaintedBefore, Is.EqualTo(SenetCell.TimeShard));
        Assert.That(board.LastAbsorbed, Is.Empty);

        board.TakeTurn(1);
        Assert.That(board.LastPainted, Is.EqualTo(-1));
        Assert.That(board.LastAbsorbed, Is.EqualTo(new[] { 4 }));
    }

    [Test]
    public void TurnWithoutServantActionClearsTheRecord()
    {
        var stats = QuietStats();
        stats.waterPaintInterval = 1;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Puzzle, SenetCell.Empty, SenetCell.Boss }, stats);

        board.TakeTurn(1);
        Assert.That(board.LastPainted, Is.EqualTo(2));

        board.TakeTurn(15);
        Assert.That(board.Encounter, Is.EqualTo(SenetCell.Boss));
        Assert.That(board.LastPainted, Is.EqualTo(-1));
        Assert.That(board.LastAbsorbed, Is.Empty);
    }

    [Test]
    public void FlowingServantAbsorbsRemainingWaterAtTheGate()
    {
        var stats = QuietStats();
        stats.waterPaintInterval = 1;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Puzzle, SenetCell.Empty, SenetCell.Boss }, stats);
        board.TakeTurn(1);
        Assert.That(board.PaintedCells, Has.Count.EqualTo(1));
        Assert.That(board.AbsorbRemainingWater(), Is.EqualTo(1));
        Assert.That(board.PaintedCells, Is.Empty);
        Assert.That(board.CellAt(2), Is.EqualTo(SenetCell.Empty));
    }

    [Test]
    public void PassingTheShopCellOpensTheShopOnce()
    {
        var stats = QuietStats();
        stats.shopCell = 3;
        var board = NewBoard(new[]
        {
            SenetCell.Empty, SenetCell.Empty, SenetCell.Shop, SenetCell.Empty, SenetCell.Empty, SenetCell.Empty,
            SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss
        }, stats);

        board.TakeTurn(0);
        Assert.That(board.Position, Is.EqualTo(5));
        Assert.That(board.ShopPending, Is.True);
        Assert.That(board.TakeTurn(1), Is.Null);
        Assert.That(board.Position, Is.EqualTo(5));

        board.CloseShop();
        board.TakeTurn(1);
        Assert.That(board.ShopPending, Is.False);
    }

    [Test]
    public void ExactGateWithinLimitIsAdvantage()
    {
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss, SenetCell.Empty, SenetCell.Empty });
        Assert.That(board.TakeTurn(7), Is.EqualTo(SenetCell.Boss));
        Assert.That(board.Grade, Is.EqualTo(GateGrade.Advantage));
    }

    [Test]
    public void PassingGateWithinLimitIsNormal()
    {
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss, SenetCell.Empty, SenetCell.Empty });
        Assert.That(board.TakeTurn(0), Is.EqualTo(SenetCell.Boss));
        Assert.That(board.Position, Is.EqualTo(5));
        Assert.That(board.Grade, Is.EqualTo(GateGrade.Normal));
    }

    [Test]
    public void ReachingGateAfterTheLimitIsPenalty()
    {
        var stats = QuietStats();
        stats.gateTurnLimit = 1;
        var board = NewBoard(new[] { SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Boss }, stats);
        Assert.That(board.TakeTurn(1), Is.Null);
        Assert.That(board.TakeTurn(3), Is.EqualTo(SenetCell.Boss));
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
