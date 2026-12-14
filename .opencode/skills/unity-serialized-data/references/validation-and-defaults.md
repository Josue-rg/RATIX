# Validation and defaults

Reference for `unity-serialized-data`. Every hook here has a different timing and a different job. Confusing them is what produces "it works in the Editor but not in the build".

---

## 1. Which hook does what

| Hook | Runs when | Editor only? | Job |
|---|---|---|---|
| `Reset()` | Component added, or `Reset` in the context menu | Yes | Sensible defaults |
| `OnValidate()` | Script reloaded, or a value changed in the Inspector | Yes | Cheap clamping |
| `Awake()` | Object created, before `Start` | No | Wire references, fail loudly |
| `OnEnable()` | Every time the object is enabled | No | Register with services |
| `Start()` | First frame after `Awake` | No | Logic that depends on other objects |
| `IProcessSceneWithReport` | Build, per scene | Yes (build) | Catch broken data before shipping |

Rules that follow:

- `Reset()` and `OnValidate()` **never** run in a build. Anything they do must also be safe to skip.
- `Awake()` is the only reliable place to validate runtime requirements.
- `OnValidate()` can run before `Awake()`, and many times. Never assume it runs once.

---

## 2. `Reset()`: defaults for new components

```csharp
void Reset()
{
    _moveSpeed = 6f;
    _acceleration = 40f;
    _groundMask = LayerMask.GetMask("World_Ground");

    // Local references are safe: the component exists, the object exists.
    _animator = GetComponent<Animator>();
}
```

- `Reset()` does **not** update components that already exist. It is not a migration tool.
- Do not put gameplay side effects here (no `Instantiate`, no scene changes).
- `GetComponent` for a component that should always be on the same object is better expressed with `[RequireComponent]`, which also adds it automatically.

---

## 3. `OnValidate()`: cheap clamping only

```csharp
void OnValidate()
{
    _maxHealth = Mathf.Max(1, _maxHealth);
    _cooldown = Mathf.Max(0f, _cooldown);
    _spawnRadius = Mathf.Max(0f, _spawnRadius);
}
```

Allowed:

- `Mathf.Clamp`, `Mathf.Max`, rounding.
- Normalizing a small vector or a weight list.
- `EditorUtility.SetDirty` is **not** needed on `this`; Unity handles it.

Forbidden:

| Do not | Why |
|---|---|
| `Instantiate` / `Destroy` | Runs on every keystroke; floods the hierarchy |
| `GetComponent` chains over children | Freezes the Inspector on big prefabs |
| Modifying other objects or the scene | Side effects on unrelated data |
| `AssetDatabase.SaveAssets` | Writes partial data mid-edit |
| `Debug.Log` on success | Spams the console while typing |
| Assuming it runs once | It runs on every change and every reload |

If validation needs more than a clamp, put it behind an explicit action instead:

```csharp
[ContextMenu("Validate")]
void ValidateNow()
{
    if (!_target) Debug.LogError($"{GetType().Name}: Target is not assigned.", this);
}
```

---

## 4. `Awake()`: fail loudly, once

```csharp
void Awake()
{
    if (!_target)
    {
        Debug.LogError($"{GetType().Name}: Target is not assigned.", this);
        enabled = false;
        return;
    }

    if (_maxHealth <= 0)
        Debug.LogError($"{GetType().Name}: Max Health must be > 0, got {_maxHealth}.", this);
}
```

- `Debug.LogError(message, this)` makes the console entry clickable and points at the object.
- Name the component, the field and the bad value. `"Missing reference"` is a wasted debug session.
- Disable the component or return early. A null reference error two frames later is much harder to trace.
- Validate **once**. Never put this in `Update`.

---

## 5. `[RequireComponent]` and friends

```csharp
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public class PlayerMotor : MonoBehaviour
{
}
```

| Attribute | Effect |
|---|---|
| `[RequireComponent(typeof(T))]` | Adds `T` automatically when the component is added, and prevents removing it |
| `[DisallowMultipleComponent]` | Prevents duplicates on the same object |
| `[SelectionBase]` | Clicking a child selects this object instead |

`[RequireComponent]` covers structure, not references. It guarantees the component exists, not that a `[SerializeField]` was assigned.

---

## 6. Build-time validation

```csharp
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

class BuildDataCheck : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null)
                {
                    Debug.LogError($"[Build] Missing script in scene '{scene.name}' on '{root.name}'.", root);
                }
            }
        }
    }
}
```

`GetComponentsInChildren<MonoBehaviour>` yields `null` entries for missing scripts, which is the cheapest way to catch a deleted script before shipping.

This hook lives in an `Editor/` folder. It runs only during a build, so it costs nothing in the Editor.

---

## 7. Choosing where a default belongs

| The default is… | Where it goes |
|---|---|
| Different per instance | `[SerializeField]` initializer, adjusted per Prefab |
| Shared by every instance | ScriptableObject asset |
| A constant that should never be tuned | `const` or `static readonly` |
| Derived from other values | Computed in `Awake`, never serialized |
| Needed by existing data after a code change | Explicit migration script, reported in the delivery |

Never use `Reset()` or `OnValidate()` as a migration path: neither runs on existing components.
