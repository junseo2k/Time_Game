using System;
using System.Collections.Generic;

// 판 단위 임시 상태. 새 판마다 새 인스턴스로 교체(= 초기화)
[Serializable]
public class RunState
{
    public int stage;
    public int elapsedHours;
    // 관문 결전 중: 보스가 다음 정각을 막고 있어 시계가 X:59에 멈춤 (WorldLevelStructure 5절)
    public bool clockHeld;

    // 세네트 판 시간 경제 (SenetBoardBossDesign 2~4절)
    public TimeWallet time;
    public int MaxHealth { get; }
    public int Health { get; private set; }

    public RunState(int maxHealth = 20)
    {
        MaxHealth = Math.Max(1, maxHealth);
        Health = MaxHealth;
    }

    public void TakeDamage(int damage) => Health = Math.Max(0, Health - Math.Max(0, damage));
    public StartAdvantage? advantage;
    public HashSet<BoardShopItem> boardItems = new();
}

// 게임 오버 후에도 유지되는 상태
[Serializable]
public class PersistentState
{
    public int day = 1;
    public int deathCount;
    public List<int> bossEncounters = new();
}
