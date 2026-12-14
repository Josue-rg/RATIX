# Collision matrix and physics setup

Reference for `unity-tags-layers`. The matrix decides what **collides and triggers**. It never decides what a raycast hits.

---

## 1. Two independent matrices

| Project type | Settings page | Runtime API | Asset |
|---|---|---|---|
| 3D | `Project Settings → Physics` | `Physics.IgnoreLayerCollision` | `ProjectSettings/DynamicsManager.asset` |
| 2D | `Project Settings → Physics 2D` | `Physics2D.IgnoreLayerCollision` | `ProjectSettings/Physics2DSettings.asset` |

A project can have both (3D world with 2D UI mechanics). They share the same Layers; only the collision matrices are separate.

---

## 2. What the matrix affects — and what it does not

| System | Filtered by matrix? | Filtered by `LayerMask`? |
|---|---|---|
| Collision events | Yes | No |
| Trigger events | Yes | No |
| `Physics.Raycast` | **No** | Yes |
| `Physics.OverlapSphere` | **No** | Yes |
| Camera rendering | No | No (uses culling mask) |

This is the most common conceptual bug: **disabling a matrix pair does not stop a raycast from hitting those colliders**, and a raycast mask does not stop two objects from colliding.

Both filters are needed, and they answer different questions:

- Matrix: "should these two physically interact?"
- Mask: "should this query consider these?"

---

## 3. Requirements for a collision or trigger to fire

| Setup | Collision | Trigger |
|---|---|---|
| Static collider + static collider | No | No |
| Static collider + dynamic `Rigidbody` | Yes | Yes |
| Dynamic + dynamic | Yes | Yes |
| Kinematic + dynamic | Yes | Yes |
| Kinematic + kinematic | No (unless `useFullKinematicContacts`) | No by default |
| Either side disabled | No | No |

A trigger event also requires the collider to have `Is Trigger` enabled **and** at least one `Rigidbody` in the pair. The matrix must also allow the pair.

In 2D the same rules hold with `Rigidbody2D` and `Collider2D`.

---

## 4. Per-object exceptions

The matrix works by Layer pair, so it cannot express "this enemy ignores that wall".

```csharp
Physics.IgnoreCollision(colliderA, colliderB, true);   // runtime only
```

- Requires both `Collider` instances.
- Not serialized: it resets when the objects are destroyed and is rebuilt on load. Re-apply in `OnEnable` if needed.
- `Physics.IgnoreLayerCollision` changes the matrix at runtime, also without persisting. Never use it as configuration.

2D equivalents: `Physics2D.IgnoreCollision(colliderA, colliderB, true)`.

---

## 5. Patterns

### Hitbox / hurtbox

```
Player_Body      capsule, collides with World_*
Player_Hitbox    child collider, layer Player_Hitbox, isTrigger, own Rigidbody (kinematic)
Enemy_Hitbox     child collider, layer Enemy_Hitbox,  isTrigger, own Rigidbody (kinematic)
```

Matrix: `Player_Hitbox × Enemy_Hitbox` enabled. All hitbox pairs against `World_*`, `FX` and each other disabled.

Result: attacks detect hitboxes, nothing else. Projectiles filter with a mask on `Player_Hitbox | Enemy_Hitbox` and ignore `FX`.

### Interaction zone

```
Interactable     layer Interactable, collider isTrigger
Player_Interact  child sphere, isTrigger
```

Matrix: `Interactable × Player_Interact` only. The zone cannot detect or be hit by anything else.

### One-way platform

Not a matrix job. Options, in order of preference:

1. `PlatformEffector2D` with `useOneWay` (2D).
2. A thin collider plus a pass-through check by velocity.
3. A separate Layer (`OneWay`) with its own pair rules, combined with one of the above.

A Layer alone cannot express "solid from above, passable from below": that is directional, and the matrix has no direction.

---

## 6. Performance

Disabling unused pairs removes broadphase work and collision callbacks. It is measurable in projects with many Layers, not a free win in a small one.

What actually costs:

| Cost | Cause | Fix |
|---|---|---|
| Contact generation | Many dynamic bodies on interacting Layers | Disable pairs that never touch |
| Trigger callbacks | `isTrigger` colliders overlapping constantly | Use masks in queries instead of triggers where possible |
| Broadphase pairs | Large overlapping colliders | Smaller colliders, fewer Layers |

---

## 7. Checklist before changing the matrix

- [ ] The change is on the correct page (3D vs 2D).
- [ ] The pair is currently unused, not "unused by this scene".
- [ ] Existing triggers that depend on the pair were searched for.
- [ ] The delivery states the exact pair and the reason.
- [ ] The asset was committed alone, not bundled with unrelated scene changes.
