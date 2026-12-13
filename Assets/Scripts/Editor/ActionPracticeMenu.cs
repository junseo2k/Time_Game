using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

static class ActionPracticeMenu
{
    const string Menu = "Tools/전투 시뮬레이터/잡몹 기본 1타";
    const string PendingKey = "TimeGame.ActionPractice.Pending";

    [InitializeOnLoadMethod]
    static void Register() => EditorApplication.playModeStateChanged += OnPlayModeChange;

    [MenuItem(Menu)]
    static void Open()
    {
        if (EditorApplication.isPlaying) Launch();
        else
        {
            SessionState.SetBool(PendingKey, true);
            EditorApplication.isPlaying = true;
        }
    }

    static void OnPlayModeChange(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PendingKey, false)) return;
        SessionState.EraseBool(PendingKey);
        EditorApplication.delayCall += Launch;
    }

    static void Launch()
    {
        if (!Application.isPlaying || Object.FindAnyObjectByType<ActionEncounter>() || TimeControl.IsStopped) return;
        var roots = Enumerable.Range(0, SceneManager.sceneCount)
            .Select(SceneManager.GetSceneAt)
            .Where(scene => scene.isLoaded)
            .SelectMany(scene => scene.GetRootGameObjects())
            .Where(root => root.activeSelf).ToArray();
        var practice = ActionEncounter.Open(false, new TimeWallet(60, 60), null);
        practice.IsolatePractice(roots);
    }
}
