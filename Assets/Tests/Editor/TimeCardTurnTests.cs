using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class TimeCardTurnTests
{
    [Test]
    public void DeckHasTwelveHoursWithFourUniqueCardsAndTwoSpecials()
    {
        var cards = Enumerable.Range(0, 50).Select(id => new TimeCard(id)).ToArray();
        var hours = cards.Where(card => !card.IsSpecial).GroupBy(card => card.Hour).ToArray();
        Assert.That(hours.Select(group => group.Key), Is.EqualTo(Enumerable.Range(18, 12).Select(hour => hour % 24)));
        Assert.That(hours.All(group => group.Count() == 4), Is.True);
        Assert.That(cards.Count(card => card.IsSpecial), Is.EqualTo(2));
        Assert.That(cards.Select(card => card.ArtKey).Distinct().Count(), Is.EqualTo(50));
        Assert.That(cards[48].Matches(cards[49]), Is.False);

        var turn = new TimeCardTurn(new Random(1));
        Assert.That(turn.Hand.Count, Is.EqualTo(6));
        Assert.That(turn.Table.Count, Is.EqualTo(6));
        Assert.That(turn.DeckCount, Is.EqualTo(38));
    }

    [Test]
    public void TwoRevealsYieldZeroOneOrTwoMatchesAndPreserveCardCounts()
    {
        var results = new HashSet<int>();
        for (int seed = 0; seed < 80; seed++)
        {
            var turn = new TimeCardTurn(new Random(seed));
            turn.Reveal();
            turn.Play(-1);
            Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.Play));

            turn.Play(0);
            ChooseFirstMatch(turn);
            Assert.That(turn.Finish(), Is.False);
            turn.Reveal();
            ChooseFirstMatch(turn);
            Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.Result));

            results.Add(turn.Matches);
            Assert.That(turn.Captured.Count, Is.EqualTo(2 * turn.Matches));
            Assert.That(turn.Table.Count, Is.EqualTo(8 - 2 * turn.Matches));
            Assert.That(turn.Finish(), Is.True);
            Assert.That(turn.Finish(), Is.False);
            Assert.That(turn.Hand.Count, Is.EqualTo(6));
            Assert.That(turn.DeckCount, Is.EqualTo(36));
        }
        Assert.That(results, Is.EquivalentTo(new[] { 0, 1, 2 }));
    }

    [Test]
    public void MultipleMatchesWaitForAValidChoice()
    {
        for (int seed = 0; seed < 80; seed++)
        {
            var turn = new TimeCardTurn(new Random(seed));
            int hand = Enumerable.Range(0, turn.Hand.Count)
                .Where(i => turn.Table.Count(card => turn.Hand[i].Matches(card)) >= 2).DefaultIfEmpty(-1).First();
            if (hand < 0) continue;

            turn.Play(hand);
            Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.MatchPlayed));
            turn.Reveal();
            turn.ChooseMatch(-1);
            Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.MatchPlayed));
            int choice = Enumerable.Range(0, turn.Table.Count).Last(turn.CanMatch);
            int id = turn.Table[choice].Id;

            turn.ChooseMatch(choice);
            Assert.That(turn.Phase, Is.EqualTo(TimeCardPhase.Reveal));
            Assert.That(turn.Captured.Select(card => card.Id), Does.Contain(id));
            Assert.That(turn.Table.Any(card => card.Id == id), Is.False);
            return;
        }
        Assert.Fail("Expected a starting hand with multiple valid matches.");
    }

    [Test]
    public void EmptyDeckReusesCapturedCardsWhileKeepingCollection()
    {
        var turn = new TimeCardTurn(new Random(1));
        for (int i = 0; i < 19; i++) PlayFirstCard(turn);
        Assert.That(turn.DeckCount, Is.Zero);
        var before = turn.Captured.Select(card => card.Id).ToArray();
        Assert.That(before, Is.Not.Empty);

        PlayFirstCard(turn);

        Assert.That(turn.DeckCount, Is.GreaterThan(0));
        Assert.That(turn.Hand.Count, Is.EqualTo(6));
        var ids = turn.Captured.Select(card => card.Id).ToArray();
        Assert.That(ids, Is.SupersetOf(before));
        Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
        Assert.That(turn.Hand.Concat(turn.Table).Select(card => card.Id).Distinct().Count(),
            Is.EqualTo(turn.Hand.Count + turn.Table.Count));
    }

    static void PlayFirstCard(TimeCardTurn turn)
    {
        turn.Play(0);
        ChooseFirstMatch(turn);
        turn.Reveal();
        ChooseFirstMatch(turn);
        Assert.That(turn.Finish(), Is.True);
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
