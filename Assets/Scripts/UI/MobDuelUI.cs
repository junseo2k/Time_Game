using UnityEngine;

// 전투 칸 일반몹 턴제 임시 화면 (OnGUI). 어두워짐 → 칼 맞댐 줌인 → 양쪽에서 들어와 마주 서는 진입 연출,
// 행동마다 공격·피격 박자(DuelBeat)를 하나씩 재생한 뒤 승패를 처리한다
[RequireComponent(typeof(GameFlow))]
public sealed class MobDuelUI : MonoBehaviour
{
    const string ClashFx = "fx_sword_clash";
    const int LogLines = 5;
    const int HeroFootY = 55;
    const int HeroAttackFootY = 95; // 공격 시트만 셀이 144px
    const float HeroX = 0.3f, MobX = 0.7f;
    const int MobFootY = 44;
    const int MobSlashFootY = 48; // 베기 시트는 셀이 56px
    static readonly Color MobColor = new(0.88f, 0.42f, 0.32f);
    static readonly Color HitTint = new(1f, 0.55f, 0.5f);
    static readonly Color VeilTint = new(0.55f, 0.9f, 1f);

    [SerializeField, Min(1)] int clashScale = 4;
    [SerializeField, Min(1)] int heroScale = 3;
    [SerializeField, Min(1)] int mobScale = 4;
    [SerializeField, Min(1f)] float idleFps = 8f;

    [Header("진입 연출 (합쳐서 2초 안쪽)")]
    [SerializeField, Min(0f)] float introDimSeconds = 0.25f;
    [SerializeField, Min(1f)] float introZoom = 1.8f;
    [SerializeField, Min(0f)] float introFlashSeconds = 0.2f;
    [SerializeField, Min(0.01f)] float duelInSeconds = 0.4f;
    [SerializeField, Min(0f)] float slideInPixels = 140f;

    [Header("행동 연출")]
    [SerializeField, Min(1f)] float heroAttackFps = 16f;
    [SerializeField, Min(0)] int heroHitFrame = 4;
    [SerializeField, Min(1f)] float enemyAttackFps = 12f;
    [SerializeField, Min(0)] int enemyHitFrame = 4;
    [SerializeField, Min(1f)] float hurtFps = 16f;
    [SerializeField, Min(0f)] float strikeGap = 100f; // 때릴 때 두 발 사이 거리
    [SerializeField, Min(0f)] float recoverSeconds = 0.18f;
    [SerializeField, Min(0f)] float hitFlashSeconds = 0.18f;
    [SerializeField, Min(0f)] float shakePixels = 5f;
    [SerializeField, Min(0.01f)] float veilSeconds = 0.5f;
    [SerializeField, Min(0.01f)] float deathFadeSeconds = 0.35f;

    GameFlow flow;
    DuelBeatPlayer beats;
    Sprite[] clash;
    float clashFps = 12f;
    float introStart = -1f;
    float duelInStart = -1f;
    Texture2D hero, heroAttack, heroHurt, mob, mobSlash;

    float ClashSeconds => clash != null && clash.Length > 0 ? clash.Length / clashFps : 0f;
    float IntroSeconds => introDimSeconds + ClashSeconds;

    void Awake()
    {
        flow = GetComponent<GameFlow>();
        beats = new DuelBeatPlayer(flow);
    }

    void OnEnable()
    {
        if (!flow) flow = GetComponent<GameFlow>();
        beats ??= new DuelBeatPlayer(flow);
        flow.MobIntroPresentationRequested += StartIntro;
        flow.AnimateDuelBeats = true;
    }

    void OnDisable()
    {
        flow.MobIntroPresentationRequested -= StartIntro;
        flow.AnimateDuelBeats = false;
    }

    void StartIntro()
    {
        clash ??= FxPlayer.Sheet(ClashFx, out clashFps);
        introStart = Time.unscaledTime;
        beats.Reset();
        if (clash.Length == 0) Finish();
    }

    void Update()
    {
        if (flow.State == GameState.MobIntro && introStart >= 0f)
        {
            if (Time.unscaledTime - introStart >= IntroSeconds) Finish();
            return;
        }

        if (flow.State != GameState.MobDuel)
        {
            duelInStart = -1f;
            beats.Reset();
            return;
        }

        if (duelInStart < 0f) duelInStart = Time.unscaledTime;
        LoadArt();
        beats.Tick(Timing, OnBeatStart, OnBeatHit);
    }

    void Finish()
    {
        introStart = -1f;
        flow.CompleteMobIntro();
    }

    void LoadArt()
    {
        hero ??= OnGuiArt.Strip("Character_idle/0_east");
        heroAttack ??= OnGuiArt.Strip("chr_player_attack1_e");
        heroHurt ??= OnGuiArt.Strip("chr_player_hurt_e");
        mob ??= OnGuiArt.Strip("enemy_sentinel_idle_w");
        mobSlash ??= OnGuiArt.Strip("enemy_sentinel_slash_w");
    }

    (float duration, float hitAt) Timing(DuelBeat beat) => beat.Kind switch
    {
        DuelBeatKind.HeroAttack => (OnGuiArt.FrameCount(heroAttack) / heroAttackFps + recoverSeconds, heroHitFrame / heroAttackFps),
        DuelBeatKind.HeroVeil => (veilSeconds, veilSeconds * 0.5f),
        _ => (OnGuiArt.FrameCount(mobSlash) / enemyAttackFps + recoverSeconds, enemyHitFrame / enemyAttackFps)
    };

    static void OnBeatStart(DuelBeat beat)
    {
        if (beat.Kind is DuelBeatKind.HeroAttack or DuelBeatKind.EnemyAttack or DuelBeatKind.EnemyBlocked)
            SoundPlayer.Play("sfx_sword_swing");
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
        }
    }

    const float LayoutWidth = 800f, LayoutHeight = 580f;

    void OnGUI()
    {
        OnGuiArt.UsePixelFont();
        if (flow.State != GameState.MobIntro && flow.State != GameState.MobDuel) return;
        int previousDepth = GUI.depth;
        GUI.depth = -20;
        var full = new Rect(0, 0, Screen.width, Screen.height);
        OnGuiArt.DrawColor(full, new Color(0f, 0f, 0f, 0.9f * DimAmount()));
        using (new OnGuiArt.FitScope(LayoutWidth, LayoutHeight, flow.MobViewportFill))
        {
            if (flow.State == GameState.MobIntro) DrawIntro();
            else if (flow.Mob != null) DrawDuel(flow.Mob);
        }

        float flash = FlashAmount();
        if (flash > 0f) OnGuiArt.DrawColor(full, new Color(1f, 1f, 1f, 0.85f * flash));
        GUI.depth = previousDepth;
    }

    // 판 화면이 갑자기 가려지지 않게 진입 처음엔 서서히 어두워진다
    float DimAmount()
    {
        if (flow.State != GameState.MobIntro || introStart < 0f || introDimSeconds <= 0f) return 1f;
        return Mathf.Clamp01((Time.unscaledTime - introStart) / introDimSeconds);
    }

    // 줌인 끝에서 하얗게 번쩍였다가 결전 화면으로 풀린다
    float FlashAmount()
    {
        if (flow.State == GameState.MobIntro && introStart >= 0f && introFlashSeconds > 0f)
            return Mathf.Clamp01((Time.unscaledTime - introStart - (IntroSeconds - introFlashSeconds)) / introFlashSeconds);
        if (flow.State == GameState.MobDuel && duelInStart >= 0f)
            return 1f - Mathf.Clamp01((Time.unscaledTime - duelInStart) / duelInSeconds);
        return 0f;
    }

    void DrawIntro()
    {
        if (clash == null || clash.Length == 0 || introStart < 0f) return;
        float t = Time.unscaledTime - introStart - introDimSeconds;
        if (t < 0f) return;
        int frame = Mathf.Min(clash.Length - 1, Mathf.FloorToInt(t * clashFps));
        float k = Mathf.Clamp01(t / ClashSeconds);
        var sprite = clash[frame];
        var r = sprite.textureRect;
        var tex = sprite.texture;
        var size = new Vector2(r.width, r.height) * (clashScale * Mathf.Lerp(1f, introZoom, k * k));
        var rect = new Rect((LayoutWidth - size.x) / 2f, (LayoutHeight - size.y) / 2f, size.x, size.y);
        GUI.DrawTextureWithTexCoords(rect, tex, new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height));
    }

    int ShownHp(MobDuel duel)
    {
        int pending = flow.PendingHeroDamage(DuelTarget.Flowing);
        if (beats.Active && beats.HitDone && beats.Beat.Kind == DuelBeatKind.HeroAttack) pending -= beats.Beat.Damage;
        return duel.Hp + pending;
    }

    void DrawDuel(MobDuel duel)
    {
        LoadArt();

        const float width = 760f;
        const float x = (LayoutWidth - width) / 2f;
        int skillCount = (duel.HasSunStrike ? 1 : 0) + (duel.HasVeil ? 1 : 0);
        float contentHeight = 272f + 42f * (1 + skillCount) + 6f + 24f + LogLines * 20f;
        float y = (LayoutHeight - contentHeight) / 2f;

        GUI.Label(new Rect(x, y, width, 24),
            $"전투   |   남은 시간 {duel.Time.Minutes} / {duel.Time.Cap}분   |   한 턴에 {duel.TurnCost}분   |   {duel.Turns}턴");

        // 무대: 바닥 띠 위에 주인공(동쪽을 봄)과 몹(서쪽을 봄)
        var stage = new Rect(x, y + 30, width, 230);
        OnGuiArt.DrawColor(new Rect(stage.x, stage.yMax - 40, stage.width, 40), new Color(0.16f, 0.17f, 0.21f));
        float groundY = stage.yMax - 26;
        DrawActors(duel, stage, groundY);

        // 몹 체력
        int shownHp = ShownHp(duel);
        var bar = new Rect(stage.x + width * 0.55f, stage.y + 6, width * 0.4f, 14);
        OnGuiArt.DrawColor(bar, new Color(0.15f, 0.15f, 0.18f));
        OnGuiArt.DrawColor(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(shownHp / (float)duel.MaxHp), bar.height), MobColor);
        GUI.Label(new Rect(bar.x, bar.yMax + 2, bar.width, 20),
            shownHp > 0 ? $"밤의 파수꾼  체력 {shownHp} / {duel.MaxHp}  ·  공격 {duel.Damage}분" : "쓰러짐");

        // 마지막에 던진 막대기
        OnGuiArt.DrawSticks(new Rect(stage.x + 8, stage.y + 6, 112, 64), duel.LastFaceMask);

        bool busy = flow.HasDuelBeats;
        float buttonsY = stage.yMax + 12;
        GUI.enabled = !busy;
        if (GUI.Button(new Rect(x, buttonsY, width, 36), "기본 공격 (막대기 던지기)")) flow.MobAttack();
        float row = buttonsY + 42;
        if (duel.HasSunStrike)
        {
            GUI.enabled = duel.CanSunStrike && !busy;
            if (GUI.Button(new Rect(x, row, width, 36), $"태양 일격 (+{duel.SunStrikeCost}분) — 피해 2배")) flow.MobSunStrike();
            GUI.enabled = true;
            row += 42;
        }
        if (duel.HasVeil)
        {
            GUI.enabled = duel.CanVeil && !busy;
            if (GUI.Button(new Rect(x, row, width, 36),
                    duel.VeilActive ? "빛의 장막 (펼쳐져 있음)" : $"빛의 장막 (+{duel.VeilCost}분) — 다음 피해를 막음"))
                flow.MobVeil();
            GUI.enabled = true;
            row += 42;
        }
        GUI.enabled = true;

        float logY = row + 6;
        GUI.Box(new Rect(x, logY, width, 24 + LogLines * 20), "기록");
        var log = duel.Log;
        int first = Mathf.Max(0, log.Count - LogLines);
        for (int i = first; i < log.Count; i++)
            GUI.Label(new Rect(x + 10, logY + 22 + (i - first) * 20, width - 20, 20), log[i]);
    }

    void DrawActors(MobDuel duel, Rect stage, float groundY)
    {
        float now = Time.unscaledTime;
        int idleFrame = Mathf.FloorToInt(now * idleFps);
        // 진입 직후엔 양쪽 바깥에서 들어와 제자리에 선다
        float slide = duelInStart < 0f ? 1f : 1f - Mathf.Clamp01((now - duelInStart) / duelInSeconds);
        slide *= slide;

        Texture2D heroTex = hero, mobTex = mob;
        int heroFrame = idleFrame, mobFrame = idleFrame;
        int heroFoot = HeroFootY, mobFoot = MobFootY;
        float heroDx = -slide * slideInPixels, mobDx = slide * slideInPixels;
        Color heroTint = Color.white, mobTint = Color.white;
        Vector2 mobShake = Vector2.zero, heroShake = Vector2.zero;

        if (beats.Active)
        {
            float t = beats.Elapsed;
            float reach = beats.Approach * Mathf.Max(0f, stage.width * (MobX - HeroX) - strikeGap);
            bool flashing = beats.HitDone && beats.SinceHit < hitFlashSeconds;
            float shake = flashing ? Mathf.Sin(now * 90f) * shakePixels * (1f - beats.SinceHit / hitFlashSeconds) : 0f;
            switch (beats.Beat.Kind)
            {
                case DuelBeatKind.HeroAttack:
                    heroTex = heroAttack;
                    heroFoot = HeroAttackFootY;
                    heroFrame = Mathf.Min(OnGuiArt.FrameCount(heroAttack) - 1, Mathf.FloorToInt(t * heroAttackFps));
                    heroDx += reach;
                    if (flashing) { mobTint = HitTint; mobShake = new Vector2(shake, 0f); }
                    break;
                case DuelBeatKind.HeroVeil:
                    heroTint = Color.Lerp(Color.white, VeilTint, Mathf.Sin(Mathf.PI * beats.Progress));
                    break;
                default:
                    mobTex = mobSlash;
                    mobFoot = MobSlashFootY;
                    mobFrame = Mathf.Min(OnGuiArt.FrameCount(mobSlash) - 1, Mathf.FloorToInt(t * enemyAttackFps));
                    mobDx -= reach;
                    if (beats.HitDone && beats.Beat.Kind == DuelBeatKind.EnemyAttack)
                    {
                        heroTex = heroHurt;
                        heroFoot = HeroFootY;
                        heroFrame = Mathf.Min(OnGuiArt.FrameCount(heroHurt) - 1, Mathf.FloorToInt(beats.SinceHit * hurtFps));
                        if (flashing) { heroTint = HitTint; heroShake = new Vector2(shake, 0f); }
                    }
                    else if (flashing && beats.Beat.Kind == DuelBeatKind.EnemyBlocked) heroTint = VeilTint;
                    break;
            }
        }

        if (heroTex)
            OnGuiArt.DrawTinted(OnGuiArt.FeetRect(heroTex, new Vector2(stage.x + stage.width * HeroX + heroDx + heroShake.x, groundY), heroScale, heroFoot),
                heroTex, heroFrame, heroTint);

        // 마지막 일격을 맞은 몹은 번쩍인 뒤 서서히 사라진다
        int shownHp = ShownHp(duel);
        bool dying = shownHp <= 0 && beats.Active && beats.HitDone && beats.Beat.Kind == DuelBeatKind.HeroAttack;
        if (mobTex && (shownHp > 0 || dying))
        {
            if (dying) mobTint.a = 1f - Mathf.Clamp01(beats.SinceHit / deathFadeSeconds);
            OnGuiArt.DrawTinted(OnGuiArt.FeetRect(mobTex, new Vector2(stage.x + stage.width * MobX + mobDx + mobShake.x, groundY), mobScale, mobFoot),
                mobTex, mobFrame, mobTint);
        }
    }
}
