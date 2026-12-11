using System;
using System.Collections.Generic;

// 전투 칸 일반몹 1:1 턴제 (2026-12-08). 19시 결전과 같은 막대기 피해 규칙, 몹 수치만 다르다
// 한 턴 = 시간 비용 → 플레이어 행동 → 몹 공격. 시간이 0이 되면 패배(게임 오버)
// 단, 마지막 1분을 낸 그 공격으로 몹이 쓰러지면 승리하고 1분을 돌려받는다 (2026-12-08 사용자 결정)
public sealed class MobDuel
{
    readonly CombatBalance.MobDuelStats stats;
    readonly List<string> log = new();
    readonly List<DuelBeat> beats = new();

    // 마지막 행동이 만든 연출 박자(내 행동 → 몹 반격). 화면이 읽기만 한다
    public IReadOnlyList<DuelBeat> LastBeats => beats;
    public TimeWallet Time { get; }
    public int Hp { get; private set; }
    public int MaxHp => stats.hp;
    public int Damage => stats.damage;
    public int TurnCost => stats.turnCost;
    public int SunStrikeCost => stats.sunStrikeCost;
    public int VeilCost => stats.veilCost;
    public bool VeilActive { get; private set; }
    public bool HasSunStrike { get; }
    public bool HasVeil { get; }
    public int DamageReduction { get; }
    public int Turns { get; private set; }
    // 마지막 행동의 막대기 면. 화면이 막대기를 그릴 때 쓴다
    public int LastFaceMask { get; private set; } = -1;
    public DuelOutcome Outcome { get; private set; }
    public bool IsOver => Outcome != DuelOutcome.None;
    public IReadOnlyList<string> Log => log;

    public MobDuel(CombatBalance.MobDuelStats stats, TimeWallet time, bool hasSunStrike = false, bool hasVeil = false,
        int damageReduction = 0)
    {
        this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
        Time = time ?? throw new ArgumentNullException(nameof(time));
        Hp = stats.hp;
        HasSunStrike = hasSunStrike;
        HasVeil = hasVeil;
        DamageReduction = Math.Max(0, damageReduction);
        if (Time.Minutes <= 0) Outcome = DuelOutcome.Defeat;
    }

    // 스킬 비용 + 턴 비용을 내고도 1분 이상 남아야 쓸 수 있다
    public bool CanSunStrike => HasSunStrike && Time.Minutes > stats.turnCost + stats.sunStrikeCost;
    public bool CanVeil => HasVeil && !VeilActive && Time.Minutes > stats.turnCost + stats.veilCost;

    public bool Attack(int faceMask) => Act(() => Strike(ServantDuel.StickDamage(faceMask), "기본 공격"), faceMask);

    public bool SunStrike(int faceMask)
    {
        if (IsOver || !CanSunStrike) return false;
        return Act(() =>
        {
            Time.TrySpend(stats.sunStrikeCost);
            Strike(ServantDuel.StickDamage(faceMask) * stats.sunStrikeMultiplier, "태양 일격");
        }, faceMask);
    }

    public bool Veil()
    {
        if (IsOver || !CanVeil) return false;
        return Act(() =>
        {
            Time.TrySpend(stats.veilCost);
            VeilActive = true;
            beats.Add(DuelBeat.HeroVeil());
            log.Add("빛의 장막: 다음 피해를 막는다");
        }, -1);
    }

    bool Act(Action action, int faceMask)
    {
        if (IsOver) return false;
        beats.Clear();
        Turns++;
        LastFaceMask = faceMask;
        Time.Lose(stats.turnCost);
        log.Add($"{Turns}턴: 시간 −{stats.turnCost}분");
        action();
        if (Outcome == DuelOutcome.Victory && Time.Minutes == 0 && stats.lastMinuteRefund > 0)
        {
            Time.Add(stats.lastMinuteRefund);
            log.Add($"마지막 순간의 승리: 시간 +{stats.lastMinuteRefund}분");
        }
        if (IsOver) return true;
        if (Time.Minutes == 0)
        {
            log.Add("시간이 다 흘렀다");
            Outcome = DuelOutcome.Defeat;
            return true;
        }

        MobTurn();
        return true;
    }

    void Strike(int damage, string name)
    {
        int before = Hp;
        Hp = Math.Max(0, Hp - damage);
        beats.Add(DuelBeat.HeroAttack(DuelTarget.Flowing, before - Hp, Hp == 0));
        log.Add($"{name}: {stats.displayName}에게 {damage}");
        if (Hp == 0) Outcome = DuelOutcome.Victory;
    }

    void MobTurn()
    {
        if (VeilActive)
        {
            VeilActive = false;
            beats.Add(DuelBeat.EnemyBlocked(DuelTarget.Flowing));
            log.Add($"{stats.displayName}의 공격을 빛의 장막이 막았다");
            return;
        }

        int taken = Math.Max(0, stats.damage - DamageReduction);
        Time.Lose(taken);
        beats.Add(DuelBeat.EnemyAttack(DuelTarget.Flowing, taken));
        log.Add($"{stats.displayName}: 시간 −{taken}분");
        if (Time.Minutes == 0) Outcome = DuelOutcome.Defeat;
    }

    public void DebugDefeat()
    {
        if (IsOver) return;
        Hp = 0;
        Outcome = DuelOutcome.Victory;
    }
}
