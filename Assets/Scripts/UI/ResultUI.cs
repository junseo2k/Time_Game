using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 시험판 클리어·게임 오버 화면: 도달 시각, 며칠째, 플레이 시간 + 다시 시작 / 종료. 규칙: Docs/Art/ArtSpecification.md 2-3
public class ResultUI : MonoBehaviour
{
    [Header("화면 요소 (생성 시 자동 연결)")]
    [SerializeField] RectTransform content;
    [SerializeField] TextMeshProUGUI title;
    [SerializeField] TextMeshProUGUI detail;
    [SerializeField] Button growthButton;
    [SerializeField] Button quitButton;

    GameFlow flow;
    RunState trackedRun;
    float runStartTime;
    bool shown;

    void Start()
    {
        flow = FindAnyObjectByType<GameFlow>();
        EnsureBuilt();
        growthButton.onClick.AddListener(Restart);
        quitButton.onClick.AddListener(Quit);
        content.gameObject.SetActive(false);
    }

    public void EnsureBuilt()
    {
        if (content) return;
        content = GameUI.MakeRect("Content", transform);
        GameUI.Fill(content);

        var dim = GameUI.MakeImage(content, "Dim", new Color(0f, 0f, 0f, 0.7f));
        GameUI.Fill(dim.rectTransform);

        title = GameUI.MakeText(content, "", 72f, GameUI.Gold);
        title.name = "Title";
        GameUI.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1200f, 100f));
        var sub = GameUI.MakeText(content, "시험판 클리어", 40f, Color.white);
        sub.name = "Subtitle";
        GameUI.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1200f, 60f));
        detail = GameUI.MakeText(content, "", 36f, new Color(0.85f, 0.85f, 0.9f));
        detail.name = "Detail";
        GameUI.Place(detail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1200f, 120f));

        growthButton = GameUI.MakeButton(content, "다시 시작", new Vector2(-200f, -160f), new Vector2(340f, 90f));
        quitButton = GameUI.MakeButton(content, "종료", new Vector2(200f, -160f), new Vector2(340f, 90f));
    }

    void Update()
    {
        if (!flow) return;
        // 플레이 시간 = 판 시작(RunState 교체) ~ 클리어
        if (trackedRun != flow.Run)
        {
            trackedRun = flow.Run;
            runStartTime = Time.time;
        }

        bool ended = flow.State == GameState.Cleared || flow.State == GameState.Dead;
        if (ended && !shown) Show();
        if (!ended && shown)
        {
            shown = false;
            content.gameObject.SetActive(false);
        }
    }

    void Show()
    {
        shown = true;
        int seconds = Mathf.FloorToInt(Time.time - runStartTime);
        bool dead = flow.State == GameState.Dead;
        title.text = dead ? "게임 오버" : $"{flow.TimeText} 도달";
        var subtitle = content.Find("Subtitle")?.GetComponent<TextMeshProUGUI>();
        if (subtitle) subtitle.text = dead ? "시간이 다 흘렀다" : "시험판 클리어";
        var label = growthButton.GetComponentInChildren<TextMeshProUGUI>();
        if (label) label.text = "다시 시작";
        detail.text = $"{flow.Persistent.day}일째\n플레이 시간 {seconds / 60:00}:{seconds % 60:00}";
        content.gameObject.SetActive(true);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(growthButton.gameObject);
    }

    void Restart() => flow.StartNextCycle();

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
