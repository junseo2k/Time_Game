using System.Reflection;
using UnityEditor;
using UnityEngine;

// 플레이 모드 화면 점검용: 세네트 판 → 상점 → 19시 결전을 메뉴로 빠르게 진행한다
static class SenetFlowDebugMenu
{
    const string Root = "Tools/세네트 점검/";

    static GameFlow Flow => Application.isPlaying ? Object.FindAnyObjectByType<GameFlow>() : null;

    [MenuItem(Root + "1 어드밴티지 선택 화면")]
    static void OpenAdvantage()
    {
        var flow = Flow;
        if (flow) typeof(GameFlow).GetMethod("OpenAdvantageSelect", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(flow, null);
    }

    [MenuItem(Root + "2 시간 어드밴티지로 판 시작")]
    static void ChooseTime() => Flow?.ChooseAdvantage(StartAdvantage.Time);

    [MenuItem(Root + "3 상점까지 진행")]
    static void AdvanceToShop() => Advance(GameState.BoardShop);

    [MenuItem(Root + "4 상점에서 스킬북 2종 구매")]
    static void BuyBooks()
    {
        var flow = Flow;
        if (!flow) return;
        flow.RunTime.Add(30);
        flow.BuyBoardItem(BoardShopItem.SunStrike);
        flow.BuyBoardItem(BoardShopItem.Veil);
    }

    [MenuItem(Root + "5 결전까지 진행")]
    static void AdvanceToDuel() => Advance(GameState.Duel);

    [MenuItem(Root + "6 결전 한 턴 (기본 공격)")]
    static void DuelTurn()
    {
        var flow = Flow;
        if (!flow || flow.Duel == null) return;
        flow.DuelAttack(flow.Duel.CanTarget(DuelTarget.Flowing) ? DuelTarget.Flowing : DuelTarget.Dry);
    }

    [MenuItem(Root + "9 시간패 한 턴 (연출 포함)")]
    static void PlayOneTurn()
    {
        var flow = Flow;
        if (flow && flow.BoardCardMotion == null) PlayCardTurn(flow);
    }

    static void PlayCardTurn(GameFlow flow)
    {
        if (flow.State != GameState.Board || flow.Board == null || flow.BoardMoving) return;
        if (flow.Board.RestPending)
        {
            flow.FinishBoardTurn();
            return;
        }

        var cards = flow.Board.Cards;
        if (cards.Phase == TimeCardPhase.Play && cards.Hand.Count > 0)
        {
            int index = 0;
            for (int i = 0; i < cards.Hand.Count; i++)
            {
                if (!HasMatch(cards, cards.Hand[i])) continue;
                index = i;
                break;
            }
            flow.PlayBoardCard(index);
            SkipCardMotions(flow);
        }
        ChooseFirstMatch(flow);
        SkipCardMotions(flow);
        flow.RevealBoardCard();
        SkipCardMotions(flow);
        ChooseFirstMatch(flow);
        SkipCardMotions(flow);
        flow.FinishBoardTurn();
    }

    static void SkipCardMotions(GameFlow flow)
    {
        while (flow.BoardCardMotion != null) flow.CompleteBoardCardMotion(flow.BoardCardMotion);
    }

    [MenuItem(Root + "9-1 바닥패 후보 둘인 패 내고 멈춤")]
    static void PlayCardWithTwoMatches()
    {
        var flow = Flow;
        if (!flow || flow.State != GameState.Board || flow.Board == null) return;
        var cards = flow.Board.Cards;
        if (cards.Phase != TimeCardPhase.Play) return;
        for (int i = 0; i < cards.Hand.Count; i++)
        {
            int count = 0;
            for (int j = 0; j < cards.Table.Count; j++)
                if (cards.CanMatch(cards.Hand[i], j)) count++;
            if (count < 2) continue;
            flow.PlayBoardCard(i);
            Debug.Log($"[세네트 점검] {cards.Played?.Label} 냄, 바닥패 후보 {count}장");
            return;
        }
        Debug.Log("[세네트 점검] 바닥패 후보가 둘인 손패 없음");
    }

    static bool HasMatch(TimeCardTurn cards, TimeCard card)
    {
        for (int i = 0; i < cards.Table.Count; i++)
            if (cards.CanMatch(card, i)) return true;
        return false;
    }

    static void ChooseFirstMatch(GameFlow flow)
    {
        var cards = flow.Board.Cards;
        for (int i = 0; i < cards.Table.Count; i++)
        {
            if (!cards.CanMatch(i)) continue;
            flow.ChooseBoardMatch(i);
            return;
        }
    }

    [MenuItem(Root + "8 전투 칸까지 진행")]
    static void AdvanceToMob() => Advance(GameState.MobIntro);

    // 카메라 캡처는 OnGUI를 빼므로 게임 화면 전체를 저장한다
    [MenuItem(Root + "7 화면 저장 (Docs/QA/screens)")]
    static void Capture()
    {
        if (!Application.isPlaying) return;
        System.IO.Directory.CreateDirectory("Docs/QA/screens");
        var flow = Flow;
        string name = flow ? flow.State.ToString() : "NoFlow";
        ScreenCapture.CaptureScreenshot($"Docs/QA/screens/senet_{name}_{System.DateTime.Now:HHmmss}.png");
    }

    // 전투 칸은 바로 승리 처리하고, 상점은 나간 뒤 시간패 턴을 이어 간다.
    static void Advance(GameState target)
    {
        var flow = Flow;
        if (!flow) return;
        for (int guard = 0; guard < 200 && flow.State != target; guard++)
        {
            switch (flow.State)
            {
                case GameState.Board:
                    if (flow.Board == null || flow.Board.Completed) return;
                    SkipCardMotions(flow);
                    PlayCardTurn(flow);
                    flow.CompleteBoardMove();
                    break;
                case GameState.BoardShop:
                    flow.ExitBoardShop();
                    break;
                case GameState.MobIntro:
                    flow.CompleteMobIntro();
                    break;
                case GameState.MobDuel:
                    flow.DebugWinEncounter();
                    break;
                default:
                    Debug.Log($"세네트 점검: {flow.State}에서 멈춤");
                    return;
            }
        }
    }
}
