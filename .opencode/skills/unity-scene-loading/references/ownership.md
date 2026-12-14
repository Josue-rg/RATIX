# Persistent objects and ownership

Reference for `unity-scene-loading`. The table that decides what survives a level change, and what breaks when two scenes both own the same thing.

---

## 1. The rule

**The loaded scene set owns the singletons, not each scene.**

With a single scene loaded, "one per scene" and "one active" are the same sentence. With additive loading they are not, and the difference produces duplicates.

---

## 2. Ownership table

| Object | Owner | Rule | If duplicated |
|---|---|---|---|
| `EventSystem` | Bootstrap | One active across loaded scenes | Double input, buttons fire twice |
| `AudioListener` | Main camera of the active scene | One active; disable the rest | Unity warning, broken spatialisation |
| Global `Volume` | Bootstrap | One base look | The last one wins unpredictably |
| Managers | Bootstrap | One each, never in a level | Two scores, two save systems |
| `SceneLoader` | Bootstrap | One, and it is the only loader | Two loads racing |
| Persistent UI | Bootstrap | Pause, fade, notifications | Duplicate pause menus |
| Main camera | Level, unless the game uses one persistent camera | One active camera | Wrong audio listener, double render |
| Level UI | Level | Recreated with the level | — |
| Spawned objects | The active scene | Requires `SetActiveScene` | Objects in the wrong scene |
| `DontDestroyOnLoad` objects | Whoever created them | Only the Bootstrap uses it | Leaks across levels |

---

## 3. Bootstrap tree

```
Bootstrap
├── MANAGERS
│   ├── GameManager
│   ├── AudioManager
│   ├── SaveManager
│   └── SceneLoader
└── PERSISTENT_UI
    ├── Canvas_Fade
    ├── Canvas_Pause
    ├── Canvas_Notifications
    └── EventSystem
```

The Bootstrap scene is never unloaded. It has no gameplay and no level geometry.

---

## 4. What happens without the rule

| Setup | Result |
|---|---|
| EventSystem in Bootstrap and in the level | Two systems; the first that answers consumes the click, so buttons seem to work "sometimes" |
| AudioListener on the Bootstrap camera and the level camera | Warning in the console, audio pans from the wrong position |
| Global Volume in Bootstrap and in the level | The result depends on load order; the look changes per scene |
| `GameManager` in every level | State resets on every load, or two managers fight for the same singleton |
| No `SetActiveScene` | Spawned objects are parented into the Bootstrap and never unloaded |

---

## 5. When a level needs a manager

Some systems are per-level: a wave spawner, a level controller, a boss state machine.

| Question | Answer |
|---|---|
| Does it survive a level change? | No → per-level, in `SYSTEMS` |
| Does it hold data across levels? | Yes → Bootstrap |
| Does it need the level to exist first? | Yes → per-level, initialized by the loader |

A per-level manager is initialized by the loader **after** `SetActiveScene`, not in its own `Awake`: at `Awake` time the level may not be the active scene yet.

```csharp
// Bootstrap
loader.LevelLoaded += scene =>
{
    var level = FindLevelController(scene);   // or a registry
    level?.Initialize();
};
```

```csharp
// Level: no Awake that spawns permanent objects
public class LevelController : MonoBehaviour
{
    [SerializeField] private Transform _spawnRoot;

    public void Initialize()
    {
        // safe: the level is the active scene now
    }
}
```

An `Awake` in a level that calls `Instantiate` puts the objects in whatever scene was active at that moment — often the menu or the Bootstrap, where they are never unloaded.

---

## 6. `DontDestroyOnLoad`

```csharp
DontDestroyOnLoad(gameObject);
```

- Moves the object to a hidden `DontDestroyOnLoad` scene that is never unloaded.
- It is a workaround for an object that should have been in the Bootstrap.
- A scene object with `DontDestroyOnLoad` that is destroyed once will not come back: a level reload does not recreate it.
- Use it for nothing outside the Bootstrap.

---

## 7. Checklist

- [ ] Exactly one `EventSystem`, in the Bootstrap.
- [ ] Exactly one active `AudioListener`.
- [ ] Exactly one global `Volume`.
- [ ] Managers only in the Bootstrap.
- [ ] `DontDestroyOnLoad` only in the Bootstrap.
- [ ] Level managers initialized after `SetActiveScene`.
- [ ] Persistent UI in the Bootstrap, level UI in the level.
