using UnityEngine;

// 19시 턴제 결전 임시 화면 (OnGUI). 연출·아트는 이후 단계
[RequireComponent(typeof(GameFlow))]
public sealed class ServantDuelUI : MonoBehaviour
{
    const int LogLines = 6;
    static readonly Color FlowingColor = new(0.35f, 0.62f, 0.95f);
    static readonly Color DryColor = new(0.72f, 0.60f, 0.45f);
    static readonly Color MoonColor = new(0.85f, 0.88f, 1f);

    GameFlow flow;

    void Awake() => flow = GetComponent<GameFlow>();

    void OnGUI()
    {
        if (flow.State != GameState.Duel || flow.Duel == null) return;
        var duel = flow.Duel;
        int previousDepth = GUI.depth;
        GUI.depth = -20;
        DrawColor(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.85f));

        float width = Mathf.Min(760f, Screen.width - 24f);
        float x = (Screen.width - width) / 2f;
        float y = Mathf.Max(12f, (Screen.height - 560f) / 2f);
        float half = (width - 12f) / 2f;

        GUI.Label(new Rect(x, y, width, 24),
            $"19시의 관문   |   남은 시간 {duel.Time.Minutes} / {duel.Time.Cap}분   |   진입 {GradeText(flow.Board.Grade)}");

        DrawServant(new Rect(x, y + 32, half, 150), "흐르는 시종 (이성 — 플레이어만 공격)", duel.FlowingHp, duel.FlowingMaxHp,
            FlowingColor, $"달 {duel.Moon} / {duel.MoonMax}   (다 차면 즉사기)", duel.Moon / (float)duel.MoonMax, MoonColor);
        string lockText = duel.StealLock > 0 ? $"   ·   갈망이 채워짐: {duel.StealLock}턴 동안 플레이어만" : "";
        DrawServant(new Rect(x + half + 12, y + 32, half, 150), "마른 시종 (갈망 — 물 많은 쪽을 노림)", duel.DryHp, duel.DryMaxHp,
            DryColor, $"빼앗은 물 {duel.DryWater}   ·   공격 {duel.DryAttackDamage}분{lockText}", 0f, MoonColor);

        float buttonsY = y + 196;
        DrawAttackRow(new Rect(x, buttonsY, width, 36), "기본 공격 (무료)", true, flow.DuelAttack);
        if (duel.HasSunStrike)
            DrawAttackRow(new Rect(x, buttonsY + 42, width, 36), $"태양 일격 ({duel.SunStrikeCost}분)", duel.CanSunStrike, flow.DuelSunStrike);
        if (duel.HasVeil)
        {
            GUI.enabled = duel.CanVeil;
            if (GUI.Button(new Rect(x, buttonsY + 84, width, 36),
                    duel.VeilActive ? "빛의 장막 (펼쳐져 있음)" : $"빛의 장막 ({duel.VeilCost}분) — 다음 피해를 막음"))
                flow.DuelVeil();
            GUI.enabled = true;
        }

        float logY = buttonsY + 132;
        GUI.Box(new Rect(x, logY, width, 24 + LogLines * 20), "기록");
        var log = duel.Log;
        int first = Mathf.Max(0, log.Count - LogLines);
        for (int i = first; i < log.Count; i++)
            GUI.Label(new Rect(x + 10, logY + 22 + (i - first) * 20, width - 20, 20), log[i]);

        GUI.depth = previousDepth;
    }

    void DrawAttackRow(Rect row, string label, bool enabled, System.Action<DuelTarget> act)
    {
        var duel = flow.Duel;
        float half = (row.width - 12f) / 2f;
        GUI.enabled = enabled && duel.IsAlive(DuelTarget.Flowing);
        if (GUI.Button(new Rect(row.x, row.y, half, row.height), $"{label} → 흐르는 시종")) act(DuelTarget.Flowing);
        GUI.enabled = enabled && duel.IsAlive(DuelTarget.Dry);
        if (GUI.Button(new Rect(row.x + half + 12, row.y, half, row.height), $"{label} → 마른 시종")) act(DuelTarget.Dry);
        GUI.enabled = true;
    }

    static void DrawServant(Rect rect, string title, int hp, int maxHp, Color color, string detail, float gauge, Color gaugeColor)
    {
        GUI.Box(rect, title);
        var bar = new Rect(rect.x + 12, rect.y + 32, rect.width - 24, 16);
        DrawColor(bar, new Color(0.15f, 0.15f, 0.18f));
        DrawColor(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(hp / (float)maxHp), bar.height), color);
        GUI.Label(new Rect(rect.x + 12, rect.y + 52, rect.width - 24, 20), hp > 0 ? $"체력 {hp} / {maxHp}" : "쓰러짐");
        if (gauge > 0f)
        {
            var moon = new Rect(rect.x + 12, rect.y + 78, rect.width - 24, 10);
            DrawColor(moon, new Color(0.15f, 0.15f, 0.18f));
            DrawColor(new Rect(moon.x, moon.y, moon.width * Mathf.Clamp01(gauge), moon.height), gaugeColor);
        }
        GUI.Label(new Rect(rect.x + 12, rect.y + 94, rect.width - 24, 48), detail);
    }

    static string GradeText(GateGrade grade) => grade switch
    {
        GateGrade.Advantage => "어드밴티지 (선공 + 시간)",
        GateGrade.Penalty => "늦음 (보스 선공)",
        _ => "일반"
    };

    static void DrawColor(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
