---
name: unity-visual-first
metadata:
  category: contract
description: Keeps AI-assisted Unity work visible and editable in the Editor — scene objects, Prefabs, components and serialized fields instead of hierarchies built in Awake, materials created at runtime or logic hidden in code — using safe Editor APIs and reporting every change with its exact location. Use when generating or modifying anything in a Unity project from a prompt, especially scenes, levels, UI, Prefabs and gameplay systems that someone will have to review, present or edit by hand later.
---

# Visible first

## Purpose

The fastest way to make something work in Unity is to build it in code. It is also the wrong answer most of the time: the result exists only while the game runs, cannot be selected, cannot be tuned, and vanishes the moment someone opens the scene.

**The bar is not "it works when I press Play". The bar is "a person opens this scene tomorrow and changes it without me."**

Every rule below follows from that sentence.

## When this applies

- Generating a scene, level, Prefab, UI or gameplay system from a description.
- Adding components, data or assets to an existing project.
- Writing an Editor tool that changes scenes, Prefabs or assets.
- Anything that will be reviewed, presented, graded or handed to another person.

## When it does not apply

| If the work is… | Where it belongs |
|---|---|
| Pure C# with no Unity objects (algorithms, math, save formats) | Normal code rules |
| Prefab architecture and overrides | `unity-prefabs` |
| Serialized fields and ScriptableObject data | `unity-serialized-data` |
| Content that genuinely must be generated at runtime | `references/runtime-generation.md` |

---

## The visibility test

Before writing code that creates or configures something, answer these five. If any answer is "no", you are building the hidden version.

| # | Question | Hidden answer looks like |
|---|---|---|
| 1 | Can I select it in the Hierarchy? | `new GameObject()` in `Awake` |
| 2 | Can I change it in the Inspector without recompiling? | a `const` or a value baked into code |
| 3 | Does it survive saving the scene? | built at runtime, gone on stop |
| 4 | Can someone who does not write code tune it? | values only a programmer can touch |
| 5 | If I delete the script, does the structure remain? | everything collapses |

Question 5 is the sharpest one. If deleting one `.cs` file erases the level, the level was never in the project — it was in the script.

---

## The ladder

Pick the highest option that works. Only step down with a reason.

| Step | Option | Use when |
|---|---|---|
| 1 | **Scene object / Prefab instance** | The thing exists in the world and someone may move it |
| 2 | **Prefab or Variant** | It repeats, or must be reused across scenes → `unity-prefabs` |
| 3 | **Component + `[SerializeField]`** | It is behavior with tunable values → `unity-serialized-data` |
| 4 | **ScriptableObject asset** | It is shared data: stats, tables, curves, definitions |
| 5 | **Editor tool** | The work is mechanical and repetitive for a human |
| 6 | **Runtime generation** | Content that cannot exist before play: pools, procedural, data-driven |

The mistake is not reaching step 6. The mistake is reaching step 6 **when step 1 or 2 was available**, because code was faster to write.

---

## Runtime generation is correct when…

| Situation | Why code is right |
|---|---|
| Pooling hundreds of bullets, enemies, particles | Instances are transient and identical |
| Procedural or roguelike levels | Layout is decided at runtime |
| Content driven by data loaded at runtime | The scene cannot contain what does not exist yet |
| Temporary VFX, damage numbers, debug gizmos | Lifetime is seconds |
| Networking or save-driven spawns | The server or the save defines the world |

In those cases, code is not a shortcut; it is the only option. Then make it **inspectable anyway**:

1. **Configuration in a ScriptableObject** — count, speed, prefabs, ranges. Never `const` in the spawner.
2. **A fixed seed in a serialized field** — so a run can be reproduced.
3. **Gizmos or a debug overlay** — so the system can be seen without playing.
4. **A "Bake to scene" action** — converts a generated result into real objects for hand editing.
5. **A preview in the Editor** — generate and inspect before pressing Play.

Patterns and code: `references/runtime-generation.md`.

---

## Rules

1. **No hidden hierarchy when the structure is fixed.** `new GameObject` and `AddComponent` in `Awake`/`Start` are for systems that own a lifecycle (spawner, pool), not for "it was easier this way".
2. **No runtime-created materials or textures** when an asset would do. `new Material(shader)` breaks batching, is invisible in the Project window and leaks.
3. **No UI built from code.** Canvas, panels and buttons live in the scene or a Prefab. A UI assembled in code cannot be art-directed.
4. **Editor code lives in `Editor/` folders or an Editor-only assembly.** Code that references `UnityEditor` in a runtime assembly breaks the build.
5. **Edits must be undoable and saved.** `Undo` on every change, `MarkSceneDirty` and save the scene, no temporary objects left behind.
6. **Touch only what was asked.** Do not refactor, rename or "improve" unrelated objects, Prefabs or settings.
7. **Report where everything ended up**, in the format below.

Safe editing APIs in detail: `unity-scene-hierarchy` (scenes) and `unity-prefabs` (Prefabs). The short version: `Undo.RecordObject`, `Undo.RegisterCreatedObjectUndo`, `SerializedObject`, `PrefabUtility.EditPrefabContentsScope`.

---

## Delivery

Every task ends with these four fields, plus an optional `WARNING:` line. No prose. Each domain skill uses the same four fields with its own detail.

Domain skills list the same fields with their own detail; none may drop the location or the manual-edit field.

```
1. Created/changed:  <what>, <type>
2. Location:         <scene path | Assets/ path | Prefab base/Variant | override>
3. How to edit:      <Inspector fields, Hierarchy nodes, asset paths>
4. Still manual:     <what the user must do, or "nothing">
```

**Bad:**

> I created the enemy system.

**Good:**

```
1. Created/changed: EnemySpawner (component), Enemy_Grunt (Prefab), WaveData (ScriptableObject)
2. Location:        Assets/Prefabs/Enemies/Enemy_Grunt.prefab
                    Assets/Data/WaveData_Level01.asset
                    EnemySpawner attached to GAMEPLAY/Spawners in Assets/Scenes/Gameplay_Level01.unity
3. How to edit:     EnemySpawner → Count, Interval, Prefab, Spawn Points (Transform[])
                    WaveData → Waves list, each with an EnemyDefinition and a count
4. Still manual:    assign Spawn Points in the scene; tune Count in WaveData
```

The report is not bureaucracy. It is the only way the person reviewing can find the work without reading your diff.

Template, edge cases and per-type examples: `references/change-report.md`.

---

## Verification before delivery

- [ ] Every object created exists in the scene or as an asset, not only at runtime.
- [ ] No `new GameObject` / `AddComponent` in `Awake`/`Start` outside a lifecycle owner.
- [ ] No runtime-created materials, textures or UI.
- [ ] Every tunable value is in the Inspector or a ScriptableObject.
- [ ] Deleting the new script leaves the scene structurally intact.
- [ ] Editor-only code is in `Editor/` or an Editor assembly.
- [ ] All changes are undoable and the scene is saved.
- [ ] No temporary objects left in the scene.
- [ ] The four-line report is complete.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| Building the level in `Awake()` | Nothing is editable, nothing is in the scene, no one can tune it | Build it in the Editor |
| UI generated from code | Cannot be art-directed or previewed | Canvas in the scene or a Prefab |
| `new Material()` at runtime | Breaks batching, leaks, invisible in the Project | Material asset |
| Values in `const` or literals | Requires a programmer to tune balance | `[SerializeField]` or ScriptableObject |
| One script that builds everything | A 900-line monolith nobody can inspect | Components + Prefabs |
| Editor tool without `Undo` | The user loses their work | `Undo` on every mutation |
| `UnityEditor` in a runtime script | Build fails | `Editor/` folder or Editor assembly |
| Temporary objects left in the scene | Clutter, broken references, confusing diffs | Delete in the same block |
| "I will document it in the summary" | The summary is not the project | Put the structure in the project |
| Generating when a Prefab was enough | Reimplements the Editor in code | Prefab instance |

## References

| File | Read it when… |
|---|---|
| `references/runtime-generation.md` | Code generation is genuinely the right answer, or you need a bake/preview pattern |
| `references/change-report.md` | You are writing the final summary, or need examples per change type |
| `references/editor-code-layout.md` | You are adding scripts that use `UnityEditor` or assemblies |
