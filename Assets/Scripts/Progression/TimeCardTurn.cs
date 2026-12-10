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

    public bool Matches(TimeCard other) => !IsSpecial && !other.IsSpecial && Hour == other.Hour;
}

public sealed class TimeCardTurn
{
    const int CardCount = 50;
    const int OpeningCount = 6;
    readonly Random random;
    readonly List<TimeCard> deck = new();
    readonly List<TimeCard> hand = new();
    readonly List<TimeCard> table = new();
    readonly List<TimeCard> spent = new();
    readonly List<TimeCard> captured = new();

    public IReadOnlyList<TimeCard> Hand => hand;
    public IReadOnlyList<TimeCard> Table => table;
    public IReadOnlyList<TimeCard> Captured => captured;
    public int DeckCount => deck.Count;
    public int Matches { get; private set; }
    public bool Exhausted => Phase == TimeCardPhase.Play && hand.Count == 0;
    public TimeCardPhase Phase { get; private set; }
    public TimeCard? Active { get; private set; }
    public TimeCard? Played { get; private set; }
    public TimeCard? Revealed { get; private set; }
    public bool PlayedMatched { get; private set; }
    public bool RevealedMatched { get; private set; }

    public TimeCardTurn(Random random = null)
    {
        this.random = random ?? new Random();
        for (int id = 0; id < CardCount; id++) deck.Add(new TimeCard(id));
        Shuffle();
        for (int i = 0; i < OpeningCount; i++)
        {
            hand.Add(Draw().Value);
            table.Add(Draw().Value);
        }
    }

    public void Play(int index)
    {
        if (Phase != TimeCardPhase.Play || index < 0 || index >= hand.Count) return;
        Matches = 0;
        PlayedMatched = RevealedMatched = false;
        Revealed = null;
        Played = hand[index];
        hand.RemoveAt(index);
        Resolve(Played.Value, TimeCardPhase.MatchPlayed);
    }

    public void Reveal()
    {
        if (Phase != TimeCardPhase.Reveal) return;
        Revealed = Draw();
        if (Revealed.HasValue) Resolve(Revealed.Value, TimeCardPhase.MatchRevealed);
        else Phase = TimeCardPhase.Result;
    }

    void Resolve(TimeCard card, TimeCardPhase matchPhase)
    {
        Active = card;
        Phase = matchPhase;
        int onlyIndex = -1;
        for (int i = 0; i < table.Count; i++)
        {
            if (!CanMatch(i)) continue;
            if (onlyIndex >= 0) return;
            onlyIndex = i;
        }
        if (onlyIndex >= 0) ChooseMatch(onlyIndex);
        else
        {
            table.Add(card);
            FinishCard();
        }
    }

    public bool CanMatch(int index) => Active.HasValue && index >= 0 && index < table.Count
        && Active.Value.Matches(table[index]);

    public void ChooseMatch(int index)
    {
        if (!CanMatch(index)) return;
        var card = Active.Value;
        var match = table[index];
        table.RemoveAt(index);
        spent.Add(card);
        spent.Add(match);
        AddToCollection(card);
        AddToCollection(match);
        Matches++;
        if (Phase == TimeCardPhase.MatchPlayed) PlayedMatched = true;
        else RevealedMatched = true;
        FinishCard();
    }

    void AddToCollection(TimeCard card)
    {
        if (!captured.Exists(existing => existing.Id == card.Id)) captured.Add(card);
    }

    void FinishCard()
    {
        Active = null;
        Phase = Phase == TimeCardPhase.MatchPlayed ? TimeCardPhase.Reveal : TimeCardPhase.Result;
    }

    public bool Finish()
    {
        if (Phase != TimeCardPhase.Result) return false;
        var replacement = Draw();
        if (replacement.HasValue) hand.Add(replacement.Value);
        Phase = TimeCardPhase.Play;
        return true;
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
