using System;
using System.Collections.Generic;

// 관문 진입 등급 (세네트 26칸 규칙, SenetBoardBossDesign 4-2절)
public enum GateGrade { Advantage, Normal, Penalty }

public sealed class SenetBoard
{
    readonly SenetCell[] cells;
    readonly CombatBalance.SenetTimeStats stats;
    readonly Random rng;
    readonly List<int> painted = new();
    readonly List<int> lastAbsorbed = new();
    readonly List<int> lastWashed = new();
    bool shopVisited;

    public TimeWallet Time { get; }
    public int Position { get; private set; }
    public int Count => cells.Length;
    public int Turns { get; private set; }
    public int LastRoll { get; private set; }
    public int LastGain { get; private set; }
    public bool RestPending { get; private set; }
    public bool ShopPending { get; private set; }
    public SenetCell? Encounter { get; private set; }
    public bool Completed { get; private set; }
    public GateGrade Grade { get; private set; }
    public int BossIndex { get; }
    public int ShopIndex { get; }
    public bool Absorbing => Turns >= stats.absorbStartTurn;
    // 흐르는 시종이 접근 판에서 흡수한 물 (결전 달로 이어짐)
    public int AbsorbedWater { get; private set; }
    // 수로 특성 '수위 상승': 0번 칸부터 이 수만큼 잠김
    public int FloodLevel { get; private set; }
    // 이번 턴 수위가 오르기 전 수위 (화면 연출용)
    public int LastFloodLevel { get; private set; }
    public IReadOnlyList<int> PaintedCells => painted;
    // 이번 턴 시종 행동 기록 (화면 연출용). 칠한 칸이 없으면 -1
    public int LastPainted { get; private set; } = -1;
    public SenetCell LastPaintedBefore { get; private set; }
    public IReadOnlyList<int> LastAbsorbed => lastAbsorbed;
    // 이번 턴 수위에 잠겨 사라진 시간 조각 칸
    public IReadOnlyList<int> LastWashed => lastWashed;

    public SenetBoard(SenetCell[] cells, CombatBalance.SenetTimeStats stats, TimeWallet time, Random rng = null)
    {
        if (!HasValidCells(cells)) throw new ArgumentException("Invalid board layout.", nameof(cells));
        this.cells = (SenetCell[])cells.Clone();
        this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
        Time = time ?? throw new ArgumentNullException(nameof(time));
        this.rng = rng ?? new Random();
        BossIndex = Array.IndexOf(this.cells, SenetCell.Boss);
        int shop = stats.shopCell - 1;
        ShopIndex = shop > 0 && shop < BossIndex ? shop : -1;
    }

    public static bool HasValidCells(SenetCell[] cells)
    {
        if (cells == null || cells.Length < 2 || cells[0] != SenetCell.Empty) return false;
        int bosses = 0;
        foreach (var cell in cells)
        {
            if (!Enum.IsDefined(typeof(SenetCell), cell)) return false;
            if (cell == SenetCell.Boss) bosses++;
        }
        return bosses == 1;
    }

    public SenetCell CellAt(int index) => cells[index];
    public bool IsPainted(int index) => painted.Contains(index);
    public bool IsFlooded(int index) => index < FloodLevel;

    public static int DistanceFor(int faceMask)
    {
        if (faceMask < 0 || faceMask >= 16) throw new ArgumentOutOfRangeException(nameof(faceMask));
        int painted = 0;
        for (int stick = 0; stick < 4; stick++) painted += (faceMask >> stick) & 1;
        return painted == 0 ? 5 : painted;
    }

    // 막대기 4개가 모두 같은 면
    public static bool AllSameFace(int faceMask) => faceMask == 0 || faceMask == 15;

    public SenetCell? TakeTurn(int faceMask)
    {
        if (Completed || Encounter.HasValue || ShopPending) return null;
        Turns++;
        LastGain = 0;
        LastPainted = -1;
        lastAbsorbed.Clear();
        lastWashed.Clear();
        LastFloodLevel = FloodLevel;
        Time.Lose(stats.moveCost);

        if (RestPending)
        {
            RestPending = false;
            LastRoll = 0;
            ServantsAct();
            return null;
        }

        LastRoll = DistanceFor(faceMask);
        int start = Position;
        Position += Math.Min(LastRoll, Count - 1 - Position);
        if (!shopVisited && ShopIndex > start && ShopIndex <= Position)
        {
            shopVisited = true;
            ShopPending = true;
        }

        if (BossIndex > start && BossIndex <= Position)
        {
            bool inTime = Turns <= stats.gateTurnLimit;
            Grade = !inTime ? GateGrade.Penalty : Position == BossIndex ? GateGrade.Advantage : GateGrade.Normal;
            Encounter = SenetCell.Boss;
            return Encounter;
        }

        Land();
        ServantsAct();
        return Encounter;
    }

    void Land()
    {
        switch (cells[Position])
        {
            case SenetCell.TimeShard:
                Gain(stats.shardTime);
                cells[Position] = SenetCell.Empty;
                break;
            case SenetCell.Puzzle:
                Gain(stats.puzzleTime);
                cells[Position] = SenetCell.Empty;
                break;
            case SenetCell.Dry:
                RestPending = true;
                break;
            case SenetCell.Combat:
                Encounter = SenetCell.Combat;
                break;
        }
    }

    void Gain(int minutes)
    {
        LastGain += minutes;
        Time.Add(minutes);
    }

    // 흐르는 시종은 앞쪽 빈 칸·시간 조각을 물로 칠하고, 흡수 턴부터 가장 오래된 물 장판을 흡수해 마른 바닥으로 만든다.
    // 그 뒤 수위가 오른다
    void ServantsAct()
    {
        if (Turns % stats.waterPaintInterval == 0) PaintAhead();
        if (Absorbing)
            for (int i = 0; i < stats.absorbPerTurn && painted.Count > 0; i++)
            {
                cells[painted[0]] = SenetCell.Dry;
                lastAbsorbed.Add(painted[0]);
                painted.RemoveAt(0);
                AbsorbedWater++;
            }
        RiseFlood();
    }

    void RiseFlood()
    {
        int level = Math.Min(BossIndex, Turns / stats.floodInterval * stats.floodStep);
        for (int i = FloodLevel; i < level; i++)
            if (cells[i] == SenetCell.TimeShard)
            {
                cells[i] = SenetCell.Empty;
                lastWashed.Add(i);
            }
        FloodLevel = Math.Max(FloodLevel, level);
    }

    void PaintAhead()
    {
        var candidates = new List<int>();
        for (int i = Math.Max(Position + 1, FloodLevel); i < BossIndex; i++)
            if (cells[i] == SenetCell.Empty || cells[i] == SenetCell.TimeShard) candidates.Add(i);
        if (candidates.Count == 0) return;
        int target = candidates[rng.Next(candidates.Count)];
        LastPainted = target;
        LastPaintedBefore = cells[target];
        cells[target] = SenetCell.Water;
        painted.Add(target);
    }

    // 결전 돌입: 흐르는 시종이 남은 물 장판을 모두 흡수한다. 흡수한 장판 수를 돌려준다
    public int AbsorbRemainingWater()
    {
        int count = painted.Count;
        foreach (int index in painted) cells[index] = SenetCell.Empty;
        painted.Clear();
        return count;
    }

    public void CloseShop() => ShopPending = false;

    public void CompleteEncounter()
    {
        if (!Encounter.HasValue) return;
        Completed = Encounter == SenetCell.Boss;
        Encounter = null;
    }
}
