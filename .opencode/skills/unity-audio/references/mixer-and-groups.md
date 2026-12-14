# Mixer and groups

Reference for `unity-audio`. The mixer is the only place a global mix exists.

---

## 1. Structure

```
Master
├── Music
├── SFX
│   ├── World
│   ├── Weapons
│   └── Player
├── UI
└── Ambience
```

| Rule | Reason |
|---|---|
| One mixer asset per project | One place for the mix |
| Groups by role | Level-independent |
| `Master` last in the chain | All sends route to it |
| Send effects on groups | One reverb for the whole level |

Every `AudioSource` gets `Output → Audio Mixer Group`. An unrouted source bypasses the mix and cannot be muted or ducked.

---

## 2. Volume in decibels

The mixer exposes dB, from −80 (silent) to +20.

```csharp
public static float LinearToDecibel(float value) =>
    value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;
```

| Slider | dB |
|---|---|
| 1.00 | 0 |
| 0.50 | −6 |
| 0.25 | −12 |
| 0.10 | −20 |
| 0.00 | −80 (mute) |

Use `AudioMixer.SetFloat("MusicVolume", LinearToDecibel(x))`, not `AudioSource.volume`, so the setting survives scene changes.

---

## 3. Exposed parameters

Right-click a group's volume → `Expose 'Volume' to script`. Rename the parameter (`MusicVolume`), because the default is unreadable.

| Expose | Why |
|---|---|
| `MasterVolume`, `MusicVolume`, `SFXVolume`, `UIVolume` | The options menu |
| Group volumes for debug | QA |

Expose nothing else unless a script needs it. Every exposed parameter is a public API you now have to keep.

---

## 4. Snapshots

A snapshot stores the current state of every group and effect.

| Snapshot | Changes |
|---|---|
| `Normal` | Base |
| `Paused` | Music −6 dB, lowpass 800 Hz |
| `Underwater` | Lowpass 500 Hz, SFX −10 dB |
| `LowHealth` | Music lowpass, heartbeat added |

```csharp
_paused.TransitionTo(0.25f);
```

Rules:

- Snapshots transition, never jump: an instant change clicks.
- Keep 3–5 snapshots. More means nobody knows which is active.
- A snapshot is a **state**, not an effect: do not use it for a one-second stinger.

---

## 5. Ducking

Music dropping when someone speaks, or SFX ducking the music briefly:

1. Add a `Duck Volume` effect to the `Music` group.
2. Set its `Send` to the `Dialogue` group (or the group that should trigger it).
3. Set `Threshold` and `Ratio`, `Attack` 0.1 s, `Release` 0.5 s.

Ducking on a group is one effect. Ducking per source is a script that will drift.

---

## 6. Effects by group

| Effect | Where | Use |
|---|---|---|
| `Lowpass` | Music | Pause, underwater |
| `Highpass` | SFX | Muffled / distant |
| `Reverb` | SFX or a send | Caves, halls |
| `ParamEQ` | Master | Tonal balance |
| `Compressor` | Master | Tames peaks |
| `Duck Volume` | Music | Dialogue, cutscenes |

Rules:

- One reverb on a send is cheaper than one per zone.
- Reverb zones still exist for positional reverb; use them for a cave entrance, not for the whole mix.
- A compressor on Master hides mix mistakes. Fix the levels first.

---

## 7. Checklist

- [ ] Every source routed to a group.
- [ ] Volume exposed for the options menu, mapped through dB.
- [ ] Snapshots used for states, not for stingers.
- [ ] Ducking implemented on the group that should be reduced.
- [ ] Effects attached to groups, not per source.
- [ ] Mixer asset committed to the repository.
