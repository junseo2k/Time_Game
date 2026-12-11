using System;
using System.Collections.Generic;

public enum DuelTarget { Flowing, Dry }
public enum DuelOutcome { None, Victory, Defeat }

// 19시 흐르는 시종 · 마른 시종 2:1 턴제 결전 (SenetBoardBossDesign 5-1절)
// 한 턴 = 플레이어 → 흐르는 시종 → 마른 시종. 시간 = 스킬 비용 + 목숨
public sealed class ServantDuel
{
    readonly CombatBalance.ServantDuelStats stats;
    readonly List<string> log = new();
    readonly List<DuelBeat> beats = new();

    // 마지막 플레이어 행동부터 이어진 연출 박자(내 행동 → 시종 차례). 화면이 읽기만 한다
    public IReadOnlyList<DuelBeat> LastBeats => beats;
    public TimeWallet Time { get; }
    public int FlowingHp { get; private set; }
    public int DryHp { get; private set; }
    // 흐르는 시종의 달(물 게이지). 최대가 되면 즉사기
    public int Moon { get; private set; }
    // 마른 시종이 빼앗은 물. 1당 공격이 강해진다
    public int DryWater { get; private set; }
    // 빼앗은 뒤 플레이어만 공격하는 남은 턴
    public int StealLock { get; private set; }
    public bool VeilActive { get; private set; }
    // 결전 턴(1부터). 마른 시종은 dryJoinTurn 턴에 참전한다
    public int Round { get; private set; } = 1;
    public bool DryJoined => Round >= stats.dryJoinTurn;
    public bool HasSunStrike { get; }
    public bool HasVeil { get; }
    public int DamageReduction { get; }
    public DuelOutcome Outcome { get; private set; }
    public IReadOnlyList<string> Log => log;

    public int MoonMax => stats.moonMax;
    public int FlowingMaxHp => stats.flowingHp;
    public int DryMaxHp => stats.dryHp;
    public int SunStrikeCost => stats.sunStrikeCost;
    public int VeilCost => stats.veilCost;
    public int DryAttackDamage => stats.dryDamage + DryWater * stats.dryDamagePerWater;
    public bool IsOver => Outcome != DuelOutcome.None;

    public ServantDuel(CombatBalance.ServantDuelStats stats, TimeWallet time, int startMoon, int dryWater,
        bool hasSunStrike = false, bool hasVeil = false, int damageReduction = 0)
    {
        this.stats = stats ?? throw new ArgumentNullException(nameof(stats));
        Time = time ?? throw new ArgumentNullException(nameof(time));
        FlowingHp = stats.flowingHp;
        DryHp = stats.dryHp;
        Moon = Math.Max(0, startMoon);
        DryWater = Math.Max(0, dryWater);
        HasSunStrike = hasSunStrike;
        HasVeil = hasVeil;
        DamageReduction = Math.Max(0, damageReduction);
        if (Time.Minutes <= 0) Outcome = DuelOutcome.Defeat;
    }

    public bool IsAlive(DuelTarget target) => (target == DuelTarget.Flowing ? FlowingHp : DryHp) > 0;
    // 공격할 수 있는 대상: 살아 있고, 마른 시종이면 참전한 뒤
    public bool CanTarget(DuelTarget target) => IsAlive(target) && (target == DuelTarget.Flowing || DryJoined);

    // 기본 공격: 무료. 막대기 수(1~5)만큼 피해, 4개가 모두 같은 면이면 2배
    public static int StickDamage(int faceMask) =>
        SenetBoard.DistanceFor(faceMask) * (SenetBoard.AllSameFace(faceMask) ? 2 : 1);

    public bool CanSunStrike => HasSunStrike && Time.Minutes > stats.sunStrikeCost;
    public bool CanVeil => HasVeil && !VeilActive && Time.Minutes > stats.veilCost;

    public bool Attack(DuelTarget target, int faceMask) => Strike(target, StickDamage(faceMask), "기본 공격");

    public bool SunStrike(DuelTarget target, int faceMask)
    {
        if (IsOver || !CanSunStrike || !CanTarget(target)) return false;
        Time.TrySpend(stats.sunStrikeCost);
        return Strike(target, StickDamage(faceMask) * stats.sunStrikeMultiplier, "태양 일격");
    }

    public bool Veil()
    {
        if (IsOver || !CanVeil) return false;
        Time.TrySpend(stats.veilCost);
        VeilActive = true;
        beats.Clear();
        beats.Add(DuelBeat.HeroVeil());
        log.Add("빛의 장막: 다음 피해를 막는다");
        return true;
    }

    bool Strike(DuelTarget target, int damage, string name)
    {
        if (IsOver || !CanTarget(target)) return false;
        int before = target == DuelTarget.Flowing ? FlowingHp : DryHp;
        if (target == DuelTarget.Flowing) FlowingHp = Math.Max(0, FlowingHp - damage);
        else DryHp = Math.Max(0, DryHp - damage);
        int after = target == DuelTarget.Flowing ? FlowingHp : DryHp;
        beats.Clear();
        beats.Add(DuelBeat.HeroAttack(target, before - after, after == 0));
        log.Add($"{name}: {(target == DuelTarget.Flowing ? "흐르는 시종" : "마른 시종")}에게 {damage}");
        if (FlowingHp == 0 && DryHp == 0) Outcome = DuelOutcome.Victory;
        return true;
    }

    public void DebugDefeat()
    {
        if (IsOver) return;
        FlowingHp = DryHp = 0;
        Outcome = DuelOutcome.Victory;
    }

    // 시종 차례. dryTargetRoll(0~1)이 흐르는 시종을 노릴 확률보다 작으면 마른 시종은 흐르는 시종을 노린다
    public void ServantsTurn(float dryTargetRoll)
    {
        if (IsOver) return;
        FlowingTurn();
        if (!IsOver && DryJoined) DryTurn(dryTargetRoll);
        if (IsOver) return;
        Round++;
        if (Round == stats.dryJoinTurn) log.Add("마른 시종이 물을 찾아 결전에 끼어들었다");
    }

    void FlowingTurn()
    {
        if (FlowingHp == 0) return;
        Moon = Math.Min(stats.moonMax, Moon + stats.moonPerTurn);
        if (Moon >= stats.moonMax)
        {
            log.Add("흐르는 시종: 달이 찼다 — 즉사기");
            beats.Add(DuelBeat.EnemyDoom(DuelTarget.Flowing));
            Time.Empty();
            Outcome = DuelOutcome.Defeat;
            return;
        }
        HitPlayer(stats.flowingDamage, "흐르는 시종", DuelTarget.Flowing);
    }

    // 갈망 가중: 물을 많이 가진 쪽을 더 노린다. 달이 찰수록 흐르는 시종 쪽으로 기운다
    public float FlowingTargetChance
    {
        get
        {
            if (FlowingHp == 0 || Moon == 0 || StealLock > 0) return 0f;
            float chance = Moon / (float)stats.moonMax;
            return Math.Clamp(chance, stats.minFlowingTargetChance, stats.maxFlowingTargetChance);
        }
    }

    void DryTurn(float targetRoll)
    {
        if (DryHp == 0) return;
        if (StealLock > 0)
        {
            StealLock--;
            HitPlayer(DryAttackDamage, "마른 시종", DuelTarget.Dry);
            return;
        }

        if (targetRoll < FlowingTargetChance)
        {
            // 흐르는 시종을 쓰러뜨리지 않는다. 물만 빼앗는다
            int stolen = Math.Min(stats.stealAmount, Moon);
            Moon -= stolen;
            DryWater += stolen;
            StealLock = stats.stealLockTurns;
            beats.Add(DuelBeat.EnemySteal(DuelTarget.Dry));
            log.Add($"마른 시종: 흐르는 시종의 물 {stolen}을 빼앗았다");
            return;
        }
        HitPlayer(DryAttackDamage, "마른 시종", DuelTarget.Dry);
    }

    void HitPlayer(int damage, string attacker, DuelTarget actor)
    {
        if (VeilActive)
        {
            VeilActive = false;
            beats.Add(DuelBeat.EnemyBlocked(actor));
            log.Add($"{attacker}의 공격을 빛의 장막이 막았다");
            return;
        }

        int taken = Math.Max(0, damage - DamageReduction);
        Time.Lose(taken);
        beats.Add(DuelBeat.EnemyAttack(actor, taken));
        log.Add($"{attacker}: 시간 −{taken}분");
        if (Time.Minutes == 0) Outcome = DuelOutcome.Defeat;
    }
}
