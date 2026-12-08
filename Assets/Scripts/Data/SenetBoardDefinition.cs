using UnityEngine;

// 순서를 바꾸지 않는다: 판 에셋에 정수로 저장된다
public enum SenetCell { Empty, Dry, Water, Combat, Boss, Shop, Puzzle, TimeShard }

[CreateAssetMenu(menuName = "Progression/Senet Board")]
public sealed class SenetBoardDefinition : ScriptableObject
{
    [Tooltip("관문(Boss)은 하나. 관문 칸에 닿거나 지나치면 보스전")]
    [SerializeField] SenetCell[] cells = DefaultCells();

    public bool IsValid => SenetBoard.HasValidCells(cells);

    public SenetBoard CreateBoard(CombatBalance.SenetTimeStats stats, TimeWallet time, System.Random rng = null) =>
        new(cells, stats, time, rng);

    // 1장 19시 기본 판: 30칸, 15칸 상점, 26칸 관문 (SenetBoardBossDesign 4절)
    public static SenetCell[] DefaultCells() => new[]
    {
        SenetCell.Empty, SenetCell.Empty, SenetCell.TimeShard, SenetCell.Empty, SenetCell.Combat,
        SenetCell.Empty, SenetCell.Dry, SenetCell.TimeShard, SenetCell.Puzzle, SenetCell.Empty,
        SenetCell.Combat, SenetCell.Empty, SenetCell.TimeShard, SenetCell.Empty, SenetCell.Shop,
        SenetCell.Empty, SenetCell.TimeShard, SenetCell.Dry, SenetCell.Puzzle, SenetCell.Combat,
        SenetCell.Empty, SenetCell.TimeShard, SenetCell.Empty, SenetCell.Empty, SenetCell.Puzzle,
        SenetCell.Boss, SenetCell.Empty, SenetCell.Empty, SenetCell.Empty, SenetCell.Empty
    };
}
