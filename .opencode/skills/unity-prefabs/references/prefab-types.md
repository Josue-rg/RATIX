# Prefab types

Reference for `unity-prefabs`. Six things can look like a Prefab in the Editor and behave very differently.

---

## 1. The types

| Type | What it is | Editable structure? | Created by |
|---|---|---|---|
| **Regular** | A Prefab you authored | Yes, in Prefab Mode | Dragging a GameObject to the Project |
| **Variant** | A Regular Prefab that inherits from another | Yes, as deltas over the base | Dragging an instance to the Project |
| **Model** | An imported FBX/OBJ exposed as a Prefab | No, the model owns the structure | Importing a model |
| **Nested instance** | A Prefab placed inside another Prefab | At its own level | Dragging a Prefab into Prefab Mode |
| **Unpacked** | Former Prefab, now plain hierarchy | Yes, but it is no longer a Prefab | `Unpack Prefab` |
| **Missing Asset** | An instance whose asset is gone | No | Deleting or losing the asset |

```csharp
var type = PrefabUtility.GetPrefabAssetType(go);
// NotAPrefab, Regular, Model, Variant, MissingAsset

var status = PrefabUtility.GetPrefabInstanceStatus(go);
// NotAPrefab, Connected, MissingAsset
```

`GetPrefabAssetType` describes the **asset**; `GetPrefabInstanceStatus` describes the **instance in a scene**. A `Connected` instance of a `Variant` asset is normal.

---

## 2. Model Prefabs

An imported model is a Prefab whose structure belongs to the file. You cannot add a child or a component to the model asset itself.

| Need | Do this |
|---|---|
| Add a script, collider or socket to a character | Select the model asset → `Create → Prefab Variant`, work on the Variant |
| Change the hierarchy of the mesh | Re-export from the DCC, or unpack and accept losing the link |
| Change import settings | Select the model, not the instance |

Model assets are also the reason a Project window can show a Prefab that cannot be opened in Prefab Mode.

---

## 3. Variants

A Variant is a Prefab whose base is another Prefab. It stores only the deltas.

**What it inherits:** every child, component and value of the base.

**What it can override:** any value, plus adding or removing children and components (structural overrides), which is exactly what a base instance cannot do cleanly.

Creation:

1. Drag the base Prefab into the scene.
2. Modify it (values, materials, children).
3. Drag the instance back into the Project window.
4. Rename the asset; open it in Prefab Mode to confirm the deltas.

Changing the base propagates to every Variant, except where the Variant already overrides.

**Variant of a Variant** works, but each level multiplies the places an override can hide. Two levels of Variant is the practical maximum.

---

## 4. Nested Prefabs

| Question | Answer |
|---|---|
| Can a Prefab contain another Prefab? | Yes, since 2018.3 |
| Can the child be edited from the parent? | Open it from inside, or edit the child asset |
| Where do overrides of the child live? | On the parent instance that contains it, unless applied |
| How deep is reasonable? | 2 levels |

Over-nesting symptoms:

- A value changes in one scene but not another.
- `Apply` on a child moves something in a parent.
- You need three windows open to change one number.

Fix: flatten the innermost level into the parent, or split the parent into two entities that share the child.

---

## 5. Unpack modes

| Mode | What it removes | Keeps |
|---|---|---|
| `Unpack Prefab` (OutermostRoot) | The link to the outermost Prefab | Nested Prefabs inside it |
| `Unpack Prefab Completely` | Every Prefab link, at every level | The hierarchy and components |

```csharp
PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.UserAction);
PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.UserAction);
```

Unpacking is not reversible in practice: there is no "repack". The object stops receiving changes from the asset forever, and the next person will not know it used to be a Prefab.

Use it only when the object must diverge completely, and report it.

---

## 6. Missing Prefab

`MissingAsset` means the instance remembers its asset by GUID and the asset is no longer there.

| Cause | Recovery |
|---|---|
| The asset was deleted | Restore it from version control, or delete the instance |
| The `.meta` file was deleted | The GUID changed; the asset is effectively new |
| The asset was moved outside Unity | Move it back, or fix the reference |
| A merge lost the asset file | Restore both the asset and its `.meta` from version control |

What you must **not** do: delete the broken instance and "recreate it" without saying so. Positions, overrides and scene references are lost.

The `.meta` file is the identity. Moving an asset inside Unity moves the `.meta` with it and keeps references; moving it in the file explorer risks a new GUID and breaks every reference.

---

## 7. Quick identification

| In the Hierarchy | Meaning |
|---|---|
| Name in bold | Instance with at least one override |
| Name in normal weight | Instance with no overrides |
| Blue icon with a small arrow | Prefab Variant |
| Red text, `Missing Prefab` | Asset lost |
| Model icon | Model Prefab (read-only structure) |
| Normal icon, no Prefab marking | Plain scene object |
