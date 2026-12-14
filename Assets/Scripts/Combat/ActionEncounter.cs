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
    const float UnfoldDuration = 0.90f;
    const float AirHoldDuration = 0.24f;
    const float FallDuration = 0.18f;
    const float EntryDuration = UnfoldDuration + AirHoldDuration + FallDuration;
    const float LandingFxDuration = 0.32f;
    const float FoldDuration = 0.68f;
    const float PawnFallDuration = 0.16f;
    static readonly Rect Arena = new(38, 70, 724, 320);
    static readonly Color Water = new(0.36f, 0.8f, 1f);
    static readonly Color Dry = new(1f, 0.64f, 0.32f);

    sealed class Enemy
    {
        public Vector2 position;
        public Vector2 aim;
        public int hp, maxHp, damage;
        public float cooldown, warning, hurt, strike;
        public bool servant, dry, secondBranch, hasAttacked;
        public string sprite;
    }

    Vector2 hero, facing, contact;
    bool moving;
    float heroHurt;
    GameObject[] suspendedRoots;
    Enemy primary, echo;
    RunState run;
    GameFlow boardFlow;
    float entryElapsed = EntryDuration;
    float landingFxRemaining;
    float returnElapsed = -1f;
    public float PawnReturnLift => returnElapsed < 0f ? 1f :
        1f - Mathf.Pow(Mathf.Clamp01((returnElapsed - FoldDuration) / PawnFallDuration), 2f);
    Vector2 landingFeet;
    static readonly Vector2 MobFeetOffset = new(0f, 27f);
    float firstBossWarning = 0.83f;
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
    Texture2D arenaGround;
    float AttackDuration => Mathf.Max((ContactFrame + 1) / AttackFps, OnGuiArt.FrameCount(attackArt) / AttackFps);

    public static ActionEncounter Open(bool boss, RunState run, Action<bool> completed,
        bool sunStrike = false, bool veil = false, int reduction = 0, GameFlow boardFlow = null)
    {
        var encounter = new GameObject(boss ? "19시 실시간 결전" : "잡몹 실시간 전투").AddComponent<ActionEncounter>();
        encounter.boss = boss;
        encounter.practice = completed == null;
        encounter.run = run;
        encounter.boardFlow = boardFlow;
        if (boardFlow && Application.isPlaying) encounter.entryElapsed = 0f;
        encounter.completed = completed;
        encounter.sunStrike = sunStrike;
        encounter.veil = veil;
        encounter.reduction = reduction;
        if (!boss && !encounter.practice)
            encounter.arenaGround = OnGuiArt.Strip("tile_ground_ch1");
        encounter.audioSource = encounter.gameObject.AddComponent<AudioSource>();
        encounter.ResetPositions(Reach - 1f);
        if (boss && run != null)
        {
            int minutes = run.time.Minutes;
            encounter.firstBossWarning = FirstBossWarningFor(minutes);
            if (minutes == 0) encounter.primary.cooldown = 0f;
        }
        return encounter;
    }

    public static float FirstBossWarningFor(int minutes) =>
        minutes <= 0 ? 0.55f : 0.83f + Mathf.Min(minutes, 20) * 0.025f;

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
        if (finished || TimeControl.IsStopped) return;
        if (returnElapsed >= 0f)
        {
            returnElapsed += Time.unscaledDeltaTime;
            if (returnElapsed >= FoldDuration + PawnFallDuration)
            {
                SoundPlayer.Play("sfx_footstep_0");
                Complete(true);
            }
            return;
        }
        landingFxRemaining = Mathf.Max(0f, landingFxRemaining - Time.unscaledDeltaTime);
        if (entryElapsed < EntryDuration)
        {
            entryElapsed = Mathf.Min(EntryDuration, entryElapsed + Time.unscaledDeltaTime);
            if (entryElapsed < EntryDuration) return;

            landingFeet = primary.position + MobFeetOffset;
            landingFxRemaining = LandingFxDuration;
            SoundPlayer.Play("sfx_footstep_0", pitchMultiplier: 0.8f);
            boardFlow.CompleteMobIntro();
        }
        if (keys == null) return;
        if (practice)
        {
            if (keys.digit1Key.wasPressedThisFrame) ResetPositions(Reach - 1f);
            if (keys.digit2Key.wasPressedThisFrame) ResetPositions(Reach + 30f);
            if (keys.digit3Key.wasPressedThisFrame) feedback = !feedback;
            if (keys.digit4Key.wasPressedThisFrame) ResetPositions(24f);
            if (keys.f8Key.wasPressedThisFrame) { Close(); return; }
        }

        if (!practice && run.Health <= 0) { Finish(false); return; }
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
                else if (sunStrike && keys.kKey.wasPressedThisFrame)
                {
                    sunStrike = false;
                    Swing(true);
                }
                else if (veil && keys.lKey.wasPressedThisFrame)
                {
                    veil = false;
                    guarded = true;
                }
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
                    run.TakeDamage(enemy.damage - (boss ? reduction : 0));
                    heroHurt = 0.16f;
                    Play("sfx_player_hurt");
                }
                if (run.Health == 0) Finish(false);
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
            enemy.warning = enemy == primary && boss && !enemy.hasAttacked
                ? firstBossWarning : enemy.servant ? 0.83f : 0.54f;
            enemy.hasAttacked = true;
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
        if (finished || returnElapsed >= 0f) return;
        if (won && boardFlow && Application.isPlaying)
        {
            returnElapsed = 0f;
            boardFlow.BeginMobReturn();
            return;
        }
        Complete(won);
    }

    void Complete(bool won)
    {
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
        GUI.depth = -30;
        OnGuiArt.UsePixelFont();
        if (returnElapsed >= 0f)
        {
            using (new OnGuiArt.FitScope(800, 450, 1f)) DrawReturn();
            GUI.depth = oldDepth;
            return;
        }
        if (entryElapsed < EntryDuration)
        {
            using (new OnGuiArt.FitScope(800, 450, 1f)) DrawEntry();
            GUI.depth = oldDepth;
            return;
        }
        OnGuiArt.DrawColor(new Rect(0, 0, Screen.width, Screen.height), new Color(0.055f, 0.07f, 0.09f));
        using (new OnGuiArt.FitScope(800, 450, 1f))
        {
            DrawArenaScene();
            GUI.Label(new Rect(38, 20, 724, 30), practice ?
                "기본 1타 연습  |  명중 " + hits + "   헛스윙 " + misses :
                (boss ? "19시 시종" : CombatBalance.Instance.mobDuel.displayName) + $"  |  체력 {run.Health}/{run.MaxHealth}" +
                (boss ? $"   ·   보유 시간 {run.time.Minutes}분" : ""));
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

    void DrawArenaScene()
    {
        var previous = GUI.matrix;
        float landingAge = LandingFxDuration - landingFxRemaining;
        if (landingFxRemaining > 0f && landingAge < 0.12f)
        {
            float strength = 1f - landingAge / 0.12f;
            var offset = new Vector3(Mathf.Sin(landingAge * 140f), Mathf.Cos(landingAge * 110f), 0f);
            GUI.matrix = previous * Matrix4x4.Translate(offset * (2.5f * strength));
        }

        DrawArenaFloor(Arena);
        DrawWarning(primary);
        DrawWarning(echo);
        DrawEnemy(primary);
        DrawEnemy(echo);
        DrawHero();
        if (impact > 0f) DrawImpact();
        if (landingFxRemaining > 0f) DrawLandingDust(landingAge / LandingFxDuration);
        GUI.matrix = previous;
    }

    void DrawLandingDust(float progress)
    {
        float spread = Mathf.Lerp(0.25f, 1f, progress);
        for (int i = 0; i < 10; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float travel = (8f + i * 2.4f) * spread;
            float rise = (6f + i % 3 * 4f) * Mathf.Sin(progress * Mathf.PI);
            float size = Mathf.Lerp(5f, 2f, progress);
            OnGuiArt.DrawColor(new Rect(landingFeet.x + side * travel - size / 2f,
                landingFeet.y - rise - size / 2f, size, size),
                new Color(0.76f, 0.69f, 0.56f, 0.8f * (1f - progress)));
        }
    }

    void DrawEntry()
    {
        float t = 0.78f * Mathf.Clamp01(entryElapsed / UnfoldDuration);
        var anchor = BoardAnchor();
        float focus = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.52f, t));
        float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.78f, t));
        float fade = Mathf.InverseLerp(0.38f, 0.78f, t);
        OnGuiArt.DrawColor(new Rect(0, 0, 800, 450), new Color(0.055f, 0.07f, 0.09f, fade));
        DrawFoldedArena(anchor, focus, t);

        var feet = Vector2.Lerp(anchor, primary.position + MobFeetOffset, focus);
        float lift = 44f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.18f, t));
        float fall = Mathf.Clamp01((entryElapsed - UnfoldDuration - AirHoldDuration) / FallDuration);
        OnGuiArt.DrawColor(new Rect(feet.x - 16f * opening, feet.y - 2f, 32f * opening, 4f),
            new Color(0f, 0f, 0f, Mathf.Lerp(0.20f, 0.46f, fall) * opening * (1f - fall)));
        feet.y -= lift * (1f - fall * fall);
        float scale = Mathf.Lerp(0.55f, 108f / 48f, focus);
        var art = OnGuiArt.Strip(primary.sprite);
        if (art) OnGuiArt.DrawFrame(OnGuiArt.FeetRect(art, feet, scale, 44), art, 0);
        var previous = GUI.color;
        GUI.color = new Color(1, 1, 1, opening);
        DrawHero();
        GUI.color = previous;
    }

    Vector2 BoardAnchor() => boardFlow.MobEntryScreenPoint == Vector2.zero ? Arena.center :
        GUIUtility.ScreenToGUIPoint(boardFlow.MobEntryScreenPoint);

    void DrawReturn()
    {
        if (returnElapsed >= FoldDuration) return;
        float t = 0.78f * (1f - returnElapsed / FoldDuration);
        float focus = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.52f, t));
        float fade = Mathf.InverseLerp(0.12f, 0.78f, t);
        OnGuiArt.DrawColor(new Rect(0, 0, 800, 450), new Color(0.055f, 0.07f, 0.09f, fade));
        var anchor = BoardAnchor();
        DrawFoldedArena(anchor, focus, t);

        var previousMatrix = GUI.matrix;
        var previousColor = GUI.color;
        var destination = Vector2.Lerp(anchor, hero, focus);
        float scale = Mathf.Lerp(0.1f, 1f, focus);
        GUI.matrix = previousMatrix * Matrix4x4.Translate(destination) *
            Matrix4x4.Scale(new Vector3(scale, scale, 1f)) * Matrix4x4.Translate(-hero);
        GUI.color = new Color(1f, 1f, 1f, focus);
        DrawHero();
        GUI.color = previousColor;
        GUI.matrix = previousMatrix;
    }

    void DrawFoldedArena(Vector2 anchor, float focus, float progress)
    {
        if (progress >= 0.78f)
        {
            DrawArenaFloor(Arena);
            return;
        }

        const float centerWidth = 44f;
        var center = Vector2.Lerp(anchor, Arena.center, focus);
        float scale = Mathf.Lerp(0.065f, 1f, focus);
        var spine = new Rect(Arena.center.x - centerWidth / 2f, Arena.y, centerWidth, Arena.height);
        var previous = GUI.matrix;
        var framing = Matrix4x4.Translate(center) * Matrix4x4.Scale(new Vector3(scale, scale, 1f)) *
            Matrix4x4.Translate(-Arena.center);
        GUI.matrix = previous * framing;
        DrawArenaFloor(spine);

        var left = Rect.MinMaxRect(Arena.xMin, Arena.yMin, spine.xMin, Arena.yMax);
        var right = Rect.MinMaxRect(spine.xMax, Arena.yMin, Arena.xMax, Arena.yMax);
        DrawArenaWing(left, spine.xMin, -1f, Mathf.InverseLerp(0.22f, 0.70f, progress));
        DrawArenaWing(right, spine.xMax, 1f, Mathf.InverseLerp(0.29f, 0.78f, progress));
        GUI.matrix = previous;
    }

    void DrawArenaWing(Rect panel, float hinge, float side, float progress)
    {
        float angle = Mathf.Lerp(88f, 0f, Mathf.SmoothStep(0f, 1f, progress)) * Mathf.Deg2Rad;
        float raised = Mathf.Sin(angle);
        var projection = Matrix4x4.identity;
        projection.m00 = Mathf.Cos(angle);
        // 양쪽 바깥 모서리는 올라가 있고, 접힌 면이 내려앉을 때 바닥과 같은 높이가 된다.
        projection.m10 = -side * raised * 0.33f;
        var previous = GUI.matrix;
        var pivot = new Vector3(hinge, panel.center.y, 0f);
        GUI.matrix = previous * Matrix4x4.Translate(pivot) * projection * Matrix4x4.Translate(-pivot);
        DrawArenaFloor(panel);
        OnGuiArt.DrawColor(panel, new Color(0.04f, 0.08f, 0.13f, 0.48f * raised));
        float rim = side < 0f ? panel.xMin : panel.xMax - 4f;
        OnGuiArt.DrawColor(new Rect(rim, panel.y, 4f, panel.height),
            new Color(0.65f, 0.80f, 0.87f, raised));
        GUI.matrix = previous;
    }

    void DrawArenaFloor(Rect rect)
    {
        OnGuiArt.DrawColor(rect, new Color(0.12f, 0.18f, 0.21f));
        if (!arenaGround) return;

        const float tile = 48f;
        // 모든 면이 같은 타일 좌표를 써서 경첩이 펴져도 무늬가 이어진다.
        float left = Arena.x + Mathf.Floor((rect.xMin - Arena.x) / tile) * tile;
        for (float y = Arena.y; y < rect.yMax; y += tile)
        for (float x = left; x < rect.xMax; x += tile)
        {
            float xMin = Mathf.Max(x, rect.xMin);
            float yMin = Mathf.Max(y, rect.yMin);
            var piece = Rect.MinMaxRect(xMin, yMin, Mathf.Min(x + tile, rect.xMax), Mathf.Min(y + tile, rect.yMax));
            GUI.DrawTextureWithTexCoords(piece, arenaGround,
                new Rect((piece.xMin - x) / tile, 1f - (piece.yMax - y) / tile, piece.width / tile, piece.height / tile));
        }
        OnGuiArt.DrawColor(rect, new Color(0.06f, 0.11f, 0.16f, 0.30f));
        OnGuiArt.DrawColor(new Rect(rect.x, rect.yMax - 3f, rect.width, 3f), new Color(0.43f, 0.53f, 0.60f));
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
