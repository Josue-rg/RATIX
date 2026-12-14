# Animator setup

Reference for `unity-animation`. States, transitions, layers, masks and events, with the settings that actually change behaviour.

---

## 1. Building the controller

```
Animator
├── Parameters
│   ├── Speed        Float
│   ├── IsGrounded   Bool
│   ├── Attack       Trigger
│   └── Death        Trigger
├── Layers
│   ├── Base         (Locomotion)
│   └── UpperBody    (Aim, Shoot) mask: spine + arms
└── States
    ├── Locomotion   (1D Blend Tree on Speed)
    ├── Jump
    ├── Attack
    └── Death
```

Naming: parameters as `PascalCase` without the `Is`/`Has` prefix inconsistency. One convention, applied everywhere.

---

## 2. Transitions, setting by setting

| Setting | Meaning | Reactive actions | Loops |
|---|---|---|---|
| `Has Exit Time` | Waits for the source clip to reach `Exit Time` | **Off** | On |
| `Exit Time` | Normalised time in the source clip | — | 0.9 |
| `Transition Duration` | Blend time | 0.05–0.1 | 0.15–0.25 |
| `Transition Offset` | Start point in the destination clip | 0 | 0 |
| `Interruption Source` | Whether a higher-priority transition can cut this one | `Current State` | `None` |
| `Ordered Interruption` | Interruptions must come from earlier sources | Off | Off |
| `Can Transition To Self` | The same transition can retrigger | Off | Off |

`Has Exit Time` on an attack means the input is ignored until the clip reaches the exit frame. That is the "my attack feels slow" bug, almost every time.

---

## 3. Triggers

| Behaviour | Consequence |
|---|---|
| `SetTrigger` sets the boolean | The transition consumes it |
| A trigger with no transition using it | Stays set forever |
| Two transitions using the same trigger | Unpredictable which fires |
| `ResetTrigger` before `SetTrigger` | Prevents a stale trigger replaying |

Rule: set a trigger only when you also know which transition consumes it, and reset it when the action can be interrupted.

---

## 4. Layers and avatar masks

| Layer | Blend | Mask | Use |
|---|---|---|---|
| Base | Override | None | Locomotion |
| UpperBody | Override, weight 1 | Spine + arms | Aim, shoot, reload |
| Additive | Additive | Full body | Breathing, hit recoil |

Creating a mask: `Assets → Create → Avatar Mask`, enable the bones the layer may touch.

- A mask with legs enabled on an upper-body layer overrides locomotion and the character freezes mid-step.
- Layer weight is the global blend; use it to fade a whole layer (aim weight 0..1).
- `Sync` on a layer makes it reuse the base state machine with different clips: useful for injured or crouched variants.

---

## 5. Animation Events

```csharp
public class AttackEvents : MonoBehaviour
{
    [SerializeField] private Combat _combat;

    // Called from a frame in the clip
    public void OpenHitWindow()  => _combat.SetHitWindow(true);
    public void CloseHitWindow() => _combat.SetHitWindow(false);

    // One primitive parameter is allowed
    public void Step(int foot) => _audio.PlayStep(foot == 0);
}
```

Constraints:

- The method must be **public**.
- Zero or one parameter; `float`, `int`, `string` or `object`.
- Renaming breaks it with **no error anywhere**. Before renaming, search the project for the clip.
- The method must be on a component of the **same GameObject** as the Animator. Any component on that object works, so moving the method between components is safe; moving it to another GameObject is not.

---

## 6. StateMachineBehaviour

For logic that belongs to a state, not a frame:

```csharp
using UnityEngine;

public class AttackState : StateMachineBehaviour
{
    public override void OnStateEnter(Animator animator, AnimatorStateInfo info, int layer)
    {
        animator.ResetTrigger("Attack");
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo info, int layer)
    {
        // cleanup that must happen even if the clip is interrupted
    }
}
```

| Need | Use |
|---|---|
| An action at a specific frame | Animation Event |
| Logic when a state starts or ends | `StateMachineBehaviour` |
| Logic that must run even if interrupted | `OnStateExit` on the behaviour |

State behaviours survive method renames and are reusable across controllers. They are the safer default for gameplay logic.

---

## 7. Blending input

```csharp
private static readonly int SpeedId = Animator.StringToHash("Speed");

void Update()
{
    float normalized = _motor.PlanarSpeed / _maxSpeed;   // 0..1
    _animator.SetFloat(SpeedId, normalized, 0.1f, Time.deltaTime);
}
```

The four-argument `SetFloat` damps the value over time, which removes the need for a scripted smoothing layer. `Mathf.SmoothDamp` on the parameter achieves the same with more control.

---

## 8. Checklist

- [ ] Every transition has a deliberate `Has Exit Time`.
- [ ] Reactive actions have no exit time and a short blend.
- [ ] Triggers are consumed and reset.
- [ ] Parameters are hashed.
- [ ] Layers have masks that match their purpose.
- [ ] Events call existing public methods on the same GameObject.
- [ ] State logic lives in `StateMachineBehaviour` where possible.
