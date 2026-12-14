# Change report

Reference for `unity-visual-first`. The report is the deliverable's receipt: without it, the person reviewing has to read a diff to find the work.

---

## 1. The template

Four lines, always, in this order:

```
1. Created/changed:  <what>, <type>
2. Location:         <scene path | Assets/ path | Prefab base/Variant | override>
3. How to edit:      <Inspector fields, Hierarchy nodes, asset paths>
4. Still manual:     <what the user must do, or "nothing">
```

Rules:

- **Exact.** `Assets/Prefabs/Enemies/Enemy_Grunt.prefab`, not "in the enemies folder".
- **Typed.** Say whether it is a scene object, a Prefab base, a Variant, an override or an asset.
- **Actionable.** Line 3 names the fields. Line 4 says what is missing.
- **No prose.** If a paragraph is needed, something is wrong with the project structure.

---

## 2. Examples by change type

### Scene structure

```
1. Created/changed: ENVIRONMENT, GAMEPLAY, UI containers; 12 props placed as Prefab instances
2. Location:        Assets/Scenes/Gameplay_Level01.unity
3. How to edit:     move instances under GAMEPLAY; container transforms are at origin
4. Still manual:    lighting bake (Window > Rendering > Lighting > Generate)
```

### Prefab

```
1. Created/changed: Enemy_Grunt (Prefab), Enemy_Grunt_Elite (Variant)
2. Location:        Assets/Prefabs/Enemies/Enemy_Grunt.prefab
                    Assets/Prefabs/Enemies/Enemy_Grunt_Elite.prefab
3. How to edit:     Prefab Mode > Enemy_Grunt > Enemy component: Health, Speed, Detection Radius
                    Variant overrides only Health (200) and material
4. Still manual:    assign the muzzle Transform reference in the base
```

### Component and data

```
1. Created/changed: WeaponController (component), Weapon_Rifle (ScriptableObject)
2. Location:        Assets/Scripts/Gameplay/WeaponController.cs
                    Assets/Data/Weapons/Weapon_Rifle.asset
3. How to edit:     WeaponController > Definition (drag the asset), Fire Point
                    Weapon_Rifle > Damage, Cooldown, Falloff curve
4. Still manual:    assign Fire Point on each weapon instance
```

### Editor tool

```
1. Created/changed: Tools > Level > Rename Props (Editor menu item)
2. Location:        Assets/Editor/LevelTools.cs
3. How to edit:     Menu Tools > Level; scope is the selected objects only
4. Still manual:    none; all operations are undoable with Ctrl+Z
```

### Bug fix (no new assets)

```
1. Created/changed: fixed null check in PlayerInteractor; no new objects
2. Location:        Assets/Scripts/Player/PlayerInteractor.cs
3. How to edit:     n/a
4. Still manual:    re-test interaction range in Gameplay_Level01
```

---

## 3. What "how to edit" means

It must answer: *which Inspector field or Hierarchy node do I touch to change this?*

| Weak | Strong |
|---|---|
| "Configurable" | "`EnemyController` → Health (1–500), Speed (0–20)" |
| "In the scene" | "`GAMEPLAY/Spawners/EnemySpawner`" |
| "In the data asset" | "`Assets/Data/WaveData_Level01.asset` → Waves list" |

If the answer is "you have to change the code", the work is not visible and the skill's main rule was broken.

---

## 4. "Still manual": the honest line

This line is where most reports fail, by pretending nothing is missing.

Legitimate entries:

- A reference that only a scene can assign.
- A bake that must be triggered by hand (lighting, NavMesh, occlusion).
- A value that depends on the level design.
- A step that affects the whole project and needs confirmation.

If the list is empty, write `nothing`. Do not omit the line.

---

## 5. When the report must warn

Add one extra line when the change is **project-wide** and could surprise someone:

- A collision matrix pair changed.
- A Tag or Layer created.
- A serialized field renamed (values in existing scenes keep the old name → `[FormerlySerializedAs]`).
- A default value changed in code (existing components keep the stored value).
- A Prefab base edited (every Variant and scene affected).

Prefix it with `WARNING:` so it is not read as another location.

```
WARNING: Enemy_Grunt base Prefab edited — all instances and Variants inherit the new Health default (150).
```
