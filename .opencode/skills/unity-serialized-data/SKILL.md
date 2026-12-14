---
name: unity-serialized-data
metadata:
  category: data-inspector
description: Places and exposes Unity data correctly through the serialization system — private [SerializeField] fields, Inspector attributes, validation, and ScriptableObject configuration assets — without magic numbers, broken references, or runtime state leaking into design data. Use when adding or reviewing serialized fields, designing a component's Inspector, creating a ScriptableObject for stats or tables, moving hardcoded values into configuration, or fixing references that are missing or values that reset themselves.
---

# Serialized data and Inspector exposure

## Purpose

Make every tunable value in a Unity project **findable, editable without code, and impossible to corrupt by accident**.

The question that drives everything: **where does this value live, and who is allowed to change it?** Answer that before writing a field, and 80% of "why did my balance disappear" bugs never happen.

## When this applies

- Adding, renaming or reviewing serialized fields.
- Designing how a component looks in the Inspector.
- Creating a `ScriptableObject` for stats, tables, curves or loot.
- Moving hardcoded numbers and strings into configuration.
- Fixing missing references, values that reset themselves, or data that changes after Play Mode.

## When it does not apply

| If the job is… | Use |
|---|---|
| Hierarchy, Prefabs and scene references between Prefab and scene | `unity-scene-hierarchy` |
| Naming, class structure, SOLID, general C# conventions | `unity-code-conventions` (planned) |
| Custom drawers, `PropertyAttribute` or Inspector windows | `unity-editor-tooling` (planned) |
| How systems talk to each other (event channels, services) | `unity-event-architecture` (planned) |

## The key decision: where does this value live?

| The value… | Home | Why |
|---|---|---|
| Never changes at runtime and is not a design knob | `const` | No Inspector noise, no per-instance copies |
| Is tuned per component or per instance | `[SerializeField] private` | Editable, encapsulated, saved with the scene |
| Is shared by many objects and tuned by designers | `ScriptableObject` asset | One source of truth, no duplication |
| Is a fixed set of options | `enum` | No typos, no string comparison |
| Is runtime state (`currentHp`, inventory, cooldown left) | Plain field or runtime object | Never in configuration data |
| Points to another object in the same scene | Serialized reference | Design-time wiring beats runtime search |
| Points to an asset from an asset or a Prefab | Asset reference | Fine, and the only direction that works |

Two rules that fall out of the table:

1. **Configuration is read-only at runtime.** Anything that changes during play is state, and state does not live in an asset.
2. **Wire at design time.** A serialized reference is documentation; `FindObjectOfType` is a runtime guess that fails silently.

## Serialized fields

```csharp
[SerializeField] private float _moveSpeed = 6f;
[SerializeField] private LayerMask _groundMask;
[SerializeField] private Transform _cameraTarget;

public float MoveSpeed => _moveSpeed;   // read access without exposing the field
```

1. **`[SerializeField] private`, never `public` fields.** A public field is a public contract with no validation and no future.
2. **No `[SerializeField]` on a public field.** It does nothing and signals confusion.
3. **`_camelCase` for private fields**, `PascalCase` for properties.
4. **Expose read access with a property** (`=> _moveSpeed`), not by opening the field.
5. **Group before you expose.** Past ~6 fields, move related ones into a `[System.Serializable]` class (`MovementSettings`, `CombatSettings`) and serialize that.
6. **One concern per component.** If the Inspector has two `[Header]` groups that never interact, that is two components.

## Inspector legibility

| Attribute | Use it when | Do not use it when |
|---|---|---|
| `[Header("...")]` | 4+ fields, grouped by function | Every field (noise, and headers don't nest well) |
| `[Tooltip("...")]` | Units, edge cases, what `0` means, what happens if empty | The name already says it |
| `[Range(min, max)]` | There is a real, meaningful max | The max is arbitrary — use `[Min]` |
| `[Min(0)]` | Values that can be large but not negative (Unity 2020.1+) | There is also a meaningful max |
| `[TextArea]` | Multi-line strings: dialogue, descriptions, notes | Short identifiers |
| `[Space]` | Two visual groups without a header | Anywhere else |
| `[Delayed]` | Expensive changes that should wait for Enter | Normal tuning fields |

Rule: **the Inspector must explain the field without opening the script.** If someone has to read the code to know what `_spd` does, the field is not finished.

Headers and tooltips inside a nested `[Serializable]` class render inconsistently depending on the Unity version; the class name already provides the grouping, so do not depend on them there.

## Defaults, renames and data safety

This is where projects silently lose data. Three rules:

**1. Code defaults only apply to new components.**

```csharp
[SerializeField] private float _speed = 5f;   // affects components added from now on
```

Every existing component already stores its own value in the scene or Prefab, and that stored value wins. Changing the initializer does **not** update them; neither does `Reset()`, which only runs when the component is added or reset by hand. To change existing data, write a migration (an Editor script that walks the assets) and say so in the delivery.

**2. Renaming a serialized field erases every Inspector assignment.**

```csharp
[FormerlySerializedAs("_speed")]
[SerializeField] private float _moveSpeed = 5f;
```

`[FormerlySerializedAs]` maps the old name to the new one, so scenes and Prefabs keep their values. **Every rename of a serialized field needs this attribute**, and it stays until the next major version.

**3. `null` is not what you think.** A `[Serializable]` class field is never `null`: Unity instantiates it. A `UnityEngine.Object` reference can be "fake null" — destroyed but not null as far as C# is concerned:

- `if (target == null)` → correct, Unity's operator handles it.
- `if (target is null)` or `target?.Method()` → **wrong**, bypasses the operator.

## What Unity can and cannot serialize

| Works | Does not work | Use instead |
|---|---|---|
| Primitives, `string`, `enum` | Properties (`{ get; set; }`) | A backing field |
| `Vector2/3/4`, `Quaternion`, `Color`, `Bounds`, `Rect`, `AnimationCurve`, `LayerMask` | `Dictionary<K,V>` | Two parallel `List<T>` or a `List<Entry>` |
| `UnityEngine.Object` references | Interfaces | `[SerializeReference]` or a base class |
| `[Serializable]` classes and structs | Abstract classes | `[SerializeReference]` |
| Arrays and `List<T>` of the above | `object`, generics other than `List` | `[SerializeReference]` |
| — | Multidimensional arrays | Nested `List<T>` |

**Structs are copied by value.** `_settings.speed = 5` works (field access), but `_list[0].speed = 5` does not compile. Copy, edit, assign back:

```csharp
var entry = _entries[i];
entry.speed = 5f;
_entries[i] = entry;
```

`[SerializeReference]` (Unity 2019.3+) handles interfaces and abstract classes, at a cost: renaming a type breaks the stored references, and it does not work with Prefab Variant overrides the way normal fields do. Use it when you actually need polymorphism, not by default.

Full rules and examples: `references/serialization-rules.md`.

## ScriptableObjects: configuration, not state

```csharp
[CreateAssetMenu(fileName = "Weapon_", menuName = "Game/Weapon Definition")]
public class WeaponDefinition : ScriptableObject
{
    [SerializeField] private float _damage = 10f;
    [SerializeField] private float _cooldown = 0.3f;
    [SerializeField] private AnimationCurve _falloff = AnimationCurve.Linear(0, 1, 1, 0);

    public float Damage => _damage;
    public float Cooldown => _cooldown;
    public float EvaluateFalloff(float t) => _falloff.Evaluate(t);
}
```

**The rule:** a configuration asset exposes read-only properties and methods. It has no `currentHp`, no `isEquipped`, no `lastShotTime`.

Why it matters in the Editor: changes to a ScriptableObject asset made at runtime are **not rolled back when you exit Play Mode** (unlike scene objects). The asset stays dirty in memory, the Inspector keeps showing the modified values, and the next save writes them to disk. A day of tuning can be destroyed by one test run that decremented `_currentHp` in the asset.

When you need per-instance state, pick one:

| Need | Pattern |
|---|---|
| A few runtime values derived from config | Small runtime class built in `Awake` from the config |
| A fresh copy the code can mutate freely | `Instantiate(config)` — a runtime copy, not an asset |
| Shared mutable state across systems | A service/manager that owns the state, not the asset |

**Assets cannot reference scene objects.** A ScriptableObject or a Prefab holding a `GameObject` from a scene will break or come back empty, because the asset outlives the scene. Resolve those at load time: the scene object registers itself, or a loader injects the reference.

Patterns, diagrams and traps: `references/scriptableobject-patterns.md`.

## Validation

Three layers, each with a different job:

| Layer | Where | For |
|---|---|---|
| Design-time | `[Range]`, `[Min]`, `[RequireComponent]` | Prevent bad values before they are typed |
| Editor-time | `OnValidate()` | Cheap clamping while the designer drags a slider |
| Runtime | `Awake()` | Fail loudly once, with context, if something is wrong |
| Build-time (optional) | `IProcessSceneWithReport` | Catch broken references before shipping |

`OnValidate` rules: cheap operations only. Clamping a number is fine; `Instantiate`, `Destroy`, `GetComponent` chains, `SaveAssets` or touching other objects are not. It runs on every keystroke in the Inspector, in the Editor only.

```csharp
void OnValidate()
{
    _maxHealth = Mathf.Max(1, _maxHealth);
    _cooldown = Mathf.Max(0f, _cooldown);
}
```

```csharp
void Awake()
{
    if (!_target) Debug.LogError($"{GetType().Name}: Target is not assigned.", this);
    if (_maxHealth <= 0) Debug.LogError($"{GetType().Name}: Max Health must be > 0, got {_maxHealth}.", this);
}
```

Validation messages must say **what** is missing, **in which component**, and **on which object**. `Debug.LogError("Missing reference")` is worse than no check: it costs a debug session and teaches nothing.

`Reset()` assigns sensible defaults when the component is added, and is also Editor-only. It is not a runtime initializer.

Full patterns: `references/validation-and-defaults.md`.

## Verification before delivery

- [ ] No public fields that exist only to be visible in the Inspector.
- [ ] Every renamed serialized field carries `[FormerlySerializedAs]`.
- [ ] Changing a code default was reported, along with how existing data is migrated.
- [ ] No `Dictionary`, interface or abstract field without `[SerializeReference]`.
- [ ] No runtime state stored in a ScriptableObject asset.
- [ ] No asset (Prefab or ScriptableObject) referencing a scene object.
- [ ] Critical references validated once, with a message naming the object and the field.
- [ ] No magic numbers or magic strings left in methods.
- [ ] `OnValidate` only clamps; it does not allocate, instantiate or mutate other objects.
- [ ] The Inspector is understandable without opening the script.

## Delivery

1. **Created/changed** — fields, attributes, serializable groups, ScriptableObjects.
2. **Location** — the component and its scene or Prefab; `Assets/` path for each asset.
3. **How to edit** — the Inspector group and field names; the asset itself.
4. **Still manual** — references to assign, renames that need `[FormerlySerializedAs]`, migrations for changed defaults.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| `public float speed;` to "see it in the Inspector" | Public contract, no validation, no encapsulation | `[SerializeField] private` + property |
| Renaming a field without `[FormerlySerializedAs]` | Silently wipes every Inspector value | Add the attribute, keep it |
| Expecting a changed default to update existing components | The stored value wins; nothing changes | Migrate explicitly, report it |
| `Dictionary` in a serialized field | Not serialized; empty at runtime | `List<Entry>` or two parallel lists |
| `_list[i].field = x` on a struct | Copy semantics: does not compile / does not stick | Copy, edit, assign back |
| `currentHp` inside a ScriptableObject | Play Mode corrupts the design asset | Runtime object or plain field |
| Asset referencing a scene `GameObject` | Breaks on scene unload, comes back empty | Register at load or inject |
| `FindObjectOfType` in `Awake` | Silent failure, slow, fragile | Serialized reference |
| `OnValidate` doing real work | Runs on every keystroke, freezes the Editor | Clamp only |
| `Reset()` used to initialize runtime state | Only runs on add, never in build | Initialize in `Awake` |
| `target?.Method()` on a `UnityEngine.Object` | Bypasses Unity's null operator | `if (target != null)` |
| Tooltip on every field | Noise; nobody reads them | Only where the name is not enough |

## References

| File | Read it when… |
|---|---|
| `references/serialization-rules.md` | A field is not showing, not saving, or you need polymorphism |
| `references/scriptableobject-patterns.md` | You are designing config assets or hit the Play Mode mutation bug |
| `references/validation-and-defaults.md` | You need `OnValidate`, `Reset`, `[RequireComponent]` or a validation pass |
| `references/attribute-reference.md` | You need the exact attribute for an Inspector requirement |
