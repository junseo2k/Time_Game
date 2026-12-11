using System;
using System.Collections.Generic;

public enum TimeCardPhase { Play, MatchPlayed, Reveal, MatchRevealed, Result }

public readonly struct TimeCard
{
    public int Id { get; }
    public bool IsSpecial => Id >= 48;
    public int Hour => (18 + Id / 4) % 24;
    public string ArtKey => IsSpecial ? $"joker_{Id - 47}" : $"hour_{Hour:00}_{Id % 4 + 1}";
    public string Label => IsSpecial ? $"특수 {Id - 47}" : $"{Hour:00}시 · {Id % 4 + 1}";

    public TimeCard(int id) => Id = id;

    public bool SameHour(TimeCard other) => !IsSpecial && !other.IsSpecial && Hour == other.Hour;
    public bool Matches(TimeCard other) => IsSpecial != other.IsSpecial || SameHour(other);
}

public enum TimeCardMotionSource { Hand, Deck, Center, Boss, BossCollect }

public sealed class TimeCardMotion
{
    public TimeCardMotionSource Source { get; }
    public int HandIndex { get; }
    public int TableIndex { get; }
    public TimeCard? Face { get; }
    public IReadOnlyList<TimeCard> Taken { get; }
    public IReadOnlyList<TimeCard> TableBefore { get; }
    public int BossScoreBefore { get; }
    public int CollectionCountBefore { get; }
    public int BossCollectionCountBefore { get; }
    public int Points { get; }
    public bool IsBoss => Source == TimeCardMotionSource.Boss || Source == TimeCardMotionSource.BossCollect;
    public bool Collecting => Points > 0;
    public bool Foul { get; }

    public TimeCardMotion(TimeCardMotionSource source, int handIndex, int tableIndex, TimeCard? face,
        IReadOnlyList<TimeCard> taken, IReadOnlyList<TimeCard> tableBefore, int bossScoreBefore,
        int collectionCountBefore, int bossCollectionCountBefore, int points, bool foul)
    {
        Source = source;
        HandIndex = handIndex;
        TableIndex = tableIndex;
        Face = face;
        Taken = taken;
        TableBefore = tableBefore;
        BossScoreBefore = bossScoreBefore;
        CollectionCountBefore = collectionCountBefore;
        BossCollectionCountBefore = bossCollectionCountBefore;
        Points = points;
        Foul = foul;
    }
}

public sealed class TimeCardTurn
{
    const int CardCount = 50;
    const int OpeningHandCount = 6;
    public const int OpeningTableCount = 5;
    readonly Random random;
    readonly List<TimeCard> deck = new();
    readonly List<TimeCard> hand = new();
    readonly List<TimeCard> bossHand = new();
    readonly List<TimeCard> table = new();
    readonly List<TimeCard> spent = new();
    readonly List<TimeCard> captured = new();
    readonly List<TimeCard> bossCaptured = new();
    TimeCard? pendingCard;
    int pendingTableIndex;

    public IReadOnlyList<TimeCard> Hand => hand;
    public IReadOnlyList<TimeCard> Table => table;
    public IReadOnlyList<TimeCard> Captured => captured;
    public IReadOnlyList<TimeCard> BossCaptured => bossCaptured;
    public int DeckCount => deck.Count;
    public int Points { get; private set; }
    public int BossScore { get; private set; }
    public bool Exhausted => Phase == TimeCardPhase.Play && hand.Count == 0;
    public TimeCardPhase Phase { get; private set; }
    public TimeCard? Active { get; private set; }
    public TimeCard? Played { get; private set; }
    public TimeCard? Revealed { get; private set; }
    public bool PlayedMatched { get; private set; }
    public bool RevealedMatched { get; private set; }
    public bool Foul { get; private set; }
    public TimeCard? PendingCard => pendingCard;
    public int PendingTableIndex => pendingTableIndex;

    public TimeCardTurn(Random random = null)
    {
        this.random = random ?? new Random();
        for (int id = 0; id < 48; id++) deck.Add(new TimeCard(id));
        Shuffle();
        DealTable();
        for (int id = 48; id < CardCount; id++) deck.Add(new TimeCard(id));
        Shuffle();
        for (int i = 0; i < OpeningHandCount; i++)
        {
            hand.Add(Draw().Value);
            bossHand.Add(Draw().Value);
        }
    }

    void DealTable()
    {
        // 네 장이 전부 먼저 깔린 시간대가 있으면 일반패만 다시 섞는다.
        while (true)
        {
            for (int i = 0; i < OpeningTableCount; i++) table.Add(Draw().Value);
            if (!table.Exists(card => CountHour(card) == 4)) return;
            deck.AddRange(table);
            table.Clear();
            Shuffle();
        }
    }

    public void Play(int index, Action<TimeCardMotion> present = null)
    {
        if (Phase != TimeCardPhase.Play || index < 0 || index >= hand.Count) return;
        Points = 0;
        Foul = PlayedMatched = RevealedMatched = false;
        Revealed = null;
        Played = hand[index];
        hand.RemoveAt(index);
        StartPlayerCard(Played.Value, TimeCardPhase.MatchPlayed, TimeCardMotionSource.Hand, index, present);
    }

    public void Reveal(Action<TimeCardMotion> present = null)
    {
        if (Phase != TimeCardPhase.Reveal) return;
        Revealed = Draw();
        if (ResolvePending(Revealed, false, present) || !Revealed.HasValue) Phase = TimeCardPhase.Result;
        else StartPlayerCard(Revealed.Value, TimeCardPhase.MatchRevealed, TimeCardMotionSource.Deck, -1, present);
    }

    void StartPlayerCard(TimeCard card, TimeCardPhase phase, TimeCardMotionSource source, int handIndex,
        Action<TimeCardMotion> present)
    {
        Active = card;
        Phase = phase;
        int index = FindMatch(card);
        if (index >= 0 && FindMatch(card, index + 1) >= 0)
        {
            Present(present, source, handIndex, -1, card);
            return;
        }
        ResolvePlayerCard(card, index, source, handIndex, present);
    }

    public bool CanMatch(int index) => Active.HasValue && CanMatch(Active.Value, index);

    public bool CanMatch(TimeCard card, int index)
    {
        if (index < 0 || index >= table.Count || !card.Matches(table[index])) return false;
        if (CountHour(table[index]) < 3) return true;
        // 세 장은 같은 시간대의 일반패만 먹을 수 있고 한 번만 선택한다.
        return card.SameHour(table[index]) && table.FindIndex(card.SameHour) == index;
    }

    int FindMatch(TimeCard card, int start = 0)
    {
        for (int i = start; i < table.Count; i++)
            if (CanMatch(card, i)) return i;
        return -1;
    }

    int CountHour(TimeCard card)
    {
        int count = 0;
        foreach (var candidate in table)
            if (card.SameHour(candidate)) count++;
        return count;
    }

    public void ChooseMatch(int index, Action<TimeCardMotion> present = null)
    {
        if (!CanMatch(index)) return;
        ResolvePlayerCard(Active.Value, index, TimeCardMotionSource.Center, -1, present);
    }

    void ResolvePlayerCard(TimeCard card, int index, TimeCardMotionSource source, int handIndex,
        Action<TimeCardMotion> present)
    {
        bool first = Phase == TimeCardPhase.MatchPlayed;
        int points = ResolveCard(card, index, first, source, handIndex, present);
        if (first) PlayedMatched = points > 0;
        else RevealedMatched = points > 0;
        Active = null;
        Phase = first ? TimeCardPhase.Reveal : TimeCardPhase.Result;
    }

    int ResolveCard(TimeCard card, int index, bool first, TimeCardMotionSource source, int handIndex,
        Action<TimeCardMotion> present)
    {
        bool boss = source == TimeCardMotionSource.Boss;
        if (index < 0)
        {
            Present(present, source, handIndex, table.Count, card);
            table.Add(card);
            return 0;
        }

        var target = table[index];
        int count = CountHour(target);
        if (first && card.SameHour(target) && count < 3)
        {
            pendingCard = card;
            pendingTableIndex = index;
            Present(present, source, handIndex, index, boss ? null : (TimeCard?)card);
            return 0;
        }

        int points = count == 3 ? 3 : card.IsSpecial || target.IsSpecial ? 2 : 1;
        var fromTable = count == 3 ? table.FindAll(card.SameHour).ToArray() : new[] { target };
        Capture(card, fromTable, points, source, handIndex, index, present);
        return points;
    }

    bool ResolvePending(TimeCard? revealed, bool boss, Action<TimeCardMotion> present)
    {
        if (!pendingCard.HasValue) return false;
        var played = pendingCard.Value;
        pendingCard = null;
        int index = pendingTableIndex;
        var source = boss ? TimeCardMotionSource.BossCollect : TimeCardMotionSource.Center;
        if (!revealed.HasValue || !played.SameHour(revealed.Value))
        {
            Capture(played, new[] { table[index] }, 1, source, -1, index, present);
            if (!boss) PlayedMatched = true;
            return false;
        }

        var matching = table.FindAll(played.SameHour);
        var revealSource = boss ? TimeCardMotionSource.Boss : TimeCardMotionSource.Deck;
        if (matching.Count == 1)
        {
            Present(present, revealSource, -1, index, revealed, foul: true);
            table.Add(played);
            table.Add(revealed.Value);
            if (!boss) Foul = true;
        }
        else
        {
            matching.Add(played);
            Capture(revealed.Value, matching.ToArray(), 3, revealSource, -1, index, present);
            if (!boss) PlayedMatched = RevealedMatched = true;
        }
        return true;
    }

    void Capture(TimeCard card, TimeCard[] matched, int points, TimeCardMotionSource source,
        int handIndex, int index, Action<TimeCardMotion> present)
    {
        bool boss = source == TimeCardMotionSource.Boss || source == TimeCardMotionSource.BossCollect;
        var taken = new TimeCard[matched.Length + 1];
        Array.Copy(matched, taken, matched.Length);
        taken[matched.Length] = card;
        Present(present, source, handIndex, index, boss ? null : (TimeCard?)card, taken, points);
        var collection = boss ? bossCaptured : captured;
        foreach (var item in taken)
        {
            table.Remove(item);
            spent.Add(item);
            if (!collection.Contains(item)) collection.Add(item);
        }
        if (boss) BossScore += points;
        else Points += points;
    }

    public bool Finish()
    {
        if (Phase != TimeCardPhase.Result) return false;
        var replacement = Draw();
        if (replacement.HasValue) hand.Add(replacement.Value);
        Phase = TimeCardPhase.Play;
        return true;
    }

    public void PlayBossTurn(Action<TimeCardMotion> present = null)
    {
        if (Phase != TimeCardPhase.Play || bossHand.Count == 0) return;

        int index = bossHand.FindIndex(card => FindMatch(card) >= 0);
        if (index < 0) index = 0;
        var played = bossHand[index];
        bossHand.RemoveAt(index);
        ResolveCard(played, FindMatch(played), true, TimeCardMotionSource.Boss, -1, present);

        var revealed = Draw();
        if (!ResolvePending(revealed, true, present) && revealed.HasValue)
            ResolveCard(revealed.Value, FindMatch(revealed.Value), false, TimeCardMotionSource.Boss, -1, present);
        var replacement = Draw();
        if (replacement.HasValue) bossHand.Add(replacement.Value);
        if (hand.Count == 0)
        {
            var recovery = Draw();
            if (recovery.HasValue) hand.Add(recovery.Value);
        }
    }

    void Present(Action<TimeCardMotion> present, TimeCardMotionSource source, int handIndex, int tableIndex,
        TimeCard? face, TimeCard[] taken = null, int points = 0, bool foul = false)
    {
        if (present == null) return;
        present(new TimeCardMotion(source, handIndex, tableIndex, face, taken ?? Array.Empty<TimeCard>(),
            table.ToArray(), BossScore, captured.Count, bossCaptured.Count, points, foul));
    }

    TimeCard? Draw()
    {
        if (deck.Count == 0)
        {
            deck.AddRange(spent);
            spent.Clear();
            Shuffle();
        }
        if (deck.Count == 0) return null;
        int last = deck.Count - 1;
        var card = deck[last];
        deck.RemoveAt(last);
        return card;
    }

    void Shuffle()
    {
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
    }
}
