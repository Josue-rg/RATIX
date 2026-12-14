---
name: unity-animation
metadata:
  category: animation-audio
description: Builds readable Unity Animator Controllers with typed parameters, clean transitions (Has Exit Time, interruption), 1D/2D Blend Trees, Avatar masks, root motion choices and safe Animation Events. Use when setting up character or object animation, when a transition feels slow or a jump does not respond, when a blend between walk and run looks wrong, when an Animation Event stops firing after a rename, or when an imported model animates at the wrong scale.
---

# Animation

## Purpose

An Animator Controller is a **state machine you can read at a glance**. If a designer needs to open a transition to know why the character is stuck, the controller is wrong.

Two decisions carry the rest: **Avatar type** (can the animation be retargeted?) and **root motion** (does the animation move the character, or does code?).

## When this applies

- Setting up character animation, an Animator Controller or a state machine.
- A transition feels slow, a jump does not respond, a state gets stuck.
- Blending walk and run, or 8-direction movement.
- Animation Events that call gameplay code.
- A model imports with the wrong scale or a broken avatar.

## When it does not apply

| If the job is… | Use |
|---|---|
| Timeline, cutscenes, cinematics | `unity-timeline` (planned) |
| Moving the character with physics or a controller | `unity-physics-movement` |
| UI transitions and tweens | `unity-ui-ugui` |
| Import settings for the mesh itself | `unity-asset-import` (planned) |

---

## Decision 1: Avatar type

| Type | Use | Consequence |
|---|---|---|
| **Humanoid** | Biped characters | Animations retarget between rigs, IK available, muscle space |
| **Generic** | Creatures, props, mechs, anything not biped | No retargeting; must match the rig |
| **Legacy** | Old projects | Avoid |

Humanoid requires a valid avatar: if the inspector shows `Avatar: None` or red bones, the rig is not mapped and nothing will animate correctly.

---

## Decision 2: root motion

| The animation… | Setting | Character movement |
|---|---|---|
| Moves the character forward (lunge, roll, climb) | `Apply Root Motion` on | Driven by the clip |
| Is in place (idle, walk on a treadmill) | `Apply Root Motion` off | Driven by code |

Mixing both is the classic bug: a walk cycle authored with root motion plus code moving the character produces double speed or sliding feet. Pick one per project.

For in-place clips, the import setting `Bake Into Pose` for `Root Transform Position (Y)` keeps vertical motion inside the clip, which is what you want for jumps and steps.

---

## Animator Controller

### Parameters

| Type | Use | API |
|---|---|---|
| `Bool` | Persistent state: grounded, aiming, dead | `SetBool` |
| `Float` | Continuous: speed, direction | `SetFloat` |
| `Int` | Discrete: weapon index, combo step | `SetInteger` |
| `Trigger` | One-shot: attack, jump, hit | `SetTrigger` / `ResetTrigger` |

Rules:

1. **Hash every parameter.**

```csharp
private static readonly int SpeedId = Animator.StringToHash("Speed");
_animator.SetFloat(SpeedId, speed);
```

Strings are looked up every call; hashes are not, and a typo becomes a silent no-op.

2. **`Trigger` is consumed by a transition**, not by code. A trigger that no transition uses stays set and fires the next time a transition appears.
3. **Reset the trigger after use** if the transition can be skipped, or a stale trigger replays the action.
4. **Never drive a bool and a float for the same concept.** `IsMoving` and `Speed` disagree eventually.

### Transitions

| Setting | Reactive actions (attack, jump, hit) | Loops and locomotion |
|---|---|---|
| `Has Exit Time` | **Off** | On |
| `Exit Time` | n/a | 0.9 so the blend starts before the clip ends |
| `Transition Duration` | 0.05–0.1 s | 0.15–0.25 s |
| `Interruption Source` | `Current State` | `None` |
| `Can Transition To Self` | Off for attacks | Off |

`Has Exit Time` is the single most common cause of "the attack feels delayed": the animator waits for the clip to reach its exit before leaving, so input feels ignored.

### Layers and masks

| Layer | Use | Mask |
|---|---|---|
| Base | Locomotion | None |
| Upper Body | Aiming, shooting, reloading | Avatar mask: spine and arms |
| Additive | Breathing, recoil offsets | Additive, weight animated |

Layer weight blends the whole layer; the mask decides which bones it touches. A full-body mask on an upper-body layer overrides the legs and the character stops walking.

---

## Blend Trees

| Situation | Tree |
|---|---|
| Walk ↔ run by speed | **1D**, one parameter (`Speed`) |
| 8 strafes, one clip each | **2D Simple Directional**, one clip per direction |
| 8 strafes × walk/run per direction | **2D Freeform Directional**, several clips per direction |
| Speed and turn rate, independent axes | **2D Freeform Cartesian** |

Rules:

- One parameter per tree is not a limitation to work around; it is what makes it predictable.
- Normalise the input: feed `speed / maxSpeed` in `0..1`, not raw units per second.
- A 1D tree with 3 clips beats 3 states and 6 transitions.

---

## Animation Events

An event calls a **public method with zero or one parameter** (`float`, `int`, `string`, `object`) on a component of the same GameObject as the Animator.

```csharp
public void OnFootstep()       => _audio.PlayStep();
public void OnHitWindow(int on) => _combat.SetHitWindow(on == 1);
```

Rules:

1. **Renaming it, or moving it to another GameObject, breaks the event silently.** No compile error, no console warning — the action simply stops happening. Moving it between components on the same GameObject is fine.
2. **One parameter, primitive.** Anything more complex belongs in the component.
3. **Events fire at a frame of the clip**, so they are frame-rate independent but tied to the clip. Retiming the clip moves them.
4. **For state logic, prefer `StateMachineBehaviour`** (`OnStateEnter` / `OnStateExit`). It survives renames and does not live in the clip.

Events and state behaviours in practice: `references/animator-setup.md`.

---

## Import settings that matter

| Setting | Effect |
|---|---|
| `Loop Time` | The clip repeats. Off for one-shots |
| `Loop Pose` | Removes the seam between loops |
| `Root Transform Rotation` → `Bake Into Pose` | Keeps turning inside the clip |
| `Root Transform Position (Y)` → `Bake Into Pose` | Keeps vertical motion in the clip |
| `Root Transform Position (XZ)` → `Bake Into Pose` | For in-place locomotion |
| `Compression` | `Optimal` for size, `Off` for precision |
| `Animation Compression` error | Too high = jitter in subtle motion |

Full table and the avatar troubleshooting: `references/animator-setup.md`.

---

## Performance

| Setting | Effect |
|---|---|
| `Animator.culling Mode` | `Cull Completely` for off-screen characters; `Always Animate` only when needed |
| `Animator.update Mode` | `Normal` (frame) vs `Animate Physics` (FixedUpdate) |
| `Write Defaults` | Mixed values cause unexpected resets; keep it consistent |
| Animator count | Every animator is evaluated; 200 characters is a real cost |
| String parameters | Use hashes |

---

## Verification before delivery

- [ ] Avatar is valid (`Humanoid` mapped, or `Generic` matching the rig).
- [ ] Root motion decided and consistent across clips.
- [ ] Parameters are typed and hashed; no duplicated concepts.
- [ ] `Has Exit Time` off for reactive actions, on for loops.
- [ ] Triggers reset where a transition can be skipped.
- [ ] Layers use masks that match their purpose.
- [ ] Animation Events point at public methods that still exist.
- [ ] Culling mode set for off-screen instances.

## Delivery

1. **Created/changed** — Animator Controller, states, layers and masks, blend trees, clips, events.
2. **Location** — `Assets/` paths for the controller and clips; the GameObject that owns the Animator.
3. **How to edit** — Animator window: parameters, transitions, blend thresholds; event frames on the clip's import tab.
4. **Still manual** — transition times and event frames to tune in play; avatar mapping if it is missing.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| `Has Exit Time` on an attack | Input feels ignored | Off, with a short transition |
| One state per speed | 12 states, 24 transitions | Blend tree |
| Raw speed into a blend tree | Thresholds never match | Normalise to 0..1 |
| String parameters | Lookup per call, typos silent | `StringToHash` |
| Trigger never reset | Action replays at a random time | `ResetTrigger` after use |
| Root motion and code movement | Double speed, sliding feet | Pick one |
| Event method renamed | Silent breakage | StateMachineBehaviour for logic |
| Full-body mask on an upper layer | Legs stop animating | Avatar mask per layer |
| `Always Animate` on 200 characters | CPU cost with no benefit | `Cull Completely` |

## References

| File | Read it when… |
|---|---|
| `references/animator-setup.md` | Building the controller: states, transitions, layers, masks, events, behaviours |
| `references/import-and-avatars.md` | Import settings, avatar mapping, root motion, compression |
