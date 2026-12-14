---
name: unity-scene-hierarchy
metadata:
  category: editor-scenes
description: Organizes Unity scenes and Hierarchy containers — grouping, parent/child transforms, naming, static flags and scene save safety — so the scene stays hand-editable in the Editor. Use when creating or restructuring a scene, cleaning up a messy Hierarchy, fixing non-uniform parent scale or reset transforms, or deciding which objects should be marked static.
---

# Scenes and Hierarchy structure

## Purpose

Leave scenes that another person can open, understand and adjust without reading a script: containers that mean something, predictable transforms and correct static state.

One rule outranks all others: **if it cannot be edited by hand in the Inspector, it is built wrong.** A system generated in `Awake()` is harder to debug than one assembled in the scene, even if it saves hierarchy.

## When this applies

- Creating a new scene, or restructuring an existing one.
- Cleaning a Hierarchy with loose objects, duplicated names or meaningless containers.
- Deciding which objects are plain scene objects and which are Prefab instances.
- Adjusting static flags for baking and batching.
- Preparing a scene so someone else can edit it by hand.

## When it does not apply

| If the job is… | Use |
|---|---|
| Moving folders or files in the Project | `unity-project-structure` |
| Materials, textures, model import settings | `unity-asset-import` (planned) |
| Gameplay logic inside a component | `unity-script-architecture` |
| Designing an `EditorWindow` or a `PropertyDrawer` | `unity-editor-tooling` (planned) |
| Tags, Layers, collision matrix, raycast masks, culling masks | `unity-tags-layers` |
| Prefabs, Prefab Variants, nested Prefabs, overrides, Apply/Revert | `unity-prefabs` |
| Bootstrap, additive loading, what persists across a load | `unity-scene-loading` |

## The key decision: what belongs in this scene?

| The object… | Form | Why |
|---|---|---|
| Repeats across scenes, or several times in one | **Prefab** → `unity-prefabs` | Single source of truth |
| Is unique to this scene (lights, spawn points, level triggers) | **Scene object** | A Prefab here only adds indirection |
| Two copies in one scene, never reused elsewhere | Copy in the scene | By the time a third appears, make it a Prefab |
| Is configuration without a transform (stats, tables, dialogue) | **ScriptableObject** → `unity-serialized-data` | Needs no hierarchy |
| Groups other objects for readability | **Empty container** | Real structure, no components |

Hard rule: **do not turn something into a Prefab "just in case"**. A Prefab with a single instance and no overrides is dead indirection.

How to model the Prefab itself — base, Variant, nesting, overrides — is `unity-prefabs`, not this skill.

## Default layout

Gameplay scene:

```
── ENVIRONMENT ────────  static geometry, lights, NavMesh
── DYNAMIC ────────────  props that move, physics, effects
── GAMEPLAY ───────────  Spawns, Interactables, Triggers, Enemies
── SYSTEMS ────────────  GameManager / AudioManager (only without a Bootstrap scene)
── UI ─────────────────  Canvas, EventSystem
── POST ───────────────  post-processing volume, reflection probes
```

Bootstrap scene, loaded once, with its managers marked `DontDestroyOnLoad`:

```
── MANAGERS ───────────  GameManager, AudioManager, SaveManager
── PERSISTENT UI ──────  pause, fade, notifications canvases
```

Naming rules: descriptive names in `Title Case`, or `UPPERCASE` for containers. **Never** suffixes like `(1)`, `New`, `Copy`, `GameObject`. An `Enemy (3)` in the Hierarchy is a naming bug, not a detail.

Full templates, scene by scene: `references/scene-templates.md`.

## Hierarchy rules

1. **Nothing loose at the root** except top-level containers. If an object sits at the root without being a container, someone failed to decide where it belongs.
2. **Reset the transform when parenting**: `localPosition = (0,0,0)`, `localRotation = identity`, `localScale = (1,1,1)`. Exception: when the local offset is part of the design (a grip, a sight).
3. **Never non-uniform scale on a parent.** It skews children, colliders and normals. Scale the mesh, not the container.
4. **Containers at the origin, no scale, no rotation.** A rotated container is a trap for the next person.
5. **Static and dynamic objects in separate containers.** What moves cannot share a parent with what gets baked.
6. **One parent, one reason.** If you cannot name why a container exists, it should not.
7. **Maximum depth 4–5 levels.** Beyond that nobody finds anything, in the Project or the Hierarchy.
8. **Do not build hierarchy from code** (`Instantiate` in `Awake`, `new GameObject`) when the structure is fixed. It hides the design and breaks hand editing. The rule and its exceptions are in `unity-visual-first`.

## Filtering is not structure

Tags, Layers, the collision matrix and culling masks are **not** part of hierarchy design. They decide what can see, touch and hit an object, and they live in project settings shared by every scene.

This skill only cares that things are where they belong. For filtering, use **`unity-tags-layers`**.

## Static flags

Marking everything `Static` "so it optimizes" is a frequent and expensive mistake. Every flag has a cost and a condition.

| Flag | Enable only if… |
|---|---|
| `BatchingStatic` | The mesh never moves and shares a material with others (costs extra memory) |
| `ContributeGI` | It must contribute to or receive baked lighting |
| `OccluderStatic` | It is large geometry that hides other objects (occlusion) |
| `OccludeeStatic` | It can be hidden by occluders |
| `NavigationStatic` | It must be baked into the NavMesh |
| `OffMeshLinkGeneration` | It must generate automatic NavMesh links |
| `ReflectionProbeStatic` | It must appear in baked reflection probes |

An object that moves **cannot** carry static flags: the result is ghost geometry in the bake. `LightmapStatic` no longer exists as such; its current equivalent is `ContributeGI`.

Per-flag detail and how to set them from code: `references/static-flags.md`.

## Safe editing from Editor scripts

When you modify a scene from code:

- `Undo.RegisterCreatedObjectUndo` / `Undo.RecordObject` on every change, or the user loses `Ctrl+Z`.
- `EditorSceneManager.MarkSceneDirty` and save the scene when done.
- **Never leave temporary objects** in the scene: if you created a helper, delete it in the same block.

Editing Prefabs from code (`PrefabUtility`, `EditPrefabContentsScope`, Prefab Stage) is `unity-prefabs`.

Ready-to-paste scene recipes: `references/editor-api.md`.

## Verification before delivery

Read the resulting hierarchy and check:

- [ ] No loose objects at the root outside the setup container.
- [ ] No names containing `(1)`, `Copy`, `New`, `GameObject`.
- [ ] No parent container has non-uniform scale or rotation.
- [ ] Newly parented children have a reset local transform.
- [ ] Static and dynamic objects live in separate containers.
- [ ] Moving objects carry no static flags.
- [ ] The scene is saved and free of temporary objects.
- [ ] `Tools > Audit > Hierarchy` reports no issues (`tools/unity-audits/HierarchyAudit.cs`).

## Delivery

1. **Created/changed** — containers, scene objects and Prefab instances.
2. **Location** — scene path and the container path inside the Hierarchy.
3. **How to edit** — Hierarchy containers and Inspector fields; static flags per object.
4. **Still manual** — references to assign, and any bake or static flag left pending.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| Everything at the root | Impossible to tell what belongs to what | One container per function |
| `--- SEPARATOR ---` objects with logic | Clutter in the Hierarchy and in the build | Real containers, empty, with no components |
| Scaling the parent to "make it bigger" | Skews children, colliders and normals | Scale the mesh, or adjust each child |
| Marking everything `Static` | Batching memory, broken bakes | Flag by flag, justified |
| Adding a Layer to label a type of object | Consumes one of 24 permanent slots | Component, or `unity-tags-layers` |
| Building the scene in `Awake()` | Not editable, not debuggable | Assemble it in the Editor |
| Turning a unique object into a Prefab | Dead indirection, one asset for one instance | Keep it a scene object |

## References

| File | Read it when… |
|---|---|
| `references/scene-templates.md` | You need the full hierarchy for a specific scene type |
| `references/static-flags.md` | Static flags, baking, batching or occlusion are involved |
| `references/editor-api.md` | You are about to modify a scene from code |
