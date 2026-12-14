---
name: unity-tags-layers
metadata:
  category: physics
description: Configures Unity Tags, Layers, the Layer Collision Matrix, raycast LayerMasks and camera culling masks so physics queries hit only what they should. Use when a collision or raycast does not behave, when assigning or creating Tags and Layers, when setting up hitboxes, trigger zones or camera visibility filters, or when auditing project-wide filtering settings.
---

# Tags, Layers and filtering

## Purpose

Control **what can see, touch and hit what** — and nothing else.

Tags and Layers are not organization tools, not type systems and not labels. They are the inputs to three subsystems: physics, queries and rendering. Everything that does not feed one of those is a component.

## When this applies

- Assigning, creating or auditing Tags and Layers.
- The Layer Collision Matrix, `Physics.IgnoreCollision`, or `Physics2D` equivalents.
- `LayerMask` in raycasts, overlaps and camera culling masks.
- Debugging "the raycast misses", "they pass through each other", "the trigger never fires" or "this object is invisible to one camera".

## When it does not apply

| If the job is… | Use |
|---|---|
| Hierarchy, containers, Prefabs, static flags, bakes | `unity-scene-hierarchy` |
| Serialized fields that hold a `LayerMask` or `Tag` | `unity-serialized-data` |
| Custom `[TagSelector]` or `[Layer]` attributes and drawers | `unity-editor-tooling` (planned) |
| Type checks, damage, health, gameplay state | `unity-script-architecture` |

## The key decision: Tag, Layer, component or nothing

| The need is… | Use | Not this |
|---|---|---|
| One quick identity check (`Player`, `MainCamera`, `Respawn`) | Tag | Layer, component |
| Physics collision filtering | Layer | Tag |
| Raycast or overlap filtering | Layer | Tag, name checks |
| Per-camera visibility | Layer + culling mask | Tag |
| Several properties at once (walkable **and** breakable) | Components / interfaces | Multiple Tags, child objects |
| A fixed set of options on one object | `enum` field | Tag, Layer |
| Shared identity across many objects (data, definitions) | ScriptableObject | Tag |
| "Is this an enemy?" | Component or interface | Layer named `Enemy` |

**A GameObject has exactly one Tag and one Layer.** Anything that needs two answers is a component, not a label.

## Tags

### Rules

1. **One Tag per object, and it is an identity, not a category.** `Player`, `MainCamera`, `Respawn`.
2. **Never as state.** `IsDead`, `IsOpen`, `IsGrounded` are fields, not Tags.
3. **Never as a type system.** `Enemy`, `Weapon`, `Pickup` belong to components or interfaces. An object that is both an enemy and a pickup cannot have two Tags, and splitting it into children to fake it breaks the hierarchy.
4. **Compare with `CompareTag`.**

```csharp
// Wrong: reads the tag as a managed string and compares it
if (gameObject.tag == "Player") { }

// Right
if (gameObject.CompareTag("Player")) { }
```

5. **Adding a Tag is cheap; removing or renaming is expensive.** Renaming breaks every string in code silently (`CompareTag` returns `false`, no compile error). Prefer to route through a constant or a config asset when a Tag is checked in more than one place.
6. **`Untagged` is not a default to fix.** It is the correct value for everything that does not need identity.

### When a Tag is genuinely right

- A single, engine-level identity check in one or two places.
- Compatibility with an API that requires it (camera lookups, `FindWithTag` in a bootstrap).
- A debug or spawn marker that is never used for logic beyond spawning.

## Layers

### The hard limits

| Fact | Consequence |
|---|---|
| 32 Layers total, indices `0–31` | Plan them; they run out permanently |
| `0–7` are built-in (`Default`, `TransparentFX`, `Ignore Raycast`, `Water`, `UI`, plus empty slots) | Do not rename them; other packages expect them |
| User Layers start at `8` | 23 usable (`8–30`) |
| Index `31` is used by Editor tooling internally | Leave it free |
| `1 << 31` overflows `int` (becomes negative) | `LayerMask.GetMask("Name")` instead of manual shifts |
| Layers are stored by **index**, not name | Renaming keeps the index; clearing the name breaks every meaning |

### Naming convention

| Prefix | For | Example |
|---|---|---|
| `Player_` | Player-owned colliders | `Player_Hitbox` |
| `Enemy_` | Enemy-owned colliders | `Enemy_Hitbox` |
| `World_` | Level geometry | `World_Static` |
| `FX_` | Visual effects | `FX_Transparent` |
| `UI_` | Interface | `UI_Overlay` |

Prefixes make the Inspector dropdown readable at a glance, which matters once 15 Layers exist.

### Economy

Before creating a Layer, ask: **what query or matrix entry changes because of it?** If the answer is "nothing, I just want to know which objects are of type X", it is not a Layer.

Typical 3D project: 6–10 user Layers. If you are past 15, the design is filtering with Layers what should be filtered with components.

Full built-in table, planning and 2D sorting layers: `references/layer-reference.md`.

## The Layer Collision Matrix

`Project Settings → Physics` (3D) and `Physics 2D` are **separate matrices**. Disabling a 3D pair does nothing in a 2D project, and the reverse.

What the matrix does: removes the *pair* of Layers from the broadphase. Fewer pairs to test, fewer contacts.

What it cannot do:

| Limitation | Workaround |
|---|---|
| Per-object exceptions (this enemy ignores that wall) | `Physics.IgnoreCollision(colA, colB, true)` at runtime |
| Change one pair for one scene | Not possible; the matrix is global |
| Persist a runtime change | Not possible; `IgnoreLayerCollision` applies to the session only |

Because it is global, a matrix change is a project-level decision. It affects every scene, every Prefab and every build, and it does **not** appear in the diff of a scene. Report it or it will be lost.

`references/collision-matrix.md` covers triggers, hitbox patterns and per-object exceptions.

## Masks and queries

```csharp
[SerializeField] private LayerMask _groundMask;

void Update()
{
    if (Physics.Raycast(transform.position, Vector3.down, out var hit, 1.5f, _groundMask))
        Debug.Log($"Grounded on {hit.collider.name}");
}
```

Patterns that matter:

| Pattern | Correct form | Trap |
|---|---|---|
| Get a mask by name | `LayerMask.GetMask("World_Ground")` | `1 << LayerMask.NameToLayer(...)` breaks on index 31 |
| Single layer | `1 << LayerMask.NameToLayer("X")` | Returns `-1` if missing → `1 << -1` is garbage |
| Everything except one layer | `~LayerMask.GetMask("UI")` | Using `~` on the *inverse* gives "only this layer" |
| Combine | `a \| b` | `a + b` works by accident, then double-adds |
| Query triggers | `QueryTriggerInteraction.Ignore` | Global `queriesHitTriggers` may be on |
| Repeated queries | Buffer overloads | `OverlapSphere` allocates every call |

Always specify the mask and `QueryTriggerInteraction` explicitly in gameplay code. Relying on global defaults is how a raycast starts hitting a trigger after another system flips `Physics.queriesHitTriggers`.

Full query API, buffer overloads and mask math: `references/masks-and-queries.md`.

## Cameras and culling

`Camera.cullingMask` decides which Layers a camera renders. It is per camera, not per layer, and it does not modify the scene.

| Canvas mode | Culling mask applies? |
|---|---|
| Screen Space - Overlay | No. It is drawn after everything, regardless of camera |
| Screen Space - Camera | Not reliably; do not use the mask to hide UI |
| World Space | Yes, it is a normal object in the world |

To hide UI from an overlay camera, disable the `Canvas` or move it to a separate camera stack. Hiding a world object from one camera but not another is a legitimate, common use of culling masks (minimap, reflections).

## Changing project settings safely

Tags, Layers and Sorting Layers live in `ProjectSettings/TagManager.asset`. The matrices live in `ProjectSettings/DynamicsManager.asset` and `Physics2DSettings.asset`.

Consequences:

- These are **text assets under version control**. Two people adding a Layer on separate branches produce a merge conflict in YAML, and a bad merge silently reorders indices.
- A Layer is referenced by index in every scene and Prefab. A bad merge can repoint every mask.
- Never edit these files by hand outside Unity. Change them in the Editor or by script, then commit the file alone.

Creating them by code, and the diff/merge rules: `references/project-settings.md`.

## Debugging

| Symptom | Likely cause |
|---|---|
| Raycast hits nothing | Mask inverted, collider on `Ignore Raycast`, query distance `0`, or a trigger filtered out |
| Raycast hits too much | Mask not passed, or `~mask` used where `mask` was meant |
| Raycast misses only sometimes | The ray starts inside the collider (Unity ignores it), the collider is disabled, or the hit is a trigger being filtered |
| Objects pass through each other | Matrix pair disabled, no `Rigidbody` on either side, or both are kinematic triggers |
| Trigger does not fire | No `Rigidbody` involved, collider not `Is Trigger`, or the matrix pair is disabled |
| Object invisible to one camera | `cullingMask` missing that Layer |
| UI invisible | Overlay canvas on a camera you disabled, or a `Canvas` layer excluded |
| Mask behaves oddly on one Layer | It is Layer 31 and the bit shift overflowed |

## Verification before delivery

- [ ] Every new Layer answers "what query or matrix entry changes".
- [ ] No Layer named after a type or a state (`Enemy`, `Dead`).
- [ ] Index `31` is unused; no `1 << 31` in code.
- [ ] No manual bit shift where `LayerMask.GetMask` is available.
- [ ] `NameToLayer` results checked for `-1`.
- [ ] Queries pass an explicit mask and `QueryTriggerInteraction`.
- [ ] Matrix changes were made in the correct matrix (3D vs 2D).
- [ ] Tags are identities, not categories or states.
- [ ] `CompareTag` used, never `tag ==`.
- [ ] Every Tag, Layer, matrix or culling mask change is listed in the delivery.
- [ ] `Tools > Audit > Layers` reports the expected count and no duplicates (`tools/unity-audits/LayersAudit.cs`).

## Delivery

1. **Created/changed** — Tags, Layers, matrix pairs, raycast masks, culling masks.
2. **Location** — the objects and Prefabs that received them; `ProjectSettings/TagManager.asset` and the physics assets.
3. **How to edit** — Tags and Layers in Project Settings; the matrix under Physics or Physics 2D; masks on components and cameras.
4. **Still manual** — re-checking collisions, triggers and rendering in Play Mode.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| `tag == "Player"` | Allocates a managed string per comparison, fails silently on rename | `CompareTag("Player")` |
| A Tag per enemy type | Cannot combine two Tags; renames break strings | Component or ScriptableObject |
| Using Layers as type checks | An object is one Layer; breaks as soon as it plays two roles | Interface or component |
| Splitting an object into children to fake a second Tag | Child transforms, colliders and overrides for nothing | One component with the data |
| Creating a Layer with no query behind it | Consumes an index forever | Component |
| `1 << 31` | Overflows to a negative mask | `LayerMask.GetMask` |
| `Physics.Raycast(..., mask: -1)` | Hits every layer; whether it hits triggers depends on `QueryTriggerInteraction` | Explicit mask |
| Changing the matrix silently | Global change invisible in the scene diff | Report it |
| Storing a Layer name in a string | Rename breaks it with no compiler error | `LayerMask` field |
| Hiding UI with a culling mask | Overlay canvases ignore it | Disable the canvas or use a camera stack |

## References

| File | Read it when… |
|---|---|
| `references/layer-reference.md` | Planning Layers, built-in indices, naming, 2D sorting layers |
| `references/masks-and-queries.md` | Writing raycasts, overlaps, mask math or culling masks |
| `references/collision-matrix.md` | Collision pairs, triggers, hitboxes, per-object exceptions |
| `references/project-settings.md` | Creating Tags/Layers by code, or handling the assets in git |
