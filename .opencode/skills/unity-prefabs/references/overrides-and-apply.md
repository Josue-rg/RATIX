# Overrides, Apply and Revert

Reference for `unity-prefabs`. This is where manual work gets lost, so the rules are strict.

---

## 1. What an override is

A stored difference between an instance and its source asset.

| Kind | Stored as | Example |
|---|---|---|
| Property | `PropertyModification` | `_health = 150`, scale, colour |
| Added object | Added child or component | A shield, an extra `BoxCollider` |
| Removed object | Removed child or component | A Variant without the tail |
| Name | `m_Name` modification | `Enemy_Grunt (2)` renamed to `Boss` |

Root position and rotation are **default overrides**, not `PropertyModification` entries; that is why applying does not move other instances (section 4).

Structural overrides (added/removed objects) are what turn a clean instance into an unmaintainable one.

---

## 2. Listing overrides before touching anything

```csharp
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

static void ReportOverrides(GameObject selected)
{
    // Resolve the root first: selecting a child must still report the root's overrides.
    var root = PrefabUtility.GetOutermostPrefabInstanceRoot(selected);
    if (root == null) { Debug.LogWarning($"{selected.name} is not part of a Prefab instance."); return; }

    if (!PrefabUtility.HasPrefabInstanceAnyOverrides(root, false))
    {
        Debug.Log($"{root.name}: no overrides.");
        return;
    }

    // Values: scale, colours, component fields
    var modifications = PrefabUtility.GetPropertyModifications(root);
    if (modifications != null)
    {
        foreach (var mod in modifications)
        {
            // Position and rotation are default overrides; Apply All ignores them.
            if (PrefabUtility.IsDefaultOverride(mod)) continue;
            Debug.Log($"Property {mod.propertyPath} = {mod.value}");
        }
    }

    // Structure: added or removed children and components
    List<ObjectOverride> objectOverrides = PrefabUtility.GetObjectOverrides(root, true);
    foreach (var o in objectOverrides)
        Debug.Log($"Override on {o.instanceObject.name} -> {o.coupledPrefabObject?.name}", o.instanceObject);
}
```

This is the step that precedes any `Apply All`. `GetPropertyModifications` returns `null` when there is nothing, and it includes the default transform overrides, which is why they are filtered: those are exactly the ones `Apply All` does not touch.

If the list contains things you did not intend to publish — a scale, a name, an added child, a temporary collider — stop.

The compiled version of this recipe lives in `samples/Editor/PrefabOverrideReport.cs`.

---

## 3. Apply and Revert, exactly

| API | Scope | Goes to |
|---|---|---|
| `PrefabUtility.ApplyPrefabInstance(root, InteractionMode.AutomatedAction)` | Everything | The asset that `root` comes from |
| `PrefabUtility.RevertPrefabInstance(root, InteractionMode.AutomatedAction)` | Everything | Discards all overrides |
| `PrefabUtility.ApplyObjectOverride(obj, assetPath, ...)` | One object | That object's asset |
| `PrefabUtility.RevertObjectOverride(obj, ...)` | One object | Discards overrides on it |

`InteractionMode.AutomatedAction` skips the confirmation dialog. `UserAction` asks. In a script that edits assets, prefer `UserAction` unless the script is fully deterministic.

### Where `Apply All` writes

| Instance of | Writes into | Then affects |
|---|---|---|
| Base Prefab | The base asset | Every instance and every Variant |
| Variant | The Variant asset | Instances of that Variant only |

`Apply All` (the button, and `ApplyPrefabInstance`) always targets the **outermost** Prefab of the instance. To push a change into a nested child, use the Overrides dropdown on that child, or apply the specific property from the child's context menu.

---

## 4. What `Apply All` does not touch

The root transform **position and rotation** are instance data, not overrides: `Apply All` never changes them, which is why moving an instance is normally safe.

What it does apply:

| Override | Effect of applying |
|---|---|
| **Scale** of the root | Every instance changes size |
| Component values | The new value becomes the default everywhere |
| Added or removed children | The structure changes for all instances |
| Added or removed components | Same |
| The instance name | The asset and every instance get that name |

That last one is the quiet one: an instance renamed `Boss` and applied renames the asset, and every instance inherits the name.

Prevention: apply property by property, or review the override list first (section 2).

---

## 5. Structural overrides

| Action | On a base instance | On a Variant instance | Verdict |
|---|---|---|---|
| Add a child | Allowed, creates a structural override | Allowed, becomes part of the Variant | Only for Variants |
| Remove a child | Allowed, fragile | Allowed | Only for Variants |
| Add a component | Allowed, fragile | Allowed | Only for Variants |
| Remove a component | Breaks other scripts that expect it | Allowed | Only for Variants |

Why the base instance is fragile: any future change to the base structure can conflict with the exception. Unity will keep both and the result is often a duplicated child or a component that reappears.

Rule: **if the change is structural and permanent, it belongs in a Variant or in the base.**

---

## 6. Nested resolution order

When an instance sits inside another Prefab, an override can be stored at more than one level. The **most specific instance wins**:

```
Base asset
  └── Nested Prefab asset
        └── Parent Prefab instance (beats the assets)
              └── Scene instance (beats everything)
```

Order: scene instance > outer Prefab instance > nested Prefab asset > base asset.

Practical consequences:

- An override applied on the child asset is inherited by every parent.
- An override applied on the parent instance affects only that parent's instances.
- An override applied on a scene instance affects only that scene.

If a value "does not apply" somewhere, look one level up.

---

## 7. Revert is destructive

`Revert All` deletes every override on the instance, including names and references the designer set by hand. There is no confirmation beyond the dialog and no undo entry for a whole-instance revert beyond `Ctrl+Z` within the same session.

Before reverting, list the overrides (section 2) and confirm the user knows which manual work disappears.

---

## 8. Registering changes written by code

When a script modifies a component on a Prefab instance, Unity does not always record the result as an override. Do it explicitly:

```csharp
using UnityEditor;
using UnityEngine;

static void SetInstanceValue(MyComponent component, float value)
{
    Undo.RecordObject(component, "Set value");
    component.value = value;
    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
    EditorUtility.SetDirty(component);
}
```

`RecordPrefabInstancePropertyModifications` tells the Prefab system that the current state is a deliberate override. Without it the change can disappear on `Revert`, fail to appear in the override list, or not survive a save.
