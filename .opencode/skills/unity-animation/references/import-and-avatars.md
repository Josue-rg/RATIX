# Import and avatars

Reference for `unity-animation`. Most "my model animates wrong" bugs are decided on the import tab.

---

## 1. Rig tab

| Setting | Use |
|---|---|
| `Animation Type` | `Humanoid` for bipeds, `Generic` for everything else |
| `Avatar` | Must map without red bones for Humanoid |
| `Optimize` | On; removes unused keyframes |
| `Root node` | The transform that represents the character root |

Humanoid mapping problems:

| Symptom | Cause |
|---|---|
| Character contorts | A bone mapped to the wrong slot |
| Nothing animates | `Avatar: None` |
| Feet slide | Wrong hips/feet mapping |
| T-pose only | Avatar invalid, or clips are for another rig |

Generic requires the animation and the rig to share hierarchy names. It does not retarget.

---

## 2. Animation tab, per clip

| Setting | Effect |
|---|---|
| `Loop Time` | Clip repeats. Off for one-shots |
| `Loop Pose` | Smooths the seam between the end and the start |
| `Cycle Offset` | Start point within the loop |
| `Root Transform Rotation` | `Bake Into Pose` keeps turning in the clip; `Based Upon` chooses the reference |
| `Root Transform Position (Y)` | `Bake Into Pose` keeps vertical motion inside the clip |
| `Root Transform Position (XZ)` | `Bake Into Pose` for in-place locomotion |
| `Mirror` | Mirrors the clip for the other side |
| `Curves` | Extra float curves readable as parameters |
| `Events` | The list of Animation Events with their frames |

### Root motion decision

| Clip | Rotation | Y | XZ |
|---|---|---|---|
| Idle in place | Bake | Bake | Bake |
| Walk/run in place | Bake | Bake | Bake |
| Roll, dodge, lunge | Bake or not, depending on control | Bake | **Not baked** (the clip moves the character) |
| Jump | Bake | Bake | Bake |
| Turn in place | **Not baked** (code turns) | Bake | Bake |

If the character slides, one of these is wrong. If it moves twice as fast, root motion and code are both moving it.

---

## 3. Compression

| Setting | Use |
|---|---|
| `Optimal` | Default; good size, some precision loss |
| `Off` | Precise, large; for hero characters or subtle motion |
| `Keyframe Reduction` | Fewer keys; can jitter |
| `Keyframe Reduction and Compression` | Smallest; check for jitter |

Raise `Animation Compression Error` only after checking the clip in motion. Subtle idle motion is the first thing to die.

---

## 4. Common import failures

| Symptom | Cause | Fix |
|---|---|---|
| Model is 100× too big | FBX unit scale | Set `Scale Factor` on the model, or fix the export |
| Character floats or sinks | Root transform not baked | Bake Y into pose |
| Feet slide | Clip has root motion, `Apply Root Motion` off | Enable it, or use in-place clips |
| Animation only plays the first frame | Clip not looped and the controller has no transition out | Check loop and transitions |
| Wrong avatar after import | Avatar not mapped | Fix the mapping, not the clips |
| Two clips fight | Both include root motion in different directions | Author one style |

---

## 5. Reusing animations

| Case | Approach |
|---|---|
| Same rig, different characters | Humanoid retargeting |
| Same skeleton, different proportions | Humanoid, check foot IK |
| Different skeleton, not biped | Generic; no reuse |
| One clip, both sides | `Mirror` on the second state |

Humanoid is the only case where an animation authored on one character works on another without editing.
