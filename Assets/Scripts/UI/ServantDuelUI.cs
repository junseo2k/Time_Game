using UnityEngine;

// 19시 턴제 결전 임시 화면 (OnGUI). 주인공·시종 idle은 게임에서 쓰던 그림.
// 진입 때 어두워지며 양쪽에서 들어와 마주 서고, 행동마다 공격·피격 박자(DuelBeat)를 하나씩 재생한 뒤 승패를 처리한다
[RequireComponent(typeof(GameFlow))]
public sealed class ServantDuelUI : MonoBehaviour
{
    const int LogLines = 6;
    static readonly Color FlowingColor = new(0.35f, 0.62f, 0.95f);
    static readonly Color DryColor = new(0.72f, 0.60f, 0.45f);
    static readonly Color MoonColor = new(0.85f, 0.88f, 1f);
    // 실시간 보스에서 쓰던 물빛·마른빛 (BranchingBoss)
    static readonly Color WaterTint = new(0.52f, 0.62f, 1f);
    static readonly Color DryTint = new(0.76f, 0.68f, 0.55f);
    static readonly Color HitTint = new(1f, 0.55f, 0.5f);
    static readonly Color VeilTint = new(0.55f, 0.9f, 1f);
    const int HeroFootY = 55;
    const int HeroActionFootY = 56;
    const int ServantFootY = 56;
    const float IdleFps = 8f;
    const float StageHeight = 200f;
    const float FlowingX = 0.58f, DryX = 0.82f, HeroX = 0.22f;

    const float LayoutWidth = 800f, LayoutHeight = 700f;
    [SerializeField, Min(1)] int heroScale = 3;
    [SerializeField, Min(1)] int servantScale = 3;

    [Header("진입 연출")]
    [SerializeField, Min(0.01f)] float duelInSeconds = 0.5f;
    [SerializeField, Min(0f)] float slideInPixels = 160f;

    [Header("행동 연출")]
    [SerializeField, Min(1f)] float heroAttackFps = 16f;
    [SerializeField, Min(0)] int heroHitFrame = 4;
    [SerializeField, Min(1f)] float hurtFps = 16f;
    [SerializeField, Min(0f)] float recoverSeconds = 0.18f;
    [SerializeField, Min(0f)] float lungePixels = 90f;
    [SerializeField, Min(0.01f)] float servantStrikeSeconds = 0.6f;
    [SerializeField, Min(0f)] float servantHitAt = 0.3f;
    [SerializeField, Min(0.01f)] float stealSeconds = 0.7f;
    [SerializeField, Min(0.01f)] float doomSeconds = 1f;
    [SerializeField, Min(0.01f)] float veilSeconds = 0.5f;
    [SerializeField, Min(0f)] float hitFlashSeconds = 0.18f;
    [SerializeField, Min(0f)] float shakePixels = 5f;
    [SerializeField, Min(0.01f)] float deathFadeSeconds = 0.35f;

    Texture2D hero, heroAttack, heroHurt, servant;
    GameFlow flow;
    DuelBeatPlayer beats;
    float duelInStart = -1f;

    void Awake()
    {
        flow = GetComponent<GameFlow>();
        beats = new DuelBeatPlayer(flow);
    }

    void OnEnable()
    {
        if (!flow) flow = GetComponent<GameFlow>();
        beats ??= new DuelBeatPlayer(flow);
        flow.AnimateDuelBeats = true;
    }

    void OnDisable() => flow.AnimateDuelBeats = false;

    void Update()
    {
        if (flow.State != GameState.Duel || flow.Duel == null)
        {
            duelInStart = -1f;
            beats.Reset();
            return;
        }

        if (duelInStart < 0f) duelInStart = Time.unscaledTime;
        LoadArt();
        beats.Tick(Timing, OnBeatStart, OnBeatHit);
    }

    void LoadArt()
    {
        hero ??= OnGuiArt.Strip("Character_idle/0_east");
        heroAttack ??= OnGuiArt.Strip("chr_player_attack1_e");
        heroHurt ??= OnGuiArt.Strip("chr_player_hurt_e");
        servant ??= OnGuiArt.Strip("boss_branching_idle_w");
    }

    (float duration, float hitAt) Timing(DuelBeat beat) => beat.Kind switch
    {
        DuelBeatKind.HeroAttack => (OnGuiArt.FrameCount(heroAttack) / heroAttackFps + recoverSeconds, heroHitFrame / heroAttackFps),
        DuelBeatKind.HeroVeil => (veilSeconds, veilSeconds * 0.5f),
        DuelBeatKind.EnemySteal => (stealSeconds, stealSeconds * 0.5f),
        DuelBeatKind.EnemyDoom => (doomSeconds, doomSeconds * 0.5f),
        _ => (servantStrikeSeconds, servantHitAt)
    };

    static void OnBeatStart(DuelBeat beat)
    {
        if (beat.Kind == DuelBeatKind.HeroAttack) SoundPlayer.Play("sfx_sword_swing");
    }

    static void OnBeatHit(DuelBeat beat)
    {
        switch (beat.Kind)
        {
            case DuelBeatKind.HeroAttack:
                SoundPlayer.Play("sfx_sword_hit");
                SoundPlayer.Play("sfx_enemy_hurt");
                break;
            case DuelBeatKind.EnemyAttack:
                SoundPlayer.Play("sfx_player_hurt");
                break;
            case DuelBeatKind.EnemyBlocked:
                SoundPlayer.Play("sfx_sword_hit");
                break;
            case DuelBeatKind.EnemyDoom:
                SoundPlayer.Play("sfx_player_death");
                break;
        }
    }

    // 맞는 순간부터 막대가 줄도록: 아직 재생 안 한 영웅 공격 피해를 체력에 더해 보여 준다
    int ShownHp(DuelTarget target)
    {
        var duel = flow.Duel;
        int hp = target == DuelTarget.Flowing ? duel.FlowingHp : duel.DryHp;
        int pending = flow.PendingHeroDamage(target);
        if (beats.Active && beats.HitDone && beats.Beat.Kind == DuelBeatKind.HeroAttack && beats.Beat.Actor == target)
            pending -= beats.Beat.Damage;
        return hp + pending;
    }

    void OnGUI()
    {
        OnGuiArt.UsePixelFont();
        if (flow.State != GameState.Duel || flow.Duel == null) return;
        var duel = flow.Duel;
        int previousDepth = GUI.depth;
        GUI.depth = -20;
        var full = new Rect(0, 0, Screen.width, Screen.height);
        float entry = duelInStart < 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - duelInStart) / duelInSeconds);
        DrawColor(full, new Color(0f, 0f, 0f, 0.85f * entry));

        using (var fit = new OnGuiArt.FitScope(LayoutWidth, LayoutHeight, flow.DuelViewportFill))
        {
            const float width = 760f;
            const float x = (LayoutWidth - width) / 2f;
            float y = (LayoutHeight - (StageHeight + 196f + 132f + 24f + LogLines * 20f)) / 2f;
            float half = (width - 12f) / 2f;

            GUI.Label(new Rect(x, y, width, 24),
                $"19시의 관문   |   남은 시간 {duel.Time.Minutes} / {duel.Time.Cap}분   |   진입 {GradeText(flow.Board.Grade)}   |   {duel.Round}턴");

            DrawStage(new Rect(x, y + 28, width, StageHeight), duel, entry);
            y += StageHeight;

            int flowingHp = ShownHp(DuelTarget.Flowing), dryHp = ShownHp(DuelTarget.Dry);
            DrawServant(new Rect(x, y + 32, half, 150), "흐르는 시종 (이성 — 플레이어만 공격)", flowingHp, duel.FlowingMaxHp,
                FlowingColor, $"달 {duel.Moon} / {duel.MoonMax}   (다 차면 즉사기)", duel.Moon / (float)duel.MoonMax, MoonColor);
            string lockText = duel.StealLock > 0 ? $"   ·   갈망이 채워짐: {duel.StealLock}턴 동안 플레이어만" : "";
            if (duel.DryJoined)
                DrawServant(new Rect(x + half + 12, y + 32, half, 150), "마른 시종 (갈망 — 물 많은 쪽을 노림)", dryHp, duel.DryMaxHp,
                    DryColor, $"빼앗은 물 {duel.DryWater}   ·   공격 {duel.DryAttackDamage}분{lockText}", 0f, MoonColor);
            else
                GUI.Box(new Rect(x + half + 12, y + 32, half, 150),
                    $"\n\n마른 시종이 물 냄새를 맡고 다가온다…\n{CombatBalance.Instance.servantDuel.dryJoinTurn}턴째에 참전");

            bool busy = flow.HasDuelBeats;
            float buttonsY = y + 196;
            DrawAttackRow(new Rect(x, buttonsY, width, 36), "기본 공격 (무료)", !busy, flow.DuelAttack);
            if (duel.HasSunStrike)
                DrawAttackRow(new Rect(x, buttonsY + 42, width, 36), $"태양 일격 ({duel.SunStrikeCost}분)", duel.CanSunStrike && !busy, flow.DuelSunStrike);
            if (duel.HasVeil)
            {
                GUI.enabled = duel.CanVeil && !busy;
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
        }

        // 입장 때 하얗게 번쩍였다가 풀리고, 달이 찬 즉사기는 붉게 번쩍인다
        if (entry < 1f) DrawColor(full, new Color(1f, 1f, 1f, 0.7f * (1f - entry)));
        if (beats.Active && beats.Beat.Kind == DuelBeatKind.EnemyDoom && beats.HitDone)
            DrawColor(full, new Color(0.8f, 0.1f, 0.1f, 0.5f * (1f - Mathf.Clamp01(beats.SinceHit / (doomSeconds * 0.5f)))));
        GUI.depth = previousDepth;
    }

    // 주인공(왼쪽, 동쪽을 봄)과 두 시종(오른쪽, 서쪽을 봄). 쓰러진 시종은 그리지 않는다
    void DrawStage(Rect stage, ServantDuel duel, float entry)
    {
        LoadArt();
        DrawColor(new Rect(stage.x, stage.yMax - 36, stage.width, 36), new Color(0.16f, 0.17f, 0.21f));
        float groundY = stage.yMax - 22;
        float now = Time.unscaledTime;
        int idleFrame = Mathf.FloorToInt(now * IdleFps);
        float slide = (1f - entry) * (1f - entry);

        Texture2D heroTex = hero;
        int heroFrame = idleFrame, heroFoot = HeroFootY;
        float heroDx = -slide * slideInPixels;
        Color heroTint = Color.white;
        float flowingDx = slide * slideInPixels, dryDx = slide * slideInPixels;
        Color flowingTint = WaterTint, dryTint = DryTint;
        float flowingShake = 0f, dryShake = 0f;

        if (beats.Active)
        {
            var beat = beats.Beat;
            float t = beats.Elapsed;
            float lunge = Mathf.Sin(Mathf.PI * beats.Progress) * lungePixels;
            bool flashing = beats.HitDone && beats.SinceHit < hitFlashSeconds;
            float shake = flashing ? Mathf.Sin(now * 90f) * shakePixels * (1f - beats.SinceHit / hitFlashSeconds) : 0f;
            switch (beat.Kind)
            {
                case DuelBeatKind.HeroAttack:
                    heroTex = heroAttack;
                    heroFoot = HeroActionFootY;
                    heroFrame = Mathf.Min(OnGuiArt.FrameCount(heroAttack) - 1, Mathf.FloorToInt(t * heroAttackFps));
                    // 맞는 시종 쪽으로 더 멀리 나간다
                    heroDx += lunge * (beat.Actor == DuelTarget.Flowing ? 1.5f : 2.2f);
                    if (flashing)
                    {
                        if (beat.Actor == DuelTarget.Flowing) { flowingTint = HitTint; flowingShake = shake; }
                        else { dryTint = HitTint; dryShake = shake; }
                    }
                    break;
                case DuelBeatKind.HeroVeil:
                    heroTint = Color.Lerp(Color.white, VeilTint, Mathf.Sin(Mathf.PI * beats.Progress));
                    break;
                case DuelBeatKind.EnemySteal:
                    // 마른 시종이 흐르는 시종 쪽으로 다가가 물을 빼앗는다
                    dryDx -= Mathf.Sin(Mathf.PI * beats.Progress) * (stage.width * (DryX - FlowingX) - 40f);
                    if (beats.HitDone) flowingTint = Color.Lerp(flowingTint, Color.white, 0.5f);
                    break;
                default:
                    float strike = lunge * (beat.Actor == DuelTarget.Flowing ? 2.4f : 3.6f);
                    if (beat.Actor == DuelTarget.Flowing) flowingDx -= strike;
                    else dryDx -= strike;
                    if (beats.HitDone && beat.Kind != DuelBeatKind.EnemyBlocked)
                    {
                        heroTex = heroHurt;
                        heroFoot = HeroActionFootY;
                        heroFrame = Mathf.Min(OnGuiArt.FrameCount(heroHurt) - 1, Mathf.FloorToInt(beats.SinceHit * hurtFps));
                        if (flashing) heroTint = HitTint;
                    }
                    else if (flashing) heroTint = VeilTint;
                    break;
            }
        }

        if (heroTex)
            OnGuiArt.DrawTinted(OnGuiArt.FeetRect(heroTex, new Vector2(stage.x + stage.width * HeroX + heroDx, groundY), heroScale, heroFoot),
                heroTex, heroFrame, heroTint);
        if (!servant) return;
        DrawServantSprite(DuelTarget.Flowing, stage, groundY, idleFrame, flowingDx + flowingShake, flowingTint);
        if (duel.DryJoined) DrawServantSprite(DuelTarget.Dry, stage, groundY, idleFrame + 3, dryDx + dryShake, dryTint);
    }

    // 마지막 일격을 맞은 시종은 번쩍인 뒤 서서히 사라진다
    void DrawServantSprite(DuelTarget target, Rect stage, float groundY, int frame, float dx, Color tint)
    {
        int shown = ShownHp(target);
        bool dying = shown <= 0 && beats.Active && beats.HitDone && beats.Beat.Kind == DuelBeatKind.HeroAttack && beats.Beat.Actor == target;
        if (shown <= 0 && !dying) return;
        if (dying) tint.a = 1f - Mathf.Clamp01(beats.SinceHit / deathFadeSeconds);
        float cx = stage.x + stage.width * (target == DuelTarget.Flowing ? FlowingX : DryX) + dx;
        OnGuiArt.DrawTinted(OnGuiArt.FeetRect(servant, new Vector2(cx, groundY), servantScale, ServantFootY), servant, frame, tint);
    }

    void DrawAttackRow(Rect row, string label, bool enabled, System.Action<DuelTarget> act)
    {
        var duel = flow.Duel;
        float half = (row.width - 12f) / 2f;
        GUI.enabled = enabled && duel.CanTarget(DuelTarget.Flowing);
        if (GUI.Button(new Rect(row.x, row.y, half, row.height), $"{label} → 흐르는 시종")) act(DuelTarget.Flowing);
        GUI.enabled = enabled && duel.CanTarget(DuelTarget.Dry);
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
