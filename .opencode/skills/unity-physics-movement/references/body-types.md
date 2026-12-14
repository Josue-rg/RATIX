# Body types

Reference for `unity-physics-movement`. The body decides what the engine owns and what your code owns.

---

## 1. Comparison

| Type | Engine controls | You control | Reacts to forces | Pushes others |
|---|---|---|---|---|
| **Dynamic** | Position, rotation, contacts | Forces, velocity | Yes | Yes |
| **Kinematic** | Contacts (detects, is not moved) | Position via `MovePosition` | No | Yes |
| **Static collider** | Nothing | Nothing (it never moves) | n/a | Blocks only |
| **`CharacterController`** | Sweep and slide | Everything | No | Only with code |
| **`Rigidbody2D`** | Same categories in 2D | Same | Yes | Yes |

---

## 2. Dynamic `Rigidbody`

```csharp
[SerializeField] private float _acceleration = 20f;

void FixedUpdate()
{
    _body.AddForce(Vector3.right * _acceleration, ForceMode.Acceleration);
}
```

| Setting | Default | Note |
|---|---|---|
| `Mass` | 1 | Keep interacting bodies within ~10× |
| `Linear Drag` | 0 | Air resistance; raises CPU cost of settling |
| `Angular Drag` | 0.05 | |
| `Interpolation` | None | `Interpolate` if the camera follows it |
| `Collision Detection` | Discrete | `Continuous` for fast objects |
| `Constraints` | None | Freeze rotation instead of a script |
| `Sleep Threshold` | 0.005 | Bodies at rest stop simulating |

Compound body: **one `Rigidbody` at the root**, colliders on children. Two bodies in the same hierarchy fight each other.

Convex requirement: a dynamic body cannot use a concave `MeshCollider`. Use primitives, or `Convex: on`, or make the mesh static.

---

## 3. Kinematic `Rigidbody`

```csharp
[SerializeField] private Vector3 _axis = Vector3.right;

void FixedUpdate()
{
    _body.MovePosition(_body.position + _axis * speed * Time.fixedDeltaTime);
}
```

Use for: moving platforms, elevators, doors, moving hazards, anything that must be reliable and must push.

- `isKinematic = true` on a 3D `Rigidbody`; `bodyType = RigidbodyType2D.Kinematic` in 2D.
- Kinematic vs kinematic generates no contacts by default (3D) unless `useFullKinematicContacts` is enabled.
- `MovePosition` on a kinematic body is the correct API. Setting `transform.position` also works but skips interpolation and contact ordering.

### Carrying a passenger

A kinematic platform does **not** carry objects standing on it. Options:

1. Parent the passenger on `OnTriggerEnter` and unparent on exit.
2. Add the platform's per-frame delta to the passenger's position.
3. Use the `CharacterController` moving-platform pattern (see `character-movement.md`).

Option 2 is the most controllable; option 1 causes scale and rotation surprises if the platform rotates.

---

## 4. `CharacterController`

| Setting | Typical | Note |
|---|---|---|
| `Height` | 1.8 | Total capsule height |
| `Radius` | 0.3 | Also sets the skin width default |
| `Center` | (0, 0.9, 0) | Half the height |
| `Slope Limit` | 45° | Above this, the character slides |
| `Step Offset` | 0.3 | Maximum step climbed automatically |
| `Skin Width` | 0.08 | Too small: jitter and penetration. Too large: floating |
| `Min Move Distance` | 0.001 | Leave it |

It is not a `Rigidbody`: it does not receive forces, does not push others and does not apply gravity. Everything is explicit — which is the point when you want precise control.

---

## 5. Static colliders

No `Rigidbody`. They block dynamic bodies and never move.

Moving a static collider at runtime is expensive: Unity rebuilds the static collision structure. If it must move, it is kinematic.

---

## 6. Joints

| Joint | Use |
|---|---|
| `FixedJoint` | Two bodies move as one |
| `HingeJoint` | Doors, wheels |
| `SpringJoint` | Cables, suspension |
| `ConfigurableJoint` | Custom constraints (advanced) |
| `CharacterJoint` | Ragdolls |

Joints are the correct tool for "these two are connected". Parenting and scripts are not.

Break force: always set `breakForce` / `breakTorque`, or an unlucky collision destroys the joint silently with no feedback.

---

## 7. 2D equivalents

| 3D | 2D |
|---|---|
| `Rigidbody` | `Rigidbody2D` |
| `isKinematic` | `bodyType = RigidbodyType2D.Kinematic` |
| `CollisionDetectionMode` | `CollisionDetectionMode2D` |
| `AddForce` | `AddForce` (same concept) |
| `MovePosition` | `MovePosition` |
| `BoxCollider` / `CapsuleCollider` | `BoxCollider2D` / `CapsuleCollider2D` |

2D-specific: `Gravity Scale` (0 for top-down), `Freeze Rotation` (now `constraints`), `Linear Drag`.

---

## 8. Choosing quickly

| Question | Answer |
|---|---|
| Should gravity and impacts move it? | Dynamic |
| Should it move exactly where I say? | Kinematic |
| Is it a player that must feel precise? | `CharacterController` |
| Does it never move? | Static collider |
| Is it a projectile? | Dynamic + continuous detection |

If the answer is "I want physics but also exact control", the project wants a `CharacterController` or a script-driven kinematic body, not a dynamic body with its velocity overwritten every frame.
