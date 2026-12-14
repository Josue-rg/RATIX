# Character movement

Reference for `unity-physics-movement`. Two valid approaches: `CharacterController` (precise) and a `Rigidbody` character (physical).

---

## 1. `CharacterController` setup

| Setting | Value |
|---|---|
| Height | 1.8 |
| Radius | 0.3 |
| Center | (0, 0.9, 0) |
| Slope Limit | 45° |
| Step Offset | 0.3 |
| Skin Width | 0.08 |
| Min Move Distance | 0.001 |

`Skin Width` too small: penetration and vibration. Too large: the character floats above the floor.

---

## 2. The movement loop

```csharp
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMotor : MonoBehaviour
{
    [SerializeField] private float _speed = 6f;
    [SerializeField] private float _jumpHeight = 1.2f;
    [SerializeField] private float _gravity = -25f;
    [SerializeField] private LayerMask _groundMask;

    private CharacterController _controller;
    private Vector3 _velocity;
    private bool _grounded;

    void Awake() => _controller = GetComponent<CharacterController>();

    void Update()
    {
        // Sphere at the bottom of the capsule, not at the pivot
        _grounded = Physics.CheckSphere(_controller.bounds.min + Vector3.up * 0.1f, 0.2f, _groundMask);

        if (_grounded && _velocity.y < 0f) _velocity.y = -2f;   // stick to the floor

        var input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        var move = transform.TransformDirection(input.normalized) * _speed;

        if (Input.GetButtonDown("Jump") && _grounded)
            _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);

        _velocity.y += _gravity * Time.deltaTime;
        _controller.Move((move + _velocity) * Time.deltaTime);
    }
}
```

Key points:

- **Gravity is yours.** `Move` does not apply it.
- `-2f` instead of `0` keeps the controller pressed to the ground on slopes.
- `CheckSphere` with a mask tells you *what* you stand on; `isGrounded` only says yes or no, and only after `Move`.
- Movement is in `Update`, because a `CharacterController` is not simulated.

---

## 3. Camera-relative movement

```csharp
var forward = Vector3.ProjectOnPlane(_camera.forward, Vector3.up).normalized;
var right   = Vector3.ProjectOnPlane(_camera.right,   Vector3.up).normalized;
var direction = (forward * input.z + right * input.x).normalized;
```

Without the projection, looking down makes the character slow down or sink.

---

## 4. Moving platforms

A `CharacterController` does not ride a platform automatically.

```csharp
void OnControllerColliderHit(ControllerColliderHit hit)
{
    var platform = hit.collider.GetComponent<MovingPlatform>();
    if (platform != null) platform.Carry(transform);
}
```

The platform applies its own per-frame delta to the passenger. The alternative — parenting — breaks if the platform rotates or scales.

---

## 5. Pushing rigidbodies

A `CharacterController` does not push by itself:

```csharp
void OnControllerColliderHit(ControllerColliderHit hit)
{
    if (hit.rigidbody == null || hit.rigidbody.isKinematic) return;

    var direction = hit.moveDirection;
    direction.y = 0f;
    hit.rigidbody.AddForce(direction * _pushForce, ForceMode.Impulse);
}
```

Without this, the character stops at the crate instead of pushing it: a `CharacterController` blocks against solid colliders but never moves another body by itself.

---

## 6. `Rigidbody` character (physical)

Choose this when the character must be pushed, ride physics, or interact with stacking and explosions.

```csharp
void FixedUpdate()
{
    var target = _desiredDirection * _speed;
    var delta = Vector3.MoveTowards(_body.linearVelocity, target, _acceleration * Time.fixedDeltaTime);

    _body.linearVelocity = new Vector3(delta.x, _body.linearVelocity.y, delta.z);

    if (_jumpQueued && _grounded)
    {
        _body.linearVelocity = new Vector3(_body.linearVelocity.x, Mathf.Sqrt(_jumpHeight * -2f * _gravity), _body.linearVelocity.z);
        _jumpQueued = false;
    }
}
```

Requirements:

| Setting | Value |
|---|---|
| `Freeze Rotation` (constraints) | X and Z |
| Collider | `CapsuleCollider`, matching the character |
| `Interpolation` | `Interpolate` |
| `Collision Detection` | `Continuous` if fast |
| Ground check | `CheckSphere` with a mask |

Do not mix approaches: a `CharacterController` and a `Rigidbody` on the same object is undefined behaviour.

---

## 7. 2D character

```csharp
void FixedUpdate()
{
    _body.linearVelocity = new Vector2(_input.x * _speed, _body.linearVelocity.y);
}
```

| Setting | Value |
|---|---|
| `Body Type` | Dynamic |
| `Gravity Scale` | 1 side-scroller, 0 top-down |
| `Freeze Rotation` | Z |
| `Collision Detection` | Continuous for fast movement |
| `Interpolation` | Interpolate |

Ground check: `Physics2D.OverlapCircle` with a ground mask.

---

## 8. Feel details that matter

| Feature | Why |
|---|---|
| Coyote time (~0.1 s) | Jumping just after leaving a ledge should work |
| Jump buffer (~0.1 s) | Pressing jump just before landing should work |
| Variable jump height | Releasing the button cuts the jump |
| Acceleration, not instant velocity | Instant movement feels cheap |
| Slope limiting | Otherwise the character climbs walls |
| Ground snap | Prevents bouncing down stairs |

These are the difference between "it moves" and "it feels good", and they are all small additions to the loop above.

---

## 9. Checklist

- [ ] Gravity applied by the code for a `CharacterController`.
- [ ] Movement in `Update` for `CharacterController`, `FixedUpdate` for `Rigidbody`.
- [ ] Ground check uses a mask, not just a boolean.
- [ ] Camera-relative input projected on the ground plane.
- [ ] Moving platforms carry the passenger explicitly.
- [ ] Pushing uses `OnControllerColliderHit`.
- [ ] No `Rigidbody` and `CharacterController` on the same object.
- [ ] `Interpolation` enabled on the body.
