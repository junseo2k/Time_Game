using System;
using System.Collections.Generic;

// 판 단위 임시 상태. 재탄생 시 새 인스턴스로 교체(= 초기화)
[Serializable]
public class RunState
{
    public int stage;
    public int elapsedHours;
    // 보스 방: 보스가 다음 정각을 막고 있어 시계가 X:59에 멈춤 (WorldLevelStructure 5절)
    public bool clockHeld;
    public List<StartAbilityDef> choices = new();
    public StartAbilityDef selectedAbility;
    public StartingPower? startingPower;

    public int gold;
    public Dictionary<TraitId, int> traits = new();
    public List<RelicId> relics = new();
    public List<RewardOffer> offers = new();
    public int offerVersion;
    public string rewardMessage = "";
    public List<RelicId> shopStock = new();

    // 세네트 판 시간 경제 (SenetBoardBossDesign 2~4절)
    public TimeWallet time;
    public StartAdvantage? advantage;
    public HashSet<BoardShopItem> boardItems = new();
}

// 재탄생해도 유지되는 상태. 기억 조각·영구 성장은 SaveData로 저장
[Serializable]
public class PersistentState
{
    public int day = 1;
    public int deathCount;
    public List<int> bossEncounters = new();
    // 직전 판이 사망으로 끝났을 때 죽은 곳: -1 사망 아님, 0 일반 방, N = N번째 보스 (부활 대사 선택용)
    public int lastDeathBoss = -1;

    public int memoryShards;
    public int invested;
    public List<int> growthLevels = new() { 0, 0, 0 };
}
