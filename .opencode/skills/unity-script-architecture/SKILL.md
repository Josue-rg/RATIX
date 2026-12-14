---
name: unity-script-architecture
metadata:
  category: script-architecture
description: Structures Unity C# scripts around one responsibility, decoupled interfaces and events, correct lifecycle placement (Awake, OnEnable, Start, Update, FixedUpdate, LateUpdate, OnDisable) and allocation-free hot loops. Use when writing, splitting or reviewing a Unity component, wiring events or interfaces between systems, deciding where code should run in the frame, or fixing garbage collection spikes and per-frame lookups.
---

# Script architecture

## Purpose

One script, one job; one system, one contract; every piece of code running where it belongs in the frame.

The rule that outranks the rest: **a class should be explainable in one sentence that does not contain "and"**. `PlayerMovement` is a class. `PlayerMovementAndShootingAndHealth` is three.

## When this applies

- Writing a new component, or splitting a "do everything" script.
- Wiring two systems: who calls whom, through what.
- Suspicious `Update` cost, GC spikes, frame drops.
- Events that fire twice, never fire, or fire on a destroyed object.

## When it does not apply

| If the job is… | Use |
|---|---|
| Naming, namespaces, file layout, asmdefs | `unity-code-conventions` (planned) |
| Serialized fields, `[SerializeField]`, ScriptableObject data | `unity-serialized-data` |
| Visible-first structure instead of code-built objects | `unity-visual-first` |
| Physics settings, Rigidbody tuning, movement | `unity-physics-movement` |
| Editor tooling | `unity-editor-tooling` (planned) |

## Decision 1: what kind of class is this?

| The class… | Shape | Example |
|---|---|---|
| Needs the lifecycle, `Transform`, components or serialized data | `MonoBehaviour` | `PlayerMovement`, `EnemyHealth` |
| Is pure logic: rules, math, state machines, damage formulas | Plain C# class | `DamageCalculator`, `Inventory` |
| Is shared configuration or a definition | `ScriptableObject` | `WeaponDefinition` |
| Owns global state for a session | A service, registered once | `SaveService` |
| Is a contract between systems | Interface | `IDamageable`, `IInteractable` |

**Thin MonoBehaviour:** the component reads input, moves transforms and forwards to plain classes. It does not contain the rules.

```csharp
public class Damageable : MonoBehaviour, IDamageable
{
    [SerializeField] private HealthSettings _settings;
    private Health _health;                       // plain C# class, testable

    void Awake() => _health = new Health(_settings.Max, _settings.RespawnDelay);

    public void TakeDamage(float amount)
    {
        bool died = _health.Apply(amount);
        if (died) gameObject.SetActive(false);
    }
}
```

The payoff: `Health` can be unit-tested, serialized, saved and reasoned about without a scene.

## Decision 2: how do these two systems talk?

Pick the cheapest option that does not create a dependency cycle.

| Mechanism | Use when | Cost |
|---|---|---|
| Serialized reference | A knows exactly which B, and B exists in the scene | Tight coupling, but explicit |
| C# `event` / `Action` | A notifies, does not care who listens | Must unsubscribe; invisible in the Inspector |
| Interface | Many types must respond to one action | No serialization without `[SerializeReference]` |
| `UnityEvent` | A designer must wire the reaction in the Inspector | Allocates, slower, invisible to code review |
| ScriptableObject channel | Systems in different scenes must communicate | Global by design; easy to abuse |
| Singleton / static service | Truly global and single: audio, save, time | Hidden dependency; hardest to test |

Rules:

1. **Reference before event, event before channel, channel before singleton.** Each step down the list trades clarity for decoupling.
2. **`event`, not a public `Action` field.** A public field lets anyone invoke it:

```csharp
public event Action<float> Damaged;          // correct
public Action<float> Damaged;                // anyone can call Damaged?.Invoke()
```

3. **Subscribe and unsubscribe symmetrically.** The pair must match:

| Subscribe in | Unsubscribe in |
|---|---|
| `Awake` | `OnDestroy` |
| `OnEnable` | `OnDisable` |
| `Start` | `OnDestroy` |

The `OnEnable`/`OnDisable` pair is the safe default: the object only hears events while it is active.

4. **`static` events are a leak.** A static event keeps every subscriber alive across scene loads and fires on destroyed objects. If you use one, clear it when the scene unloads, or do not use one.
5. **Never leave a subscription in a lambda** you cannot remove. Store the delegate in a field if you need to unsubscribe:

```csharp
void OnEnable()  => _health.Damaged += HandleDamaged;
void OnDisable() => _health.Damaged -= HandleDamaged;
```

Patterns, channels and singleton alternatives: `references/decoupling-patterns.md`.

## Decision 3: where does the code run?

| Method | Called when | Put here |
|---|---|---|
| `Awake` | Once, when the object is created, if the **GameObject** is active | Own state, `GetComponent` on itself, cache |
| `OnEnable` | Every time the component becomes active | Subscriptions, registration in a service |
| `Start` | Once, before the first `Update`, only if enabled | Cross-object setup that can tolerate order |
| `Update` | Every frame, variable delta | Input, timers, non-physical movement |
| `FixedUpdate` | Fixed steps, 0..n per frame | `Rigidbody` forces, physics queries |
| `LateUpdate` | After all `Update`s | Camera follow, final adjustments |
| `OnDisable` | When disabled or destroyed | Unsubscribe, deregister |
| `OnDestroy` | On destroy, scene unload, play stop | Cleanup that outlives `OnDisable` |

Three facts that decide most bugs:

1. **`Awake` does not run while the GameObject is inactive.** It runs when it is first activated.
2. **Unity does not guarantee order between different objects.** Not in `Awake`, not in `Start`. All `Awake`s of a loaded scene complete before the first `Start`, but object A's `Start` may run before object B's `Awake` if B was instantiated later.
3. **`LateUpdate` is not "after everything",** it is after every `Update` in the same frame.

If A needs B ready, do not rely on `Start`. Either assign the reference in the Inspector, resolve it lazily on first use, or initialize explicitly from a bootstrapper that owns the order.

Full lifecycle, execution order settings and coroutines: `references/lifecycle-and-order.md`.

## Hot loops: `Update` and `FixedUpdate`

Anything in a hot loop runs 60+ times per second, per object. The rules:

### Never per frame

| Never | Because | Instead |
|---|---|---|
| `FindObjectOfType` / `FindFirstObjectByType` | Scene-wide search | Serialized reference |
| `GetComponent` | Native call each time | Cache in `Awake`, or `TryGetComponent` once |
| `Camera.main` | Tag lookup under the hood | Cache in a field |
| `SendMessage` | Reflection | Direct call or an event |
| `new List<T>()` | Allocation every frame | Clear and reuse a field |
| LINQ | Enumerators and closures per call | A `for` loop |
| String concatenation | One string allocation per frame | `StringBuilder`, or log only on change |
| `Debug.Log` | Builds the string even when filtered | Log on state change, or behind a flag |
| `new WaitForSeconds` in a loop | Allocates per iteration | Cache the instance |
| Lambdas subscribed per frame | Closure allocated per call | A method group stored in a field |

### Property traps

A `GetComponent` inside a property getter looks free and is called constantly:

```csharp
// Hides a native call behind every read
private Animator Anim => GetComponent<Animator>();

// Cache once
private Animator _anim;
void Awake() => TryGetComponent(out _anim);
```

The same applies to `gameObject.name` and `gameObject.tag` — both return a managed string on every access. `CompareTag` exists for that reason.

Allocation sources, profiling and pooling: `references/hot-loops.md`.

## Verification before delivery

- [ ] Each new class has one responsibility, nameable in one sentence.
- [ ] Rules and math that do not need the scene live in a plain C# class.
- [ ] Every `event` subscription has a matching removal in the same class.
- [ ] No `static` event that outlives a scene without being cleared.
- [ ] No `Find*`, `GetComponent`, `Camera.main`, `SendMessage` or LINQ in `Update`/`FixedUpdate`.
- [ ] No allocation per frame in hot loops.
- [ ] No logic that depends on `Start` order between different objects.
- [ ] Events that fire on disabled objects were checked.

## Delivery

1. **Created/changed** — classes, splits, event and interface wiring.
2. **Location** — `Assets/` script paths and the GameObjects they sit on.
3. **How to edit** — serialized fields in the Inspector; subscriptions in each component.
4. **Still manual** — scene wiring that depends on other objects, and behaviour to verify in Play Mode.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| A 500-line "PlayerManager" | Nothing can be reused or tested | Split by responsibility |
| Rules inside `Update` | Untestable, unreadable, easy to break | Plain class, called from the component |
| `public Action OnDied` | Anyone can invoke it | `public event Action OnDied` |
| Subscribing in `Awake`, never removing | Fires on destroyed objects | Symmetric pair |
| Relying on `Start` order | Works until the scene changes | Explicit initialization |
| Singleton everywhere | Hidden dependency graph | Serialized reference or channel |
| `GetComponent` in a property | Hidden cost on every access | Cache in `Awake` |
| `new List` per frame | GC spikes | Reuse a field |
| `UnityEvent` for code-to-code | Slow and invisible in review | C# event |
| Interface field without `[SerializeReference]` | Silently empty in the Inspector | Base class, or resolve at runtime |

## References

| File | Read it when… |
|---|---|
| `references/lifecycle-and-order.md` | Order, execution settings, coroutines, inactive objects |
| `references/decoupling-patterns.md` | Events vs interfaces vs channels vs services |
| `references/hot-loops.md` | Allocations, caching, pooling and profiling |
