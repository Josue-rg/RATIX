# Prefab library

Reference for `unity-prefabs`. How to keep a project's Prefabs findable once there are three hundred of them.

---

## 1. Naming

| Pattern | Use | Example |
|---|---|---|
| `Type_Name` | Most Prefabs | `Enemy_Grunt`, `Weapon_Rifle`, `Prop_Crate` |
| `Type_Name_Variant` | Variants | `Enemy_Grunt_Elite` |
| `FX_Name` | Effects | `FX_Impact_Sparks` |
| `UI_Name` | Interface pieces | `UI_Button_Primary` |

Rules:

- The asset name and the root GameObject name are **the same**. A Prefab called `Enemy_Grunt` with a root called `Enemy(Clone)` is a bug.
- No `(1)`, `New`, `Copy`, `Final`. Versioning belongs to git.
- The type prefix is what makes the Project window sortable and searchable.

---

## 2. Folders

Two layouts work; pick one and stay consistent.

**By type** (better for small and medium projects):

```
Assets/Prefabs/
├── Enemies/
├── Weapons/
├── Props/
├── UI/
└── FX/
```

**By feature** (better when systems are split across teams):

```
Assets/Features/Combat/
├── Prefabs/
├── Data/
└── Scripts/
```

Do not mix both halfway. A Prefab library that is half by type and half by feature is a library nobody searches.

---

## 3. Composition: components before child Prefabs

| Need | Prefer |
|---|---|
| Shared behavior on different objects | A component |
| A shared visual or data block | A ScriptableObject |
| A physically separable part (a door, a turret, a wheel) | A nested Prefab |
| A variation of an existing entity | A Variant |

A Prefab for every small thing produces the nesting chain that makes overrides unreadable. A health system, an inventory or a damage rule does not need to be a Prefab: it needs to be a component or an asset.

---

## 4. The Prefab is the entity

Design in Prefab Mode, not in the scene:

1. Create the Prefab, put the root script on it.
2. Add parts, colliders, sockets, VFX anchors as children.
3. Verify it in an empty scene (see `prefab-mode-and-editor-api.md`, section 5).
4. Only then place instances in the level and move them.

If the entity only works because a scene object is wired to it, it is not a Prefab yet.

---

## 5. Dependency direction

| From | To | Allowed |
|---|---|---|
| Prefab | Asset (material, texture, other Prefab, ScriptableObject) | Yes |
| Prefab | Scene object | **Never** |
| Scene object | Prefab instance | Yes |
| ScriptableObject | Prefab asset | Yes (spawn definitions) |

"Prefab references scene object" is the mistake that looks fine in the Editor and returns `null` in the build, because the asset cannot point at something that only exists in a loaded scene.

---

## 6. Scaling: when a Prefab splits

| Signal | Action |
|---|---|
| More than ~15 children on the root | Split into parts or extract a child Prefab |
| A variant overrides 30%+ of the base | Make it a new Prefab |
| The same property is overridden in many instances | Fix the base default |
| Two Prefabs differ by one child | A variant, if it stays under the 30% line |
| A Prefab is used in exactly one scene, once | Consider a plain scene object |

---

## 7. Working with a team

- **Commit a Prefab alone** when its structure changed. A Prefab YAML diff mixed with scene changes is unreviewable.
- **Review structure, not only values**: added children show up as new `GameObject` blocks in the YAML.
- **Never hand-merge Prefab YAML.** Reopen the asset in Unity, redo the change, commit.
- **Announce Variant changes**: editing a base Prefab silently changes every Variant and every scene that uses them.
- **Pull before editing a shared Prefab.** Two people editing the same base is the most expensive merge in Unity.

---

## 8. Audit checklist for an existing library

- [ ] No Prefab with a root name different from the asset name.
- [ ] No Prefab nested deeper than 2 levels.
- [ ] No Variant overriding more than ~30% of its base.
- [ ] No instance with structural overrides that should be a Variant.
- [ ] No Prefab referencing a scene object.
- [ ] No `Missing Prefab` in any scene.
- [ ] Every Prefab instantiates cleanly in an empty scene.
- [ ] Folders follow one layout, not two.
