using UnityEditor;
using UnityEngine;

public static class MissingScriptFinder
{
    [MenuItem("Tools/Diagnostics/Find Missing Scripts")]
    public static void Find()
    {
        int total = 0;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (EditorUtility.IsPersistent(go) || !go.scene.IsValid() || !go.scene.isLoaded) continue;
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (count == 0) continue;
            total += count;
            string path = go.name;
            for (Transform t = go.transform.parent; t != null; t = t.parent)
                path = t.name + "/" + path;
            Debug.LogWarning($"Missing scripts ({count}): {go.scene.path} / {path}", go);
        }
        Debug.Log($"Loaded scenes: {total} missing script components.");
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                    Debug.LogWarning($"Missing script in prefab: {path} / {t.name}", t.gameObject);
        }
    }
}