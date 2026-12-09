using System;
using UnityEngine;

// 전투 밸런스 수치의 유일한 정의. Assets/Resources/CombatBalance.asset (메뉴 Tools/전투 밸런스 열기)
// 각 스크립트가 쓸 때마다 읽으므로 플레이 중 수정도 바로 반영된다. 최대 HP·개수처럼 생성 시 정해지는 값은 다음 등장부터
public class CombatBalance : ScriptableObject
{
    public const string ResourcePath = "CombatBalance";

    // Docs/Design/SenetBoardBossDesign.md 2~4절. 임시 수치는 2026-12-08 계획서 기본값
    [Serializable]
    public class SenetTimeStats
    {
        [Tooltip("시간 보유량 상한(분)")] [Min(1)] public int timeCap = 60;
        [Tooltip("판 시작 시간(분)")] [Min(0)] public int startTime = 5;
        [Tooltip("시작 어드밴티지 '시간'의 추가 시간(분)")] [Min(0)] public int advantageTime = 20;
        [Tooltip("막대기를 한 번 던질 때(마른 칸에서 쉬는 턴 포함) 쓰는 시간(분)")] [Min(0)] public int moveCost = 1;
        [Min(0)] public int shardTime = 3;
        [Tooltip("퍼즐 칸 정화로 돌아오는 시간(분)")] [Min(0)] public int puzzleTime = 5;
        [Min(1)] public int skillBookPrice = 10;
        [Min(1)] public int relicPrice = 8;
        [Tooltip("유물: 보스전에서 받는 피해 감소(분)")] [Min(0)] public int relicDamageReduction = 1;
        [Tooltip("상점 칸 번호(1부터). 지나가기만 해도 들름")] [Min(2)] public int shopCell = 15;
        [Tooltip("관문 진입 제한 턴")] [Min(1)] public int gateTurnLimit = 15;
        [Tooltip("관문 어드밴티지 등급의 추가 시간(분)")] [Min(0)] public int gateAdvantageTime = 5;
        [Tooltip("흐르는 시종이 물 장판을 까는 주기(턴)")] [Min(1)] public int waterPaintInterval = 2;
        [Tooltip("흐르는 시종이 물 장판을 흡수하기 시작하는 턴. 흡수한 칸은 마른 바닥이 된다")]
        [UnityEngine.Serialization.FormerlySerializedAs("dryArrivalTurn")] [Min(1)] public int absorbStartTurn = 8;
        [Tooltip("흐르는 시종이 턴마다 흡수하는 물 장판 수")]
        [UnityEngine.Serialization.FormerlySerializedAs("dryAbsorbPerTurn")] [Min(0)] public int absorbPerTurn = 1;
        [Tooltip("수로 특성 '수위 상승': 수위가 오르는 주기(턴)")] [Min(1)] public int floodInterval = 4;
        [Tooltip("수위가 한 번 오를 때 잠기는 칸 수(1칸부터 차례로)")] [Min(0)] public int floodStep = 2;
    }

    // Docs/Design/SenetBoardBossDesign.md 5-1절. 19시 흐르는 시종 · 마른 시종 턴제 결전
    [Serializable]
    public class ServantDuelStats
    {
        [Min(1)] public int flowingHp = 10;
        [Tooltip("흐르는 시종 공격이 깎는 시간(분)")] [Min(0)] public int flowingDamage = 3;
        [Min(1)] public int dryHp = 8;
        [Tooltip("마른 시종 공격이 깎는 시간(분)")] [Min(0)] public int dryDamage = 2;
        [Tooltip("빼앗은 물 1당 마른 시종 공격 추가(분)")] [Min(0)] public int dryDamagePerWater = 1;
        [Tooltip("달(물 게이지) 최대. 다 차면 즉사기")] [Min(1)] public int moonMax = 10;
        [Tooltip("흐르는 시종이 결전 중 매 턴 흡수하는 물")] [Min(0)] public int moonPerTurn = 1;
        [Tooltip("결전 돌입 때 남은 물 장판 1개당 달")] [Min(0)] public int moonPerWaterTile = 1;
        [Tooltip("결전 돌입 때 수위에 잠긴 칸 몇 개당 달 +1")] [Min(1)] public int floodedCellsPerMoon = 2;
        [Tooltip("마른 시종이 참전하는 결전 턴(1 = 처음부터)")] [Min(1)] public int dryJoinTurn = 2;
        [Tooltip("마른 시종이 한 번에 빼앗는 물. 3턴 흡수량보다 작아야 달이 결국 참")] [Min(0)] public int stealAmount = 2;
        [Tooltip("빼앗은 뒤 플레이어만 공격하는 턴")] [Min(0)] public int stealLockTurns = 3;
        [Range(0f, 1f)] public float minFlowingTargetChance = 0.2f;
        [Range(0f, 1f)] public float maxFlowingTargetChance = 0.8f;
        [Min(0)] public int sunStrikeCost = 3;
        [Min(1)] public int sunStrikeMultiplier = 2;
        [Min(0)] public int veilCost = 2;
    }

    // 전투 칸 일반몹 1:1 턴제 (2026-12-08). 막대기 피해 규칙은 결전과 같고 몹 수치만 다르다
    [Serializable]
    public class MobDuelStats
    {
        public string displayName = "밤의 파수꾼";
        [Min(1)] public int hp = 6;
        [Tooltip("몹 공격이 깎는 시간(분)")] [Min(0)] public int damage = 2;
        [Tooltip("플레이어 턴마다 쓰는 시간(분)")] [Min(0)] public int turnCost = 1;
        [Min(0)] public int sunStrikeCost = 3;
        [Min(1)] public int sunStrikeMultiplier = 2;
        [Min(0)] public int veilCost = 2;
        [Tooltip("시간 0으로 이겼을 때 돌려받는 시간(분)")] [Min(0)] public int lastMinuteRefund = 1;
    }

    [Header("세네트 판 — 시간 경제")]
    public SenetTimeStats senetTime = new();
    [Header("전투 칸 — 일반몹 턴제")]
    public MobDuelStats mobDuel = new();
    [Header("19시 시종 — 턴제 결전")]
    public ServantDuelStats servantDuel = new();

    static CombatBalance cached;

    public static CombatBalance Instance
    {
        get
        {
            if (cached) return cached;
            cached = Resources.Load<CombatBalance>(ResourcePath);
            if (!cached)
            {
                Debug.LogWarning($"Resources/{ResourcePath}.asset이 없어 기본값을 사용합니다. 메뉴 Tools/전투 밸런스 열기로 생성하세요.");
                cached = CreateInstance<CombatBalance>();
            }
            return cached;
        }
    }
}
