# Prefab Mode and Editor API

Reference for `unity-prefabs`. All code here belongs in an `Editor/` folder.

---

## 1. Prefab Mode from script

```csharp
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

static void OpenPrefab(string path)
{
    var stage = PrefabStageUtility.OpenPrefab(path);
    if (stage == null) { Debug.LogError($"Could not open {path}"); return; }

    var root = stage.prefabContentsRoot;
    // edit root here

    stage.ClearDirtiness();          // discard, or leave dirty to save on exit
}
```

| API | Returns |
|---|---|
| `PrefabStageUtility.OpenPrefab(path)` | The opened `PrefabStage`, or `null` |
| `PrefabStageUtility.GetCurrentPrefabStage()` | The open stage, or `null` in the main scene |
| `stage.prefabContentsRoot` | The Prefab's root `GameObject` |
| `StageUtility.GoToMainStage()` | Back to the scene |

Prefer `OpenPrefab` over opening the asset with `AssetDatabase.OpenAsset`: it gives you the stage and a clean way back.

---

## 2. Editing without opening anything

```csharp
static void EditPrefabInPlace(string path)
{
    using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
    {
        var root = scope.prefabContentsRoot;

        if (!root.TryGetComponent(out Enemy enemy))
            root.AddComponent<Enemy>();

        // Saved to the asset when the scope is disposed.
    }
}
```

- No scene is opened, no stage is created, nothing can be left dirty.
- If an exception is thrown inside the block, the scope still disposes and saves what was changed so far. Keep the block small and deterministic.
- Do not call `AssetDatabase.SaveAssets` inside the block.

---

## 3. Creating and updating assets

```csharp
// From a scene object, keeping the instance linked
var prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
    go, "Assets/Prefabs/Enemy_Grunt.prefab", InteractionMode.UserAction);

// From an object that is not in a scene
var asset = PrefabUtility.SaveAsPrefabAsset(go, "Assets/Prefabs/Enemy_Grunt.prefab");

// Instantiate keeping the link (Editor only)
var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);
Undo.RegisterCreatedObjectUndo(instance, "Instantiate Enemy_Grunt");
```

`Object.Instantiate` in the Editor produces a clone with no link: it cannot be reverted, applied or updated, and the mistake is invisible until someone edits the asset and wonders why that one object did not change.

---

## 4. Validating a Prefab before delivering

```csharp
using System.Linq;
using UnityEditor;
using UnityEngine;

static bool ValidatePrefab(string path)
{
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    if (prefab == null) { Debug.LogError($"Prefab not found: {path}"); return false; }

    bool ok = true;

    // Missing scripts show up as null entries
    foreach (var mb in prefab.GetComponentsInChildren<MonoBehaviour>(true))
    {
        if (mb == null)
        {
            Debug.LogError($"[Prefab] Missing script in {path}", prefab);
            ok = false;
        }
    }

    // Root must be at identity
    var t = prefab.transform;
    if (t.localPosition != Vector3.zero || t.localRotation != Quaternion.identity || t.localScale != Vector3.one)
    {
        Debug.LogWarning($"[Prefab] Root transform is not at identity: {path}", prefab);
    }

    return ok;
}
```

References to assets are legitimate; references to scene objects serialize as `null` in the asset and only fail at load. The reliable check is instantiating the Prefab in a scene and inspecting it (section 5).

---

## 5. Instantiating for a test

The fastest way to prove a Prefab is self-contained:

```csharp
var scene = EditorSceneManager.NewPreviewScene();
var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

// inspect instance here

EditorSceneManager.ClosePreviewScene(scene);
```

Anything that is null or wrong here will be null or wrong in the game.

---

## 6. Common API mistakes

| Mistake | Result | Fix |
|---|---|---|
| `Object.Instantiate` in the Editor | Clone with no link | `PrefabUtility.InstantiatePrefab` |
| Editing the stage root without `Undo` | No `Ctrl+Z` for the stage | `Undo.RegisterCreatedObjectUndo` / `RecordObject` |
| Leaving the stage dirty after a tool runs | Half-applied Prefab | `stage.ClearDirtiness()` or finish the edit |
| `SaveAsPrefabAsset` on a connected instance | Duplicate asset | `SaveAsPrefabAssetAndConnect` |
| Applying overrides with `AutomatedAction` in a shared asset | Silent project-wide change | `UserAction`, or property-level apply |
| Reading `prefab.transform` before `LoadAssetAtPath` completes | Null reference | Check the load result |
