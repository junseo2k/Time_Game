using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 열린 씬에서 스크립트가 지워진 빈 컴포넌트 칸을 없앤다 (2026-12-08 실시간 코드 삭제 뒤 정리용)
static class MissingScriptCleaner
{
    [MenuItem("Tools/씬 빈 스크립트 정리")]
    static void Clean()
    {
        if (Application.isPlaying) return;
        int removed = 0;
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var root in scene.GetRootGameObjects())
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            if (count == 0) continue;
            Undo.RegisterCompleteObjectUndo(t.gameObject, "빈 스크립트 정리");
            removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }
        if (removed > 0) EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"[MissingScriptCleaner] {scene.name}: 빈 스크립트 {removed}개 제거");
    }
}
