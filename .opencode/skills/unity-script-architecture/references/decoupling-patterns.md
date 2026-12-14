# Decoupling patterns

Reference for `unity-script-architecture`. Every option here is a trade: clarity against coupling. Pick the cheapest one that does not create a cycle.

---

## 1. The ladder

| Mechanism | Coupling | Visible in Inspector | Cost |
|---|---|---|---|
| Serialized reference | High | Yes | None |
| C# `event` | Low | No | Unsubscribe discipline |
| Interface | Low | No (needs resolution) | `GetComponent` at wiring time |
| `UnityEvent` | Low | Yes | Allocation, slow |
| ScriptableObject channel | Very low | Yes (asset) | Global scope |
| Singleton / static service | Lowest | No | Hidden dependency |

Rule: **start at the top.** A serialized reference is not a sin; a hidden global is.

---

## 2. Serialized reference

```csharp
[SerializeField] private Health _target;
```

Best when the relationship is structural: a player has one health, a turret has one muzzle.

Downside: if the reference is to another system that may not exist, the Inspector can hold `null` and nothing tells you until runtime. Validate it (see `unity-serialized-data`).

---

## 3. C# events

```csharp
public class Health : MonoBehaviour
{
    public event Action<float> Damaged;
    public event Action Died;

    public void Apply(float amount)
    {
        _current -= amount;
        Damaged?.Invoke(amount);
        if (_current <= 0f) Died?.Invoke();
    }
}
```

Rules:

1. **`event`, never a public `Action` field.** The field lets anyone invoke.
2. **Invoke only from the owner.**
3. **Symmetric subscription.** Subscribe in `OnEnable`, remove in `OnDisable`.
4. **Store the delegate when the handler is a lambda** you need to remove:

```csharp
private Action<float> _handler;

void OnEnable()
{
    _handler = amount => Debug.Log(amount);
    _health.Damaged += _handler;
}

void OnDisable() => _health.Damaged -= _handler;
```

5. **Static events leak.** They keep subscribers alive across scene loads. If one is unavoidable, clear it on scene unload:

```csharp
public static event Action LevelCompleted;
public static void Clear() => LevelCompleted = null;
```

Otherwise the next scene's objects receive events from the previous one.

---

## 4. Interfaces

```csharp
public interface IDamageable
{
    void TakeDamage(float amount);
}

public class Enemy : MonoBehaviour, IDamageable { /* ... */ }
public class Crate : MonoBehaviour, IDamageable { /* ... */ }
```

Use when one action must reach unrelated types: damage, interaction, pooling, targeting.

The trap: **an interface field cannot be serialized.**

```csharp
[SerializeField] private IDamageable _target;   // always null
```

Options:

| Need | Solution |
|---|---|
| Reference in the Inspector | Serialize a `MonoBehaviour` and cast, or use a base class |
| Polymorphic serialized data | `[SerializeReference]` (data only) |
| Runtime lookup | `GetComponent<IDamageable>()` once, then cache |
| Many targets | `GetComponentsInChildren<IDamageable>()` at wiring time |

Note: `GetComponent<T>()` works with interfaces in Unity; it does not need a concrete class.

---

## 5. UnityEvent

```csharp
[SerializeField] private UnityEvent _onOpened;
```

Use only when a designer must wire the reaction in the Inspector (UI buttons, level triggers, cutscene hooks).

Costs: allocates, slower than a C# event, and the connection is invisible in code review. Never for code-to-code communication.

---

## 6. ScriptableObject channel

```csharp
[CreateAssetMenu(menuName = "Game/Events/Int Channel")]
public class IntChannel : ScriptableObject
{
    public event Action<int> Raised;
    public void Raise(int value) => Raised?.Invoke(value);
}
```

Use when systems in different scenes must communicate: score, currency, achievements, game state.

Costs: it is a global. Anyone holding the asset can raise, and the subscriber must still unsubscribe on disable or it leaks between scenes.

`unity-serialized-data` covers how to keep the asset free of runtime state.

---

## 7. Singletons and services

Acceptable when the thing is genuinely single for the session: audio, save, time, input source.

```csharp
public class AudioService : MonoBehaviour
{
    public static AudioService Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void OnDestroy() { if (Instance == this) Instance = null; }
}
```

Rules:

1. **Clear the instance on destroy.** Otherwise the next scene sees a destroyed object.
2. **Never call a singleton from `Awake` of another object in the same frame.** It may not exist yet.
3. **One or two per project.** Three means the architecture is using globals instead of references.

---

## 8. Dependency direction

```
UI  →  gameplay  →  data (ScriptableObject)
                    ↑
              assets, never scenes
```

- A gameplay system may know a UI system exists via an event, never by holding a reference to a specific widget.
- Data assets never reference scene objects.
- If two systems need each other, one of them is not a system; it is a responsibility that was not split.

---

## 9. Overengineering check

Before adding an event bus, a service locator and three channels, ask:

- Do these two objects already share a scene? A serialized reference is enough.
- Does the reaction need to exist in another scene? Then a channel is justified.
- Is there exactly one listener? Call it directly.

Patterns are a cost. Every layer added is a layer someone has to trace when a value does not update.
