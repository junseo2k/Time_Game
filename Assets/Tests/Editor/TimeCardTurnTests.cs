using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

public class TimeCardTurnTests
{
    [Test]
    public void DeckHasTwelveHoursAndValidOpeningDeal()
    {
        var cards = Enumerable.Range(0, 50).Select(id => new TimeCard(id)).ToArray();
        var hours = cards.Where(card => !card.IsSpecial).GroupBy(card => card.Hour).ToArray();
        Assert.That(hours.Select(group => group.Key), Is.EqualTo(Enumerable.Range(18, 12).Select(hour => hour % 24)));
        Assert.That(hours.All(group => group.Count() == 4), Is.True);
        Assert.That(cards.Select(card => card.ArtKey).Distinct().Count(), Is.EqualTo(50));

        var random = new RejectFirstDealRandom();
        var turn = new TimeCardTurn(random);
        Assert.That(random.Calls, Is.GreaterThan(47 + 44));
        Assert.That(turn.Table.Count, Is.EqualTo(5));
        Assert.That(turn.Table.Any(card => card.IsSpecial), Is.False);
        Assert.That(turn.Table.GroupBy(card => card.Hour).Max(group => group.Count()), Is.LessThan(4));
        Assert.That(turn.Hand.Count, Is.EqualTo(6));
        Assert.That(turn.DeckCount, Is.EqualTo(33));
    }

    sealed class RejectFirstDealRandom : Random
    {
        public int Calls { get; private set; }
        public override int Next(int maxValue) => ++Calls <= 47 ? maxValue - 1 : base.Next(maxValue);
    }

    [TestCase(12, 8, 0)]
    [TestCase(1, 8, 1)]
    [TestCase(1, 5, 2)]
    public void TurnPointsFollowOrdinaryMatches(int played, int revealed, int points)
    {
        var turn = Arrange(new[] { 0, 4 }, played, revealed);
        FinishTurn(turn);
        Assert.That(turn.Points, Is.EqualTo(points));
        Assert.That(turn.Captured.Count, Is.EqualTo(2 * points));
        Assert.That(turn.Table.Count, Is.EqualTo(4 - 2 * points));
    }

    [Test]
    public void CanPickEitherCardInStartingPair()
    {
        var turn = Arrange(new[] { 0, 1 }, 2, 8);
        var motions = new List<TimeCardMotion>();
        turn.Play(0, motions.Add);
        Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.MatchPlayed));
        Assert.That(motions.Single().TableIndex, Is.EqualTo(-1));
        turn.ChooseMatch(1, motions.Add);
        Assert.That(motions[1].TableIndex, Is.EqualTo(1));
        turn.Reveal();
        Assert.That(turn.Points, Is.EqualTo(1));
        Assert.That(Ids(turn.Captured), Is.EquivalentTo(new[] { 1, 2 }));
        Assert.That(Ids(turn.Table), Is.EquivalentTo(new[] { 0, 8 }));
    }

    [Test]
    public void FoulLeavesThreeAndOnlyNaturalFourthCardTakesThem()
    {
        var turn = Arrange(new[] { 0 }, 1, 2);
        var motions = new List<TimeCardMotion>();
        turn.Play(0, motions.Add);
        turn.Reveal(motions.Add);
        Assert.That(turn.Foul, Is.True);
        Assert.That(motions.Last().Foul, Is.True);
        Assert.That(turn.Points, Is.Zero);
        Assert.That(turn.Captured, Is.Empty);
        Assert.That(Ids(turn.Table), Is.EquivalentTo(new[] { 0, 1, 2 }));
        Assert.That(turn.CanMatch(new TimeCard(48), 0), Is.False);
        turn.Finish();

        Replace(turn, "hand", 3);
        Replace(turn, "deck", 8);
        FinishTurn(turn);
        Assert.That(turn.Points, Is.EqualTo(3));
        Assert.That(Ids(turn.Captured), Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
    }

    [Test]
    public void FourthCardOnRevealCapturesAllFourInsteadOfMakingFoul()
    {
        var turn = Arrange(new[] { 0, 1 }, 2, 3);
        FinishTurn(turn);
        Assert.That(turn.Foul, Is.False);
        Assert.That(turn.Points, Is.EqualTo(3));
        Assert.That(turn.Table, Is.Empty);
        Assert.That(Ids(turn.Captured), Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
    }

    [TestCase(48, 0)]
    [TestCase(0, 48)]
    public void JokerPairScoresTwoWithoutMakingFoul(int played, int starting)
    {
        var turn = Arrange(new[] { starting }, played, 1);
        FinishTurn(turn);
        Assert.That(turn.Foul, Is.False);
        Assert.That(turn.Points, Is.EqualTo(2));
        Assert.That(Ids(turn.Captured), Is.EquivalentTo(new[] { starting, played }));
        Assert.That(new TimeCard(48).Matches(new TimeCard(49)), Is.False);
    }

    [Test]
    public void BossRecordsBothCapturesInOrderAndKeepsItsOwnCollection()
    {
        var turn = Arrange(new[] { 0, 4, 5, 6 }, 11, 7);
        Replace(turn, "bossHand", 48);
        var motions = new List<TimeCardMotion>();
        turn.PlayBossTurn(motions.Add);

        Assert.That(motions, Has.Count.EqualTo(2));
        Assert.That(motions.Select(motion => motion.Points), Is.EqualTo(new[] { 2, 3 }));
        Assert.That(motions.Select(motion => motion.BossScoreBefore), Is.EqualTo(new[] { 0, 2 }));
        Assert.That(motions.Select(motion => motion.BossCollectionCountBefore), Is.EqualTo(new[] { 0, 2 }));
        Assert.That(motions.All(motion => motion.Face == null), Is.True);
        Assert.That(turn.BossScore, Is.EqualTo(5));
        Assert.That(Ids(turn.BossCaptured), Is.EquivalentTo(new[] { 0, 4, 5, 6, 7, 48 }));
        Assert.That(turn.Captured, Is.Empty);
    }

    [Test]
    public void BossCanMakeFoulWithoutAwardingPoints()
    {
        var turn = Arrange(new[] { 0 }, 8, 2);
        Replace(turn, "bossHand", 1);
        var motions = new List<TimeCardMotion>();
        turn.PlayBossTurn(motions.Add);
        Assert.That(motions.Last().Foul, Is.True);
        Assert.That(turn.BossScore, Is.Zero);
        Assert.That(turn.BossCaptured, Is.Empty);
        Assert.That(Ids(turn.Table), Is.EquivalentTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void EmptyDeckReusesCapturedCardsWhileKeepingCollection()
    {
        var turn = new TimeCardTurn(new Random(1));
        for (int i = 0; i < 8; i++)
        {
            FinishTurn(turn);
            Assert.That(turn.Finish(), Is.True);
            turn.PlayBossTurn();
        }
        Assert.That(turn.DeckCount, Is.EqualTo(1));
        var before = Ids(turn.Captured);
        Assert.That(before, Is.Not.Empty);

        FinishTurn(turn);
        Assert.That(turn.Finish(), Is.True);
        turn.PlayBossTurn();

        Assert.That(turn.DeckCount, Is.GreaterThan(1));
        Assert.That(turn.Hand.Count, Is.EqualTo(6));
        var ids = Ids(turn.Captured);
        Assert.That(ids, Is.SupersetOf(before));
        Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
        var visible = turn.Hand.Concat(turn.Table).ToArray();
        Assert.That(Ids(visible).Distinct().Count(), Is.EqualTo(visible.Length));
    }

    static TimeCardTurn Arrange(int[] table, int played, int revealed)
    {
        var turn = new TimeCardTurn(new Random(1));
        Replace(turn, "table", table);
        Replace(turn, "hand", played);
        Replace(turn, "deck", revealed);
        Replace(turn, "bossHand");
        return turn;
    }

    static void Replace(TimeCardTurn turn, string field, params int[] ids)
    {
        var cards = (List<TimeCard>)typeof(TimeCardTurn).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(turn);
        cards.Clear();
        cards.AddRange(ids.Select(id => new TimeCard(id)));
    }

    static int[] Ids(IEnumerable<TimeCard> cards) => cards.Select(card => card.Id).ToArray();

    static void FinishTurn(TimeCardTurn turn)
    {
        turn.Play(0);
        ChooseFirstMatch(turn);
        turn.Reveal();
        ChooseFirstMatch(turn);
        Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.Result));
    }

    static void ChooseFirstMatch(TimeCardTurn turn)
    {
        for (int i = 0; i < turn.Table.Count; i++)
        {
            if (!turn.CanMatch(i)) continue;
            turn.ChooseMatch(i);
            break;
        }
    }
}
