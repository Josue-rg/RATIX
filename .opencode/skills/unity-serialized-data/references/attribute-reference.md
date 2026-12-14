# Attribute reference

Reference for `unity-serialized-data`. Pick the attribute that matches the requirement; do not decorate everything.

---

## Field presentation

| Attribute | Effect | Use when |
|---|---|---|
| `[Header("Movement")]` | Bold label above a group | A component has 4+ fields and clear groups |
| `[Tooltip("Units per second")]` | Hover text | Units, edge cases, what `0` means |
| `[Space]` | Vertical gap | Two groups without a header |
| `[Range(0f, 10f)]` | Slider with min/max | There is a real max |
| `[Min(0f)]` | Clamps the inspector input to a minimum (2020.1+) | Large or unbounded values that cannot be negative |
| `[TextArea(3, 10)]` | Multi-line box | Dialogue, descriptions, notes |
| `[Multiline]` | Multi-line without scroll | Short multi-line text |
| `[Delayed]` | Applies on Enter / focus loss | Expensive callbacks |
| `[ColorUsage(true, true)]` | HDR color with alpha | Emissive colors |
| `[GradientUsage(true)]` | HDR gradient | VFX gradients |

`[Range]` works on `int` and `float` only. On an `int`, the slider steps by 1.

## Visibility

| Attribute | Effect | Use when |
|---|---|---|
| `[SerializeField]` | Serializes a private field | Almost always |
| `[HideInInspector]` | Serialized but not shown | Data that must persist but not be edited by hand |
| `[NonSerialized]` | Not serialized at all | Runtime-only fields that must survive nothing |
| `[SerializeReference]` | Stores a managed reference | Interfaces, abstract types, polymorphism |
| `[FormerlySerializedAs("old")]` | Migrates the old field name | **Every** rename of a serialized field |

`[System.NonSerialized]` is a C# attribute. `[HideInInspector]` is Unity's: the field still saves and still shows in the debug Inspector view.

## Behaviour

| Attribute | Effect | Watch out |
|---|---|---|
| `[RequireComponent(typeof(T))]` | Adds and protects `T` | Does not assign references |
| `[DisallowMultipleComponent]` | One instance per object | Add it to most components |
| `[SelectionBase]` | Clicking a child selects this object | Useful on character roots |
| `[ExecuteAlways]` | Runs in Edit Mode | Can dirty scenes and prefabs; use with care |
| `[ExecuteInEditMode]` | Older form of `ExecuteAlways` | Prefer `ExecuteAlways` |
| `[ContextMenuItem("Reset", "ResetValues")]` | Right-click action on a field | Quick per-field tools |
| `[ContextMenu("Validate")]` | Right-click action on the component | Explicit validation instead of `OnValidate` |

## Assets

| Attribute | Effect | Convention |
|---|---|---|
| `[CreateAssetMenu(fileName = "Weapon_", menuName = "Game/Weapon")]` | Adds the asset to `Create` menu | Prefix `fileName` so files are grouped and pre-named |
| `[System.Serializable]` | Makes a class or struct serializable | Required for nested data |
| `[PreferBinarySerialization]` | Binary instead of YAML | Large data assets only; breaks diffs |

---

## Rules of thumb

1. **Every `[Header]` needs at least two fields under it.** A header over one field is noise.
2. **`[Tooltip]` for units and edge cases**, not for restating the name.
3. **`[Range]` only with a real maximum.** An invented max makes the value untunable later.
4. **Attributes on properties are ignored.** If it does not show up, check that it is a field.
5. **`[ExecuteAlways]` is a last resort.** It runs in the Editor and can modify scenes without a Play Mode session.
6. **Do not stack `[Header]` inside deeply nested classes.** Layout breaks across versions; the class name is the grouping.

---

## Common combinations

**Character movement**

```csharp
[Header("Movement")]
[SerializeField, Tooltip("Units per second at full speed")]
[Min(0f)] private float _moveSpeed = 6f;

[SerializeField, Tooltip("Units per second squared")]
[Min(0f)] private float _acceleration = 40f;

[Header("Ground")]
[SerializeField] private LayerMask _groundMask;
[SerializeField, Range(0.01f, 1f)] private float _groundCheckRadius = 0.2f;
```

**Definition asset**

```csharp
[CreateAssetMenu(fileName = "Weapon_", menuName = "Game/Weapon Definition")]
public class WeaponDefinition : ScriptableObject
{
    [Header("Combat")]
    [SerializeField, Min(0f)] private float _damage = 10f;
    [SerializeField, Min(0f)] private float _cooldown = 0.3f;

    [Header("Curves")]
    [SerializeField] private AnimationCurve _falloff = AnimationCurve.Linear(0f, 1f, 1f, 0f);
}
```

**Serializable group**

```csharp
[Serializable]
public class MovementSettings
{
    [SerializeField, Min(0f)] private float _speed = 6f;
    [SerializeField, Min(0f)] private float _acceleration = 40f;
    [SerializeField, Range(0f, 1f)] private float _airControl = 0.5f;

    public float Speed => _speed;
    public float Acceleration => _acceleration;
    public float AirControl => _airControl;
}

[SerializeField] private MovementSettings _movement = new();
```

Public fields in a nested `[Serializable]` type are common, but the house rule is the same as everywhere: private field, `[SerializeField]`, public property for reading.
