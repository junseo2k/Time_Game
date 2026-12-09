using UnityEngine;

// 전투 칸 일반몹 턴제 임시 화면 (OnGUI). 칼 맞댐 진입 연출 → 주인공(왼쪽)과 몹(오른쪽)이 마주 보는 전투
[RequireComponent(typeof(GameFlow))]
public sealed class MobDuelUI : MonoBehaviour
{
    const string ClashFx = "fx_sword_clash";
    const int LogLines = 5;
    const int HeroFootY = 55;
    const int MobFootY = 44;
    static readonly Color MobColor = new(0.88f, 0.42f, 0.32f);

    [SerializeField, Min(1)] int clashScale = 4;
    [SerializeField, Min(1)] int heroScale = 3;
    [SerializeField, Min(1)] int mobScale = 4;
    [SerializeField, Min(1f)] float idleFps = 8f;

    GameFlow flow;
    Sprite[] clash;
    float clashFps = 12f;
    float introStart = -1f;
    Texture2D hero, mob;

    void Awake() => flow = GetComponent<GameFlow>();

    void OnEnable()
    {
        if (!flow) flow = GetComponent<GameFlow>();
        flow.MobIntroPresentationRequested += StartIntro;
    }

    void OnDisable() => flow.MobIntroPresentationRequested -= StartIntro;

    void StartIntro()
    {
        clash ??= FxPlayer.Sheet(ClashFx, out clashFps);
        introStart = Time.unscaledTime;
        if (clash.Length == 0) Finish();
    }

    void Update()
    {
        if (flow.State != GameState.MobIntro || introStart < 0f) return;
        if (Time.unscaledTime - introStart >= clash.Length / clashFps) Finish();
    }

    void Finish()
    {
        introStart = -1f;
        flow.CompleteMobIntro();
    }

    void OnGUI()
    {
        OnGuiArt.UsePixelFont();
        if (flow.State != GameState.MobIntro && flow.State != GameState.MobDuel) return;
        int previousDepth = GUI.depth;
        GUI.depth = -20;
        OnGuiArt.DrawColor(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.9f));
        if (flow.State == GameState.MobIntro) DrawIntro();
        else if (flow.Mob != null) DrawDuel(flow.Mob);
        GUI.depth = previousDepth;
    }

    void DrawIntro()
    {
        if (clash == null || clash.Length == 0 || introStart < 0f) return;
        int frame = Mathf.Min(clash.Length - 1, Mathf.FloorToInt((Time.unscaledTime - introStart) * clashFps));
        var sprite = clash[frame];
        var r = sprite.textureRect;
        var tex = sprite.texture;
        var size = new Vector2(r.width, r.height) * clashScale;
        var rect = new Rect((Screen.width - size.x) / 2f, (Screen.height - size.y) / 2f, size.x, size.y);
        GUI.DrawTextureWithTexCoords(rect, tex, new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height));
    }

    void DrawDuel(MobDuel duel)
    {
        hero ??= OnGuiArt.Strip("Character_idle/0_east");
        mob ??= OnGuiArt.Strip("enemy_sentinel_idle_w");

        float width = Mathf.Min(760f, Screen.width - 24f);
        float x = (Screen.width - width) / 2f;
        float y = Mathf.Max(12f, (Screen.height - 600f) / 2f);

        GUI.Label(new Rect(x, y, width, 24),
            $"전투   |   남은 시간 {duel.Time.Minutes} / {duel.Time.Cap}분   |   한 턴에 {duel.TurnCost}분   |   {duel.Turns}턴");

        // 무대: 바닥 띠 위에 주인공(동쪽을 봄)과 몹(서쪽을 봄)
        var stage = new Rect(x, y + 30, width, 230);
        OnGuiArt.DrawColor(new Rect(stage.x, stage.yMax - 40, stage.width, 40), new Color(0.16f, 0.17f, 0.21f));
        float groundY = stage.yMax - 26;
        int frame = Mathf.FloorToInt(Time.unscaledTime * idleFps);
        if (hero) OnGuiArt.DrawFrame(OnGuiArt.FeetRect(hero, new Vector2(stage.x + width * 0.3f, groundY), heroScale, HeroFootY), hero, frame);
        if (mob && duel.Hp > 0)
            OnGuiArt.DrawFrame(OnGuiArt.FeetRect(mob, new Vector2(stage.x + width * 0.7f, groundY), mobScale, MobFootY), mob, frame);

        // 몹 체력
        var bar = new Rect(stage.x + width * 0.55f, stage.y + 6, width * 0.4f, 14);
        OnGuiArt.DrawColor(bar, new Color(0.15f, 0.15f, 0.18f));
        OnGuiArt.DrawColor(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(duel.Hp / (float)duel.MaxHp), bar.height), MobColor);
        GUI.Label(new Rect(bar.x, bar.yMax + 2, bar.width, 20),
            duel.Hp > 0 ? $"밤의 파수꾼  체력 {duel.Hp} / {duel.MaxHp}  ·  공격 {duel.Damage}분" : "쓰러짐");

        // 마지막에 던진 막대기
        OnGuiArt.DrawSticks(new Rect(stage.x + 8, stage.y + 6, 112, 64), duel.LastFaceMask);

        float buttonsY = stage.yMax + 12;
        if (GUI.Button(new Rect(x, buttonsY, width, 36), "기본 공격 (막대기 던지기)")) flow.MobAttack();
        float row = buttonsY + 42;
        if (duel.HasSunStrike)
        {
            GUI.enabled = duel.CanSunStrike;
            if (GUI.Button(new Rect(x, row, width, 36), $"태양 일격 (+{duel.SunStrikeCost}분) — 피해 2배")) flow.MobSunStrike();
            GUI.enabled = true;
            row += 42;
        }
        if (duel.HasVeil)
        {
            GUI.enabled = duel.CanVeil;
            if (GUI.Button(new Rect(x, row, width, 36),
                    duel.VeilActive ? "빛의 장막 (펼쳐져 있음)" : $"빛의 장막 (+{duel.VeilCost}분) — 다음 피해를 막음"))
                flow.MobVeil();
            GUI.enabled = true;
            row += 42;
        }

        float logY = row + 6;
        GUI.Box(new Rect(x, logY, width, 24 + LogLines * 20), "기록");
        var log = duel.Log;
        int first = Mathf.Max(0, log.Count - LogLines);
        for (int i = first; i < log.Count; i++)
            GUI.Label(new Rect(x + 10, logY + 22 + (i - first) * 20, width - 20, 20), log[i]);
    }
}
