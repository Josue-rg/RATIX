---
name: unity-physics-movement
metadata:
  category: physics
description: Chooses and drives Unity bodies correctly — dynamic Rigidbody, kinematic bodies, CharacterController or plain transform — with the right movement API, FixedUpdate integration, and fixes for tunneling, jitter, spawn explosions and moving-platform bugs. Use when implementing player or object movement, choosing between Rigidbody and CharacterController, debugging pass-through walls, vibration at rest, or objects launching on spawn.
---

# Physics and movement

## Purpose

Movement has one architectural decision (**which body**) and a set of engineering rules that all follow from it. Get the body wrong and no amount of tuning fixes it.

The rest of this skill exists because physics bugs are almost never "the physics engine": they are a body moved the wrong way, in the wrong frame, or spawned inside geometry.

## When this applies

- Implementing player, enemy or object movement.
- Choosing between `Rigidbody`, kinematic bodies and `CharacterController`.
- Objects passing through walls, vibrating, or launching on spawn.
- Moving platforms, doors and elevators.
- Physics feels different at different framerates.

## When it does not apply

| If the job is… | Use |
|---|---|
| Colliders, triggers, Layers, collision matrix, raycast masks | `unity-tags-layers` |
| Uniform scale and hierarchy rules | `unity-scene-hierarchy` |
| Level geometry, spawn volumes | `unity-worldbuilding` |
| Input reading and component structure | `unity-script-architecture` |
| Cloth, joints, soft bodies (advanced) | `references/body-types.md` |

---

## Decision: which body?

| The object… | Body | Why |
|---|---|---|
| Falls, bounces, is pushed, reacts to forces | **Dynamic `Rigidbody`** | The simulation owns it |
| Moves on a fixed path: platform, door, elevator | **Kinematic `Rigidbody`** | Moves reliably, pushes others, ignores forces |
| Is a player character that must feel precise and climb slopes | **`CharacterController`** | Capsule sweep, no unwanted physics response |
| Never moves, but must be hit | **Collider, no body** | Static geometry |
| Is a projectile that must not tunnel | **Dynamic + CCD** | Continuous detection |
| Is a 2D counterpart | `Rigidbody2D` with `bodyType` | Same categories |

Rules that follow:

1. **One body per object.** A `Rigidbody` on a parent with colliders on children is one compound body; a `Rigidbody` on both parent and child is a mistake.
2. **Never `transform.position` on a dynamic body** in a colliding context. It teleports through walls and skips contacts.
3. **Kinematic means "I control it".** If forces or gravity should move it, it is not kinematic.

Code per type: `references/body-types.md`.

---

## Movement APIs

| Body | Correct | Wrong |
|---|---|---|
| Dynamic `Rigidbody` | `linearVelocity = v` (Unity 6) / `velocity` (older), `AddForce`, `MoveRotation` for turning | `transform.position` |
| Kinematic `Rigidbody` | `MovePosition`, `MoveRotation` in `FixedUpdate` | Setting `transform` directly |
| `CharacterController` | `Move(delta)` with your own gravity | `SimpleMove` when you need control of Y |
| Static | Nothing. Static colliders are never moved | Moving them at runtime |

```csharp
// Dynamic: the simulation resolves the motion
void FixedUpdate()
{
    _body.linearVelocity = new Vector3(_input.x * speed, _body.linearVelocity.y, _input.z * speed);
}

// Kinematic platform: explicit, reliable
void FixedUpdate()
{
    _body.MovePosition(_body.position + _direction * speed * Time.fixedDeltaTime);
}

// CharacterController: you own gravity
void Update()
{
    if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
    _verticalVelocity += Physics.gravity.y * Time.deltaTime;

    var move = _desiredMove * speed;
    move.y = _verticalVelocity;
    _controller.Move(move * Time.deltaTime);
}
```

`MovePosition` on a **dynamic** body teleports it with interpolation on top: no contacts are generated along the way, and CCD is bypassed. That is the most common "my character ignores walls" cause.

---

## Which loop

| Code | Loop |
|---|---|
| Forces, velocity, `MovePosition`, physics queries | `FixedUpdate` |
| Input reading | `Update` |
| Camera follow, UI, anything visual | `LateUpdate` |
| `CharacterController.Move` | `Update` (it is not a simulation body) |
| Gravity for a `CharacterController` | `Update`, scaled with `deltaTime` |

Why: `FixedUpdate` runs at `Time.fixedDeltaTime` (default 0.02 s, 50 Hz). Physics is solved there, so writing velocity in `Update` means the body can hold a value for several frames or change twice in one.

If a body looks choppy, the fix is `Rigidbody.interpolation = Interpolate` (and `Extrapolate` for very smooth motion), not moving the code to `Update`.

---

## Physics settings that matter

`Project Settings → Time` and `Physics`:

| Setting | Effect |
|---|---|
| `Fixed Timestep` | 0.02 default. Lower = more accurate, more CPU |
| `Maximum Allowed Timestep` | Caps how much physics runs after a hitch |
| `Solver Iterations` | Higher = more stable stacking, more CPU |
| `Default Contact Offset` | 0.01 default. Larger tolerates more, looks worse |
| `Auto Sync Transforms` | Off by default; move a transform then raycast needs `Physics.SyncTransforms()` |

Touching `Fixed Timestep` to "fix" jitter is usually wrong: it changes the behaviour of every body in the project and every tuned speed. Fix the body instead.

---

## Tunneling

An object passes through a wall when it moves further in one step than the wall is thick.

**Do the arithmetic before changing anything:** `speed × Time.fixedDeltaTime`. At 50 Hz, 60 m/s is 1.2 m per step, so a 0.2 m wall is invisible to the body. Most "the collider is broken" reports end here.

| Fix | When |
|---|---|
| `CollisionDetectionMode.Continuous` on the fast body | Fast dynamic bodies |
| `ContinuousDynamic` | Fast body against other fast bodies |
| Thinner geometry? No: **thicker** | A 1 cm wall cannot stop anything at high speed |
| Lower maximum speed | A projectile at 500 m/s needs more than CCD |
| Raycast between frames | Projectiles with custom movement |
| `CollisionDetectionMode2D.Continuous` | 2D equivalent |

Speed limits are not a compromise: no real projectile should cross a 100 m level in three frames.

Debugging table and CCD details: `references/tunneling-and-jitter.md`.

---

## Jitter and explosions

| Symptom | Cause | Fix |
|---|---|---|
| Objects launch on spawn | Colliders already overlapping | Spawn clear, or `maxDepenetrationVelocity` |
| Vibration at rest | Two colliders touching with conflicting constraints | Contact offset, solver iterations, check nested colliders |
| Jitter only when moving fast | Interpolation off | `Interpolation = Interpolate` |
| Jitter only in the camera | Camera in `Update` instead of `LateUpdate` | `LateUpdate` |
| Stack of boxes sinks | Mass ratio too extreme | Keep masses within ~10× of each other |
| Object bounces forever | `bounciness` high, `bounceCombine` Maximum | Lower bounciness, `bounceCombine = Average` |
| Character climbs walls | Slope limit too high, or a `MeshCollider` with bad normals | `slopeLimit`, `stepOffset` |
| Moving platform drops the player | Platform moved in `transform`, not `MovePosition` | Kinematic + `MovePosition` |

`maxDepenetrationVelocity` is the specific fix for the "spawn inside a wall and get launched across the map" case: it caps how fast the solver pushes an overlapping body out.

---

## Ground detection

| Approach | Use |
|---|---|
| `CharacterController.isGrounded` | Simple, but only after `Move` |
| Raycast down | Precise ground normal, slope limits |
| `CheckSphere` | Forgiving, good for capsule feet |
| `OnCollisionStay` normals | Rigidbody characters |

For a `Rigidbody` character, a downward `CheckSphere` with a mask is the most controllable: it tells you *what* you are standing on, which `isGrounded` does not.

Masks and query APIs: `unity-tags-layers`.

---

## Verification before delivery

- [ ] The body type matches the behaviour required.
- [ ] Dynamic bodies are never moved with `transform.position`.
- [ ] Kinematic bodies use `MovePosition`/`MoveRotation` in `FixedUpdate`.
- [ ] `CharacterController` applies its own gravity.
- [ ] No uniform-scale violation on bodies or their ancestors.
- [ ] Fast bodies have continuous detection and sane speeds.
- [ ] No object spawns with overlapping colliders.
- [ ] Moving platforms are kinematic and use `MovePosition`.
- [ ] Interpolation is enabled on bodies that the camera follows.

## Delivery

1. **Created/changed** — body type, colliders, movement script, detection settings.
2. **Location** — `Assets/` script path; the scene object and the components added to it.
3. **How to edit** — Rigidbody or CharacterController Inspector; movement values as serialized fields.
4. **Still manual** — Play Mode testing: walls, rest stability, spawn, slopes, moving platforms.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| `transform.position` on a dynamic body | Walls are skipped, contacts lost | Velocity or `AddForce` |
| `MovePosition` on a dynamic character | Teleports, bypasses CCD | Velocity, or a `CharacterController` |
| Physics in `Update` | Frame-rate dependent, double steps | `FixedUpdate` |
| `SimpleMove` and adding gravity | Gravity applied twice | `Move` and own gravity |
| Camera in `Update` | Visible jitter | `LateUpdate` |
| Spawning inside geometry | Body launched across the map | Spawn clear, cap depenetration |
| Non-convex `MeshCollider` on a dynamic body | Invalid for dynamic bodies; auto-convexed on import and expensive | Primitives, or `Convex` on a simple mesh |
| One `Rigidbody` on parent and children | Compound body chaos | One body at the root |
| Lowering `Fixed Timestep` to fix jitter | Retunes the entire project | Fix interpolation and the code |
| Mass ratio 1:1000 | Unstable stacking | Keep within ~10× |

## References

| File | Read it when… |
|---|---|
| `references/body-types.md` | Comparing body types, moving platforms, 2D equivalents, joints |
| `references/tunneling-and-jitter.md` | Pass-through, CCD, stability, spawn explosions |
| `references/character-movement.md` | Building a `CharacterController` or a rigidbody character properly |
