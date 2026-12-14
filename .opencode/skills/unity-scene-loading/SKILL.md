---
name: unity-scene-loading
metadata:
  category: editor-scenes
description: Loads and unloads Unity scenes without duplicating singletons — one SceneLoader owned by a Bootstrap scene, additive loading with SetActiveScene, transitions, and a single rule for which objects are persistent and which belong to a level. Use when building the loading flow, when two EventSystems or AudioListeners appear, when spawned objects land in the wrong scene, or when a level transition leaves objects behind.
---

# Scene loading

## Purpose

Loading is not `LoadScene` in a button handler. It is a workflow with **one owner**, and that owner decides what persists and what dies with the level.

The rule that prevents almost every bug here: **the scene set defines the singletons, not the individual scene.**

## When this applies

- Creating the Bootstrap scene or the loading flow.
- Moving between menu, levels and settings.
- Two `EventSystem`s, two `AudioListener`s or duplicated managers.
- Objects appearing in the wrong scene after a load.
- A transition that leaves the previous level running.

## When it does not apply

| If the job is… | Use |
|---|---|
| Scene layout, containers, static flags | `unity-scene-hierarchy` |
| What persists in audio, UI or post-processing | this skill, section "Ownership" |
| Addressables and asset bundles | planned; this skill covers scenes only |
| Loading a Prefab, not a scene | `unity-prefabs` |

---

## Decision: single or additive

| Situation | Mode |
|---|---|
| One scene at a time, menu replaces level | `LoadSceneMode.Single` |
| Persistent systems plus a level | Additive, with a Bootstrap |
| Level plus a UI scene loaded separately | Additive, two loads |
| Streaming open-world chunks | Additive, many loads |

Rule: **if anything must survive a level change, load additively.** With `Single`, everything not marked `DontDestroyOnLoad` is destroyed.

Do not use `DontDestroyOnLoad` as the default. It is the escape hatch; a Bootstrap that is never unloaded is the design.

---

## The SceneLoader

One component, in the Bootstrap scene, never unloaded.

`````csharp
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Mirrors the loader in unity-scene-loading/SKILL.md.</summary>
public class SceneLoader : MonoBehaviour
{
    [SerializeField] private CanvasGroup _fade;
    [SerializeField] private float _minimumLoadTime = 0.4f;

    private string _currentLevel;
    private bool _isLoading;

    public event Action<Scene> LevelLoaded;
    public bool IsLoading => _isLoading;

    public IEnumerator LoadLevel(string sceneName)
    {
        // One load at a time: a second click must not start a competing coroutine.
        if (_isLoading)
        {
            Debug.LogWarning($"Already loading a level; ignoring '{sceneName}'.", this);
            yield break;
        }

        // Loading the current level additively would duplicate it; do nothing.
        if (sceneName == _currentLevel)
        {
            Debug.Log($"'{sceneName}' is already the current level.", this);
            yield break;
        }

        // Validate before touching anything: never unload a level for a scene that cannot load.
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene '{sceneName}' is not in Build Settings.", this);
            yield break;
        }

        _isLoading = true;
        try
        {
            yield return Fade(1f);

            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (load == null)
            {
                Debug.LogError($"Could not start loading '{sceneName}'.", this);
                yield return Fade(0f);
                yield break;
            }

            float start = Time.unscaledTime;
            while (!load.isDone) yield return null;
            while (Time.unscaledTime - start < _minimumLoadTime) yield return null;

            var scene = SceneManager.GetSceneByName(sceneName);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError($"'{sceneName}' loaded but is not available.", this);
                yield return Fade(0f);
                yield break;
            }

            // New level is loaded: make it active before anything is instantiated into it.
            SceneManager.SetActiveScene(scene);

            if (!string.IsNullOrEmpty(_currentLevel))
            {
                var previous = SceneManager.GetSceneByName(_currentLevel);
                if (previous.isLoaded)
                {
                    var unload = SceneManager.UnloadSceneAsync(previous);
                    if (unload != null) yield return unload;
                    else Debug.LogWarning($"Could not unload '{previous.name}'.", this);
                }
            }

            _currentLevel = sceneName;

            // A throwing subscriber must not leave the screen black.
            try { LevelLoaded?.Invoke(scene); }
            catch (Exception exception) { Debug.LogException(exception, this); }

            yield return Fade(0f);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private IEnumerator Fade(float target)
    {
        if (_fade == null) yield break;

        float start = _fade.alpha;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
        {
            _fade.alpha = Mathf.Lerp(start, target, t);
            yield return null;
        }
        _fade.alpha = target;
    }
}
```

Rules the code encodes:

1. **One load at a time.** `_isLoading` ignores a second request instead of starting a competing coroutine; two clicks would race and both would unload the previous level.
2. **Loading the current level is a no-op.** Additively loading it again duplicates it, and the unload may remove the wrong copy.
3. **Validate the scene before unloading anything.** `CanStreamedLevelBeLoaded` is the check; without it, a missing scene leaves a black screen with the previous level already gone.
4. **Load, then unload.** The old level dies only after the new one is loaded and active, and the unload result is checked.
5. **`SetActiveScene` before instantiating**, and before unloading the previous level, so nothing new is created in the scene that is about to disappear.
6. **`LevelLoaded` is invoked inside `try`/`catch`**, so a throwing subscriber cannot leave the screen black.
7. **Level initialization goes through `LevelLoaded`**, not `Awake`: when the level's `Awake` runs, it is not the active scene yet.
8. **Unscaled time in the fade**, or it never finishes while paused.

Reloading the current level is deliberately **not** part of `LoadLevel`: a reload unloads and loads the same scene, which is a different flow. If the game needs it, add a separate `ReloadCurrent` that unloads first and then loads.

Full workflow, async progress and failure handling: `references/additive-loading.md`.

---

## Ownership

The canonical rule for what survives a level change.

| Object | Owner | Rule |
|---|---|---|
| `EventSystem` | Bootstrap | Exactly one active across the loaded scenes |
| `AudioListener` | Main camera of the active scene | Exactly one active; disable the others |
| Global `Volume` | Bootstrap | One base look; local volumes stay with their level |
| Managers (`GameManager`, `AudioManager`, `SaveManager`) | Bootstrap | Persistent; never duplicated in a level |
| `SceneLoader` | Bootstrap | One; it is the only thing that calls `LoadSceneAsync` |
| Main camera | The level, unless the game uses one persistent camera | One active camera, or an explicit stack |
| UI canvas | The level, except persistent UI | Persistent UI lives in the Bootstrap |
| Spawned objects | The active scene | Set the active scene first |

Why it matters: with additive loading, "one per scene" produces two of everything. Unity warns for the listener, silently double-processes input for the `EventSystem`, and applies the wrong post-processing look.

Details and the failure modes: `references/ownership.md`.

---

## Transitions

| Transition | Do | Do not |
|---|---|---|
| Fade | `CanvasGroup.alpha` in the Bootstrap | A full-screen image per level |
| Loading bar | `AsyncOperation.progress` (0 to 0.9, then 1 on activation) | A fake timer that never matches the load |
| Minimum duration | Hold the screen for ~0.4 s | Show a flash for 40 ms on a fast load |
| Unload | `UnloadSceneAsync` after the fade | Unload before, leaving an empty frame |

A load that finishes in 50 ms feels broken if the screen disappears instantly. The minimum duration is a design decision, not a bug.

---

## Verification before delivery

- [ ] Exactly one `SceneLoader`, in a scene that is never unloaded.
- [ ] Only the loader calls `LoadSceneAsync`.
- [ ] Every load checks for `null` and reports the scene name.
- [ ] `SetActiveScene` runs before any instantiation.
- [ ] The previous level unloads after the transition.
- [ ] One active `EventSystem`, `AudioListener` and global `Volume` across the loaded set.
- [ ] No `DontDestroyOnLoad` outside the Bootstrap.
- [ ] Fades use unscaled time.

## Delivery

1. **Created/changed** — loader, Bootstrap scene, loading UI, unload logic.
2. **Location** — `Assets/` paths and the scene that owns the loader.
3. **How to edit** — the loader's serialized fields; Build Settings scene list and order.
4. **Still manual** — scenes to add to Build Settings, and transitions to tune by playing.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| `LoadScene` in a button handler | No fade, no unload, no owner | One `SceneLoader` |
| `DontDestroyOnLoad` on managers found in levels | Duplicates on every load | Bootstrap owns them |
| Active scene never set | Objects spawn in the previous scene | `SetActiveScene` first |
| Two `EventSystem`s | Double clicks, broken input | One, in the Bootstrap |
| Two `AudioListener`s | Broken spatialisation | Disable the extra |
| Unload before the fade | Black frame with nothing | Unload after |
| `timeScale`-dependent fade | Never finishes while paused | `unscaledDeltaTime` |
| Scene missing from Build Settings | `null` operation, silent failure | Check and log the name |
| Unloading the Bootstrap | Every persistent system dies | Never unload it |

## References

| File | Read it when… |
|---|---|
| `references/additive-loading.md` | Writing the loader, async progress, failure cases |
| `references/ownership.md` | Deciding what persists, or debugging duplicated singletons |
