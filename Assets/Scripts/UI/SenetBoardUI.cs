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
    const float SpinFps = 14f;
    static readonly Rect LastTile = new(15f / 16f, 0f, 1f / 16f, 1f);
    static readonly Color WaterFallback = new(0.08f, 0.12f, 0.26f);
    static readonly Color StoneFallback = new(0.20f, 0.23f, 0.28f);
    static readonly Color CombatMarker = new(0.88f, 0.28f, 0.25f);
    static readonly Color ShopMarker = new(0.95f, 0.78f, 0.30f);
    static readonly Color PuzzleMarker = new(0.62f, 0.42f, 0.90f);
    static readonly Color ShardMarker = new(1f, 0.92f, 0.55f);

    [SerializeField, Min(1)] int displayScale = 2;
    [SerializeField, Min(0)] int cellGap = 12;
    [Header("던지기·이동 연출")]
    [SerializeField, Min(0f)] float throwSeconds = 0.7f;
    [SerializeField, Min(0f)] float resultHoldSeconds = 0.4f;
    [SerializeField, Min(0.02f)] float stepSeconds = 0.22f;

    readonly List<Texture2D> pointCopies = new();
    GameFlow flow;
    Texture2D ground, dry, water, wall, idleEast, idleWest, runEast, runWest;
    SenetBoard shownBoard;
    int shownPosition, moveFrom, moveTo;
    float moveStart = -1f;
    GUIStyle cellNumber;
    Vector2 scroll;

    void Awake()
    {
        flow = GetComponent<GameFlow>();
        flow.AnimateBoardMoves = true;
    }

    float MoveElapsed => Time.unscaledTime - moveStart;
    bool Throwing => moveStart >= 0f && MoveElapsed < throwSeconds;

    // 판 상태는 던지는 순간 바로 바뀐다. 화면은 회전 → 결과 → 칸마다 달리기를 보여 준 뒤 도착을 알린다
    void Update()
    {
        var board = flow.Board;
        if (board == null) return;
        if (board != shownBoard)
        {
            shownBoard = board;
            shownPosition = board.Position;
            moveStart = -1f;
        }

        if (!flow.BoardMoving)
        {
            moveStart = -1f;
            shownPosition = board.Position;
            return;
        }
        if (moveStart < 0f)
        {
            moveStart = Time.unscaledTime;
            moveFrom = shownPosition;
            moveTo = board.Position;
        }
        float total = throwSeconds + resultHoldSeconds + Mathf.Abs(moveTo - moveFrom) * stepSeconds;
        if (MoveElapsed < total) return;
        moveStart = -1f;
        shownPosition = moveTo;
        flow.CompleteBoardMove();
    }

    // 걷는 중이면 지금 칸(소수), 아니면 -1
    float WalkPosition()
    {
        if (moveStart < 0f) return -1f;
        float walk = MoveElapsed - throwSeconds - resultHoldSeconds;
        if (walk < 0f) return -1f;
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

    void DrawBoard(SenetBoard board)
    {
        int scale = Mathf.Max(1, displayScale);
        int tileSize = TilePixels * scale;
        int step = tileSize + Mathf.Max(0, cellGap);
        int margin = Mathf.Max(12, cellGap);
        // 30칸처럼 3줄로 나눠떨어지면 모두 판 안에, 31칸 검증 판은 마지막 칸을 셋째 줄 바깥에 둔다
        bool outsideLast = board.Count % RowCount != 0;
        int columns = Mathf.CeilToInt((board.Count - (outsideLast ? 1 : 0)) / (float)RowCount);
        Vector2Int gate = CellCoordinate(board.Count - 1, board.Count, columns, outsideLast);
        int left = Mathf.Min(0, gate.x);
        int right = Mathf.Max(columns - 1, gate.x);
        int boardWidth = (right - left) * step + tileSize + margin * 2;
        int boardHeight = gate.y * step + tileSize + margin * 2;
        int viewportWidth = Mathf.Min(boardWidth, Mathf.Max(1, Screen.width - 24));
        int viewportHeight = Mathf.Min(boardHeight, Mathf.Max(1, Screen.height - 160));
        int x = (Screen.width - viewportWidth) / 2;
        int y = (Screen.height - (viewportHeight + 104)) / 2 + 28;

        GUI.Label(new Rect(x, y - 30, viewportWidth, 24),
            $"밤길   {Mathf.Clamp(shownPosition, 0, board.Count - 1) + 1} / {board.Count}칸   |   남은 시간 {board.Time.Minutes} / {board.Time.Cap}분   |   " +
            $"턴 {board.Turns} / 관문 제한 {CombatBalance.Instance.senetTime.gateTurnLimit}" +
            (board.DryServantArrived ? $"   |   마른 시종이 흡수한 물 {board.DryWater}" : ""));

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

        var rects = new Rect[board.Count];
        var east = new bool[board.Count];
        for (int i = 0; i < board.Count; i++)
        {
            Vector2Int cell = CellCoordinate(i, board.Count, columns, outsideLast);
            rects[i] = new Rect(margin + (cell.x - left) * step, margin + cell.y * step, tileSize, tileSize);
            east[i] = cell.y % 2 == 0;
            DrawCell(rects[i], board.CellAt(i), scale);
            GUI.Label(new Rect(rects[i].x + 3, rects[i].y + 1, 30, 17), (i + 1).ToString(), cellNumber);
        }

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

        GUI.EndScrollView();

        bool throwing = Throwing;
        string status = throwing ? "막대기를 던지는 중…" : board.LastRoll > 0 ? $"막대기 결과  {board.LastRoll}칸" : "";
        if (board.LastGain > 0 && !flow.BoardMoving) status += $"   ·   시간 +{board.LastGain}분";
        if (board.RestPending) status += "   ·   마른 칸에서 다음 턴을 쉽니다.";
        if (board.Completed) status = "관문 통과";
        GUI.Label(new Rect(x, viewport.yMax + 8, viewportWidth, 22), status);

        // 막대기 4개: 던지는 동안 돌고, 멈추면 결과 면을 보인다 (나무 면 / 칠한 면)
        var sticks = new Rect(x + Mathf.Min(196, viewportWidth), viewport.yMax + 30, 112, 64);
        if (throwing) OnGuiArt.DrawSpinningSticks(sticks, MoveElapsed, SpinFps);
        else if (board.LastRoll > 0) OnGuiArt.DrawSticks(sticks, flow.LastFaceMask);

        string action = board.Completed ? "계속" : board.RestPending ? "한 턴 쉬기" : "막대기 던지기";
        GUI.enabled = flow.State == GameState.Board && !flow.BoardMoving;
        bool pressed = GUI.Button(new Rect(x, viewport.yMax + 32, Mathf.Min(180, viewportWidth), 34), action);
        GUI.enabled = true;
        if (!pressed) return;
        if (board.Completed) flow.ContinueAfterBoard();
        else flow.TakeBoardTurn();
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

    static void DrawColor(Rect rect, Color color)
    {
        var previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
