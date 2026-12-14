# Lifecycle and execution order

Reference for `unity-script-architecture`. Most "it works sometimes" bugs in Unity are an ordering assumption.

---

## 1. The full order, for one object

```
Awake           once, when created (if the GameObject is active)
OnEnable        every time the component becomes active
Start           once, before the first Update, only if enabled
FixedUpdate     0..n times per frame, before Update
Update          once per frame
LateUpdate      once per frame, after every Update
OnDisable       when disabled or destroyed
OnDestroy       on destroy, scene unload, play stop
```

There is no `OnEnable` after `OnDestroy`, and `OnDisable` always runs before `OnDestroy`.

---

## 2. What is guaranteed, and what is not

| Guarantee | Status |
|---|---|
| `Awake` before `OnEnable` before `Start` on the same object | Guaranteed |
| All `Awake` of a loaded scene before the first `Start` | Guaranteed |
| Order between **different** objects | **Not guaranteed** |
| `Start` of A before `Awake` of a runtime-instantiated B | No |
| `LateUpdate` after every `Update` | Guaranteed |
| `FixedUpdate` before `Update` in the same frame | Guaranteed |

The dangerous one is the third. A scene loads, `Player.Start` runs before `Enemy.Awake` finishes if the enemy was instantiated by a spawner at runtime.

**Rule: `Start` is not a synchronization point.** It is only "once, before my first update".

---

## 3. Inactive objects

| Situation | `Awake` | `OnEnable` | `Start` |
|---|---|---|---|
| GameObject active at load | Runs | Runs | Runs |
| GameObject inactive at load | **Deferred** until first activation | On activation | On activation, before first `Update` |
| Component disabled, GameObject active | Runs | Not until enabled | Not until enabled |
| Instantiated inactive | Deferred | On activation | On activation |

Consequence: a pooled object created inactive has never run `Awake`. Initialize it when it is first activated, or make pooling explicit (`pool.Get()` initializes on first use).

---

## 4. Script Execution Order

`Project Settings → Script Execution Order` defines a numeric order for specific classes. It affects all event functions (`Awake`, `Update`, etc.) for those classes.

Use it when:

- A manager must always update before its consumers (input before movement).
- A camera must always update after the target.

Do not use it when:

- A simple explicit initialization from a bootstrapper solves it.
- You would need to add 12 entries. At that point the architecture has a hub problem.

---

## 5. Coroutines

```csharp
void OnEnable() => _routine = StartCoroutine(Tick());

void OnDisable()
{
    if (_routine != null) StopCoroutine(_routine);
    _routine = null;
}
```

- A coroutine stops when the **GameObject** is deactivated or destroyed. It keeps running if only the component is disabled.
- `yield return null` waits one frame and does not allocate per iteration.
- `new WaitForSeconds(t)` allocates every time. Cache it in a field if the value is constant.
- Starting the same coroutine twice creates two instances; guard with a handle.

Common leak: a coroutine restarted in `Update` without stopping the previous one. Each call adds an instance.

---

## 6. Common ordering bugs and their fixes

| Symptom | Cause | Fix |
|---|---|---|
| `NullReferenceException` on first frame only | `Start` read a reference another object sets in its own `Start` | Serialized reference, or lazy resolve on first use |
| Works in the Editor, not in a build | Relied on scene order that happens to be alphabetical | Explicit initialization |
| Event fires before the listener exists | Listener subscribes in `Start` | Subscribe in `OnEnable`, or use a channel |
| Camera jitter | Follow logic in `Update` | `LateUpdate` |
| Physics jitter | Movement applied in `Update` to a `Rigidbody` | `FixedUpdate`: velocity/`AddForce` for a dynamic body, `MovePosition` only for a kinematic one |
| Movement stops when `timeScale = 0` | Logic in `FixedUpdate` | Move non-physical logic to `Update` |

---

## 7. Initialization pattern when order matters

When B must be ready before A starts:

```csharp
// The bootstrapper owns the order, explicitly.
public class GameBootstrap : MonoBehaviour
{
    [SerializeField] private World _world;
    [SerializeField] private Player _player;

    void Awake()
    {
        _world.Initialize();     // creates what the player needs
        _player.Initialize(_world);  // explicit dependency
    }
}
```

Explicit beats implicit. A bootstrapper that calls `Initialize` in a visible order is readable; a stack of `Start` methods that happen to run in the right order is a time bomb.
