using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The board and the practice range use the same movement, attack timing and hit feedback.
public sealed class ActionEncounter : MonoBehaviour
{
    const float AttackFps = 16f;
    static readonly int[] ContactFrames = { 3, 2, 1 };
    const float ComboWindow = 0.35f;
    const float Reach = 52f;
    const float WalkSpeed = 175f;
    static readonly Rect Arena = new(38, 70, 724, 320);
    static readonly Color Water = new(0.36f, 0.8f, 1f);
    static readonly Color Dry = new(1f, 0.64f, 0.32f);

    sealed class Enemy
    {
        public Vector2 position;
        public Vector2 aim;
        public int hp, maxHp, damage;
        public float cooldown, warning, hurt, strike;
        public bool servant, dry, secondBranch;
        public string sprite;
    }

    Vector2 hero, facing, contact;
    bool moving;
    float heroHurt;
    GameObject[] suspendedRoots;
    Enemy primary, echo;
    TimeWallet time;
    Action<bool> completed;
    AudioSource audioSource;
    float attack, dodge, freeze, impact, elapsed;
    bool contactChecked, practice, boss, finished;
    bool sunStrike, veil, guarded, empowered, feedback = true;
    int reduction;
    string result;
    int hits, misses, comboStep;
    float comboExpires;
    bool queuedAttack;
    int ContactFrame => ContactFrames[comboStep];
    Texture2D attackArt;
    float AttackDuration => Mathf.Max((ContactFrame + 1) / AttackFps, OnGuiArt.FrameCount(attackArt) / AttackFps);

    public static ActionEncounter Open(bool boss, TimeWallet time, Action<bool> completed,
        bool sunStrike = false, bool veil = false, int reduction = 0, bool penalty = false)
    {
        var encounter = new GameObject(boss ? "19시 실시간 결전" : "잡몹 실시간 전투").AddComponent<ActionEncounter>();
        encounter.boss = boss;
        encounter.practice = completed == null;
        encounter.time = time;
        encounter.completed = completed;
        encounter.sunStrike = sunStrike;
        encounter.veil = veil;
        encounter.reduction = reduction;
        encounter.audioSource = encounter.gameObject.AddComponent<AudioSource>();
        encounter.ResetPositions(Reach - 1f);
        if (penalty) encounter.primary.cooldown = 0f;
        return encounter;
    }

    public void IsolatePractice(GameObject[] roots)
    {
        suspendedRoots = roots;
        foreach (var root in roots) if (root) root.SetActive(false);
        gameObject.AddComponent<AudioListener>();
    }

    void OnDestroy()
    {
        if (suspendedRoots == null) return;
        foreach (var root in suspendedRoots) if (root) root.SetActive(true);
    }

    void ResetPositions(float practiceDistance)
    {
        var balance = CombatBalance.Instance;
        hero = new Vector2(practice ? 395f - practiceDistance : 230f, 230f);
        facing = Vector2.right;
        primary = boss
            ? Spawn(new Vector2(550, 230), balance.servantDuel.flowingHp, balance.servantDuel.flowingDamage, true, false)
            : Spawn(new Vector2(395, 230), practice ? int.MaxValue : balance.mobDuel.hp, balance.mobDuel.damage, false, false);
        echo = null;
        attack = -1f;
        dodge = freeze = impact = elapsed = heroHurt = 0f;
        moving = queuedAttack = false;
        comboExpires = -1f;
        comboStep = 0;
        contactChecked = guarded = false;
    }

    static Enemy Spawn(Vector2 position, int hp, int damage, bool servant, bool dry) => new()
    {
        position = position, hp = hp, maxHp = hp, damage = damage, servant = servant, dry = dry,
        sprite = servant ? "boss_branching_idle_w" : "enemy_sentinel_idle_w",
        cooldown = 0.6f
    };

    void Update()
    {
        var keys = Keyboard.current;
        if (finished || keys == null || TimeControl.IsStopped) return;
        if (practice)
        {
            if (keys.digit1Key.wasPressedThisFrame) ResetPositions(Reach - 1f);
            if (keys.digit2Key.wasPressedThisFrame) ResetPositions(Reach + 30f);
            if (keys.digit3Key.wasPressedThisFrame) feedback = !feedback;
            if (keys.digit4Key.wasPressedThisFrame) ResetPositions(24f);
            if (keys.f8Key.wasPressedThisFrame) { Close(); return; }
        }

        if (!practice && time.Minutes <= 0) { Finish(false); return; }
        float dt = Time.deltaTime;
        if (freeze > 0f)
        {
            freeze = Mathf.Max(0f, freeze - dt);
            return;
        }

        impact = Mathf.Max(0f, impact - dt);
        elapsed += dt;
        heroHurt = Mathf.Max(0f, heroHurt - dt);
        var move = new Vector2(
            Axis(keys.dKey.isPressed || keys.rightArrowKey.isPressed, keys.aKey.isPressed || keys.leftArrowKey.isPressed),
            Axis(keys.sKey.isPressed || keys.downArrowKey.isPressed, keys.wKey.isPressed || keys.upArrowKey.isPressed)).normalized;

        bool attackPressed = keys.jKey.wasPressedThisFrame ||
            Mouse.current?.leftButton.wasPressedThisFrame == true;
        if (!practice && attackPressed && attack >= 0f && attack >= AttackDuration - 0.10f)
            queuedAttack = true;
        moving = attack < 0f && move != Vector2.zero;
        if (attack < 0f)
        {
            if (dodge <= 0f && move != Vector2.zero) facing = move;
            if (dodge <= 0f && keys.spaceKey.wasPressedThisFrame) dodge = 0.17f;
            if (dodge <= 0f)
            {
                if (attackPressed)
                    Swing(false);
                else if (sunStrike && keys.kKey.wasPressedThisFrame &&
                    time.Minutes > SkillCost && time.TrySpend(SkillCost))
                    Swing(true);
                else if (veil && !guarded && keys.lKey.wasPressedThisFrame &&
                    time.Minutes > VeilCost && time.TrySpend(VeilCost))
                    guarded = true;
            }
            if (attack < 0f)
                hero = Clamp(hero + (dodge > 0f ? facing * WalkSpeed * 2.8f : move * WalkSpeed) * dt);
        }

        dodge = Mathf.Max(0f, dodge - dt);
        if (attack >= 0f)
        {
            attack += dt;
            if (!contactChecked && attack >= ContactFrame / AttackFps)
            {
                contactChecked = true;
                CheckContact();
                if (finished || freeze > 0f) return;
            }
            if (attack >= AttackDuration + 0.09f)
            {
                attack = -1f;
                comboExpires = empowered ? -1f : elapsed + ComboWindow;
                if (queuedAttack) Swing(false);
            }
        }

        primary.hurt = Mathf.Max(0f, primary.hurt - dt);
        if (practice) return;
        if (boss && echo == null && (primary.hp <= primary.maxHp / 2 || elapsed >= 12f))
        {
            var stats = CombatBalance.Instance.servantDuel;
            echo = Spawn(new Vector2(590, 315), stats.dryHp, stats.dryDamage, true, true);
        }
        TickEnemy(primary, dt);
        if (!finished && echo != null)
        {
            echo.hurt = Mathf.Max(0f, echo.hurt - dt);
            TickEnemy(echo, dt);
        }
    }

    int SkillCost => boss ? CombatBalance.Instance.servantDuel.sunStrikeCost : CombatBalance.Instance.mobDuel.sunStrikeCost;
    int VeilCost => boss ? CombatBalance.Instance.servantDuel.veilCost : CombatBalance.Instance.mobDuel.veilCost;
    static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);
    static Vector2 Clamp(Vector2 p) => new(Mathf.Clamp(p.x, Arena.xMin + 22, Arena.xMax - 22),
        Mathf.Clamp(p.y, Arena.yMin + 28, Arena.yMax - 20));

    void Swing(bool powered)
    {
        comboStep = !practice && !powered && elapsed <= comboExpires
            ? (comboStep + 1) % ContactFrames.Length : 0;
        queuedAttack = false;
        attack = 0f;
        contactChecked = false;
        empowered = powered;
        attackArt = OnGuiArt.Strip("chr_player_attack" + (comboStep + 1) + "_" + Direction(facing));
        Play("sfx_sword_swing");
    }

    static string Direction(Vector2 vector) => Mathf.Abs(vector.x) >= Mathf.Abs(vector.y)
        ? (vector.x >= 0 ? "e" : "w") : (vector.y >= 0 ? "s" : "n");

    bool InReach(Enemy target)
    {
        if (target == null || target.hp <= 0) return false;
        Vector2 offset = target.position - hero;
        return offset.sqrMagnitude <= Reach * Reach &&
            (offset.sqrMagnitude < 1f || Vector2.Dot(facing, offset.normalized) >= 0.48f);
    }

    void CheckContact()
    {
        Enemy target = InReach(primary) ? primary : null;
        if (InReach(echo) && (target == null ||
            (hero - echo.position).sqrMagnitude < (hero - target.position).sqrMagnitude)) target = echo;
        if (target == null)
        {
            misses++;
            result = "헛스윙";
            return;
        }

        hits++;
        result = "명중";
        int damage = empowered ? (boss ? CombatBalance.Instance.servantDuel.sunStrikeMultiplier :
            CombatBalance.Instance.mobDuel.sunStrikeMultiplier) : comboStep == 2 ? 2 : 1;
        if (!practice) target.hp = Mathf.Max(0, target.hp - damage);
        if (feedback)
        {
            // Match the visual torso rather than the feet used by the melee range check.
            var incoming = (target.position - hero).normalized;
            if (incoming == Vector2.zero) incoming = facing;
            float torsoHeight = target.servant ? 29f : 25f;
            var torso = target.position - new Vector2(0f, torsoHeight);
            contact = torso - Vector2.Scale(incoming, new Vector2(11f, 7f));
            impact = 0.14f;
            target.hurt = 0.18f;
            freeze = comboStep == 2 ? 0.09f : 0.05f;
            Play("sfx_sword_hit");
        }
    }

    void TickEnemy(Enemy enemy, float dt)
    {
        if (enemy.hp <= 0)
        {
            if (primary.hp <= 0 && (!boss || echo != null && echo.hp <= 0) && impact <= 0f) Finish(true);
            return;
        }
        enemy.strike = Mathf.Max(0f, enemy.strike - dt);
        if (enemy.hurt > 0f) return;
        var offset = hero - enemy.position;
        if (enemy.warning > 0f)
        {
            enemy.warning -= dt;
            if (enemy.warning > 0f) return;
            enemy.strike = 0.28f;
            var aim = enemy.secondBranch ? Rotated(enemy.aim, 38f) : enemy.aim;
            float reach = enemy.servant ? 155f : 72f;
            if (dodge <= 0f && InStrike(offset, aim, reach))
            {
                if (guarded) guarded = false;
                else
                {
                    time.Lose(Mathf.Max(0, enemy.damage - (boss ? reduction : 0)));
                    heroHurt = 0.16f;
                    Play("sfx_player_hurt");
                }
                if (time.Minutes == 0) Finish(false);
            }
            if (enemy.servant) enemy.position = Clamp(enemy.position + aim * 62f);
            enemy.cooldown = enemy.servant ? 1.35f : 0.85f;
            return;
        }
        enemy.cooldown -= dt;
        float range = enemy.servant ? 124f : 58f;
        if (offset.sqrMagnitude > range * range)
            enemy.position = Clamp(enemy.position + offset.normalized * (enemy.servant ? 90f : 115f) * dt);
        else if (enemy.cooldown <= 0f)
        {
            var aim = offset.sqrMagnitude > 1f ? offset.normalized : Vector2.left;
            enemy.secondBranch = enemy.servant && UnityEngine.Random.value < 0.5f;
            enemy.aim = enemy.secondBranch ? Rotated(aim, -38f) : aim;
            enemy.warning = enemy.servant ? 0.83f : 0.54f;
        }
    }

    static bool InStrike(Vector2 offset, Vector2 direction, float length)
    {
        float along = Vector2.Dot(offset, direction);
        return along >= -10f && along <= length && (offset - direction * along).sqrMagnitude <= 27f * 27f;
    }

    static Vector2 Rotated(Vector2 direction, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians), cos = Mathf.Cos(radians);
        return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
    }

    void Play(string key)
    {
        if (!practice)
        {
            SoundPlayer.Play(key);
            return;
        }
        var clip = AssetLibrary.LoadClip(key);
        if (clip) audioSource.PlayOneShot(clip);
    }

    public void Finish(bool won)
    {
        if (finished) return;
        Close();
        completed?.Invoke(won);
    }

    void Close()
    {
        finished = true;
        if (Application.isPlaying) Destroy(gameObject);
        else DestroyImmediate(gameObject);
    }

    void OnGUI()
    {
        if (finished || primary == null) return;
        int oldDepth = GUI.depth;
        GUI.depth = -20;
        OnGuiArt.UsePixelFont();
        OnGuiArt.DrawColor(new Rect(0, 0, Screen.width, Screen.height), new Color(0.055f, 0.07f, 0.09f));
        using (new OnGuiArt.FitScope(800, 450, 1f))
        {
            OnGuiArt.DrawColor(Arena, new Color(0.12f, 0.18f, 0.21f));
            GUI.Label(new Rect(38, 20, 724, 30), practice ?
                "기본 1타 연습  |  명중 " + hits + "   헛스윙 " + misses :
                (boss ? "19시 시종" : CombatBalance.Instance.mobDuel.displayName) + "  |  남은 시간 " + time.Minutes + "분");
            DrawWarning(primary);
            DrawWarning(echo);
            DrawEnemy(primary);
            DrawEnemy(echo);
            DrawHero();
            if (impact > 0f) DrawImpact();
            if (practice)
            {
                GUI.Label(new Rect(38, 398, 724, 24), "J 공격   1 사거리 끝   4 밀착   2 헛스윙   3 연출 켜기/끄기   F8 닫기");
                GUI.Label(new Rect(38, 422, 724, 24), "피격 연출 " + (feedback ? "켜짐" : "꺼짐") + "   ·   마지막 공격 " + (result ?? "–"));
            }
            else GUI.Label(new Rect(38, 407, 724, 28), "WASD / 방향키 이동   J / 클릭 공격   Space 회피" +
                (sunStrike ? "   K 태양 일격" : "") + (veil ? "   L 장막" : ""));
        }
        GUI.depth = oldDepth;
    }

    void DrawHero()
    {
        var direction = Direction(facing);
        var art = attack >= 0f ? attackArt : dodge > 0f ? OnGuiArt.Strip("chr_player_dash_" + direction) :
            moving ? OnGuiArt.Strip("chr_player_run_" + direction) : OnGuiArt.Strip(IdleResource(facing));
        int frame = attack >= 0f ? Mathf.Min(OnGuiArt.FrameCount(art) - 1, (int)(attack * AttackFps)) :
            (int)(elapsed * 8f);
        bool useAttackSheet = attack >= 0f && art;
        if (!art) art = OnGuiArt.Strip("Character_idle/0_east");

        // 공격 시트는 검 궤적을 담도록 여백이 넓다. 같은 픽셀 배율과 발 위치를 유지한다.
        const float scale = 104f / 64f;
        const int idleFootY = 55;
        int footY = useAttackSheet ? (direction == "n" || direction == "w" ? 94 : 95) : idleFootY;
        var feet = hero + new Vector2(0f, idleFootY * scale - 71f);
        var rect = OnGuiArt.FeetRect(art, feet, scale, footY);
        TintFrame(rect, art, frame, heroHurt > 0f ? Dry : dodge > 0f || guarded ? Water : Color.white);
    }

    static string IdleResource(Vector2 direction) => Direction(direction) switch
    {
        "w" => "Character_idle/0_west",
        "s" => "Character_idle/0_south",
        "n" => "Character_idle/0_north",
        _ => "Character_idle/0_east"
    };

    void DrawEnemy(Enemy enemy)
    {
        if (enemy == null || enemy.hp <= 0 && enemy.hurt <= 0f) return;
        var color = enemy.hurt > 0f && ((int)(enemy.hurt * 40f) % 2 == 0)
            ? new Color(1f, 0.51f, 0.37f) : enemy.dry ? Dry : Color.white;
        var shift = enemy.hurt > 0f ? (enemy.position - hero).normalized * (enemy.hurt * 54f) : Vector2.zero;
        var p = enemy.position + shift;
        var art = enemy.strike > 0f
            ? OnGuiArt.Strip(enemy.servant ? "boss_branching_tap_s" : "enemy_sentinel_slash_w")
            : OnGuiArt.Strip(enemy.sprite);
        var rect = new Rect(p.x - 54f, p.y - 72f, 108f, 108f);
        if (art) TintFrame(rect, art, enemy.strike > 0f
            ? Mathf.Min(OnGuiArt.FrameCount(art) - 1, (int)((0.28f - enemy.strike) * 24f))
            : (int)(elapsed * 7f), color);
        else OnGuiArt.DrawColor(new Rect(p.x - 13f, p.y - 34f, 26f, 33f), color);
        if (!practice)
        {
            var bar = new Rect(p.x - 26f, p.y - 56f, 52f, 4f);
            OnGuiArt.DrawColor(bar, Color.black);
            bar.width *= enemy.hp / (float)enemy.maxHp;
            OnGuiArt.DrawColor(bar, enemy.dry ? Dry : Water);
        }
    }

    static void TintFrame(Rect rect, Texture2D art, int frame, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        OnGuiArt.DrawFrame(rect, art, frame);
        GUI.color = previous;
    }

    static void DrawWarning(Enemy enemy)
    {
        if (enemy == null || enemy.hp <= 0 || enemy.warning <= 0f) return;
        bool reveal = !enemy.servant || enemy.warning <= 0.43f;
        var faded = new Color(0.73f, 0.78f, 0.82f, 0.36f);
        float length = enemy.servant ? 155f : 72f;
        DrawLine(enemy.position, enemy.aim, length, 6f, reveal && !enemy.secondBranch ? Water : faded);
        if (enemy.servant)
            DrawLine(enemy.position, Rotated(enemy.aim, 38f), length, 6f, reveal && enemy.secondBranch ? Dry : faded);
    }

    void DrawImpact()
    {
        float length = Mathf.Lerp(26f, 8f, impact / 0.14f);
        for (int i = 0; i < 4; i++)
            DrawLine(contact, Rotated(Vector2.right, 45f + 90f * i), length, 3f,
                new Color(1f, 0.88f, 0.56f, impact / 0.14f));
    }

    static void DrawLine(Vector2 start, Vector2 direction, float length, float width, Color color)
    {
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, start);
        OnGuiArt.DrawColor(new Rect(start.x, start.y - width / 2f, length, width), color);
        GUI.matrix = matrix;
    }
}
