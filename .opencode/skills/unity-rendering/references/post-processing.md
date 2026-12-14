# Post-processing

Reference for `unity-rendering`. URP and HDRP use Volumes; Built-in uses the Post Processing Stack v2 and the two do not mix.

---

## 1. The pieces

| Piece | What it is |
|---|---|
| `Volume` (Global) | Applies to the whole scene, no collider |
| `Volume` (Local) | Applies inside a collider, with a blend distance |
| `Volume Profile` | An asset listing the overrides and their values |
| Override | One effect: Bloom, Vignette, Tonemapping… |
| `Priority` | Higher priority wins when volumes overlap |
| `Weight` | 0 to 1 blend of the whole volume |

A volume without a profile does nothing. A profile with no overrides does nothing.

---

## 2. Setup that works

1. Create `Assets/Settings/Volumes/VP_Base.asset` (`Create → Volume Profile`).
2. Add overrides: Tonemapping, Color Adjustments, Vignette.
3. Add a `Volume` to the scene: `Mode = Global`, profile = `VP_Base`, priority 0.
4. **Enable post-processing on the camera.**
   - URP: `Camera → Rendering → Post Processing` on.
   - HDRP: always on, controlled by the volume.
5. Check `Project Settings → Quality` → the URP asset has `HDR` on if you use bloom.

Local volumes:

1. Empty object with a `BoxCollider` (`Is Trigger`) and a `Volume`.
2. `Mode = Local`, `Blend Distance = 1`.
3. A profile with only what changes: for example `Color Adjustments` with a blue tint and `Vignette`.

---

## 3. Overrides and their cost

| Override | Cost | Note |
|---|---|---|
| Tonemapping | None | Once, on the base volume |
| Color Adjustments | None | Cheap |
| White Balance, Split Toning | None | Cheap |
| Vignette | Low | |
| Film Grain | Low | |
| Chromatic Aberration | Low | Keep subtle |
| Bloom | Medium | Needs HDR; expensive on mobile |
| Depth of Field | **High** | Post or gaussian; avoid on mobile |
| Motion Blur | Medium | Per-object mode is more expensive |
| Screen Space Ambient Occlusion | **High** | Renderer feature in URP, not a volume override |
| Screen Space Reflections | **High** | Renderer feature |
| Lens Distortion, Panini | Low | |

Rule: the base volume carries the cheap, global look. Expensive effects are local, per scene, and justified.

---

## 4. Anti-aliasing

| Method | Where |
|---|---|
| MSAA | URP asset (`Quality → Anti Aliasing`) — geometry edges, no post cost |
| FXAA | Camera post-processing — cheap, blurry |
| SMAA | Camera post-processing — better than FXAA |
| TAA | Camera post-processing — best for stills, ghosting on fast motion |

Do not enable MSAA and FXAA "just in case": pick one based on the art style and the target hardware.

---

## 5. Troubleshooting

| Symptom | Cause |
|---|---|
| Volume has no effect | Post-processing off on the camera |
| Effect applies everywhere, not just the zone | Volume left on `Global` |
| Two looks fighting | Two global volumes with similar priority |
| Bloom does nothing | HDR off in the URP asset, or emission too low |
| Whole scene washed out | Gamma colour space, or exposure/tonemapping missing |
| Effect flickers when crossing a zone | Blend distance too small |
| Mobile framerate collapses | Depth of field, SSAO or SSR enabled |

---

## 6. Checklist

- [ ] Post-processing enabled on the camera.
- [ ] One global volume with the base look.
- [ ] Local volumes for zones, with a blend distance.
- [ ] Profiles are shared assets, not inline values per volume.
- [ ] Expensive overrides justified per scene.
- [ ] HDR enabled if bloom is used.
- [ ] One anti-aliasing method, chosen deliberately.
