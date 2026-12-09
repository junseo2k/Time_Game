using NUnit.Framework;

// 19시 흐르는 시종 · 마른 시종 턴제 결전 규칙 (SenetBoardBossDesign 5-1절)
public class ServantDuelTests
{
    const float DryTargetsPlayer = 1f;
    const float DryTargetsFlowing = 0f;

    static CombatBalance.ServantDuelStats Stats() => new()
    {
        flowingHp = 20,
        flowingDamage = 3,
        dryHp = 15,
        dryDamage = 2,
        dryDamagePerWater = 1,
        moonMax = 10,
        moonPerTurn = 1,
        stealAmount = 2,
        stealLockTurns = 3,
        minFlowingTargetChance = 0.2f,
        maxFlowingTargetChance = 0.8f,
        sunStrikeCost = 3,
        sunStrikeMultiplier = 2,
        veilCost = 2,
        dryJoinTurn = 1
    };

    static ServantDuel NewDuel(CombatBalance.ServantDuelStats stats = null, int minutes = 30, int startMoon = 0,
        int dryWater = 0, bool sunStrike = false, bool veil = false, int reduction = 0) =>
        new(stats ?? Stats(), new TimeWallet(60, minutes), startMoon, dryWater, sunStrike, veil, reduction);

    [Test]
    public void BasicAttackDamageIsStickCountDoubledWhenAllFacesMatch()
    {
        Assert.That(ServantDuel.StickDamage(1), Is.EqualTo(1));
        Assert.That(ServantDuel.StickDamage(3), Is.EqualTo(2));
        Assert.That(ServantDuel.StickDamage(15), Is.EqualTo(8));
        Assert.That(ServantDuel.StickDamage(0), Is.EqualTo(10));
    }

    [Test]
    public void BothServantsDownIsVictory()
    {
        var stats = Stats();
        stats.flowingHp = 1;
        stats.dryHp = 1;
        var duel = NewDuel(stats);

        Assert.That(duel.Attack(DuelTarget.Flowing, 1), Is.True);
        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.None));
        Assert.That(duel.Attack(DuelTarget.Flowing, 1), Is.False);
        Assert.That(duel.Attack(DuelTarget.Dry, 1), Is.True);
        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Victory));
    }

    [Test]
    public void FlowingServantHitsOnlyThePlayerAndFullMoonIsInstantKill()
    {
        var stats = Stats();
        stats.moonMax = 3;
        var duel = NewDuel(stats, startMoon: 1);

        duel.ServantsTurn(DryTargetsPlayer);
        Assert.That(duel.Moon, Is.EqualTo(2));
        Assert.That(duel.Time.Minutes, Is.EqualTo(30 - 3 - 2));
        Assert.That(duel.FlowingHp, Is.EqualTo(stats.flowingHp));

        duel.ServantsTurn(DryTargetsPlayer);
        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Defeat));
        Assert.That(duel.Time.Minutes, Is.Zero);
    }

    [Test]
    public void DryServantStealsWaterThenHitsOnlyThePlayerForThreeTurns()
    {
        var duel = NewDuel(startMoon: 8);

        duel.ServantsTurn(0.5f);
        Assert.That(duel.Moon, Is.EqualTo(9 - 2));
        Assert.That(duel.DryWater, Is.EqualTo(2));
        Assert.That(duel.StealLock, Is.EqualTo(3));
        Assert.That(duel.FlowingHp, Is.EqualTo(20));
        Assert.That(duel.Time.Minutes, Is.EqualTo(30 - 3));

        duel.ServantsTurn(DryTargetsFlowing);
        Assert.That(duel.StealLock, Is.EqualTo(2));
        Assert.That(duel.DryWater, Is.EqualTo(2));
        Assert.That(duel.Time.Minutes, Is.EqualTo(30 - 3 - 3 - (2 + 2)));
    }

    [Test]
    public void CravingWeightFollowsTheMoonWithinBounds()
    {
        var stats = Stats();
        stats.moonPerTurn = 0;
        Assert.That(NewDuel(stats, startMoon: 0).FlowingTargetChance, Is.Zero);
        Assert.That(NewDuel(stats, startMoon: 1).FlowingTargetChance, Is.EqualTo(0.2f));
        Assert.That(NewDuel(stats, startMoon: 5).FlowingTargetChance, Is.EqualTo(0.5f));
        Assert.That(NewDuel(stats, startMoon: 9).FlowingTargetChance, Is.EqualTo(0.8f));
    }

    [Test]
    public void DryServantOnlyTargetsThePlayerOnceFlowingIsDown()
    {
        var stats = Stats();
        stats.flowingHp = 1;
        var duel = NewDuel(stats, startMoon: 9);
        duel.Attack(DuelTarget.Flowing, 1);

        Assert.That(duel.FlowingTargetChance, Is.Zero);
        duel.ServantsTurn(DryTargetsFlowing);
        Assert.That(duel.Time.Minutes, Is.EqualTo(30 - 2));
        Assert.That(duel.Moon, Is.EqualTo(9));
    }

    [Test]
    public void VeilCostsTimeAndBlocksTheNextHit()
    {
        var duel = NewDuel(minutes: 10, veil: true);
        Assert.That(duel.Veil(), Is.True);
        Assert.That(duel.Time.Minutes, Is.EqualTo(8));
        Assert.That(duel.Veil(), Is.False);

        duel.ServantsTurn(DryTargetsPlayer);
        Assert.That(duel.VeilActive, Is.False);
        Assert.That(duel.Time.Minutes, Is.EqualTo(8 - 2));
    }

    [Test]
    public void SunStrikeDoublesDamageForTimeAndNeedsMoreThanItsCost()
    {
        var duel = NewDuel(minutes: 4, sunStrike: true);
        Assert.That(duel.SunStrike(DuelTarget.Dry, 1), Is.True);
        Assert.That(duel.DryHp, Is.EqualTo(15 - 2));
        Assert.That(duel.Time.Minutes, Is.EqualTo(1));
        Assert.That(duel.CanSunStrike, Is.False);
        Assert.That(duel.SunStrike(DuelTarget.Dry, 1), Is.False);
    }

    [Test]
    public void SkillsNeedTheirBooks()
    {
        var duel = NewDuel();
        Assert.That(duel.SunStrike(DuelTarget.Flowing, 1), Is.False);
        Assert.That(duel.Veil(), Is.False);
        Assert.That(duel.Time.Minutes, Is.EqualTo(30));
    }

    [Test]
    public void RelicReducesDamageAndTimeZeroIsDefeat()
    {
        var reduced = NewDuel(reduction: 1);
        reduced.ServantsTurn(DryTargetsPlayer);
        Assert.That(reduced.Time.Minutes, Is.EqualTo(30 - 2 - 1));

        var dying = NewDuel(minutes: 3);
        dying.ServantsTurn(DryTargetsPlayer);
        Assert.That(dying.Outcome, Is.EqualTo(DuelOutcome.Defeat));
    }

    [Test]
    public void StartingWithNoTimeIsDefeat()
    {
        Assert.That(NewDuel(minutes: 0).Outcome, Is.EqualTo(DuelOutcome.Defeat));
    }

    [Test]
    public void DryServantJoinsOnTheConfiguredTurn()
    {
        var stats = Stats();
        stats.dryJoinTurn = 2;
        var duel = NewDuel(stats);

        Assert.That(duel.DryJoined, Is.False);
        Assert.That(duel.Attack(DuelTarget.Dry, 1), Is.False);
        duel.ServantsTurn(DryTargetsPlayer);
        Assert.That(duel.Time.Minutes, Is.EqualTo(27), "1턴에는 흐르는 시종만 공격");
        Assert.That(duel.DryJoined, Is.True);
        Assert.That(duel.Attack(DuelTarget.Dry, 1), Is.True);
        duel.ServantsTurn(DryTargetsPlayer);
        Assert.That(duel.Time.Minutes, Is.EqualTo(22));
    }
}
