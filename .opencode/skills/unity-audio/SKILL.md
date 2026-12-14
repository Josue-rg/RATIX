---
name: unity-audio
metadata:
  category: animation-audio
description: Routes and plays Unity audio correctly — AudioSources with the right spatial blend and rolloff, AudioMixer groups and snapshots instead of per-source volume, pooled one-shots without PlayClipAtPoint, and import settings that match the clip's role. Use when adding sound effects, music, ambience or UI audio, when sounds cut each other off, when 3D audio is inaudible or wrong, or when the mix is inconsistent between scenes.
---

# Audio

## Purpose

Audio in Unity is two things running in parallel: a **budget of voices** and a **mixer tree**. Both must be visible in the Editor, and both fail quietly — nobody notices a stolen voice or a mixer group that does not exist.

## When this applies

- Adding sound effects, music, ambience, UI sounds.
- A one-shot cuts the previous one, or a sound never plays.
- 3D audio is inaudible, too loud far away, or mono when it should be spatial.
- The level of effects differs between scenes.
- Pausing should muffle the music.

## When it does not apply

| If the job is… | Use |
|---|---|
| Syncing audio to a cutscene timeline | `unity-timeline` (planned) |
| UI button feedback wiring | `unity-ui-ugui` |
| Triggering a sound from an animation frame | `unity-animation` (Animation Events) |
| Import settings for the asset itself | `unity-asset-import` (planned) |
| Which AudioListener survives a scene load | `unity-scene-loading` |

---

## Decision 1: 2D or 3D?

| Sound | Spatial Blend | Why |
|---|---|---|
| Music, UI, voice-over | **0 (2D)** | Constant level, independent of position |
| SFX in the world: footsteps, impacts | **1 (3D)** | Position matters |
| Ambience | 0.5–1 depending | Usually 3D with a large range |
| Menu sounds in world space | 0 | The player is looking at the menu |

A 3D clip with `Max Distance` too small is inaudible; a 2D clip "in the world" sounds the same from everywhere. Both look like a volume bug.

---

## Decision 2: looped source or one-shot pool?

| Need | Approach |
|---|---|
| Music, ambience, a continuous engine | One `AudioSource`, `loop = true` |
| Occasional effect, one at a time | One source per object, `PlayOneShot` |
| Many effects per second (shots, footsteps, hits) | **A pool of `AudioSource`s** |
| Effect at a world position, once | A pooled source moved to that position |

`AudioSource.Play()` **interrupts** the current clip on that source. `PlayOneShot()` layers on top without cutting. Using `Play` for overlapping effects is the "my shots cut each other" bug.

---

## AudioSource settings

| Setting | Typical | Note |
|---|---|---|
| `Spatial Blend` | 0 or 1 | 0.5 exists but is rarely what you want |
| `Min Distance` | 1–3 | Full volume inside this radius |
| `Max Distance` | 15–30 | Silent beyond |
| `Rolloff Mode` | Linear, or Logarithmic | Linear is predictable, Logarithmic is natural |
| `Doppler Level` | **0** | The physics pitch shift is almost always unwanted |
| `Priority` | 128 default, 64 for important | Lower number = higher priority |
| `Loop` | Only for looping clips | |
| `Volume` / `Pitch` | Pitch randomised ±5% | Prevents machine-gun sameness |
| `Mixer Group` | Always assigned | Unrouted audio bypasses the mix |

The **voice limit** is around 32 simultaneous sources (platform dependent). When exceeded, Unity steals the lowest-priority voice. A sound that "randomly does not play" is usually a stolen voice, not a broken clip.

---

## AudioMixer

```
Master
├── Music
├── SFX
│   ├── World
│   └── Weapons
├── UI
└── Ambience
```

| Rule | Why |
|---|---|
| Every source routed to a group | Unrouted audio cannot be mixed or ducked |
| Groups by role, not by scene | One mix for the whole game |
| Expose only what the options menu changes | `MusicVolume`, `SFXVolume` |
| Snapshots for states | Pause, low health, underwater |
| Effects on groups, not sources | One lowpass on `Music` mutes everything at once |

Volume is **logarithmic**: the mixer works in dB from −80 to 20.

```csharp
// Slider 0..1 → dB
public static float LinearToDecibel(float value) =>
    value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;

_mixer.SetFloat("MusicVolume", LinearToDecibel(slider.value));
```

A linear slider mapped straight to dB feels dead at the top and hyper-sensitive at the bottom.

Snapshots:

```csharp
[SerializeField] private AudioMixerSnapshot _normal;
[SerializeField] private AudioMixerSnapshot _paused;

public void SetPaused(bool paused) =>
    (paused ? _paused : _normal).TransitionTo(0.25f);
```

The paused snapshot usually lowers `Music` a few dB and adds a lowpass. That is the whole "muffled while paused" feature, with no code touching each source.

Details, ducking and effects: `references/mixer-and-groups.md`.

---

## The listener

- Exactly **one active** `AudioListener` across the loaded scenes. Usually on the camera of the active scene.
- Two listeners produce a warning and unpredictable spatialisation.
- In a split-screen or multi-camera setup, disable the listener on all but one camera.

---

## Playing sounds without garbage

```csharp
// Wrong for frequent effects: creates a GameObject, an AudioSource,
// plays, then destroys it.
AudioSource.PlayClipAtPoint(clip, position);
```

`PlayClipAtPoint` allocates and destroys an object per call. At ten shots per second it is a steady stream of garbage and an audio-source spawn storm.

Use a pool:

```csharp
using UnityEngine;
using UnityEngine.Audio;

public class SfxPool : MonoBehaviour
{
    [SerializeField] private int _size = 12;
    [SerializeField] private AudioMixerGroup _group;
    [SerializeField] private bool _spatial = true;
    [SerializeField] private float _maxDistance = 25f;

    private AudioSource[] _sources;
    private int _next;

    void Awake()
    {
        _sources = new AudioSource[_size];
        for (int i = 0; i < _size; i++)
        {
            var go = new GameObject($"Sfx_{i}");
            go.transform.SetParent(transform);

            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = _group;          // routed, or the mix ignores it
            source.spatialBlend = _spatial ? 1f : 0f;       // 0 would make every "3D" sound 2D
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = _maxDistance;
            source.dopplerLevel = 0f;
            source.priority = 100;
            _sources[i] = source;
        }
    }

    public void Play(AudioClip clip, Vector3 position, float volume = 1f)
    {
        var source = _sources[_next++ % _size];
        source.Stop();                                      // avoid stacking on a busy voice
        source.transform.position = position;
        source.pitch = Random.Range(0.95f, 1.05f);
        source.clip = clip;
        source.volume = volume;
        source.Play();
    }
}
```

`PlayOneShot` is right for a single source playing several clips on top; a pool that reuses voices needs `Play` after `Stop`, or the previous sound keeps playing under the new one.

Pool size is a design decision: 12 voices is plenty for most games; 40 for a bullet hell.

---

## Import settings

| Clip | Load Type | Compression |
|---|---|---|
| Short SFX (< 1 s) | Decompress On Load | ADPCM or PCM |
| Medium SFX | Compressed In Memory | Vorbis |
| Music, long ambience | Streaming | Vorbis |
| 3D SFX | `Force To Mono` on | Mono spatialises correctly |

`Decompress On Load` on a 5-minute track costs memory for the whole track. `Streaming` on a footstep adds disk latency. Match the load type to the length.

---

## Verification before delivery

- [ ] One `AudioListener` active across the loaded scenes.
- [ ] Every source routed to a mixer group.
- [ ] 2D or 3D chosen per clip's role.
- [ ] `Doppler Level` set to 0 unless wanted.
- [ ] Overlapping effects use `PlayOneShot` or a pool, not `Play`.
- [ ] No `PlayClipAtPoint` in a loop.
- [ ] Volume sliders mapped through dB.
- [ ] Load type matches clip length.

## Delivery

1. **Created/changed** — clips, AudioSources, mixer groups, snapshots, pool.
2. **Location** — `Assets/` paths; the scene object that owns each source; the mixer asset.
3. **How to edit** — AudioSource Inspector (spatial blend, distance, priority); mixer groups and exposed parameters; per-clip import settings.
4. **Still manual** — volumes and pitch ranges to tune by ear; any source left unrouted.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| Two `AudioListener`s | Duplicated, broken spatialisation | One active; disable the rest |
| `Play` for overlapping SFX | Cuts the previous sound | `PlayOneShot` |
| `PlayClipAtPoint` per shot | Object churn, GC | Pool |
| Per-source volume sliders | No global mix, inconsistent scenes | Mixer groups |
| Linear slider into mixer dB | Unusable volume curve | `Log10` mapping |
| 3D clip with tiny range | Inaudible | Check distance and rolloff |
| `Doppler Level` left at 1 | Weird pitch shifts | 0 |
| Streaming a footstep | Latency | Decompress On Load |
| Decompress On Load on music | Memory | Streaming |
| Unrouted sources | Cannot duck or mute | Assign a group |

## References

| File | Read it when… |
|---|---|
| `references/audio-source-setup.md` | Spatial blend, distances, priority, pooling, listener |
| `references/mixer-and-groups.md` | Groups, exposed parameters, snapshots, ducking, effects |
