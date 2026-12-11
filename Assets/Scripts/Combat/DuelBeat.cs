// 결전 한 번의 행동이 화면에서 차례로 보여 줄 박자. 규칙은 이미 끝난 결과이고, 이 기록은 화면이 읽기만 한다
// Actor: 영웅 박자(HeroAttack)는 맞는 쪽, 적 박자는 행동하는 쪽. 일반몹 전투는 항상 Flowing 한 칸을 쓴다
public enum DuelBeatKind { HeroAttack, HeroVeil, EnemyAttack, EnemyBlocked, EnemySteal, EnemyDoom }

public readonly struct DuelBeat
{
    public DuelBeatKind Kind { get; }
    public DuelTarget Actor { get; }
    // 실제로 깎인 양(체력 또는 시간). 막혔거나 물 빼앗기면 0
    public int Damage { get; }
    // HeroAttack이 대상을 쓰러뜨렸는가
    public bool Kills { get; }

    DuelBeat(DuelBeatKind kind, DuelTarget actor, int damage, bool kills)
    {
        Kind = kind;
        Actor = actor;
        Damage = damage;
        Kills = kills;
    }

    public static DuelBeat HeroAttack(DuelTarget target, int damage, bool kills) => new(DuelBeatKind.HeroAttack, target, damage, kills);
    public static DuelBeat HeroVeil() => new(DuelBeatKind.HeroVeil, DuelTarget.Flowing, 0, false);
    public static DuelBeat EnemyAttack(DuelTarget attacker, int damage) => new(DuelBeatKind.EnemyAttack, attacker, damage, false);
    public static DuelBeat EnemyBlocked(DuelTarget attacker) => new(DuelBeatKind.EnemyBlocked, attacker, 0, false);
    public static DuelBeat EnemySteal(DuelTarget attacker) => new(DuelBeatKind.EnemySteal, attacker, 0, false);
    public static DuelBeat EnemyDoom(DuelTarget attacker) => new(DuelBeatKind.EnemyDoom, attacker, 0, false);
}
