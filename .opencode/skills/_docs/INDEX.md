# Skill index

The pack is organized in **eight chapters** plus **one transversal contract**. Chapters are navigation; a skill is one domain with one main decision.

| # | Chapter | `metadata.category` |
|---|---|---|
| 0 | Visible-first contract | `contract` |
| 1 | Editor, Hierarchy & Scenes | `editor-scenes` |
| 2 | Inspector, Data & ScriptableObjects | `data-inspector` |
| 3 | Project Organization & Assets | `project-assets` |
| 4 | C# Script Architecture | `script-architecture` |
| 5 | Maps & Worlds | `worlds` |
| 6 | Physics, Collisions & Movement | `physics` |
| 7 | Rendering, Materials, Lighting & UI | `rendering` |
| 8 | Animation & Audio | `animation-audio` |

Looking for a symptom → skill table? See [SYMPTOMS.md](SYMPTOMS.md). A chapter is **not** a skill. A chapter can hold five skills; a skill covers one domain with one main decision. If it bundles two unrelated jobs, it is two skills.

**Planned names are reserved.** A route to one is marked `(planned)`: the name is fixed, but there is no folder yet, so a loader cannot open it. When you hit one, do the work with the rules in the current skill and say in the report that the specialized skill is not available yet.

---

## 0 · Visible-first contract

Transversal. Applies to every other chapter, which is why it is not inside one.

| Skill | What it solves | Status |
|---|---|---|
| [`unity-visual-first`](skills/unity-visual-first/SKILL.md) | Visible-first decisions, runtime generation rules, Editor code layout, change reports | **available** |

## 1 · Editor, Hierarchy & Scenes

| Skill | What it solves | Status |
|---|---|---|
| [`unity-scene-hierarchy`](skills/unity-scene-hierarchy/SKILL.md) | Containers, transforms, naming, static flags, scene save safety | **available** |
| [`unity-prefabs`](skills/unity-prefabs/SKILL.md) | Prefab base/Variant/nested, overrides, Apply/Revert, Prefab Mode | **available** |
| [`unity-scene-loading`](skills/unity-scene-loading/SKILL.md) | Bootstrap and additive loading, `SceneLoader`, persistent vs per-level ownership | **available** |
| `unity-editor-tooling` | Menus, windows, `PropertyDrawer`, custom inspectors | planned |

## 2 · Inspector, Data & ScriptableObjects

| Skill | What it solves | Status |
|---|---|---|
| [`unity-serialized-data`](skills/unity-serialized-data/SKILL.md) | `[SerializeField]`, attributes, validation, ScriptableObject config vs state | **available** |
| `unity-save-load` | Save files, versioning, migration of saved data | planned |

## 3 · Project Organization & Assets

| Skill | What it solves | Status |
|---|---|---|
| [`unity-project-structure`](skills/unity-project-structure/SKILL.md) | Folder layout, `.meta` GUIDs, git/LFS hygiene, naming, special folders, assemblies | **available** |
| `unity-asset-import` | Model, texture and audio import settings; import presets | planned |

## 4 · C# Script Architecture

| Skill | What it solves | Status |
|---|---|---|
| [`unity-script-architecture`](skills/unity-script-architecture/SKILL.md) | Responsibility split, interfaces and events, lifecycle placement, allocation-free hot loops | **available** |
| `unity-code-conventions` | Namespaces, file layout, naming, `#region` discipline, asmdef organization | planned |
| `unity-event-architecture` | Event channels, services, dependency direction between systems | planned |

## 5 · Maps & Worlds

| Skill | What it solves | Status |
|---|---|---|
| [`unity-worldbuilding`](skills/unity-worldbuilding/SKILL.md) | Tilemaps and Rule Tiles, Terrain, ProBuilder, modular kits and trim sheets, spawns, zones, level scale | **available** |
| `unity-navigation` | NavMesh bake, agents, off-mesh links, obstacles | planned |

## 6 · Physics, Collisions & Movement

| Skill | What it solves | Status |
|---|---|---|
| [`unity-tags-layers`](skills/unity-tags-layers/SKILL.md) | Tags, Layers, collision matrix, raycast masks, culling masks | **available** |
| [`unity-physics-movement`](skills/unity-physics-movement/SKILL.md) | Body choice, movement APIs, FixedUpdate, tunneling, jitter, spawn explosions, character controllers | **available** |
| `unity-2d-physics` | Effectors, one-way platforms, joints 2D | planned |

## 7 · Rendering, Materials, Lighting & UI

| Skill | What it solves | Status |
|---|---|---|
| [`unity-rendering`](skills/unity-rendering/SKILL.md) | Pipeline detection, materials, Shader Graph, batching, post-processing Volumes | **available** |
| `unity-lighting` | Baked vs realtime, lightmaps, probes, exposure | planned |
| [`unity-ui-ugui`](skills/unity-ui-ugui/SKILL.md) | Canvases, anchors, Canvas Scaler, Layout Groups, screens and tabs | **available** |
| `unity-ui-toolkit` | UXML, USS, data binding, runtime panels | planned |

## 8 · Animation & Audio

| Skill | What it solves | Status |
|---|---|---|
| [`unity-animation`](skills/unity-animation/SKILL.md) | Animator Controllers, transitions, Blend Trees, layers and masks, root motion, Animation Events | **available** |
| [`unity-audio`](skills/unity-audio/SKILL.md) | Sources, mixers, groups, snapshots, spatial setup | **available** |
| `unity-timeline` | Timeline tracks, signals, binding | planned |

---

## Why the folders are flat

```
skills/
  unity-scene-hierarchy/
    SKILL.md
    references/
```

Skill loaders (Claude Code, opencode, most agent runtimes) discover `skills/<name>/SKILL.md`. Nesting by chapter — `skills/01-editor/scene-hierarchy/SKILL.md` — silently breaks discovery in some clients.

So the chapter lives in two places that cannot break anything:

1. `metadata.category` in each `SKILL.md` frontmatter (inside `metadata`, so strict frontmatter validators do not reject an unknown top-level key).
2. The grouping in this file.

---

## Anatomy of a skill

Every skill follows the same structure, so the agent reads them all the same way:

```
skills/<name>/
├── SKILL.md            ← frontmatter + decisions + verification
└── references/         ← depth, opened only when needed
```

`SKILL.md`:

1. **Frontmatter**: `name` (slug, matching the folder), `metadata.category` (one of the nine above) and `description` (what it does **and** when it activates).
2. **Purpose**: two or three lines. The rule that outranks the others.
3. **When it applies / when it does not**: prevents overlap with other skills.
4. **Key decision**: the table or tree that resolves 80% of cases.
5. **Rules**: numbered, verifiable, with a clear default.
6. **Verification**: a checklist the agent can check before handing off.
7. **Delivery**: the format of the final summary.
8. **Anti-patterns**: what not to do, and what breaks.
9. **References**: which file to open, and in which case.

Style rules:

- `SKILL.md` under 300 lines (enforced by `tools/check_skills.py`). If it grows, something moves to `references/`.
- No theory: a skill decides, it does not teach.
- Tables and checklists before paragraphs.
- One default. Alternatives are mentioned, not offered.

---

## Rules for adding a skill

1. **One domain, one main decision.** If the skill bundles two unrelated jobs, split it. A domain with depth (tilemaps + terrain + modular) is fine; two domains are not.
2. **A default answer.** Five valid options and no recommendation is an article, not a skill.
3. **Fixes something the agent gets wrong today.** Otherwise it is noise.
4. **Verifiable.** There is a checklist that says when it is done.
5. **No conflicting rules.** If another skill already rules on it, either this one wins and the other is trimmed, or this one is dropped. Two skills with the same rule means the agent picks one at random.
