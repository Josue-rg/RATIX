---
name: unity-rendering
metadata:
  category: rendering
description: Works inside the project's actual render pipeline — URP, HDRP, Built-in or the URP 2D renderer — creating compatible materials, Shader Graphs and post-processing Volumes without pink materials, hidden material instances or broken batching. Use when creating or fixing materials, a Shader Graph shows pink, colours look wrong after a pipeline change, draw calls are high, or post-processing needs to be added or tuned.
---

# Rendering, materials and post-processing

## Purpose

Rendering has one non-negotiable starting point: **the pipeline the project already uses**. Everything you create — material, shader, volume — must target it.

Get that wrong and the result is a pink mesh that looks like a crash, plus a hunt through three windows to find out why.

## When this applies

- Creating or editing materials and Shader Graphs.
- Everything is pink, or one mesh is.
- Draw calls are high, or batching is not happening.
- Adding bloom, vignette, colour grading or depth of field.
- A pipeline change broke the look of the project.

## When it does not apply

| If the job is… | Use |
|---|---|
| Lightmaps, light probes, baked vs realtime lights | `unity-lighting` (planned) |
| Static flags for baking | `unity-scene-hierarchy` |
| Import settings for textures and models | `unity-asset-import` (planned) |
| UI Canvas and layout | `unity-ui-ugui` |
| Which global Volume owns the look across loaded scenes | `unity-scene-loading` |
| Creating a mesh or a prop | separate Blender skills repo (outside this pack) |

---

## Decision 1: which pipeline is this project on?

**Check before creating anything.** Four possibilities:

| Pipeline | Detect | Shader prefix |
|---|---|---|
| URP | `GraphicsSettings.currentRenderPipeline` is a `UniversalRenderPipelineAsset` | `Universal Render Pipeline/` |
| HDRP | Same API, `HDRenderPipelineAsset` | `HDRP/` |
| Built-in | `GraphicsSettings.currentRenderPipeline == null` | `Standard`, `Legacy Shaders/…` |
| URP 2D Renderer | URP asset whose renderer is the 2D renderer | 2D shaders: `Universal Render Pipeline/2D/Sprite-Lit-Default` |

```csharp
using UnityEngine;
using UnityEngine.Rendering;

static string PipelineName()
{
    var asset = GraphicsSettings.currentRenderPipeline;
    if (asset == null) return "Built-in";
    return asset.GetType().Name;   // UniversalRenderPipelineAsset, HDRenderPipelineAsset, ...
}
```

Also check `QualitySettings.renderPipeline`: a quality level can override the pipeline asset. The effective pipeline is the quality one if set, otherwise the graphics one.

Details, including the 2D renderer and how to migrate a material: `references/pipeline-detection.md`.

---

## Pink means one of four things

| Cause | Check |
|---|---|
| Shader from another pipeline | Material's shader name vs the active pipeline |
| Shader compile error | Console, or the shader inspector |
| Shader Graph with the wrong target | Graph settings: Universal / HDRP / Built-in |
| Missing shader after an upgrade | `Shader.Find` returning null, or an empty slot |

The fix is never "reassign a random material". Identify which of the four it is, then create the material with a shader **from the correct prefix** (`Universal Render Pipeline/Lit`, not `Standard`).

---

## Materials: the rules

1. **Material assets, not `new Material()`.** A runtime-created material is invisible in the Project window, breaks batching and leaks unless destroyed. This is the `unity-visual-first` rule applied to rendering.
2. **`renderer.material` clones; `renderer.sharedMaterial` does not.**

```csharp
// Wrong: creates a copy every access, never destroyed
renderer.material.color = Color.red;

// Right: changes the shared asset (all users), or use a property block deliberately
renderer.sharedMaterial.color = Color.red;
```

Reading or writing `.material` in `Update` creates one copy per frame. That is a memory leak that looks like a colour bug.

3. **One material per look, not per object.** Sharing a material enables instancing and static batching; the SRP Batcher still batches different materials that use the same shader.
4. **Expose parameters with names that mean something** (`_BaseColor`, `_EmissionStrength`), with `[Header]` groups in the shader.
5. **No `_MainTex` from a Built-in material** reused in URP: the property names differ (`_BaseMap` in URP Lit).

Material creation and property APIs: `references/materials-and-batching.md`.

---

## Batching: what actually reduces draw calls

| Technique | Works when | Breaks when |
|---|---|---|
| **SRP Batcher** (URP/HDRP) | Same shader variant, different materials | Shader variant differs, or `MaterialPropertyBlock` is used |
| **GPU instancing** | Same mesh + same material, many copies | More than a few properties vary without instanced properties |
| **Static batching** | Objects never move, marked `BatchingStatic` | Objects move or are disabled |
| **Dynamic batching** (Built-in) | Small meshes, few vertices | Meshes over the limit, URP |
| **Sprite atlas / texture atlas** | Many sprites or UI elements | Textures differ |

The counterintuitive rule: **`MaterialPropertyBlock` disables the SRP Batcher.** Use it only when you have few objects and instancing is not an option. For hundreds of identical objects with one varying colour, use instanced properties in the shader, not a property block per object.

---

## Post-processing

URP and HDRP use the **Volume** system:

| Concept | Rule |
|---|---|
| Global Volume | One for the loaded scene set, for the base look: tonemapping, colour grading, vignette |
| Local Volume | For a zone: underwater, interior, cave. With a collider and a blend distance |
| Profile | A shared asset, not one per volume |
| Priority | Higher wins; do not stack two globals with the same priority |
| Weight | Animate this to fade effects, not the profile values |

Rules:

1. **Post-processing must be enabled on the camera** (`Rendering → Post Processing` in URP). Without it, volumes do nothing and the bug looks like "the volume is broken".
2. **No two global volumes with different tonemapping.** Pick one base look; local volumes only override what changes.
3. **Heavy effects are budget items:** depth of field, motion blur, SSAO and screen-space reflections cost real GPU time. Add them per scene, not everywhere.
4. **Colour space:** the project should use Linear. Gamma makes everything look washed out and is not fixable by tuning volumes.

Volume setup, override list and costs: `references/post-processing.md`.

---

## Verification before delivery

- [ ] The material's shader belongs to the active pipeline.
- [ ] No `renderer.material` access in a loop or in `Update`.
- [ ] No `new Material()` at runtime without a `Destroy`.
- [ ] Materials are shared where the look is identical.
- [ ] Batching is not broken by property blocks on many objects.
- [ ] Post-processing is enabled on the camera.
- [ ] One global volume owns the base look.
- [ ] No pink object left in the scene.

## Delivery

1. **Created/changed** — materials, Shader Graphs, Volumes, renderer settings.
2. **Location** — `Assets/` paths; the scene object that holds each Volume.
3. **How to edit** — material and shader properties; the Volume Profile asset; post-processing on the camera.
4. **Still manual** — the base look in Game view and a batching check with the Frame Debugger.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| `Standard` shader in URP | Pink mesh | `Universal Render Pipeline/Lit` |
| `renderer.material` per frame | Material clone per frame, leak | `sharedMaterial` or a property block |
| A material per object | No batching | Share the material |
| MPB on hundreds of objects | Disables SRP Batcher | Instanced properties |
| Two global volumes | Unpredictable grade | One base, locals for zones |
| Post-processing off on camera | Volumes appear broken | Enable on the camera |
| `new Material` at runtime | Invisible, leaks | Material asset |
| Gamma colour space | Washed-out look | Linear |

## References

| File | Read it when… |
|---|---|
| `references/pipeline-detection.md` | You need to confirm URP/HDRP/Built-in, or migrate a material |
| `references/materials-and-batching.md` | Creating materials, property blocks, instancing, diagnosing draw calls |
| `references/post-processing.md` | Setting up volumes, overrides and their cost |
