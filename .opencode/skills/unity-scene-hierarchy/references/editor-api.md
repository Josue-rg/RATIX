# Editor API recipes (scenes)

Reference for `unity-scene-hierarchy`. All of this code belongs in an `Editor/` folder (or an assembly that references `UnityEditor`).

Always use `Undo` and save the scene: without it, the user loses `Ctrl+Z` and the work never reaches disk.

Prefab-specific recipes (`PrefabUtility`, `EditPrefabContentsScope`, Prefab Stage) live in `unity-prefabs`.

---

## 1. Create a container

```csharp
using UnityEditor;
using UnityEngine;

static GameObject CreateContainer(string name, Transform parent = null)
{
    var go = new GameObject(name);
    Undo.RegisterCreatedObjectUndo(go, "Create container " + name);

    if (parent != null)
        Undo.SetTransformParent(go.transform, parent, "Parent " + name);

    go.transform.localPosition = Vector3.zero;
    go.transform.localRotation = Quaternion.identity;
    go.transform.localScale = Vector3.one;
    return go;
}
```

---

## 2. Parent and reset

`Undo.SetTransformParent` keeps the world position. That is exactly why you reset the local transform afterwards:

```csharp
static void Parent(Transform child, Transform parent)
{
    Undo.SetTransformParent(child, parent, "Parent " + child.name);
    Undo.RecordObject(child, "Reset local transform");

    child.localPosition = Vector3.zero;
    child.localRotation = Quaternion.identity;
    child.localScale = Vector3.one;

    EditorUtility.SetDirty(child);
}
```

If the local offset is deliberate (a weapon anchored to a hand), **do not** reset it: document the value.

---

## 3. Delete without leaving garbage

```csharp
if (temporary != null)
    Undo.DestroyObjectImmediate(temporary);
```

`Object.Destroy` does not exist in Editor mode outside Play Mode. `DestroyImmediate` without `Undo` leaves an undeletable-with-undo removal.

Rule: if you created a helper to compute something, delete it in the same method.

---

## 4. Modify components with Undo

```csharp
Undo.RecordObject(component, "Change " + nameof(component));
component.something = newValue;
EditorUtility.SetDirty(component);
```

Without `RecordObject`, the change never enters the undo history.

---

## 5. Save and dirty the scene

```csharp
using UnityEditor.SceneManagement;

var scene = EditorSceneManager.GetActiveScene();
EditorSceneManager.MarkSceneDirty(scene);
EditorSceneManager.SaveScene(scene);
```

Save to another path:

```csharp
EditorSceneManager.SaveScene(scene, "Assets/Scenes/Gameplay_Level01.unity");
```

---

## 6. Create and open scenes

```csharp
var scene = EditorSceneManager.NewScene(
    NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

EditorSceneManager.SaveScene(scene, "Assets/Scenes/Gameplay_Level01.unity");

// Open additively
EditorSceneManager.OpenScene("Assets/Scenes/UI_HUD.unity", OpenSceneMode.Additive);

// Set the active scene before instantiating
SceneManager.SetActiveScene(scene);
```

If you never set the active scene, new objects land in the wrong scene and appear to "disappear".

---

## 7. Hierarchy auditor (copy and use)

`Assets/Editor/HierarchyAudit.cs`. Detects the problems from the skill's checklist.

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HierarchyAudit
{
    [MenuItem("Tools/Audit/Check Hierarchy")]
    static void Check()
    {
        var scene = SceneManager.GetActiveScene();
        int issues = 0;

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.transform.childCount == 0)
            {
                Debug.LogWarning($"[Hierarchy] Loose object at the root: {root.name}", root);
                issues++;
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.childCount > 0 && !IsUniform(t.localScale))
                {
                    Debug.LogWarning($"[Hierarchy] Non-uniform scale on a parent: {t.name}", t);
                    issues++;
                }

                if (t.name.Contains("(1)") || t.name.Contains("(Clone)") || t.name.EndsWith(" Copy"))
                {
                    Debug.LogWarning($"[Hierarchy] Auto-generated name: {t.name}", t);
                    issues++;
                }
            }
        }

        Debug.Log(issues == 0
            ? $"[Hierarchy] {scene.name}: no issues."
            : $"[Hierarchy] {scene.name}: {issues} issue(s).");
    }

    static bool IsUniform(Vector3 s) =>
        Mathf.Abs(s.x - s.y) < 0.001f && Mathf.Abs(s.y - s.z) < 0.001f;
}
```

---

## 8. Common API mistakes

| Mistake | Cause | Fix |
|---|---|---|
| `NullReferenceException` around `Undo` | `Undo` called outside an Editor context | Keep the script in `Editor/` |
| The change did not save | Missing `SetDirty` or `SaveScene` | `EditorUtility.SetDirty` + `MarkSceneDirty` |
| The object shows up in another scene | Active scene was not set | `SceneManager.SetActiveScene` |
| `Object.Destroy` does not compile | Does not exist in Editor mode outside Play Mode | `Undo.DestroyObjectImmediate` |
