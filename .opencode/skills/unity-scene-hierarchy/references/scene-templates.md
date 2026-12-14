# Scene templates

Reference for `unity-scene-hierarchy`. Four scenes cover 90% of projects. Copy the template; do not reinvent it.

---

## 1. Gameplay scene

```
Gameplay_Level01
├── ENVIRONMENT            (Static: Batching + ContributeGI + Occluder/Occludee)
│   ├── Static
│   │   ├── Ground
│   │   ├── Walls
│   │   └── Props_Static
│   ├── Dynamic
│   │   ├── Props_Moving
│   │   └── Destructibles
│   ├── Lighting
│   │   ├── Directional Light        (Mixed)
│   │   └── Point Lights             (Baked if they never move)
│   └── Reflections
│       └── Reflection Probe
├── GAMEPLAY
│   ├── Spawns
│   ├── Enemies                      (Prefab instances)
│   ├── Interactables
│   └── Triggers
├── SYSTEMS
│   └── LevelController
├── UI
│   ├── Canvas_HUD
│   └── EventSystem                  (only if no Bootstrap is loaded)
└── POST
    └── Global Volume                (only if no Bootstrap owns the base look)
```

Rules for this template:

- `ENVIRONMENT/Static` is the only thing carrying static flags.
- `GAMEPLAY` never shares a parent with `ENVIRONMENT`.
- `SYSTEMS` exists only if the scene does not depend on a `Bootstrap` scene.
- `UI` stays last: it is the last thing anyone reviews.
- With a Bootstrap, the `EventSystem` and the base global `Volume` live there. Loading them again in the level gives two of each.

---

## 2. Bootstrap scene (persistent)

Loaded once and never unloaded. Its managers persist because the scene itself is never unloaded — `DontDestroyOnLoad` is the escape hatch, not the design.

```
Bootstrap
├── MANAGERS
│   ├── GameManager
│   ├── AudioManager
│   ├── SaveManager
│   └── SceneLoader
└── PERSISTENT_UI
    ├── Canvas_Fade
    ├── Canvas_Pause
    ├── Canvas_Notifications
    ├── EventSystem
    └── Global Volume                (base look)
```

- One `EventSystem` for the whole game: it lives here.
- One `AudioListener`: on the main camera, and only one active across all loaded scenes.
- No duplicated global managers in level scenes.
- If a level needs its own manager, it is a level manager, not a global one, and it goes in `SYSTEMS`.

### Who owns the singletons when scenes load additively

The canonical table lives in `unity-scene-loading` (`references/ownership.md`). Short version:

- `EventSystem`, global `Volume`, managers and the loader: the Bootstrap.
- `AudioListener`: one active across the loaded scenes.
- Everything else: the level.

"One per scene" is only correct while the game loads a single scene at a time.

---

## 3. Menu scene

```
MainMenu
├── CAMERA
│   └── Main Camera
├── ENVIRONMENT
│   └── Background
└── UI
    ├── Canvas_Menu
    └── EventSystem        (only if no Bootstrap is loaded)
```

No managers, no gameplay logic. If it needs audio, it asks the `Bootstrap` `AudioManager`.

---

## 4. Sandbox / laboratory

```
Sandbox_EnemyAI
├── ENVIRONMENT
│   └── TestGround
├── SUBJECTS
│   └── Enemy_Test
└── DEBUG
    ├── Gizmos
    └── SpawnPoint
```

- Always prefixed `Sandbox_` or `Test_`.
- Never added to Build Settings.
- Used to test one system in isolation; if it grows too much, it becomes a level scene.

---

## Additive loading: how they combine

```
Bootstrap   (always loaded)
    └── additive load → MainMenu
    └── additive load → Gameplay_Level01  (+ unload MainMenu)
```

Rules:

- One "owner" scene drives the flow. Everything else is loaded by name from a `SceneLoader`.
- The `SceneLoader` lives in `Bootstrap`, not in the level scene.
- When loading additively, set the **active scene** (`SetActiveScene`) before instantiating objects; otherwise new objects land in the wrong scene.

---

## Scene naming

| Prefix | Use | Example |
|---|---|---|
| `Bootstrap` | Single entry point | `Bootstrap` |
| `MainMenu` | Main menu | `MainMenu` |
| `Gameplay_` | Playable levels | `Gameplay_Forest_01` |
| `Sandbox_` | Tests | `Sandbox_Combat` |
| `UI_` | Additive UI scenes | `UI_Settings` |

No spaces, no accents, no `_v2`, `_final`, `_final2` suffixes. The version comes from source control, not the name.
