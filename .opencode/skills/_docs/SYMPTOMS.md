# Symptoms → skill

Use this when the request is a **symptom**, not a task: "it falls through the floor", "everything is pink", "the UI breaks on my phone".

Load **`unity-visual-first`** plus the skill in the last column. If two rows seem to fit, the `When it does not apply` section of each skill decides.

## Scenes and structure

| Symptom | Likely cause | Skill |
|---|---|---|
| Everything sits at the root, nobody finds anything | No containers, no naming | `unity-scene-hierarchy` |
| A parent is stretched and the colliders look wrong | Non-uniform scale on a parent | `unity-scene-hierarchy` |
| Objects are baked into lightmaps where they no longer are | Static flags on moving objects | `unity-scene-hierarchy` |
| Nothing can be edited by hand; the scene is "empty" | Structure built in `Awake()` | `unity-visual-first` |

## Prefabs

| Symptom | Likely cause | Skill |
|---|---|---|
| My changes disappeared after Revert | Options applied as instance overrides | `unity-prefabs` |
| Applying a change moved every other instance | Structural or scale override applied | `unity-prefabs` |
| `Missing Prefab` in red | Asset or its `.meta` is gone | `unity-prefabs` |
| A Variant fights every edit to the base | Variant overrides too much | `unity-prefabs` |

## Scenes loaded together

| Symptom | Likely cause | Skill |
|---|---|---|
| Two EventSystems, buttons fire twice | One per scene instead of one active | `unity-scene-loading` |
| Audio pans from the wrong place, or a warning | Two AudioListeners | `unity-scene-loading` |
| Spawned enemies appear in the menu scene | Active scene never set | `unity-scene-loading` |
| The old level is still visible after a transition | Previous scene not unloaded | `unity-scene-loading` |
| State resets on every level | Managers in the level, not the Bootstrap | `unity-scene-loading` |

## Data and Inspector

| Symptom | Likely cause | Skill |
|---|---|---|
| Values reset when I change the code | Code defaults do not update existing components | `unity-serialized-data` |
| A field is empty and cannot be dragged | Interface field without `[SerializeReference]` | `unity-serialized-data` |
| The asset changed after Play Mode | Runtime state written into a ScriptableObject | `unity-serialized-data` |
| The Inspector is 30 fields with no grouping | No serializable groups | `unity-serialized-data` |

## Project and version control

| Symptom | Likely cause | Skill |
|---|---|---|
| References broke after moving files | Asset moved outside Unity, or `.meta` lost | `unity-project-structure` |
| `.meta` conflicts on every merge | Meta files not committed or not visible | `unity-project-structure` |
| Every script edit recompiles the project | No assembly definitions | `unity-project-structure` |
| The repo is 2 GB | Binaries without Git LFS | `unity-project-structure` |

## Physics, collisions and movement

| Symptom | Likely cause | Skill |
|---|---|---|
| A raycast hits nothing | Wrong mask, `Ignore Raycast`, or starting inside a collider | `unity-tags-layers` |
| A raycast hits triggers I did not want | `QueryTriggerInteraction` not passed | `unity-tags-layers` |
| Objects pass through walls | Tunneling: speed × fixed step vs thickness | `unity-physics-movement` |
| Objects launch across the map on spawn | Spawned overlapping geometry | `unity-physics-movement` |
| Everything vibrates at rest | Solver, mass ratio or scale | `unity-physics-movement` |
| The character stops at crates and cannot push them | CharacterController blocks but pushes nothing without code | `unity-physics-movement` |
| The character jitters but the camera is smooth | Missing interpolation | `unity-physics-movement` |
| Triggers never fire | No Rigidbody in the pair, or the matrix pair is off | `unity-tags-layers` |

## Scripts

| Symptom | Likely cause | Skill |
|---|---|---|
| Frame drops, GC spikes | Allocations in `Update` | `unity-script-architecture` |
| Events fire on destroyed objects | Missing unsubscribe | `unity-script-architecture` |
| A field throws `NullReferenceException` on frame one | `Start` order assumption | `unity-script-architecture` |
| A 900-line MonoBehaviour | No responsibility split | `unity-script-architecture` |

## Rendering and UI

| Symptom | Likely cause | Skill |
|---|---|---|
| Everything is pink | Shader from another pipeline | `unity-rendering` |
| Draw calls are high | Materials not shared, batching broken | `unity-rendering` |
| Bloom does nothing | HDR off, or post-processing off on the camera | `unity-rendering` |
| The UI breaks on a phone or an ultrawide | Fixed positions, no Canvas Scaler | `unity-ui-ugui` |
| Buttons do not respond | Raycast Target off, or two EventSystems | `unity-ui-ugui` |
| One element rebuilds the whole HUD every frame | Single Canvas for everything | `unity-ui-ugui` |

## Levels and worlds

| Symptom | Likely cause | Skill |
|---|---|---|
| The character is tiny and every value feels wrong | Level built at 10× scale | `unity-worldbuilding` |
| Gaps between tiles | PPU vs cell size, or a `Tight` mesh type | `unity-worldbuilding` |
| The player snags on flat ground | Tilemap collider without a composite | `unity-worldbuilding` |
| Modular pieces do not fit | Mixed grid sizes or centre pivots | `unity-worldbuilding` |

## Animation and audio

| Symptom | Likely cause | Skill |
|---|---|---|
| Attacks feel delayed after the input | `Has Exit Time` on a reactive transition | `unity-animation` |
| Feet slide, or the character moves twice as fast | Root motion and code movement together | `unity-animation` |
| An Animation Event stopped firing | Method renamed or moved to another GameObject | `unity-animation` |
| Sound effects cut each other | `Play` on a shared source | `unity-audio` |
| A sound randomly does not play | Voice limit, low priority | `unity-audio` |
| 3D sounds play like 2D | `Spatial Blend` at 0 | `unity-audio` |
| The volume slider is unusable | Linear value sent to a dB mixer | `unity-audio` |

## When nothing matches

If no row fits, the request is a task, not a symptom. Start from [INDEX.md](INDEX.md), pick the chapter, and read that skill's `When this applies`.
