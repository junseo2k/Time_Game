using System;

// 한 판의 시간(분). 이동 비용·상점 화폐·결전 스킬 비용·결전 목숨을 모두 맡는다 (SenetBoardBossDesign 2절)
[Serializable]
public sealed class TimeWallet
{
    public int Cap { get; }
    public int Minutes { get; private set; }

    public TimeWallet(int cap, int minutes)
    {
        if (cap < 1) throw new ArgumentOutOfRangeException(nameof(cap));
        Cap = cap;
        Minutes = Math.Clamp(minutes, 0, cap);
    }

    // 상한을 넘는 시간은 사라진다
    public void Add(int minutes)
    {
        if (minutes > 0) Minutes = Math.Min(Cap, Minutes + minutes);
    }

    // 0 아래로는 내려가지 않는다
    public void Lose(int minutes)
    {
        if (minutes > 0) Minutes = Math.Max(0, Minutes - minutes);
    }

    public bool TrySpend(int minutes)
    {
        if (minutes < 0 || Minutes < minutes) return false;
        Minutes -= minutes;
        return true;
    }

    public void Empty() => Minutes = 0;
}
