using System.Collections.Generic;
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
    readonly HashSet<int> washedCells = new();
    Rect servantRect;
    GUIStyle cellNumber;
    Vector2 scroll, tableScroll, handScroll, collectionScroll;
    bool showCollection;
    readonly Dictionary<int, Texture2D> cardArt = new();

    void Awake()
    {
        flow = GetComponent<GameFlow>();
        flow.AnimateBoardMoves = true;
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
        var board = flow.Board;
        if (board == null) return;
        if (board != shownBoard)
        {
            shownBoard = board;
            shownPosition = board.Position;
            shownMoveRevision = board.MoveRevision;
            moveStart = -1f;
            tableScroll = handScroll = collectionScroll = Vector2.zero;
            showCollection = false;
            if (flow.BoardMoving) BeginMove(board);
        }

        if (board.MoveRevision != shownMoveRevision) BeginMove(board);
        if (!Animating) return;
        if (ServantElapsed >= 0f) shownPosition = moveTo;
        if (MoveElapsed < WalkSeconds + FlowingSeconds + AbsorbSeconds + FloodSeconds) return;
        moveStart = -1f;
        shownPosition = moveTo;
        if (flow.BoardMoving) flow.CompleteBoardMove();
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
        washedCells.Clear();
        foreach (int index in board.LastWashed) washedCells.Add(index);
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
            if (washedCells.Contains(index) && FloodProgress < 0.5f) return SenetCell.TimeShard;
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
        bool boardVisible = (flow.State == GameState.Board || flow.State == GameState.BoardShop) && flow.Board != null;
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
        else if (flow.State == GameState.AdvantageSelect) DrawAdvantageSelect();
        else
        {
            if (cellNumber == null) LoadArt();
            DrawBoard(flow.Board);
            if (flow.State == GameState.BoardShop) DrawShop();
        }
        GUI.depth = previousDepth;
    }

    int Lift(int index, int scale) => index * liftPerCell * scale;

    void DrawBoard(SenetBoard board)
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
        int viewportWidth = Mathf.Min(boardWidth, Mathf.Max(1, Screen.width - 24));
        const int cardPanelHeight = 44 + CardRowHeight * 2 + 4 + 36;
        int viewportHeight = Mathf.Min(boardHeight, Mathf.Max(1, Screen.height - cardPanelHeight - 48));
        int x = (Screen.width - viewportWidth) / 2;
        int y = (Screen.height - (viewportHeight + cardPanelHeight)) / 2 + 16;

        GUI.Label(new Rect(x, y - 30, viewportWidth, 24),
            $"밤길   {Mathf.Clamp(shownPosition, 0, board.Count - 1) + 1} / {board.Count}칸   |   남은 시간 {board.Time.Minutes} / {board.Time.Cap}분   |   " +
            $"턴 {board.Turns} / 관문 제한 {CombatBalance.Instance.senetTime.gateTurnLimit}   |   " +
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
            GUI.color = previous;
            float flood = FloodAlpha(i);
            if (flood > 0f) DrawFlood(new Rect(r.x, r.y, r.width, r.height + side.height), flood);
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
            DrawPawn(rect, east[to], scale, true);
        }
        else
        {
            int at = Mathf.Clamp(shownPosition, 0, board.Count - 1);
            DrawPawn(rects[at], east[at], scale, false);
        }
        DrawAbsorbStream(rects, scale);

        GUI.EndScrollView();

        DrawCards(board, new Rect(x, viewport.yMax + 4, viewportWidth, cardPanelHeight));
    }

    void DrawCards(SenetBoard board, Rect panel)
    {
        var cards = board.Cards;
        var phase = cards.Phase;
        bool enabled = GUI.enabled;
        bool canAct = enabled && flow.State == GameState.Board && !flow.BoardMoving && !Animating;
        float labelWidth = Mathf.Min(115f, panel.width * 0.23f);
        string prompt = board.Completed ? "관문 통과" : board.RestPending ? "마른 칸에서 한 턴 쉽니다."
            : phase switch
            {
                TimeCardPhase.Play => "손에서 시간패 한 장을 내세요.",
                TimeCardPhase.MatchPlayed => "낸 패와 시간대가 같은 바닥패를 고르세요.",
                TimeCardPhase.Reveal => "덱에서 시간패 한 장을 뒤집으세요.",
                TimeCardPhase.MatchRevealed => "뒤집은 패와 시간대가 같은 바닥패를 고르세요.",
                _ => $"짝 {cards.Matches}개   ·   {cards.Matches}칸 전진"
            };

        float buttonWidth = Mathf.Min(164f, panel.width * 0.48f);
        GUI.Label(new Rect(panel.x, panel.y, panel.width - buttonWidth - 4, 22), prompt);
        if (phase != TimeCardPhase.Play)
        {
            string result = CardResult("낸 패", cards.Played, cards.PlayedMatched, phase == TimeCardPhase.MatchPlayed);
            if (phase == TimeCardPhase.Result || cards.Revealed.HasValue)
                result += "   |   " + CardResult("공개", cards.Revealed, cards.RevealedMatched, phase == TimeCardPhase.MatchRevealed);
            GUI.Label(new Rect(panel.x, panel.y + 20, panel.width, 22), result);
        }
        else if (board.Turns > 0)
        {
            string gain = board.LastGain > 0 ? $"   ·   시간 +{board.LastGain}분" : "";
            GUI.Label(new Rect(panel.x, panel.y + 20, panel.width, 22), $"직전 턴 {board.LastDistance}칸{gain}");
        }

        GUI.enabled = canAct;
        if (GUI.Button(new Rect(panel.xMax - buttonWidth, panel.y + 1, buttonWidth, 25),
                showCollection ? "바닥패 보기" : $"먹은 패 {cards.Captured.Count}장"))
            showCollection = !showCollection;

        float cardX = panel.x + labelWidth;
        float rowWidth = panel.width - labelWidth;
        var tableRow = new Rect(cardX, panel.y + 44, rowWidth, CardRowHeight);
        GUI.enabled = enabled;
        bool pickingMatch = phase == TimeCardPhase.MatchPlayed || phase == TimeCardPhase.MatchRevealed;
        GUI.Label(new Rect(panel.x, tableRow.y, labelWidth, 24), showCollection && !pickingMatch ? "먹은 패" : "바닥패");
        // 짝을 골라야 하는 동안은 바닥패를 보여 준다.
        int match = showCollection && !pickingMatch
            ? DrawCardRow(tableRow, cards.Captured, ref collectionScroll, false)
            : DrawCardRow(tableRow, cards.Table, ref tableScroll, canAct && pickingMatch, cards);

        var handRow = new Rect(cardX, tableRow.yMax + 4, rowWidth, CardRowHeight);
        GUI.Label(new Rect(panel.x, handRow.y, labelWidth, 24), "손패");
        int hand = DrawCardRow(handRow, cards.Hand, ref handScroll,
            canAct && !board.RestPending && !board.Completed && phase == TimeCardPhase.Play);

        GUI.enabled = canAct;
        string action = board.Completed ? "계속" : board.RestPending ? "한 턴 쉬기"
            : phase == TimeCardPhase.Reveal ? "한 장 뒤집기" : phase == TimeCardPhase.Result
            ? (cards.Matches == 0 ? "턴 마치기" : $"{cards.Matches}칸 전진") : null;
        bool clicked = action != null && GUI.Button(new Rect(panel.x, handRow.yMax + 3, buttonWidth, 30), action);
        GUI.enabled = enabled;

        GUI.Label(new Rect(panel.x + buttonWidth + 8, handRow.yMax + 7, rowWidth, 22),
            cards.DeckCount == 0 ? "덱 0장 · 다음 드로우 시 재섞기" : $"덱 {cards.DeckCount}장");

        if (match >= 0) flow.ChooseBoardMatch(match);
        else if (hand >= 0)
        {
            showCollection = false;
            flow.PlayBoardCard(hand);
        }
        else if (clicked)
        {
            if (board.Completed) flow.ContinueAfterBoard();
            else if (!board.RestPending && phase == TimeCardPhase.Reveal) flow.RevealBoardCard();
            else flow.FinishBoardTurn();
        }
    }

    static string CardResult(string slot, TimeCard? card, bool matched, bool choosing) =>
        !card.HasValue ? $"{slot} 없음" : $"{slot} {card.Value.Label} · {(choosing ? "선택 중" : matched ? "성공" : "빗나감")}";

    int DrawCardRow(Rect row, IReadOnlyList<TimeCard> cards, ref Vector2 offset, bool canClick, TimeCardTurn match = null)
    {
        // 32×48 카드를 정수 2배로 그리고, 시간대·번호는 그림 아래에 따로 둔다.
        const float artWidth = 64f, artHeight = 96f, labelHeight = 22f, stride = artWidth + 6f;
        var content = new Rect(0, 0, Mathf.Max(row.width, cards.Count * stride), artHeight + labelHeight);
        bool enabled = GUI.enabled;
        int chosen = -1;
        offset = GUI.BeginScrollView(row, offset, content);
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            var rect = new Rect(i * stride, 0, artWidth, content.height);
            bool clickable = canClick && (match == null || match.CanMatch(i));
            GUI.enabled = enabled;
            if (clickable)
            {
                if (GUI.Button(rect, GUIContent.none)) chosen = i;
            }
            else GUI.Box(rect, GUIContent.none);

            if (!cardArt.TryGetValue(card.Id, out var art))
            {
                art = Resources.Load<Texture2D>($"Art/TimeCards/{card.ArtKey}");
                cardArt.Add(card.Id, art);
            }
            if (art) GUI.DrawTexture(new Rect(rect.x, rect.y, artWidth, artHeight), art, ScaleMode.ScaleToFit);
            if (match != null && match.CanMatch(i)) DrawFrame(rect, ShopMarker, 6, 2);
            GUI.Box(new Rect(rect.x, art ? rect.y + artHeight : rect.y + (artHeight - labelHeight) / 2, artWidth, labelHeight), card.Label);
        }
        GUI.enabled = enabled;
        GUI.EndScrollView();
        return chosen;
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
        else if (cell == SenetCell.TimeShard)
        {
            int shard = 3 * scale;
            DrawColor(new Rect(rect.center.x - shard / 2f, rect.center.y - shard / 2f, shard, shard), ShardMarker);
        }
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
        float width = Mathf.Min(520f, Screen.width - 24f);
        float height = 64f + Advantages.Length * 44f;
        var panel = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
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
        (BoardShopItem.SunStrike, "스킬북: 태양 일격"),
        (BoardShopItem.Veil, "스킬북: 빛의 장막"),
        (BoardShopItem.Relic, "유물: 받는 피해 감소")
    };

    void DrawShop()
    {
        float width = Mathf.Min(460f, Screen.width - 24f);
        float height = 104f + ShopItems.Length * 42f;
        var panel = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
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
