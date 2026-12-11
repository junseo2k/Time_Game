using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[RequireComponent(typeof(GameFlow))]
public sealed class ChapterDialogue : MonoBehaviour
{
    const float DefaultPanelHeight = 187f;

    [SerializeField, Min(0.1f)] float secondsPerLine = 3f;
    [Header("대화창 배치")]
    [SerializeField, Range(0.5f, 1f)] float panelWidth = 0.84f;
    [SerializeField, Range(0f, 1f)] float panelCenter = 0.5f;
    [SerializeField, Range(0f, 360f)] float panelBottom = 112f;
    [SerializeField, Range(130f, 320f)] float panelHeight = DefaultPanelHeight;
    [SerializeField] UnityEvent bossThresholdReached = new();
    [SerializeField] UnityEvent clockTurned = new();

    public static bool IsShowing { get; private set; }
    static readonly HashSet<ChapterScene> seen = new();
    static readonly (string speaker, string text)[] Rebirth =
    {
        ("태양신", "밤이라."),
        ("태양신", "해가 지는 쪽에서 눈을 뜨다니."),
        ("태양신", "순서가 틀렸다."),
        ("태양신", "내 것을 훔친 자들이 이 밤 어딘가에 있겠지."),
        ("태양신", "하나씩 돌려받으면 될 일이다.")
    };
    // Docs/Story/Dialogue/Ch1_19.md 4·6절. 시종은 반말, 동기는 대사로 암시하지 않는다.
    static readonly (string speaker, string text)[] FirstBossIntro =
    {
        ("19시의 시종", "멈춰. 여긴 수로야."),
        ("태양신", "물이 흐르다 말라 버리고, 마른 땅에서 다시 물이 솟는구나."),
        ("태양신", "그것은 내 권능이다. 돌려놓아라."),
        ("태양신", "제대로 다루지도 못하면서 쥐고 있을 물건이 아니다."),
        ("19시의 시종", "돌려줄 생각 없어.")
    };
    static readonly (string speaker, string text)[] FirstBossVictory =
    {
        ("19시의 시종", "마른 쪽이 자꾸 짙어져."),
        ("19시의 시종", "언제부터였는지 모르겠어.")
    };

    GameFlow flow;
    GameObject canvasRoot, panel;
    RectTransform panelRect;
    TextMeshProUGUI speakerText, lineText;
    Coroutine playback;
    Action completion;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSeenScenes() { seen.Clear(); IsShowing = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap() => GameScene.WhenLoaded(() =>
    {
        var gameFlow = FindAnyObjectByType<GameFlow>();
        if (gameFlow && !gameFlow.GetComponent<ChapterDialogue>())
            gameFlow.gameObject.AddComponent<ChapterDialogue>();
    });

    void OnEnable()
    {
        flow = GetComponent<GameFlow>();
        flow.ChapterSceneRequested += Play;
        flow.FirstBossClockTurned += NotifyClockTurned;
        flow.RunReset += ResetScene;
    }

    void OnDisable()
    {
        flow.ChapterSceneRequested -= Play;
        flow.FirstBossClockTurned -= NotifyClockTurned;
        flow.RunReset -= ResetScene;
        var pending = completion;
        ResetScene();
        if (flow.isActiveAndEnabled && gameObject.scene.isLoaded) pending?.Invoke();
    }

    void OnDestroy()
    {
        if (canvasRoot) Destroy(canvasRoot);
    }

    void Play(ChapterScene scene, Action onComplete)
    {
        completion = onComplete;
        playback = StartCoroutine(PlayScene(scene));
    }

    IEnumerator PlayScene(ChapterScene scene)
    {
        yield return null;
        if (scene == ChapterScene.FirstBossIntro) bossThresholdReached.Invoke();

        if (completion == null) yield break;
        if (!seen.Contains(scene))
        {
            BuildView();
            yield return ShowLines(scene);
            seen.Add(scene);
        }

        playback = null;
        Complete();
    }

    void NotifyClockTurned() => clockTurned.Invoke();

    IEnumerator ShowLines(ChapterScene scene)
    {
        var lines = scene switch
        {
            ChapterScene.Rebirth => Rebirth,
            ChapterScene.FirstBossIntro => FirstBossIntro,
            _ => FirstBossVictory
        };

        panel.SetActive(true);
        IsShowing = true;
        foreach (var line in lines)
        {
            speakerText.text = line.speaker;
            lineText.text = line.text;
            float remaining = Mathf.Max(0.1f, secondsPerLine);
            // Start on the next frame so the key that entered this scene cannot skip its first line.
            yield return null;
            while (remaining > 0f)
            {
                if (!TimeControl.IsStopped)
                {
                    var keyboard = Keyboard.current;
                    if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame ||
                        keyboard.numpadEnterKey.wasPressedThisFrame)) break;
                    remaining -= Time.unscaledDeltaTime;
                }
                yield return null;
            }
        }

        // Defer the next screen until Enter is no longer a submit press in this frame.
        yield return null;
    }

    void Complete()
    {
        var done = completion;
        ResetScene();
        done?.Invoke();
    }

    void ResetScene()
    {
        if (playback != null) StopCoroutine(playback);
        playback = null;
        completion = null;
        if (panel) panel.SetActive(false);
        IsShowing = false;
    }

    void BuildView()
    {
        if (panel) return;
        canvasRoot = new GameObject("ChapterDialogueCanvas");
        canvasRoot.transform.SetParent(transform, false);
        GameUI.AddCanvas(canvasRoot, 50);
        canvasRoot.GetComponent<UnityEngine.UI.CanvasScaler>().matchWidthOrHeight = 1f;

        var background = GameUI.MakeImage(canvasRoot.transform, "Dialogue", new Color(0.04f, 0.05f, 0.07f, 0.92f));
        background.raycastTarget = false;
        panelRect = background.rectTransform;
        ApplyPanelLayout();
        panel = background.gameObject;

        speakerText = AddText(background.transform, "", 30f, GameUI.Gold, 122f, 174f);
        lineText = AddText(background.transform, "", 36f, Color.white, 50f, 127f);
        AddText(background.transform, "Enter  다음", 22f, Color.white, 10f, 46f);
    }

    void ApplyPanelLayout()
    {
        float halfWidth = panelWidth / 2f;
        float center = Mathf.Clamp(panelCenter, halfWidth, 1f - halfWidth);
        panelRect.anchorMin = new Vector2(center - halfWidth, 0f);
        panelRect.anchorMax = new Vector2(center + halfWidth, 0f);
        panelRect.offsetMin = new Vector2(0f, panelBottom);
        panelRect.offsetMax = new Vector2(0f, panelBottom + panelHeight);
    }

#if UNITY_EDITOR
    void LateUpdate()
    {
        if (panel && panel.activeSelf) ApplyPanelLayout();
    }
#endif

    static TextMeshProUGUI AddText(Transform parent, string value, float size, Color color, float bottom, float top)
    {
        var text = GameUI.MakeText(parent, value, size, color, TextAlignmentOptions.MidlineLeft);
        var rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, bottom / DefaultPanelHeight);
        rect.anchorMax = new Vector2(1f, top / DefaultPanelHeight);
        rect.offsetMin = new Vector2(28f, 0f);
        rect.offsetMax = new Vector2(-28f, 0f);
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = 18f;
        return text;
    }
}
