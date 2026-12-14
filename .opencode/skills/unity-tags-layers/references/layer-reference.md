# Layer reference

Reference for `unity-tags-layers`. What the 32 slots are for, and how to spend them.

---

## 1. Built-in layers (indices 0–7)

| Index | Name | Purpose | Touch it? |
|---|---|---|---|
| 0 | `Default` | Everything with no explicit Layer | Never rename |
| 1 | `TransparentFX` | Legacy, unused by modern pipelines | Never rename |
| 2 | `Ignore Raycast` | Colliders here are skipped by raycasts | Never rename |
| 3 | — | Empty slot reserved by Unity | Leave alone |
| 4 | `Water` | Legacy | Never rename |
| 5 | `UI` | UI canvases and elements | Never rename |
| 6 | — | Empty slot reserved by Unity | Leave alone |
| 7 | — | Empty slot reserved by Unity | Leave alone |
| 8–30 | User Layers | Your filtering | Plan them |
| 31 | Reserved | Used by Editor tooling internally | Leave free |

Two hard technical reasons to avoid index 31:

1. `1 << 31` evaluates to `-2147483648`. Any manual mask math on that Layer produces a negative mask and hits everything or nothing.
2. Editor tooling uses it for internal preview rendering; objects there behave inconsistently between Edit and Play Mode.

If you need a mask for Layer 31 anyway, use `LayerMask.GetMask("Name")`, never a shift.

---

## 2. Planning a Layer set

Ask for each Layer: **which query or matrix entry changes because of it?** If nothing changes, it is a component.

A typical 3D layout:

| Layer | Why it exists | Who filters on it |
|---|---|---|
| `Player_Hitbox` | Player colliders, so enemies can target them specifically | Enemy attacks |
| `Enemy_Hitbox` | Enemy colliders | Player attacks |
| `Player_Body` | Player capsule, so the ground raycast ignores the hitbox | Movement |
| `World_Static` | Level geometry | Ground raycast, camera |
| `World_Dynamic` | Moving props | Physics |
| `Interactable` | Objects a trigger can detect | Interaction sphere |
| `FX` | Particles, decals | Camera culling, raycast exclusion |
| `MinimapOnly` | Markers only the minimap camera sees | Culling mask |

A typical 2D layout:

| Layer | Why |
|---|---|
| `Player` | Player colliders |
| `Enemy` | Enemy colliders |
| `Ground` | Standing raycast |
| `OneWay` | Platforms (see `collision-matrix.md`) |
| `Projectile` | Bullets, filtered out of most queries |
| `Pickup` | Overlap queries |
| `UI_World` | World-space UI |

Two rules that keep the count low:

1. **Hitboxes are child objects with their own Layer.** A compound collider can mix Layers, and that is how you get "the enemy's attack hits the player's hitbox but not their camera collider".
2. **Do not add a Layer for each enemy type.** That is a component or a ScriptableObject.

---

## 3. Naming

Prefix by owner, use `Pascal_Case`:

```
Player_Hitbox
Player_Body
Enemy_Hitbox
Enemy_Body
World_Static
World_Dynamic
FX_Transparent
UI_Overlay
```

The dropdown is alphabetical, so prefixes group related Layers together. Once 15 Layers exist, an unprefixed `Hitbox` and `Hitbox2` is unusable.

Never encode a state in a Layer name (`Enemy_Dead`). Layers are static for the object's lifetime; states change.

---

## 4. Sorting Layers (2D) are not Layers

| Concept | Lives in | Controls |
|---|---|---|
| Layer | `TagManager.asset`, `layers:` | Physics, raycasts, culling |
| Sorting Layer | `TagManager.asset`, `m_SortingLayers:` | Draw order of sprite renderers |
| Order in Layer | Each `SpriteRenderer` | Tie-break inside a Sorting Layer |
| Z position | Transform | Only in perspective/orthographic 3D sorting |

Creating a Sorting Layer does **not** affect physics, and creating a Layer does **not** affect draw order. Mixing them up is a classic 2D bug: an object "in front" that is still hit by the wrong raycast because its Layer never changed.

```csharp
spriteRenderer.sortingLayerName = "Characters";
spriteRenderer.sortingOrder = 10;
```

Sorting Layers are not limited to 32, but keep them few and ordered by gameplay concept: `Background`, `World`, `Characters`, `FX`, `UI`.

---

## 5. Checking the state of a project

```csharp
// Every user layer with a name
for (int i = 8; i < 32; i++)
{
    var name = LayerMask.LayerToName(i);
    if (!string.IsNullOrEmpty(name)) Debug.Log($"{i}: {name}");
}
```

Empty slots are free. A gap in the middle is normal (a Layer was removed); it does not need to be compacted, and compacting would shift indices and break existing masks.
