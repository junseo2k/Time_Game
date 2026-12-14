using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(GameFlow))]
public sealed class SenetBoardUI : MonoBehaviour
{
    const int TilePixels = 32;
    const int RowCount = 3;
    const int IdleFramesPerSecond = 8;
    const int IdleFootY = 55;
    const int RunFootY = 55;
    const float RunFps = 12f;
    static readonly Rect LastTile = new(15f / 16f, 0f, 1f / 16f, 1f);
    static readonly Color WaterFallback = new(0.08f, 0.12f, 0.26f);
    static readonly Color StoneFallback = new(0.20f, 0.23f, 0.28f);
    static readonly Color CombatMarker = new(0.88f, 0.28f, 0.25f);
    static readonly Color ShopMarker = new(0.95f, 0.78f, 0.30f);
    // 카드 96 + 글자 22 + 가로 스크롤바
    const int CardRowHeight = 96 + 22 + 16;
    static readonly Color PuzzleMarker = new(0.62f, 0.42f, 0.90f);
    static readonly Color ShardMarker = new(1f, 0.92f, 0.55f);
    static readonly Color FaceColor = new(0.11f, 0.13f, 0.17f);
    static readonly Color FaceEdge = new(0.30f, 0.33f, 0.39f);
    static readonly Color FloodColor = new(0.16f, 0.26f, 0.58f, 0.72f);
    static readonly Color[] DropColors = { new(0.23f, 0.33f, 0.66f), new(0.42f, 0.56f, 0.88f), new(0.72f, 0.82f, 1f) };
    // 96px 시종(1.5배 승인본): 발 y84, 자루 찍기 15장 중 접촉 f8, idle 4장 300·200·300·200ms
    const int ServantFootY = 84;
    const int ServantChestY = 50;
    const int TapContactFrame = 7;
    static readonly float[] ServantIdleSeconds = { 0.3f, 0.2f, 0.3f, 0.2f };
    // 판 칸용 pixelfx 시트(water/board-paint·board-drain): 64px 프레임, 4열 격자, 피벗 = 칸 가운데
    const int ImpactFrameSize = 64;
    const int ImpactColumns = 4;
    const int ImpactFrames = 10;

    const float LayoutWidth = 1280f, LayoutHeight = 750f;
    [SerializeField, Min(1)] int displayScale = 2;
    [SerializeField, Min(0)] int cellGap = 12;
    [Header("이동 연출")]
    [SerializeField, Min(0.02f)] float stepSeconds = 0.22f;
    [Header("시종 행동 연출 (관문 칸)")]
    [SerializeField, Min(1f)] float tapFps = 14f;
    [SerializeField, Min(1f)] float impactFps = 12f;
    [Tooltip("물이 칸에서 시종에게 빨려 드는 시간(초)")] [SerializeField, Min(0.1f)] float absorbSeconds = 1.1f;
    [Tooltip("수위가 오르는 연출 시간(초)")] [SerializeField, Min(0.1f)] float floodSeconds = 0.8f;
    [Header("계단식 수로 (칸 번호가 클수록 높음)")]
    [Tooltip("칸 하나마다 올라가는 높이(그림 픽셀)")] [SerializeField, Min(0)] int liftPerCell = 2;
    [Tooltip("가장 낮은 칸의 옆벽 두께(그림 픽셀)")] [SerializeField, Min(1)] int baseFace = 6;

    readonly List<Texture2D> pointCopies = new();
    GameFlow flow;
    Texture2D ground, dry, water, wall, idleEast, idleWest, runEast, runWest, servantIdle, servantTap, impactPaint, impactDrain;
    SenetBoard shownBoard;
    int shownPosition, shownMoveRevision, moveFrom, moveTo;
    float moveStart = -1f;
    int paintedCell = -1, floodFrom, floodTo, absorbedAtTurnStart;
    SenetCell paintedBefore;
    readonly HashSet<int> absorbedCells = new();
    Rect servantRect;
    GUIStyle cellNumber;
    Vector2 scroll, handScroll, collectionScroll, bossCollectionScroll;
    int draggedHand = -1, returningHand = -1, shownCapturedCount, shownBossCapturedCount;
    Vector2 dragPosition;
    Rect returnFrom;
    float returnStarted;
    TimeCardMotion droppedMotion;
    Rect droppedFrom;
    const float ReturnSeconds = 0.18f;
    readonly Dictionary<int, Texture2D> cardArt = new();
    TimeCardMotion shownCardMotion;
    float cardMotionElapsed;
    bool contactSounded, collectSounded;
    static readonly Color SpecialGold = new(1f, 0.85f, 0.35f);
    static readonly Color FoulRed = new(0.95f, 0.25f, 0.2f);
    const float CardContactSeconds = 0.32f;
    const float CardCollectSeconds = 0.62f;

    void Awake()
    {
        flow = GetComponent<GameFlow>();
        flow.AnimateBoardMoves = true;
    }

    void OnEnable() => flow.SetBoardCardAnimation(true);
    void OnDisable()
    {
        if (flow) flow.SetBoardCardAnimation(false);
    }

    static float CardTravelSeconds(TimeCardMotion motion) => motion.Source switch
    {
        TimeCardMotionSource.PlayerCollect or TimeCardMotionSource.BossCollect => 0f,
        TimeCardMotionSource.Center => 0.17f,
        TimeCardMotionSource.Deck => 0.36f,
        _ => 0.25f
    };

    static float CardSweepStart(TimeCardMotion motion) => motion.CollectionOnly ? 0f
        : CardTravelSeconds(motion) + CardContactSeconds;

    void UpdateCardMotion()
    {
        var motion = flow.BoardCardMotion;
        if (motion != shownCardMotion)
        {
            shownCardMotion = motion;
            cardMotionElapsed = 0f;
            contactSounded = collectSounded = false;
            return;
        }
        if (motion == null || TimeControl.IsStopped) return;

        cardMotionElapsed += Time.unscaledDeltaTime;
        PlayCardSounds(motion);
        float duration = CardSweepStart(motion)
            + (motion.Collecting ? CardCollectSeconds : motion.Foul ? 0.25f : 0f);
        if (cardMotionElapsed >= duration) flow.CompleteBoardCardMotion(motion);
    }

    // 착지(접촉) 순간과 먹는 순간에 한 번씩. 뻑은 피격음, 특수패는 열리는 소리
    void PlayCardSounds(TimeCardMotion motion)
    {
        float travel = CardTravelSeconds(motion);
        if (!motion.CollectionOnly && !contactSounded && cardMotionElapsed >= travel)
        {
            contactSounded = true;
            SoundPlayer.Play(motion.Foul ? "sfx_player_hurt" : IsSpecialMotion(motion) ? "sfx_card_special" : "sfx_card_place");
        }
        if (!collectSounded && motion.Collecting && cardMotionElapsed >= CardSweepStart(motion))
        {
            collectSounded = true;
            SoundPlayer.Play("sfx_card_slide");
        }
    }

    static bool IsSpecialMotion(TimeCardMotion motion)
    {
        if (motion.Face.HasValue && motion.Face.Value.IsSpecial) return true;
        foreach (var card in motion.Taken)
            if (card.IsSpecial) return true;
        return false;
    }

    float MoveElapsed => Time.unscaledTime - moveStart;
    bool Animating => moveStart >= 0f;
    float WalkSeconds => Mathf.Abs(moveTo - moveFrom) * stepSeconds;
    // 찍기 한 번 = 망치 동작과 접촉 장부터 터지는 효과 중 더 긴 쪽
    float TapSeconds => Mathf.Max((servantTap ? OnGuiArt.FrameCount(servantTap) : 15) / tapFps,
        TapContactFrame / tapFps + ImpactFrames / impactFps);
    float FlowingSeconds => paintedCell >= 0 ? TapSeconds : 0f;
    float AbsorbSeconds => absorbedCells.Count > 0 ? Mathf.Max(absorbSeconds, ImpactFrames / impactFps) : 0f;
    float FloodSeconds => floodTo > floodFrom ? floodSeconds : 0f;
    // 흡수 단계에서 칸이 마른 바닥으로 바뀌는 때 (물이 다 빠져나간 뒤)
    float DriedAt => FlowingSeconds + AbsorbSeconds * 0.75f;
    // 시종 단계에 들어선 뒤 지난 시간. 아직이면 음수
    float ServantElapsed => MoveElapsed - WalkSeconds;

    // 상점이나 전투를 거친 이동도 구간 단위로 연출한다.
    void Update()
    {
        UpdateCardMotion();
        var board = flow.Board;
        if (board == null) return;
        if (board != shownBoard)
        {
            shownBoard = board;
            shownPosition = board.Position;
            shownMoveRevision = board.MoveRevision;
            moveStart = -1f;
            handScroll = collectionScroll = bossCollectionScroll = Vector2.zero;
            draggedHand = returningHand = -1;
            shownCapturedCount = shownBossCapturedCount = 0;
            droppedMotion = null;
            if (flow.BoardMoving) BeginMove(board);
        }

        if (board.MoveRevision != shownMoveRevision) BeginMove(board);
        if (!Animating)
        {
            AutoReveal(board);
            return;
        }
        if (ServantElapsed >= 0f) shownPosition = moveTo;
        if (MoveElapsed < WalkSeconds + FlowingSeconds + AbsorbSeconds + FloodSeconds) return;
        moveStart = -1f;
        shownPosition = moveTo;
        if (flow.BoardMoving) flow.CompleteBoardMove();
    }

    // 낸 패의 연출(짝을 골라야 하면 고른 뒤)이 끝나면 덱에서 바로 한 장 뒤집는다
    void AutoReveal(SenetBoard board)
    {
        if (board.Cards.Phase == TimeCardPhase.Reveal && !TimeControl.IsStopped) flow.RevealBoardCard();
    }

    void BeginMove(SenetBoard board)
    {
        shownMoveRevision = board.MoveRevision;
        moveStart = Time.unscaledTime;
        moveFrom = shownPosition;
        moveTo = board.Position;
        paintedCell = board.LastPainted;
        paintedBefore = board.LastPaintedBefore;
        absorbedCells.Clear();
        foreach (int index in board.LastAbsorbed) absorbedCells.Add(index);
        absorbedAtTurnStart = board.AbsorbedWater - absorbedCells.Count;
        floodFrom = board.LastFloodLevel;
        floodTo = board.FloodLevel;
    }

    int ShownAbsorbed(SenetBoard board) => Animating && ServantElapsed < DriedAt ? absorbedAtTurnStart : board.AbsorbedWater;

    // 수위 상승 단계 진행(0~1). 단계 전이면 0
    float FloodProgress => !Animating || FloodSeconds <= 0f ? 1f
        : Mathf.Clamp01((ServantElapsed - FlowingSeconds - AbsorbSeconds) / FloodSeconds);

    // 시종이 망치로 찍는 접촉 장 전까지 대상 칸은 이전 모습으로 보인다
    SenetCell ShownCell(SenetBoard board, int index)
    {
        if (Animating)
        {
            float elapsed = ServantElapsed;
            // 균열이 보이는 동안(효과 앞 4장)은 돌바닥, 물이 차오르면 물 칸
            if (index == paintedCell && elapsed < TapContactFrame / tapFps + 4f / impactFps) return paintedBefore;
            if (absorbedCells.Contains(index) && elapsed < DriedAt) return SenetCell.Water;
        }
        return board.CellAt(index);
    }

    // 걷는 중이면 지금 칸(소수), 아니면 -1
    float WalkPosition()
    {
        if (moveStart < 0f) return -1f;
        float walk = MoveElapsed;
        if (walk < 0f || walk >= Mathf.Abs(moveTo - moveFrom) * stepSeconds) return -1f;
        return Mathf.Min(moveTo, moveFrom + walk / stepSeconds);
    }

    void LoadArt()
    {
        ground = LoadPointTexture("tile_ground_ch1");
        dry = LoadPointTexture("tile_dry_ch1");
        water = LoadPointTexture("tile_water_ch1");
        wall = LoadPointTexture("tile_wall_ch1");
        idleEast = LoadStrip("Character_idle/0_east");
        idleWest = LoadStrip("Character_idle/4_west");
        runEast = LoadStrip("chr_player_run_e");
        runWest = LoadStrip("chr_player_run_w");
        servantIdle = LoadStrip("boss_servant19_idle_s96");
        servantTap = LoadStrip("boss_servant19_tap_s96");
        impactPaint = PointCopy(Resources.Load<Texture2D>("Art/FX/fx_board_water_paint"));
        impactDrain = PointCopy(Resources.Load<Texture2D>("Art/FX/fx_board_water_drain"));

        cellNumber = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 12
        };
    }

    // 같은 이름의 .aseprite가 함께 있어 Resources.Load가 PNG 스트립이 아닌 텍스처를 줄 수 있다
    Texture2D LoadStrip(string resource)
    {
        foreach (var texture in Resources.LoadAll<Texture2D>("Art/" + resource))
            if (texture.height > 0 && texture.width >= texture.height && texture.width % texture.height == 0)
                return PointCopy(texture);
        return null;
    }

    Texture2D LoadPointTexture(string resource) => PointCopy(AssetLibrary.LoadTexture(resource));

    Texture2D PointCopy(Texture2D texture)
    {
        if (!texture || texture.filterMode == FilterMode.Point) return texture;

        var copy = Instantiate(texture);
        copy.filterMode = FilterMode.Point;
        pointCopies.Add(copy);
        return copy;
    }

    void OnDestroy()
    {
        foreach (var texture in pointCopies) Destroy(texture);
    }

    void OnGUI()
    {
        OnGuiArt.UsePixelFont();
        bool mobTransition = flow.State is GameState.MobIntro or GameState.MobReturn;
        bool boardVisible = (flow.State == GameState.Board || flow.State == GameState.BoardShop || mobTransition) && flow.Board != null;
        if (flow.State != GameState.BoardConfigurationError && flow.State != GameState.AdvantageSelect && !boardVisible) return;

        int previousDepth = GUI.depth;
        GUI.depth = -20;
        OnGuiArt.DrawColor(new Rect(0, 0, Screen.width, Screen.height), Color.black);
        if (flow.State == GameState.BoardConfigurationError)
        {
            float width = Mathf.Min(580f, Screen.width - 24f);
            GUI.Box(new Rect((Screen.width - width) / 2f, (Screen.height - 76f) / 2f, width, 76f),
                $"세네트 {flow.BoardNumber}번 판 설정 오류\nGameFlow의 Senet Boards에서 판 설정을 확인해 주세요.");
        }
        else if (flow.State == GameState.AdvantageSelect)
        {
            using var fit = new OnGuiArt.FitScope(LayoutWidth, LayoutHeight, flow.BoardViewportFill);
            DrawAdvantageSelect();
        }
        else
        {
            if (cellNumber == null) LoadArt();
            using var fit = new OnGuiArt.FitScope(LayoutWidth, LayoutHeight, flow.BoardViewportFill);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !mobTransition;
            DrawBoardAndCards(flow.Board);
            GUI.enabled = wasEnabled;
            if (flow.State == GameState.BoardShop) DrawShop();
        }
        GUI.depth = previousDepth;
    }

    int Lift(int index, int scale) => index * liftPerCell * scale;

    void DrawBoardAndCards(SenetBoard board)
    {
        const float margin = 12f;
        var panel = new Rect(margin, margin, 448f, LayoutHeight - margin * 2f);
        DrawCards(board, panel);

        float left = panel.xMax + margin;
        DrawBoard(board, new Rect(left, margin, LayoutWidth - left - margin, panel.height));
    }

    void DrawBoard(SenetBoard board, Rect area)
    {
        int scale = Mathf.Max(1, displayScale);
        int tileSize = TilePixels * scale;
        int step = tileSize + Mathf.Max(0, cellGap);
        int margin = Mathf.Max(12, cellGap);
        int pawnScale = Mathf.Max(1, scale / 2);
        // 관문 시종이 맨 윗줄 위로 솟으므로 그 키만큼 위를 비운다
        int topPad = Mathf.Max(0, (ServantFootY - 18) * pawnScale - tileSize + 4 * scale);
        // 30칸처럼 3줄로 나눠떨어지면 모두 판 안에, 31칸 검증 판은 마지막 칸을 셋째 줄 바깥에 둔다
        bool outsideLast = board.Count % RowCount != 0;
        int columns = Mathf.CeilToInt((board.Count - (outsideLast ? 1 : 0)) / (float)RowCount);
        Vector2Int gate = CellCoordinate(board.Count - 1, board.Count, columns, outsideLast);
        int rows = gate.y + 1;
        int maxLift = Lift(board.Count - 1, scale);
        int face = baseFace * scale;
        int left = Mathf.Min(0, gate.x);
        int right = Mathf.Max(columns - 1, gate.x);
        int boardWidth = (right - left) * step + tileSize + margin * 2;
        int boardHeight = topPad + maxLift + (rows - 1) * step + tileSize + face + (board.Count - 1) / 5 * scale * 2 + margin * 2;
        float viewportWidth = Mathf.Min(boardWidth, area.width);
        float viewportHeight = Mathf.Min(boardHeight, Mathf.Max(1f, area.height - 46f));
        float x = area.x + (area.width - viewportWidth) / 2f;
        float y = area.y + 44f;

        GUI.Label(new Rect(x, area.y, viewportWidth, 22),
            $"밤길 {Mathf.Clamp(shownPosition, 0, board.Count - 1) + 1}/{board.Count}칸   |   시간 {board.Time.Minutes}/{board.Time.Cap}분   |   체력 {flow.Run.Health}/{flow.Run.MaxHealth}   |   턴 {board.Turns}/{CombatBalance.Instance.senetTime.gateTurnLimit}");
        GUI.Label(new Rect(x, area.y + 20, viewportWidth, 22),
            $"수위 {ShownFloodLevel()}칸" + (board.Absorbing ? $"   |   흐르는 시종이 흡수한 물 {ShownAbsorbed(board)}" : ""));

        var viewport = new Rect(x, y, viewportWidth, viewportHeight);
        var content = new Rect(0, 0, boardWidth, boardHeight);
        scroll = GUI.BeginScrollView(viewport, scroll, content);

        if (water)
        {
            for (int py = 0; py < boardHeight; py += tileSize)
            for (int px = 0; px < boardWidth; px += tileSize)
            {
                int width = Mathf.Min(tileSize, boardWidth - px);
                int height = Mathf.Min(tileSize, boardHeight - py);
                var source = new Rect(LastTile.x, 1f - height / (float)tileSize,
                    LastTile.width * width / tileSize, height / (float)tileSize);
                GUI.DrawTextureWithTexCoords(new Rect(px, py, width, height), water, source);
            }
        }
        else DrawColor(content, WaterFallback);

        // 첫 줄이 맨 아래, 칸 번호가 클수록 위로 올라간다. 높은 칸부터 그려 낮은(앞쪽) 칸의 옆벽이 뒤 칸을 가린다
        var rects = new Rect[board.Count];
        var east = new bool[board.Count];
        for (int i = 0; i < board.Count; i++)
        {
            Vector2Int cell = CellCoordinate(i, board.Count, columns, outsideLast);
            float top = margin + topPad + maxLift + (rows - 1 - cell.y) * step - Lift(i, scale);
            rects[i] = new Rect(margin + (cell.x - left) * step, top, tileSize, tileSize);
            east[i] = cell.y % 2 == 0;
        }
        for (int i = board.Count - 1; i >= 0; i--)
        {
            var r = rects[i];
            // 옆벽: 높은 칸일수록 두꺼워 계단처럼 보이되, 줄 사이 물은 보이게 둔다
            var side = new Rect(r.x, r.yMax, r.width, face + i / 5 * scale * 2);
            DrawColor(side, FaceColor);
            DrawColor(new Rect(side.x, side.y, side.width, scale), FaceEdge);
            var previous = GUI.color;
            float light = Mathf.Lerp(0.68f, 1f, i / (float)Mathf.Max(1, board.Count - 1));
            GUI.color = new Color(light, light, light, 1f);
            DrawCell(r, ShownCell(board, i), scale);
            if (board.CellAt(i) == SenetCell.Combat && (board.Encounter != SenetCell.Combat || i != board.Position || flow.State == GameState.Board))
            {
                var enemy = OnGuiArt.Strip("enemy_sentinel_idle_w");
                if (enemy)
                    OnGuiArt.DrawFrame(OnGuiArt.FeetRect(enemy, new Vector2(r.center.x, r.yMax - 2f), 0.55f, 44), enemy, 0);
            }
            GUI.color = previous;
            float flood = FloodAlpha(i);
            if (flood > 0f) DrawFlood(new Rect(r.x, r.y, r.width, r.height + side.height), flood);
            if (board.CellAt(i) == SenetCell.TimeShard || board.HasPaintedShard(i))
            {
                int shard = 3 * scale;
                DrawColor(new Rect(r.center.x - shard / 2f, r.center.y - shard / 2f, shard, shard), ShardMarker);
            }
            GUI.Label(new Rect(r.x + 3, r.y + 1, 30, 17), (i + 1).ToString(), cellNumber);
        }

        if (board.BossIndex >= 0) DrawServant(rects[board.BossIndex], scale);
        DrawImpacts(rects, scale);

        float walking = WalkPosition();
        if (walking >= 0f && moveTo < board.Count)
        {
            int from = Mathf.Clamp(Mathf.FloorToInt(walking), 0, board.Count - 1);
            int to = Mathf.Min(from + 1, board.Count - 1);
            float t = walking - from;
            var rect = new Rect(Vector2.Lerp(rects[from].position, rects[to].position, t), rects[from].size);
            if (to == board.Position && board.Encounter == SenetCell.Combat)
                rect.y -= PawnSuspension * Mathf.SmoothStep(0f, 1f, t);
            DrawPawn(rect, east[to], scale, true);
        }
        else
        {
            int at = Mathf.Clamp(shownPosition, 0, board.Count - 1);
            var rect = rects[at];
            if (board.Encounter == SenetCell.Combat)
                rect.y -= PawnSuspension * (flow.State == GameState.MobReturn ? flow.MobPawnReturnLift : 1f);
            DrawPawn(rect, east[at], scale, false);
        }
        DrawAbsorbStream(rects, scale);
        var encounterCell = rects[board.Position];
        flow.MobEntryScreenPoint = GUIUtility.GUIToScreenPoint(new Vector2(encounterCell.center.x, encounterCell.yMax - 2f));

        GUI.EndScrollView();
    }

    void DrawCards(SenetBoard board, Rect panel)
    {
        var cards = board.Cards;
        var phase = cards.Phase;
        var motion = flow.BoardCardMotion;
        float elapsed = motion == shownCardMotion ? cardMotionElapsed : 0f;
        bool collecting = motion != null && motion.Collecting && elapsed >= CardSweepStart(motion);
        bool enabled = GUI.enabled;
        bool canAct = enabled && flow.State == GameState.Board && !flow.BoardMoving && !Animating && motion == null && !TimeControl.IsStopped;
        string prompt = board.Completed ? "관문 통과"
            : phase switch
            {
                TimeCardPhase.Play => "손패를 바닥의 짝 위로 끌어 놓으세요.",
                TimeCardPhase.MatchPlayed => "낸 패와 짝지을 바닥패를 고르세요.",
                TimeCardPhase.Reveal => "덱에서 시간패를 뒤집는 중…",
                TimeCardPhase.MatchRevealed => "뒤집은 패와 짝지을 바닥패를 고르세요.",
                _ => cards.Foul ? "뻑! 세 장이 남았습니다.   ·   0칸" : $"{cards.Points}점   ·   {cards.Points}칸 전진"
            };

        float buttonWidth = Mathf.Min(132f, panel.width * 0.42f);
        int score = motion == null ? cards.BossScore : motion.BossScoreBefore;
        GUI.Label(new Rect(panel.x, panel.y, panel.width - buttonWidth, 24), $"보스 점수 {score}");
        if (motion != null)
            prompt = motion.Foul && elapsed >= CardTravelSeconds(motion) ? "뻑!"
                : motion.IsBoss ? "보스가 패를 냅니다." : "패를 내는 중…";
        GUI.Label(new Rect(panel.x, panel.y + 27, panel.width, 22), prompt);
        if (motion == null && phase != TimeCardPhase.Play && !cards.Foul)
        {
            string result = CardResult("낸 패", cards.Played, cards.PlayedMatched, phase == TimeCardPhase.MatchPlayed || cards.PendingCard.HasValue);
            if (phase == TimeCardPhase.Result || cards.Revealed.HasValue)
                result += "   |   " + CardResult("공개", cards.Revealed, cards.RevealedMatched, phase == TimeCardPhase.MatchRevealed);
            GUI.Label(new Rect(panel.x, panel.y + 47, panel.width, 22), result);
        }
        else if (motion == null && board.Turns > 0)
        {
            string gain = board.LastGain > 0 ? $"   ·   시간 +{board.LastGain}분" : "";
            GUI.Label(new Rect(panel.x, panel.y + 47, panel.width, 22), $"직전 턴 {board.LastDistance}칸{gain}");
        }

        bool pickingMatch = phase == TimeCardPhase.MatchPlayed || phase == TimeCardPhase.MatchRevealed;
        int bossCount = motion?.BossCollectionCountBefore ?? cards.BossCaptured.Count;
        GUI.Label(new Rect(panel.x, panel.y + 65, panel.width, 18), $"보스가 먹은 패 {bossCount}장");
        var bossRow = new Rect(panel.x, panel.y + 83, panel.width, 86f);
        FollowNewCaptures(bossRow, bossCount, ref shownBossCapturedCount, ref bossCollectionScroll);
        DrawCardRow(bossRow, cards.BossCaptured, ref bossCollectionScroll, bossCount);

        var collectionRow = new Rect(panel.x, panel.yMax - 121f, panel.width, 86f);
        var handRow = new Rect(panel.x, collectionRow.y - CardRowHeight - 20f, panel.width, CardRowHeight);
        var tableArea = new Rect(panel.x, bossRow.yMax + 19f, panel.width, handRow.y - bossRow.yMax - 39f);
        GUI.Label(new Rect(panel.x, bossRow.yMax, panel.width, 19), "바닥패");
        DrawColor(tableArea, new Color(0.075f, 0.085f, 0.12f));
        var table = motion?.TableBefore ?? cards.DisplayTable;
        var tableLayout = new TableCardLayout(tableArea, table);
        Rect? incomingSlot = null;
        if (motion != null && motion.TableIndex == table.Count && motion.Face.HasValue)
            incomingSlot = new TableCardLayout(tableArea, table, motion.Face).Slot(motion.TableIndex);

        bool canDrag = canAct && !board.Completed && phase == TimeCardPhase.Play;
        if (HandleHandDrag(cards, handRow, tableLayout, canDrag)) return;
        TimeCard? dragged = draggedHand >= 0 ? cards.Hand[draggedHand] : (TimeCard?)null;
        if (dragged.HasValue && !cards.HasMatch(dragged.Value))
            GUI.Box(tableLayout.Center, "여기에 놓기");
        int match = DrawTableCards(tableLayout, table, cards, motion, canAct && pickingMatch, collecting, dragged);

        GUI.Label(new Rect(panel.x, handRow.y - 20f, panel.width, 20f), "손패");
        float motionHandScroll = handScroll.x;
        bool returning = returningHand >= 0 && Time.unscaledTime - returnStarted < ReturnSeconds;
        int hiddenHand = draggedHand >= 0 ? draggedHand : returning ? returningHand : -1;
        DrawCardRow(handRow, cards.Hand, ref handScroll, cards.Hand.Count, hiddenHand);

        int collected = motion?.CollectionCountBefore ?? cards.ShownCapturedCount;
        GUI.Label(new Rect(panel.x, collectionRow.y - 20f, panel.width, 20f), $"내가 먹은 패 {collected}장");
        FollowNewCaptures(collectionRow, collected, ref shownCapturedCount, ref collectionScroll);
        DrawCardRow(collectionRow, cards.Captured, ref collectionScroll, collected);

        GUI.enabled = canAct;
        string action = board.Completed ? "계속"
            : phase == TimeCardPhase.ReadyToAdvance
            ? (cards.Points == 0 ? "턴 마치기" : $"{cards.Points}칸 전진") : null;
        var actionRect = new Rect(panel.x, collectionRow.yMax + 5f, buttonWidth, 30);
        bool clicked = motion == null && action != null && GUI.Button(actionRect, action);
        GUI.enabled = enabled;

        GUI.Label(new Rect(panel.x + buttonWidth + 8, actionRect.y + 4f, panel.width - buttonWidth - 8, 22),
            cards.DeckCount == 0 ? "덱 0장 · 다음 드로우 시 재섞기" : $"덱 {cards.DeckCount}장");

        if (!collecting) DrawStagedTakes(tableLayout, table, motion?.StagedTakes ?? cards.StagedTakes);
        if (motion != null)
            DrawCardMotion(motion, elapsed, tableLayout, handRow, motionHandScroll, collectionRow, incomingSlot);
        else if (pickingMatch && cards.Active.HasValue)
            DrawCard(tableLayout.Center, cards.Active.Value, false);
        else if (cards.PendingCard.HasValue)
        {
            var pending = tableLayout.Slot(cards.PendingTableIndex);
            pending.position += new Vector2(13f, -9f);
            DrawCard(pending, cards.PendingCard.Value, false);
        }

        if (dragged.HasValue) DrawCard(DraggedRect(handRow), dragged.Value, false);
        else if (returning && returningHand < cards.Hand.Count)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - returnStarted) / ReturnSeconds);
            var target = HandSlot(handRow, returningHand);
            DrawCard(new Rect(Vector2.Lerp(returnFrom.position, target.position, t), target.size),
                cards.Hand[returningHand], false);
        }

        if (match >= 0) flow.ChooseBoardMatch(match);
        else if (clicked)
        {
            if (board.Completed) flow.ContinueAfterBoard();
            else flow.FinishBoardTurn();
        }
    }

    Rect HandSlot(Rect row, int index) => new(row.x + index * 70f - handScroll.x, row.y, 64f, 118f);

    Rect DraggedRect(Rect row)
    {
        var rect = HandSlot(row, draggedHand);
        rect.center = dragPosition;
        return rect;
    }

    bool HandleHandDrag(TimeCardTurn cards, Rect handRow, TableCardLayout layout, bool canDrag)
    {
        var input = Event.current;
        int control = GUIUtility.GetControlID(FocusType.Passive);
        if (!canDrag || (draggedHand >= 0 && GUIUtility.hotControl != control))
        {
            if (draggedHand >= 0 && GUIUtility.hotControl == control) GUIUtility.hotControl = 0;
            draggedHand = -1;
            return false;
        }

        Vector2 pointer = input.mousePosition;
        if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0 && handRow.Contains(pointer))
        {
            for (int i = 0; i < cards.Hand.Count; i++)
            {
                if (!HandSlot(handRow, i).Contains(pointer)) continue;
                draggedHand = i;
                returningHand = -1;
                dragPosition = pointer;
                GUIUtility.hotControl = control;
                input.Use();
                break;
            }
        }
        else if (draggedHand >= 0 && input.type == EventType.MouseDrag)
        {
            dragPosition = pointer;
            input.Use();
        }
        else if (draggedHand >= 0 && input.type == EventType.MouseUp && input.button == 0)
        {
            dragPosition = pointer;
            Rect source = DraggedRect(handRow);
            int target = layout.HitTest(pointer);
            bool played = (target >= 0 || layout.Center.Contains(pointer)) &&
                flow.DropBoardCard(draggedHand, target >= 0 ? target : (int?)null);
            if (played)
            {
                droppedMotion = flow.BoardCardMotion;
                droppedFrom = source;
            }
            else
            {
                returningHand = draggedHand;
                returnFrom = source;
                returnStarted = Time.unscaledTime;
            }
            draggedHand = -1;
            GUIUtility.hotControl = 0;
            input.Use();
            return played;
        }
        return false;
    }

    static void FollowNewCaptures(Rect row, int count, ref int shown, ref Vector2 offset)
    {
        if (count > shown) offset.x = Mathf.Max(0f, count * 38f - row.width);
        shown = count;
    }

    static string CardResult(string slot, TimeCard? card, bool matched, bool choosing) =>
        !card.HasValue ? $"{slot} 없음" : $"{slot} {card.Value.Label} · {(choosing ? "선택 중" : matched ? "성공" : "빗나감")}";

    readonly struct TableCardLayout
    {
        public readonly Rect Area;
        readonly Rect[] slots;
        readonly int[] choices;
        readonly Vector2 size;

        public TableCardLayout(Rect area, IReadOnlyList<TimeCard> table, TimeCard? incoming = null)
        {
            Area = area;
            int count = table.Count + (incoming.HasValue ? 1 : 0);
            slots = new Rect[count];
            choices = new int[count];
            var groups = new List<List<int>>();
            var regularGroups = new Dictionary<int, List<int>>();
            for (int i = 0; i < count; i++)
            {
                var card = i < table.Count ? table[i] : incoming.Value;
                if (!card.IsSpecial && regularGroups.TryGetValue(card.Hour, out var group))
                {
                    group.Add(i);
                    continue;
                }
                var next = new List<int> { i };
                groups.Add(next);
                if (!card.IsSpecial) regularGroups.Add(card.Hour, next);
            }

            int n = groups.Count;
            int maxDepth = n == 0 ? 0 : groups.Max(group => group.Count - 1);
            float span = Mathf.Min(area.width, area.height) - 12f;
            float sine = n > 1 ? Mathf.Sin(Mathf.PI / n) : 1f;
            float stackExtra = maxDepth * 9f;
            float scale = Mathf.Clamp((span * sine - stackExtra - 5f) / (110f + 95f * sine), 0.34f, 1f);
            float spread = Mathf.Max(8f, 12f * scale);
            size = new Vector2(54f, 95f) * scale;
            float radius = Mathf.Max(0f, (span - size.y - stackExtra) * 0.5f);
            for (int g = 0; g < n; g++)
            {
                float angle = 2f * Mathf.PI * g / n + (n == 2 ? Mathf.PI / 2f : 0f);
                Vector2 anchor = area.center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius;
                if (n == 1) anchor.x -= radius;
                var group = groups[g];
                for (int j = 0; j < group.Count; j++)
                {
                    Vector2 fan = new Vector2(spread, 0f) * (j - (group.Count - 1) / 2f);
                    slots[group[j]] = new Rect(anchor + fan - size / 2f, size);
                    choices[group[j]] = group.Count >= 3 ? group[0] : group[j];
                }
            }
        }

        public Rect Center => new(Area.center - size / 2f, size);
        public Rect Slot(int index) => slots[index];
        public int Choice(int index) => choices[index];

        public int HitTest(Vector2 pointer)
        {
            for (int i = slots.Length - 1; i >= 0; i--)
                if (slots[i].Contains(pointer)) return choices[i];
            return -1;
        }
    }

    int DrawTableCards(TableCardLayout layout, IReadOnlyList<TimeCard> table, TimeCardTurn cards,
        TimeCardMotion motion, bool canPick, bool collecting, TimeCard? dragged)
    {
        int chosen = -1;
        // A fan's exposed left strip stays selectable when the next card covers its right side.
        for (int i = 0; i < table.Count; i++)
        {
            if (collecting && motion.Taken.Contains(table[i])) continue;
            int count = table.Count(card => card.SameHour(table[i]));
            int choice = cards.TableIndexOf(table[layout.Choice(i)]);
            bool matching = motion == null && (dragged.HasValue
                ? cards.CanMatch(dragged.Value, choice) : cards.CanMatch(choice));
            var slot = layout.Slot(i);
            var hit = slot;
            for (int j = i + 1; j < table.Count; j++)
                if (table[i].SameHour(table[j]))
                {
                    hit.width = layout.Slot(j).x - slot.x;
                    break;
                }
            if (canPick && matching && GUI.Button(hit, GUIContent.none)) chosen = choice;
            DrawCard(slot, table[i], false, matching);
            if (count >= 3 && !table.Skip(i + 1).Any(table[i].SameHour))
                GUI.Label(new Rect(slot.x, slot.y - 19f, slot.width + 20f, 22f), "뻑");
        }
        return chosen;
    }

    void DrawStagedTakes(TableCardLayout layout, IReadOnlyList<TimeCard> table, IReadOnlyList<TimeCardTake> takes)
    {
        foreach (var take in takes)
        {
            var slot = TakeSlot(layout, table, take);
            foreach (var card in take.Cards)
            {
                if (table.Contains(card)) continue;
                slot.position += new Vector2(7f, -6f);
                DrawCard(slot, card, false);
            }
        }
    }

    static Rect TakeSlot(TableCardLayout layout, IReadOnlyList<TimeCard> table, TimeCardTake take)
    {
        for (int i = 0; i < table.Count; i++)
            if (table[i].Id == take.Anchor.Id) return layout.Slot(i);
        return layout.Center;
    }

    void DrawCardMotion(TimeCardMotion motion, float elapsed, TableCardLayout layout, Rect handRow,
        float handOffset, Rect collectionRow, Rect? incomingSlot)
    {
        var to = incomingSlot ?? (motion.TableIndex < 0 ? layout.Center : layout.Slot(motion.TableIndex));
        var from = to;
        switch (motion.Source)
        {
            case TimeCardMotionSource.Hand:
                float width = handRow.height >= CardRowHeight ? 64f : 32f;
                from = new Rect(handRow.x + motion.HandIndex * (width + 6f) - handOffset,
                    handRow.y, width, width * 1.5f + 22f);
                if (motion == droppedMotion) from = droppedFrom;
                break;
            case TimeCardMotionSource.Deck:
                from = layout.Center;
                break;
            case TimeCardMotionSource.Boss:
                from.center = new Vector2(layout.Center.center.x, layout.Area.y - 14f);
                break;
            case TimeCardMotionSource.BossCollect:
            case TimeCardMotionSource.PlayerCollect:
                break;
            default:
                from = layout.Center;
                break;
        }

        float travel = CardTravelSeconds(motion);
        float sweepStart = CardSweepStart(motion);
        float sweep = Mathf.Clamp01((elapsed - sweepStart) / CardCollectSeconds);
        if (motion.Collecting && elapsed >= sweepStart)
        {
            Vector2 exit = motion.IsBoss ? new Vector2(layout.Area.x + 52f, layout.Area.y - 58f)
                : collectionRow.center;
            float slide = sweep * sweep * (3f - 2f * sweep);
            var previousColor = GUI.color;
            GUI.color = new Color(previousColor.r, previousColor.g, previousColor.b, 1f - Mathf.InverseLerp(0.65f, 1f, sweep) * 0.9f);
            foreach (var take in motion.StagedTakes)
            {
                var pair = TakeSlot(layout, motion.TableBefore, take);
                pair.center = Vector2.Lerp(pair.center, exit, slide);
                foreach (var card in take.Cards)
                {
                    DrawCard(pair, card, false);
                    pair.position += new Vector2(6f, -6f);
                }
            }
            GUI.color = previousColor;
            var popColor = GUI.color;
            GUI.color = SpecialGold;
            GUI.Label(new Rect(to.xMax + 6f, to.y - 34f * sweep, 60f, 24f), $"+{motion.Points}");
            GUI.color = popColor;
            return;
        }

        float t = Mathf.Clamp01(elapsed / travel);
        float afterImpact = elapsed - travel;
        float flight = t * t * (3f - 2f * t);
        var flying = new Rect(Vector2.Lerp(from.position, to.position, flight), Vector2.Lerp(from.size, to.size, flight));
        flying.y -= Mathf.Sin(Mathf.PI * t) * (motion.IsBoss ? 8f : 24f);
        bool flipped = motion.Source != TimeCardMotionSource.Deck || t >= 0.6f;
        if (motion.Source == TimeCardMotionSource.Deck && t > 0.4f && t < 0.8f)
        {
            float flipWidth = Mathf.Lerp(0.06f, 1f, Mathf.Abs(t - 0.6f) / 0.2f);
            flying.x += flying.width * (1f - flipWidth) / 2f;
            flying.width *= flipWidth;
        }
        if (afterImpact >= 0f)
        {
            float settle = 1f - Mathf.Clamp01(afterImpact / CardContactSeconds);
            flying.y += flying.height * settle * 0.08f;
            flying.height *= 1f - settle * 0.08f;
        }

        // 뻑은 붉게 떨리고, 착지 순간 테두리가 번져 나가며 특수패는 금빛으로 빛난다
        if (motion.Foul && afterImpact >= 0f)
            flying.x += Mathf.Sin(Time.unscaledTime * 90f) * 4f * (1f - Mathf.Clamp01(afterImpact / 0.25f));
        DrawMotionCard(flying, flipped ? motion.Face : null);
        if (afterImpact >= 0f)
        {
            Color edge = motion.Foul ? FoulRed : IsSpecialMotion(motion) ? SpecialGold : motion.IsBoss ? FloodColor : ShardMarker;
            DrawFrame(flying, edge, 10, 2);
            float burst = Mathf.Clamp01(afterImpact / (CardContactSeconds + 0.1f));
            var ring = new Rect(flying.x - 8f * burst, flying.y - 8f * burst, flying.width + 16f * burst, flying.height + 16f * burst);
            var ringColor = GUI.color;
            GUI.color = new Color(edge.r, edge.g, edge.b, 1f - burst);
            DrawFrame(ring, edge, 10, 2);
            GUI.color = ringColor;
        }
    }

    void DrawMotionCard(Rect rect, TimeCard? face)
    {
        if (face.HasValue)
        {
            DrawCard(rect, face.Value, false);
            return;
        }

        var back = new Rect(rect.x, rect.y, rect.width, Mathf.Max(1f, rect.height - 22f));
        DrawColor(back, WaterFallback);
        DrawFrame(back, FaceEdge, 8, 2);
        var center = back.center;
        DrawFrame(new Rect(center.x - 7f, center.y - 7f, 14f, 14f), ShardMarker, 5, 2);
    }

    void DrawCardRow(Rect row, IReadOnlyList<TimeCard> cards, ref Vector2 offset, int limit, int hiddenIndex = -1)
    {
        float width = row.height >= CardRowHeight ? 64f : 32f;
        float height = width * 1.5f + 22f;
        float stride = width + 6f;
        int count = Mathf.Min(limit, cards.Count);
        var content = new Rect(0, 0, Mathf.Max(row.width, count * stride), height);
        offset = GUI.BeginScrollView(row, offset, content);
        for (int i = 0; i < count; i++)
            if (i != hiddenIndex) DrawCard(new Rect(i * stride, 0, width, height), cards[i], false);
        GUI.EndScrollView();
    }

    bool DrawCard(Rect rect, TimeCard card, bool clickable, bool highlight = false)
    {
        bool pressed = false;
        if (clickable) pressed = GUI.Button(rect, GUIContent.none);
        else GUI.Box(rect, GUIContent.none);

        if (!cardArt.TryGetValue(card.Id, out var art))
        {
            art = Resources.Load<Texture2D>($"Art/TimeCards/{card.ArtKey}");
            cardArt.Add(card.Id, art);
        }
        float artHeight = rect.height - 22f;
        if (art) GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, artHeight), art, ScaleMode.ScaleToFit);
        if (highlight) DrawFrame(rect, ShopMarker, 6, 2);
        string label = rect.width >= 64f ? card.Label : card.IsSpecial ? $"J{card.Id - 47}" : $"{card.Hour:00}시";
        GUI.Box(new Rect(rect.x, art ? rect.y + artHeight : rect.y + (artHeight - 22f) / 2f, rect.width, 22f), label);
        return pressed;
    }

    static Vector2Int CellCoordinate(int index, int count, int columns, bool outsideLast)
    {
        bool gate = outsideLast && index == count - 1;
        int pathIndex = gate ? index - 1 : index;
        int row = pathIndex / columns;
        int offset = pathIndex % columns + (gate ? 1 : 0);
        int column = row % 2 == 0 ? offset : columns - 1 - offset;
        return new Vector2Int(column, row);
    }

    void DrawCell(Rect rect, SenetCell cell, int scale)
    {
        switch (cell)
        {
            case SenetCell.Water:
                if (water) GUI.DrawTextureWithTexCoords(rect, water, LastTile);
                else DrawColor(rect, WaterFallback);
                return;
            case SenetCell.Boss:
                if (wall) GUI.DrawTexture(rect, wall);
                else DrawColor(rect, StoneFallback);
                return;
        }

        if (ground) GUI.DrawTexture(rect, ground);
        else DrawColor(rect, StoneFallback);
        if (cell == SenetCell.Dry && dry) GUI.DrawTextureWithTexCoords(rect, dry, LastTile);
        if (cell == SenetCell.Shop) DrawFrame(rect, ShopMarker, 10 * scale, scale);
        else if (cell == SenetCell.Puzzle) DrawFrame(rect, PuzzleMarker, 8 * scale, scale);
        if (cell == SenetCell.Combat) DrawFrame(rect, CombatMarker, 6 * scale, scale);
    }

    static void DrawFrame(Rect rect, Color color, int size, int edge)
    {
        var marker = new Rect(rect.x + (rect.width - size) / 2, rect.y + (rect.height - size) / 2, size, size);
        DrawColor(new Rect(marker.x, marker.y, size, edge), color);
        DrawColor(new Rect(marker.x, marker.yMax - edge, size, edge), color);
        DrawColor(new Rect(marker.x, marker.y, edge, size), color);
        DrawColor(new Rect(marker.xMax - edge, marker.y, edge, size), color);
    }

    static readonly (StartAdvantage advantage, string label)[] Advantages =
    {
        (StartAdvantage.Time, "시간  —  시작 시간 +{0}분")
    };

    void DrawAdvantageSelect()
    {
        var stats = CombatBalance.Instance.senetTime;
        const float width = 520f;
        float height = 64f + Advantages.Length * 44f;
        var panel = new Rect((LayoutWidth - width) / 2f, (LayoutHeight - height) / 2f, width, height);
        GUI.Box(panel, $"밤길에 들고 갈 힘을 고르세요   (기본 시간 {stats.startTime}분)");
        for (int i = 0; i < Advantages.Length; i++)
        {
            string label = string.Format(Advantages[i].label, stats.advantageTime);
            if (GUI.Button(new Rect(panel.x + 16, panel.y + 40 + i * 44, width - 32, 36), label))
                flow.ChooseAdvantage(Advantages[i].advantage);
        }
    }

    static readonly (BoardShopItem item, string label)[] ShopItems =
    {
        (BoardShopItem.SunStrike, "스킬북: 태양 일격 (전투당 1회)"),
        (BoardShopItem.Veil, "스킬북: 빛의 장막 (전투당 1회)"),
        (BoardShopItem.Relic, "유물: 받는 피해 감소")
    };

    void DrawShop()
    {
        const float width = 460f;
        float height = 104f + ShopItems.Length * 42f;
        var panel = new Rect((LayoutWidth - width) / 2f, (LayoutHeight - height) / 2f, width, height);
        DrawColor(panel, new Color(0f, 0f, 0f, 0.85f));
        GUI.Box(panel, $"시간이 멈춘 상점   ·   남은 시간 {flow.RunTime.Minutes}분");
        for (int i = 0; i < ShopItems.Length; i++)
        {
            var (item, label) = ShopItems[i];
            int price = flow.BoardShopPrice(item);
            bool owned = flow.OwnsBoardItem(item);
            GUI.enabled = !owned && flow.RunTime.Minutes >= price;
            if (GUI.Button(new Rect(panel.x + 16, panel.y + 36 + i * 42, width - 32, 34),
                    owned ? $"{label}   (보유)" : $"{label}   —   {price}분"))
                flow.BuyBoardItem(item);
            GUI.enabled = true;
        }
        if (GUI.Button(new Rect(panel.x + 16, panel.yMax - 48, width - 32, 34), "상점 나가기")) flow.ExitBoardShop();
    }

    const float PawnSuspension = 12f;

    void DrawPawn(Rect cell, bool east, int scale, bool running)
    {
        var run = east ? runEast : runWest;
        if (running && run)
        {
            int runScale = Mathf.Max(1, scale / 2);
            var feet = new Vector2(cell.center.x, cell.yMax - 4 * scale);
            OnGuiArt.DrawLoop(OnGuiArt.FeetRect(run, feet, runScale, RunFootY), run, RunFps);
            return;
        }
        var idle = east ? idleEast : idleWest;
        if (!idle)
        {
            int size = 6 * scale;
            DrawColor(new Rect(cell.center.x - size / 2, cell.yMax - 4 * scale - size, size, size), Color.white);
            return;
        }

        int pawnScale = Mathf.Max(1, scale / 2);
        int frameSize = idle.height;
        int frameCount = idle.width / frameSize;
        int frame = Mathf.FloorToInt(Time.unscaledTime * IdleFramesPerSecond) % frameCount;
        int sizeOnScreen = frameSize * pawnScale;
        var rect = new Rect(cell.center.x - sizeOnScreen / 2, cell.yMax - 4 * scale - IdleFootY * pawnScale,
            sizeOnScreen, sizeOnScreen);
        GUI.DrawTextureWithTexCoords(rect, idle, new Rect(frame / (float)frameCount, 0f, 1f / frameCount, 1f));
    }

    int ShownFloodLevel() => !Animating || FloodProgress >= 1f ? floodTo : floodFrom;

    // 잠긴 칸 물빛 세기. 이번 턴 새로 잠기는 칸은 수위 상승 단계에서 차오른다
    float FloodAlpha(int index)
    {
        if (index >= floodTo) return 0f;
        if (index < floodFrom) return 1f;
        return FloodProgress;
    }

    // 잠긴 칸: 물 타일을 반투명으로 덮고 윗면에 수면 선을 긋는다
    void DrawFlood(Rect rect, float alpha)
    {
        var previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.8f * alpha);
        if (water) GUI.DrawTextureWithTexCoords(rect, water, LastTile);
        else DrawColor(rect, FloodColor);
        GUI.color = previous;
        DrawColor(new Rect(rect.x, rect.y, rect.width, 2f), new Color(0.72f, 0.82f, 1f, 0.7f * alpha));
    }

    // 관문 칸의 흐르는 시종. 칠하는 차례면 자루 찍기, 아니면 숨쉬기 idle
    void DrawServant(Rect gate, int scale)
    {
        if (!servantIdle) return;
        int servantScale = Mathf.Max(1, scale / 2);
        var feet = new Vector2(gate.center.x, gate.yMax - 4 * scale);
        float elapsed = Animating ? ServantElapsed : -1f;
        int tapFrame = elapsed >= 0f && elapsed < FlowingSeconds ? Mathf.FloorToInt(elapsed * tapFps) : -1;
        bool tapping = tapFrame >= 0 && servantTap;
        var strip = tapping ? servantTap : servantIdle;
        servantRect = OnGuiArt.FeetRect(strip, feet, servantScale, ServantFootY);
        OnGuiArt.DrawFrame(servantRect, strip, tapping ? tapFrame : IdleFrame());
    }

    static int IdleFrame()
    {
        float total = 0f;
        foreach (float seconds in ServantIdleSeconds) total += seconds;
        float t = Time.unscaledTime % total;
        for (int i = 0; i < ServantIdleSeconds.Length; i++)
        {
            if (t < ServantIdleSeconds[i]) return i;
            t -= ServantIdleSeconds[i];
        }
        return 0;
    }

    // 칠하기: 망치 접촉 장부터 칸이 부서지며 물이 찬다. 흡수: 칸의 물이 빠지며 마른다
    void DrawImpacts(Rect[] rects, int scale)
    {
        if (!Animating) return;
        float elapsed = ServantElapsed;
        if (paintedCell >= 0 && paintedCell < rects.Length) DrawImpact(rects[paintedCell], impactPaint, elapsed - TapContactFrame / tapFps);
        foreach (int index in absorbedCells)
            if (index < rects.Length) DrawImpact(rects[index], impactDrain, elapsed - FlowingSeconds);
    }

    void DrawImpact(Rect cell, Texture2D strip, float elapsed)
    {
        if (!strip || elapsed < 0f) return;
        int frame = Mathf.FloorToInt(elapsed * impactFps);
        if (frame >= ImpactFrames) return;
        float w = ImpactFrameSize / (float)strip.width, h = ImpactFrameSize / (float)strip.height;
        var uv = new Rect(frame % ImpactColumns * w, 1f - (frame / ImpactColumns + 1) * h, w, h);
        GUI.DrawTextureWithTexCoords(cell, strip, uv);
    }

    // 흡수: 물방울이 칸에서 솟아 포물선을 그리며 시종 가슴으로 빨려 든다
    void DrawAbsorbStream(Rect[] rects, int scale)
    {
        if (!Animating || absorbedCells.Count == 0 || servantRect.width <= 0f) return;
        float elapsed = ServantElapsed - FlowingSeconds;
        if (elapsed < 0f || elapsed >= AbsorbSeconds) return;
        int pixel = Mathf.Max(1, scale / 2);
        var target = new Vector2(servantRect.center.x, servantRect.y + ServantChestY * pixel);
        const int Drops = 18;
        float travel = AbsorbSeconds * 0.45f;
        foreach (int index in absorbedCells)
        {
            if (index >= rects.Length) continue;
            var from = rects[index].center;
            for (int k = 0; k < Drops; k++)
            {
                float t = (elapsed - k * (AbsorbSeconds - travel) / Drops) / travel;
                if (t < 0f || t >= 1f) continue;
                float eased = t * t;
                float wobble = ((k * 7) % 5 - 2) * 3f * pixel;
                var p = Vector2.Lerp(from + new Vector2(wobble, 0f), target, eased);
                p.y -= Mathf.Sin(t * Mathf.PI) * Mathf.Min(60f, Vector2.Distance(from, target) * 0.25f);
                // 물방울 = 어두운 테 + 밝은 속 + 뒤로 끌리는 꼬리
                int size = (k % 3 == 0 ? 6 : 4) * pixel;
                var back = Vector2.Lerp(from, target, Mathf.Max(0f, t - 0.08f) * Mathf.Max(0f, t - 0.08f));
                back.y -= Mathf.Sin(Mathf.Max(0f, t - 0.08f) * Mathf.PI) * Mathf.Min(60f, Vector2.Distance(from, target) * 0.25f);
                DrawColor(new Rect(Mathf.Round(back.x - size / 4f), Mathf.Round(back.y - size / 4f), size / 2, size / 2), DropColors[1]);
                DrawColor(new Rect(Mathf.Round(p.x - size / 2f), Mathf.Round(p.y - size / 2f), size, size), DropColors[0]);
                DrawColor(new Rect(Mathf.Round(p.x - size / 2f) + pixel, Mathf.Round(p.y - size / 2f) + pixel, size - 2 * pixel, size - 2 * pixel), DropColors[k % 2 + 1]);
            }
        }
    }

    static void DrawColor(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
