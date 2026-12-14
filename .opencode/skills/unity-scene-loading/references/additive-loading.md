# Additive loading

Reference for `unity-scene-loading`. The workflow, the async details and the failures that happen silently.

---

## 1. The flow

```
Bootstrap (loaded once, never unloaded)
   │
   ├─ MainMenu        additive
   │     └─ LoadLevel("Gameplay_Level01")
   │           ├─ validate: CanStreamedLevelBeLoaded(level)
   │           ├─ fade in
   │           ├─ LoadSceneAsync(level, Additive)
   │           ├─ wait for isDone + minimum duration
   │           ├─ SetActiveScene(level)
   │           ├─ unload previous level
   │           ├─ LevelLoaded(level)   ← level managers initialize here
   │           └─ fade out
   │
   └─ Gameplay_Level01
```

Only the loader calls `LoadSceneAsync`. Nothing else loads a scene directly, or two loads can race and the second one unloads what the first just built.

Two rules the order protects:

- **Never unload before the new scene is loaded and active.** A missing scene then costs a log line, not the level.
- **Never instantiate before `SetActiveScene`.** Level managers initialize on `LevelLoaded`, because at `Awake` the level is not the active scene yet.

---

## 2. `LoadSceneAsync` details

```csharp
var operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
if (operation == null) { /* not in Build Settings, or name typo */ }
```

| Property | Meaning |
|---|---|
| `isDone` | The scene is loaded and activated |
| `progress` | 0 to 0.9 while loading, jumps to 1 on activation |
| `allowSceneActivation` | Set `false` to hold activation until your fade is ready |

The 0.9 ceiling is not a bug: Unity reserves the last step for activation. A progress bar fed only by `progress` stalls at 90% on every load. Remap it:

```csharp
float displayed = Mathf.Clamp01(operation.progress / 0.9f);
```

Holding activation:

```csharp
operation.allowSceneActivation = false;
while (operation.progress < 0.9f) yield return null;
// show the "press to continue" prompt, or finish the fade
operation.allowSceneActivation = true;
while (!operation.isDone) yield return null;
```

---

## 3. Active scene

```csharp
var scene = SceneManager.GetSceneByName(sceneName);
if (scene.IsValid() && scene.isLoaded) SceneManager.SetActiveScene(scene);
```

The active scene decides where new objects are created. Without it, `Instantiate` puts the player in the menu scene that is still loaded, or in the Bootstrap.

Symptoms of a missing `SetActiveScene`:

- Spawned enemies are not in the Hierarchy of the level you are looking at.
- Lighting settings do not apply to the new objects.
- Unloading the menu destroys the player.

---

## 4. Unloading

```csharp
yield return SceneManager.UnloadSceneAsync(previousSceneName);
```

- Unload **after** the fade, never before.
- Never unload the Bootstrap. Check the name before calling.
- `UnloadSceneAsync` returns `null` for an invalid scene; check it.
- Objects parented to a `DontDestroyOnLoad` root survive; everything else in that scene is destroyed.
- Event subscriptions to destroyed objects leak until the publisher is also destroyed: unsubscribe in `OnDisable` (`unity-script-architecture`).

---

## 5. Failure cases

| Symptom | Cause | Fix |
|---|---|---|
| Black screen after a failed load | Previous level unloaded before validating | Validate with `CanStreamedLevelBeLoaded` first; restore the fade |
| Nothing happens on load | Scene not in Build Settings | Add it; check `LoadSceneAsync == null` |
| Objects spawn in the wrong scene | Active scene not set | `SetActiveScene` after load |
| Two EventSystems | One in Bootstrap, one in level | Level template marks it Bootstrap-only |
| Audio doubles | Two `AudioListener`s | Disable the level's |
| Old level still visible | Not unloaded | `UnloadSceneAsync` after the transition, result checked |
| The same level appears twice | Loading the current level additively | Compare with `_currentLevel` and do nothing |
| Black screen after the load finishes | A `LevelLoaded` subscriber threw | Invoke inside `try`/`catch` |
| Player destroyed on transition | Player instanced into the unloaded scene | Set active scene before instancing |
| Fade never ends | `timeScale = 0` | `unscaledDeltaTime` |
| Scene loads twice | Two callers, or a double click | Only the loader loads; `_isLoading` ignores the second request |

---

## 6. Loading screens

- The screen lives in the **Bootstrap**, not in each level: it must exist before any level loads.
- Use a `CanvasGroup` for the fade and a separate element for the spinner or bar.
- Keep the minimum visible duration around 0.3–0.5 s. A 40 ms flash reads as a glitch.
- `Canvas.sortingOrder` above every level canvas, or a dedicated overlay camera.
- Do not animate the loading screen with `Time.deltaTime` if the game can be paused.

---

## 7. Checklist

- [ ] One loader, in a scene that is never unloaded.
- [ ] Every scene is in Build Settings, in the intended order.
- [ ] `LoadSceneAsync` result checked.
- [ ] Active scene set before instantiating.
- [ ] Previous level unloaded after the transition.
- [ ] Progress remapped from 0.9.
- [ ] Loading screen in the Bootstrap, above everything.
