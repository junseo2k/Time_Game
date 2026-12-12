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

        var random = new OpeningDeckInHourOrder();
        var turn = new TimeCardTurn(random);
        Assert.That(turn.Table.Count, Is.EqualTo(5));
        Assert.That(turn.Table.Any(card => card.IsSpecial), Is.False);
        Assert.That(turn.Table.Select(card => card.Hour).Distinct().Count(), Is.EqualTo(5));
        Assert.That(turn.Hand.Count, Is.EqualTo(6));
        Assert.That(turn.DeckCount, Is.EqualTo(33));
    }

    sealed class OpeningDeckInHourOrder : Random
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
    public void RevealedJokerCanChooseAmongDifferentHours()
    {
        var turn = Arrange(new[] { 0, 4 }, 8, 48);
        Assert.That(turn.TryDrop(0, null), Is.True);
        turn.Reveal();
        Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.MatchRevealed));

        turn.ChooseMatch(1);

        Assert.That(turn.Points, Is.EqualTo(2));
        Assert.That(Ids(turn.Captured), Is.EquivalentTo(new[] { 4, 48 }));
        Assert.That(Ids(turn.Table), Is.EquivalentTo(new[] { 0, 8 }));
    }

    [Test]
    public void DraggedJokerUsesChosenSlotWithoutOpeningAnotherChoice()
    {
        var turn = Arrange(new[] { 0, 4 }, 48, 8);
        var motions = new List<TimeCardMotion>();

        Assert.That(turn.TryDrop(0, 1, motions.Add), Is.True);
        Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.Reveal));
        Assert.That(motions.Single().TableIndex, Is.EqualTo(1));
        Assert.That(Ids(turn.Captured), Is.EquivalentTo(new[] { 4, 48 }));
        Assert.That(turn.Points, Is.EqualTo(2));
    }

    [Test]
    public void InvalidDropLeavesCardsAndPhaseAlone()
    {
        var turn = Arrange(new[] { 0, 4 }, 1, 8);

        Assert.That(turn.TryDrop(0, 1), Is.False);
        Assert.That(turn.TryDrop(0, null), Is.False);
        Assert.That(turn.TryDrop(0, 99), Is.False);
        Assert.That(Ids(turn.Hand), Is.EqualTo(new[] { 1 }));
        Assert.That(Ids(turn.Table), Is.EqualTo(new[] { 0, 4 }));
        Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.Play));

        Assert.That(turn.TryDrop(0, 0), Is.True);
        turn.Reveal();
        Assert.That(turn.Points, Is.EqualTo(1));
    }

    [Test]
    public void BothPairsSweepTogetherOnlyAfterTheDeckLanding()
    {
        var turn = Arrange(new[] { 0, 4 }, 1, 5);
        var motions = new List<TimeCardMotion>();

        Assert.That(turn.TryDrop(0, 0, motions.Add), Is.True);
        turn.Reveal(motions.Add);

        Assert.That(motions.Select(motion => motion.Source), Is.EqualTo(new[]
        {
            TimeCardMotionSource.Hand, TimeCardMotionSource.Deck, TimeCardMotionSource.PlayerCollect
        }));
        Assert.That(motions[1].Collecting, Is.False);
        Assert.That(motions[1].Face.Value.Id, Is.EqualTo(5));
        Assert.That(motions[1].StagedTakes.Count, Is.EqualTo(1));
        Assert.That(motions[2].CollectionOnly, Is.True);
        Assert.That(motions[2].StagedTakes.Count, Is.EqualTo(2));
        Assert.That(motions[2].Points, Is.EqualTo(2));
        Assert.That(turn.Points, Is.EqualTo(2));
    }

    [Test]
    public void MissedSecondCardLandsBeforeTheFirstPairIsCollected()
    {
        var turn = Arrange(new[] { 0 }, 1, 8);
        var motions = new List<TimeCardMotion>();
        turn.Play(0, motions.Add);
        turn.Reveal(motions.Add);

        Assert.That(motions[1].Source, Is.EqualTo(TimeCardMotionSource.Deck));
        Assert.That(motions[1].StagedTakes.Count, Is.EqualTo(1));
        Assert.That(motions[2].CollectionOnly, Is.True);
        Assert.That(Ids(motions[2].TableBefore), Does.Contain(8));
        Assert.That(Ids(turn.Table), Is.EqualTo(new[] { 8 }));
        Assert.That(turn.Points, Is.EqualTo(1));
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
        turn.PrepareAdvance();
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

        Assert.That(motions, Has.Count.EqualTo(3));
        Assert.That(motions.Select(motion => motion.Points), Is.EqualTo(new[] { 0, 0, 5 }));
        Assert.That(motions.All(motion => motion.BossScoreBefore == 0 && motion.BossCollectionCountBefore == 0), Is.True);
        Assert.That(motions.Take(2).Select(motion => motion.Face.Value.Id), Is.EqualTo(new[] { 48, 7 }));
        Assert.That(motions.Last().StagedTakes.Count, Is.EqualTo(2));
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
            turn.PrepareAdvance();
            Assert.That(turn.Finish(), Is.True);
        }
        Assert.That(turn.DeckCount, Is.EqualTo(1));
        var before = Ids(turn.Captured);
        Assert.That(before, Is.Not.Empty);

        FinishTurn(turn);
        turn.PrepareAdvance();
        Assert.That(turn.Finish(), Is.True);

        Assert.That(turn.DeckCount, Is.GreaterThan(1));
        Assert.That(turn.Hand.Count, Is.EqualTo(6));
        var ids = Ids(turn.Captured);
        Assert.That(ids, Is.SupersetOf(before));
        Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
        var visible = turn.Hand.Concat(turn.Table).ToArray();
        Assert.That(Ids(visible).Distinct().Count(), Is.EqualTo(visible.Length));
    }

    [Test]
    public void PreparationRefillsPlayerBeforeBossAndKeepsResultUntilMove()
    {
        var turn = Arrange(new[] { 0, 4 }, 12, 8);
        Replace(turn, "deck", 21, 5, 16, 8);
        Replace(turn, "bossHand", 1);
        FinishTurn(turn);

        turn.PrepareAdvance();
        turn.PrepareAdvance();

        Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.ReadyToAdvance));
        Assert.That(Ids(turn.Hand), Is.EqualTo(new[] { 16 }));
        Assert.That(Ids(turn.BossCaptured), Does.Contain(5));
        Assert.That(turn.DeckCount, Is.Zero);
        Assert.That(turn.Finish(), Is.True);
        Assert.That(turn.Finish(), Is.False);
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
