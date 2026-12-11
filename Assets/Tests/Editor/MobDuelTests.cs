using NUnit.Framework;

// 전투 칸 일반몹 턴제 (2026-12-08): 턴마다 1분, 시간 0 = 패배
public class MobDuelTests
{
    static CombatBalance.MobDuelStats Stats(int hp = 6, int damage = 2) =>
        new() { hp = hp, damage = damage, turnCost = 1, sunStrikeCost = 3, sunStrikeMultiplier = 2, veilCost = 2, lastMinuteRefund = 1 };

    [Test]
    public void EachTurnCostsOneMinuteThenMobHits()
    {
        var time = new TimeWallet(60, 20);
        var duel = new MobDuel(Stats(hp: 20), time);

        // faceMask 1 = 칠한 면 1개 → 1칸 → 피해 1
        Assert.That(duel.Attack(1), Is.True);

        Assert.That(duel.Hp, Is.EqualTo(19));
        Assert.That(time.Minutes, Is.EqualTo(20 - 1 - 2));
        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.None));
    }

    [Test]
    public void KillingTheMobWinsWithoutTakingItsHit()
    {
        var time = new TimeWallet(60, 20);
        var duel = new MobDuel(Stats(hp: 5), time);

        // faceMask 0 = 모두 같은 면 → 5칸 × 2배 = 10
        duel.Attack(0);

        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Victory));
        Assert.That(time.Minutes, Is.EqualTo(19));
        Assert.That(duel.Attack(0), Is.False);
    }

    [Test]
    public void RunningOutOfTimeOnTheTurnCostIsDefeat()
    {
        var time = new TimeWallet(60, 1);
        var duel = new MobDuel(Stats(hp: 20), time);

        duel.Attack(0);

        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Defeat));
        Assert.That(duel.Hp, Is.EqualTo(10));
    }

    [Test]
    public void KillingTheMobWithTheLastMinuteIsVictory()
    {
        var time = new TimeWallet(60, 1);
        var duel = new MobDuel(Stats(hp: 1), time);

        duel.Attack(0);

        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Victory));
        Assert.That(time.Minutes, Is.EqualTo(1));
    }

    [Test]
    public void MobHitThatEmptiesTimeIsDefeat()
    {
        var time = new TimeWallet(60, 3);
        var duel = new MobDuel(Stats(hp: 20, damage: 5), time);

        duel.Attack(1);

        Assert.That(time.Minutes, Is.Zero);
        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Defeat));
    }

    [Test]
    public void StartingWithNoTimeIsDefeat()
    {
        var duel = new MobDuel(Stats(), new TimeWallet(60, 0));
        Assert.That(duel.Outcome, Is.EqualTo(DuelOutcome.Defeat));
    }

    [Test]
    public void VeilBlocksTheNextHitAndRelicReducesDamage()
    {
        var time = new TimeWallet(60, 20);
        var duel = new MobDuel(Stats(hp: 20, damage: 3), time, hasVeil: true, damageReduction: 1);

        Assert.That(duel.Veil(), Is.True);
        Assert.That(time.Minutes, Is.EqualTo(20 - 1 - 2));
        duel.Attack(1);
        Assert.That(time.Minutes, Is.EqualTo(17 - 1 - (3 - 1)));
    }

    [Test]
    public void ActionRecordsHeroAttackThenMobCounterBeats()
    {
        var duel = new MobDuel(Stats(hp: 20, damage: 3), new TimeWallet(60, 20));

        duel.Attack(1);

        Assert.That(duel.LastBeats.Count, Is.EqualTo(2));
        Assert.That(duel.LastBeats[0].Kind, Is.EqualTo(DuelBeatKind.HeroAttack));
        Assert.That(duel.LastBeats[0].Damage, Is.EqualTo(1));
        Assert.That(duel.LastBeats[1].Kind, Is.EqualTo(DuelBeatKind.EnemyAttack));
        Assert.That(duel.LastBeats[1].Damage, Is.EqualTo(3));
    }

    [Test]
    public void KillingBlowRecordsOnlyTheHeroBeat()
    {
        var duel = new MobDuel(Stats(hp: 5), new TimeWallet(60, 20));

        duel.Attack(0);

        Assert.That(duel.LastBeats.Count, Is.EqualTo(1));
        Assert.That(duel.LastBeats[0].Kills, Is.True);
    }

    [Test]
    public void BlockedHitRecordsBlockedBeat()
    {
        var duel = new MobDuel(Stats(hp: 20, damage: 3), new TimeWallet(60, 20), hasVeil: true);
        duel.Veil();

        Assert.That(duel.LastBeats[0].Kind, Is.EqualTo(DuelBeatKind.HeroVeil));
        Assert.That(duel.LastBeats[1].Kind, Is.EqualTo(DuelBeatKind.EnemyBlocked));
    }
}
