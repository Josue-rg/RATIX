# Tunneling, jitter and stability

Reference for `unity-physics-movement`. Physics bugs are deterministic; they can be reasoned about, not guessed.

---

## 1. Tunneling: the arithmetic

An object tunnels when it moves farther in one physics step than the obstacle is thick.

```
distance per step = speed × Time.fixedDeltaTime
```

At 50 Hz, a body at 60 m/s moves **1.2 m per step**. A 0.2 m wall is invisible to it.

| Speed | Distance per step (50 Hz) |
|---|---|
| 5 m/s | 0.1 m |
| 20 m/s | 0.4 m |
| 60 m/s | 1.2 m |
| 200 m/s | 4.0 m |

---

## 2. Collision detection modes (3D)

| Mode | Works between | Cost |
|---|---|---|
| `Discrete` | Everything, but only at the end of the step | Cheapest |
| `Continuous` | Dynamic vs static | Moderate |
| `ContinuousDynamic` | Dynamic vs dynamic and static | Higher |
| `ContinuousSpeculative` | Kinematic and dynamic, speculative sweep | Moderate |

Rules:

- Fast dynamic body vs walls: `Continuous`.
- Fast dynamic vs other fast dynamic: `ContinuousDynamic`.
- **CCD does not help against thin geometry at extreme speed.** Fix the speed or the geometry.
- Kinematic bodies cannot use `Continuous`; use `ContinuousSpeculative`.
- 2D: `CollisionDetectionMode2D.Continuous`.

Additional fixes, in order of preference:

1. **Thicker geometry.** A 0.2 m wall stops more than a 0.02 m plane.
2. **Lower maximum speed.** Clamp velocity per step.
3. **Raycast between frames.** For custom projectile movement, cast the step and stop at the hit.
4. **Sub-steps.** Move the object in several smaller steps per frame.

---

## 3. Timestep

| Setting | Default | Changing it |
|---|---|---|
| `Fixed Timestep` | 0.02 | Affects every body and every tuned value |
| `Maximum Allowed Timestep` | 0.333 | Caps physics after a hitch |

Lowering the timestep to 0.01 improves precision and doubles physics cost. If a project needs it, do it at the start, not to patch one object.

Never use `Time.deltaTime` inside `FixedUpdate` for physics: it returns the fixed step anyway, and mixing the two produces frame-rate dependent behaviour.

---

## 4. Spawn explosions

Symptom: an object instantiated inside a wall or another collider is launched at high speed.

Cause: the solver resolves the overlap as fast as it can.

| Fix | Effect |
|---|---|
| Spawn clear of geometry | Removes the cause |
| `Rigidbody.maxDepenetrationVelocity` | Caps how fast overlap is resolved |
| `Physics.defaultMaxDepenetrationVelocity` | Project-wide cap |
| `CollisionDetectionMode` | Unrelated to this bug |

Set `maxDepenetrationVelocity` to a sane value (2–5 m/s) on bodies that can be spawned or pooled.

---

## 5. Jitter

| Symptom | Cause | Fix |
|---|---|---|
| Choppy motion, stable values | No interpolation | `Interpolation = Interpolate` |
| Camera jitter only | Follow in `Update` | `LateUpdate` |
| Jitter at rest on a slope | Friction and gravity fighting | Higher solver iterations, reduce slope angle, add a ground check |
| Jitter in a stack | Mass ratios, solver iterations | Keep masses within ~10×, raise iterations |
| Jitter on a moving platform | Platform moved with `transform` | Kinematic + `MovePosition` |
| Character vibrates on the ground | `Skin Width` too small | Raise it, or check the collider size |
| Bouncing without end | `bounciness = 1`, `bounceCombine = Maximum` | Lower bounciness, `Average` |

---

## 6. Stability rules

| Rule | Reason |
|---|---|
| Uniform scale on bodies and ancestors | Non-uniform scale distorts collider shapes and normals |
| One `Rigidbody` per object root | Nested bodies fight |
| Masses within ~10× of each other | Extreme ratios destabilise contacts |
| No script writing `transform` on a dynamic body | Teleports, skipped contacts |
| No parenting a rigidbody under another rigidbody | Compound-body confusion |
| Avoid concave `MeshCollider` on dynamic bodies | Invalid or auto-convexed at import |
| Set `breakForce` on joints | Silent failure otherwise |

---

## 7. Debugging checklist

1. Is the body the right type?
2. Is the movement code in `FixedUpdate`?
3. Is the object moving with `transform` anywhere?
4. How far does it move per step?
5. Is the geometry thick enough?
6. Is CCD enabled on the fast body?
7. Is the scale uniform, on the body and its parents?
8. Are masses within an order of magnitude?
9. Does it spawn overlapping something?
10. Is interpolation on?

Answering these in order finds almost every physics bug in under a minute.
