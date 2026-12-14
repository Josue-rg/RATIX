# AudioSource setup

Reference for `unity-audio`. The source is where spatialisation is decided.

---

## 1. Spatial Blend

| Value | Result | Use |
|---|---|---|
| 0 | Fully 2D, constant volume | Music, UI, narration |
| 1 | Fully 3D, position and distance | World SFX |
| 0.2–0.8 | Hybrid | Rare; usually a mistake |

With `Spatial Blend = 0`, `Min Distance` and `Rolloff` are ignored entirely.

---

## 2. Distance and rolloff

```csharp
source.spatialBlend = 1f;
source.minDistance = 2f;
source.maxDistance = 20f;
source.rolloffMode = AudioRolloffMode.Linear;
```

| Mode | Attenuation |
|---|---|
| `Logarithmic` | Natural, drops fast near `Min Distance` |
| `Linear` | Predictable, 1 at min to 0 at max |
| `Custom` | Editable curve |

Rules:

- `Max Distance` should be a little beyond the distance the player can hear or cares about. Too large and dozens of quiet voices eat the voice budget.
- `Min Distance` smaller than the listener's own size makes the sound jump when the player moves.
- For a sound that must be heard across the level (a boss roar), raise `Max Distance`, not `Volume`.

---

## 3. Priority and voices

| Value | Meaning |
|---|---|
| 0 | Highest priority |
| 128 | Default |
| 256 | Lowest |

When the voice limit (~32) is reached, the lowest-priority voices are stolen. Set `64` on important sounds (player damage, dialogue) and leave ambience at `180` so it is the first to go.

---

## 4. Play vs PlayOneShot

| Call | Behaviour | Use |
|---|---|---|
| `Play()` | Stops the current clip on that source | Music, loops, single ambience |
| `PlayOneShot(clip)` | Layers without stopping | Effects |
| `PlayDelayed(t)` | Starts after a delay | Tight timing without a coroutine |
| `PlayScheduled(t)` | Starts at an exact DSP time | Music sync |

`PlayOneShot` has no way to stop a specific instance. For sounds that must be stoppable (a looping alarm), use `Play`.

---

## 5. The listener

- Exactly **one active** `AudioListener` across the loaded scenes, on the main camera. Disable the listeners of any additional loaded camera.
- `AudioListener.volume` is the master, above the mixer.
- `AudioListener.pause` pauses everything; the mixer does not.
- Spatialisation is computed from **the listener's** position, not the camera's, unless they are the same object.

---

## 6. Pooling

| Pool size | Use |
|---|---|
| 8–12 | Most games |
| 24–40 | Shooters, bullet-hell, many impacts |
| 1 | Loops |

Rules:

- Sources in the pool have `playOnAwake = false`.
- Round-robin, not first-free: overwriting the oldest is cheaper than searching.
- Set the pool's parent to a scene object so the sources are not root clutter.
- Set the position before `PlayOneShot`.

---

## 7. Import settings per clip

| Clip | Load Type | Compression | Preload |
|---|---|---|---|
| Footstep, click (< 0.5 s) | Decompress On Load | ADPCM | On |
| Impact, weapon (0.5–3 s) | Decompress On Load | Vorbis | On |
| Dialogue (3–30 s) | Compressed In Memory | Vorbis | Off |
| Music (> 30 s) | Streaming | Vorbis | Off |
| Ambience loop | Streaming | Vorbis | Off |

`Force To Mono` on any 3D effect: a stereo clip in 3D cannot be positioned correctly and costs twice the memory.

---

## 8. Common bugs

| Symptom | Cause | Fix |
|---|---|---|
| Sound does not play | Voice stolen, or `Volume` 0, or the source is disabled | Check priority and the object state |
| Sound cuts another | `Play` on a shared source | `PlayOneShot` or a pool |
| 3D sound inaudible | `Max Distance` too small, or `Spatial Blend` 0 | Check both |
| Sound is mono everywhere | `Force To Mono` on a 2D clip | Expected; choose per role |
| Sound ducks when paused | `AudioListener.pause` | Expected |
| Pitch drifts | `Doppler Level` not 0 | Set 0 |
| Random delay | `PlayDelayed` or a coroutine with a frame wait | `PlayScheduled` |
