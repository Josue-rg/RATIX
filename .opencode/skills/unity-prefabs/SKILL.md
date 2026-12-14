---
name: unity-prefabs
metadata:
  category: editor-scenes
description: Designs and edits Unity Prefabs, Prefab Variants and nested Prefabs, and manages instance overrides, Apply/Revert and Prefab Mode without losing manual work. Use when creating a Prefab or Prefab Variant, deciding what belongs in the base, editing a Prefab from the Editor or from a script, resolving or reverting overrides, flattening a nesting chain, unpacking an instance, or recovering from a Missing Prefab.
---

# Prefabs, variants and overrides

## Purpose

A Prefab is a **contract**: every instance agrees to the same structure and behavior. An override is an exception to that contract.

Keep the contract small, the exceptions deliberate, and always know which level you are editing. Almost every "the AI destroyed my Prefabs" incident is an Apply, a Revert or a structural edit made at the wrong level.

## When this applies

- Creating a Prefab or a Prefab Variant.
- Deciding what goes in the base and what becomes a Variant.
- Editing a Prefab from Prefab Mode, the scene, or a script.
- Resolving, applying, reverting or listing overrides.
- Flattening an over-nested chain, or unpacking an instance.
- A `Missing Prefab` or broken instance.

## When it does not apply

| If the job is… | Use |
|---|---|
| Containers, transforms, naming, static flags, scene layout | `unity-scene-hierarchy` |
| Serialized field defaults, validation, ScriptableObject data | `unity-serialized-data` |
| Importing an FBX or a model as a Prefab | `unity-asset-import` (planned) |
| Colliders, Layers, hitboxes, collision matrix | `unity-tags-layers` |

## The key decision: which kind of object is this?

```
Does it repeat, or will it be reused in another scene?
├── No  → plain scene object (see unity-scene-hierarchy). Done.
└── Yes → Does an existing Prefab already do most of it?
          ├── No  → new Prefab.
          └── Yes → How much differs?
                    ├── Values only (health, colour, speed) → instance with overrides
                    ├── A few values, shared by many → Variant
                    └── Structure, children or components differ → Variant, or a new Prefab
```

| Form | Use it for | Cost |
|---|---|---|
| **Base Prefab** | A reusable entity or part, defined once | None |
| **Prefab Variant** | The same shape with different data, materials or a few children | One more asset to open when debugging |
| **Nested Prefab** | Composing a real part (`Door`, `Turret`) inside a bigger entity | Override debugging gets harder per level |
| **Unpacked copy** | A one-off that must diverge completely | No inheritance; it will drift |
| **Plain scene object** | A unique element of this scene | Cannot be reused |

**The 70% rule:** if a Variant overrides more than about 30% of its base, or removes half of its children, it is not a Variant. Make a new Prefab. Inheritance you fight is worse than duplication you can see.

## Anatomy of a good Prefab

1. **The root is the entity**, named like the asset (`Enemy_Grunt`), with the main script on it.
2. **Root transform at identity**: position, rotation and scale `(0,0,0) / identity / (1,1,1)`. Position belongs to the instance in the scene, not to the asset.
3. **Children are real parts**: `Model`, `Hitbox`, `Muzzle`, `VFX_Spawn`. Child colliders can carry their own Layers.
4. **No empty group Prefabs.** A Prefab that only groups children has no behavior and no reuse: use a container inside the parent Prefab.
5. **No references to scene objects.** A Prefab outlives the scene; resolve those at load time instead.
6. **No scene-specific values baked in.** A spawn position, a level id or a `Transform` from `Level_01` does not belong in an asset.

## Overrides: the budget

| Override type | Example | Rule |
|---|---|---|
| Transform | Position of one instance | Normal, expected |
| Reference | A unique `Transform` target | Fine |
| Component value | Health 150 instead of 100 | Fine, if deliberate |
| Rename | `Enemy_Grunt (2)` renamed to `Boss` | Creates a name override; keep it |
| Child added or removed | An extra shield on one enemy | **Structural**: move to a Variant |
| Component added or removed | An extra `Rigidbody` | **Structural**: move to a Variant |

**If the override changes the shape, it is not an override — it is another Prefab.**

The budget: when the same property is overridden across many instances, the base default is wrong. Fix the base, or split into Variants. Thirty instances overriding `_speed` is a design that has not been modeled yet.

## Apply and Revert

| Operation | Effect | Safe when |
|---|---|---|
| **Apply All** | Pushes every override of the instance into the asset | **Never blindly** on a shared Prefab |
| **Apply (property)** | Pushes that one property into the asset | The value should become the new default |
| **Revert All** | Discards the instance's overrides | Returning to the asset state |
| **Revert (property)** | Discards one override | Removing an accidental change |

`Apply All` does **not** move the Prefab: the root's position and rotation are instance data and are never applied. The real trap is **scale, component values, added or removed children and components, and the instance name** — applying those changes every other instance.

On a Variant instance, `Apply All` writes into the **Variant asset**, never into the base. On a base-Prefab instance, it writes into the base and every Variant inherits it.

## Prefab Mode

Double-click the asset. It opens the Prefab in isolation, as a temporary scene; nothing from the level is visible.

- The correct place for **structural** changes.
- Changes save on exit, or with `Ctrl+S` when Auto Save is off.
- Nested Prefabs appear with a badge; opening one from inside another works the same way.
- If you are editing a Prefab and see level objects, you are not in Prefab Mode.
- Never leave a Prefab Mode session unsaved or a temporary scene dirty when a script finishes.

## Nested Prefabs

Nesting is supported since Unity 2018.3. The problem is depth, not nesting:

| Level | Verdict |
|---|---|
| 1 (Prefab with ordinary children) | Normal |
| 2 (Prefab inside a Prefab) | Acceptable when the child is a real part |
| 3+ | Flatten, or split the parent |

Warning sign: to change a value you open three Prefabs and guess which one wins. If that happens, the hierarchy is wrong.

Resolution order: the **most specific instance** wins. Scene instance > outer Prefab instance > nested Prefab asset > base asset. An override applied at the wrong level looks correct in one scene and wrong everywhere else.

## Structural changes and unpacking

| You want to… | Do this |
|---|---|
| Add a component that every instance needs | Prefab Mode on the base |
| Add a component that one entity needs | Variant, then add it there |
| Remove a child for one entity | Variant with the child removed |
| Break the link permanently | `Unpack Prefab` (outer level) or `Unpack Prefab Completely` |
| Keep the children but drop the parent link | `Unpack Prefab` |
| Drop every nested link | `Unpack Prefab Completely` |

Unpacking is irreversible in practice: the object becomes plain scene hierarchy with no source asset. Use it only for a genuine one-off, and say so in the delivery.

If Unity reports a conflict when you apply a structural override on a nested Prefab, the change belongs one level up or down. Do not force it.

## Editing from code

```csharp
// Instantiate keeping the link
var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, scene);

// Create an asset from a scene object, or update an existing one
PrefabUtility.SaveAsPrefabAssetAndConnect(go, "Assets/Prefabs/Enemy_Grunt.prefab",
    InteractionMode.UserAction);

// Edit a Prefab without opening it
using (var scope = new PrefabUtility.EditPrefabContentsScope(path))
{
    var root = scope.prefabContentsRoot;   // saved automatically on dispose
}
```

Rules: `Undo` on every creation, `PrefabUtility.InstantiatePrefab` instead of `Object.Instantiate`, and validate missing scripts before saving.

Recipes, listing overrides and the `PrefabStage` API: `references/prefab-mode-and-editor-api.md`.

## Verification before delivery

- [ ] Every created or edited Prefab is a **connected** instance (not `MissingAsset`).
- [ ] No instance carries a structural override that should live in a Variant.
- [ ] No nesting deeper than 2 levels.
- [ ] No Prefab references a scene object.
- [ ] No Prefab Mode session left unsaved, no temporary scene dirty.
- [ ] No missing scripts in the Prefab (`GetComponentsInChildren<MonoBehaviour>` returns no `null`).
- [ ] Root transform at identity; position lives on the instance.
- [ ] The level of every change is reported: base, Variant, instance override or plain scene object.
- [ ] `Tools > Audit > Prefabs` reports no missing scripts, missing assets or deep nesting (`tools/unity-audits/PrefabAudit.cs`).

## Delivery

1. **Created/changed** — base Prefab, Variant, instance or unpacked object.
2. **Location** — `Assets/` path plus the level of the change: base, Variant, scene override or plain object.
3. **How to edit** — Prefab Mode for structure; the instance's Inspector for overrides.
4. **Still manual** — overrides to Apply or Revert, and what they will affect.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| Editing an instance and hitting `Apply All` | Pushes scale, values and structural overrides to every instance | Property-level Apply, or Prefab Mode |
| Structural changes on a scene instance | Invisible overrides, lost on Revert | Variant or Prefab Mode |
| A Variant that overrides 70% of the base | Inheritance fights you on every change | New Prefab |
| Three levels of nesting | Nobody knows which override wins | Flatten to two |
| `Object.Instantiate` in the Editor | Clone with no link, invisible to overrides | `PrefabUtility.InstantiatePrefab` |
| `Unpack Prefab` to "fix" a broken instance | Permanent loss of the link | Reparent or recreate the instance |
| Prefab referencing a scene `GameObject` | Breaks on scene unload | Register or inject at load |
| Scene-specific values inside the asset | Every instance inherits a wrong value | Put it on the instance |
| Empty Prefab used as a folder | No behavior, no reuse | Container inside the parent Prefab |
| Committing a Prefab Mode session mid-edit | Half-applied structure | Finish, save, then commit |

## References

| File | Read it when… |
|---|---|
| `references/prefab-types.md` | Base vs Variant vs nested vs model vs unpacked, and their APIs |
| `references/overrides-and-apply.md` | Listing overrides, Apply/Revert semantics, structural overrides |
| `references/prefab-mode-and-editor-api.md` | Editing Prefabs from code, Prefab Stage, validation |
| `references/prefab-library.md` | Designing a Prefab library: naming, folders, composition |
