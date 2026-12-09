using UnityEngine;
using UnityEngine.InputSystem;

// 디버그 화면(F1로 켜고 끔): 상태 확인, 시간 추가, 전투 즉시 승리
[RequireComponent(typeof(GameFlow))]
public class FlowDebugUI : MonoBehaviour
{
    [SerializeField] GameFlow flow;
    [SerializeField] bool visible;

    void Awake()
    {
        if (!flow) flow = GetComponent<GameFlow>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;
    }

    void OnGUI()
    {
        OnGuiArt.UsePixelFont();
        if (!visible || ChapterDialogue.IsShowing) return;
        GUI.depth = -40;
        GUILayout.BeginArea(new Rect(Screen.width - 310, 10, 300, 220), GUI.skin.box);
        GUILayout.Label($"{flow.Persistent.day}일째  {flow.TimeText}");
        GUILayout.Label($"게임 오버 {flow.Persistent.deathCount}회  보스 만남 [{string.Join(", ", flow.Persistent.bossEncounters)}]");
        GUILayout.Label($"상태: {flow.State}");
        if (flow.RunTime != null)
        {
            GUILayout.Label($"남은 시간 {flow.RunTime.Minutes} / {flow.RunTime.Cap}분");
            if (GUILayout.Button("시간 +10분")) flow.RunTime.Add(10);
        }
        if ((flow.State == GameState.MobDuel || flow.State == GameState.Duel) && GUILayout.Button("전투 즉시 승리"))
            flow.DebugWinEncounter();
        GUILayout.EndArea();
    }
}
