# Pipeline detection and migration

Reference for `unity-rendering`. One wrong assumption here costs an afternoon of pink meshes.

---

## 1. What is active

```csharp
using UnityEngine;
using UnityEngine.Rendering;

static void Report()
{
    // Already includes the per-quality override.
    var effective = GraphicsSettings.currentRenderPipeline;

    Debug.Log(effective == null
        ? "Built-in Render Pipeline"
        : effective.GetType().Name);
}
```

| Result | Pipeline |
|---|---|
| `null` | Built-in |
| `UniversalRenderPipelineAsset` | URP (3D or 2D renderer) |
| `HDRenderPipelineAsset` | HDRP |
| Custom `RenderPipelineAsset` | Custom SRP |

`GraphicsSettings.currentRenderPipeline` is the **effective** pipeline: it already reflects `QualitySettings.renderPipeline`. Use `GraphicsSettings.defaultRenderPipeline` when you want the project-level asset regardless of quality.

If you prefer the explicit form:

```csharp
var effective = QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline;
```

`Project Settings → Graphics → Scriptable Render Pipeline Settings` shows the project-level asset; `Project Settings → Quality` shows the per-level one.

---

## 2. URP 3D vs URP 2D

Both are URP, but the renderer differs:

| URP renderer | Shaders |
|---|---|
| Universal Renderer (3D) | `Universal Render Pipeline/Lit`, `/Unlit`, `/Simple Lit` |
| 2D Renderer | `Universal Render Pipeline/2D/Sprite-Lit-Default`, `Sprite-Unlit-Default` |

In a 2D project, a 3D `Lit` material on a sprite renders but ignores 2D lights and looks flat. The renderer is on the URP asset.

---

## 3. Shader prefixes

| Pipeline | Lit shader | Notes |
|---|---|---|
| URP | `Universal Render Pipeline/Lit` | Properties: `_BaseMap`, `_BaseColor`, `_Metallic`, `_Smoothness` |
| HDRP | `HDRP/Lit` | Different property set again |
| Built-in | `Standard` | Properties: `_MainTex`, `_Color`, `_Glossiness` |

A URP Lit material does not understand `_MainTex`. Copying a Built-in material by hand produces a white or black mesh, not an error.

---

## 4. Migrating materials

| From → To | Action |
|---|---|
| Built-in → URP | `Edit → Rendering → Materials → Convert Selected Built-in Materials to URP` |
| Built-in → HDRP | No reliable automatic path; re-author the material |
| URP → HDRP | Re-author |
| Shader Graph target change | Graph Settings → change target → re-save → re-create the material |

After any migration:

1. Check every material for a pink or untextured result.
2. Re-check texture properties (`_MainTex` → `_BaseMap`).
3. Re-check post-processing: Built-in used the Post Processing Stack v2, URP/HDRP use Volumes.
4. Re-check lighting: Built-in lightmaps do not carry over cleanly.

---

## 5. Pink in a build but not in the Editor

Cause: the shader was stripped because nothing referenced it by an asset.

| Fix | How |
|---|---|
| Reference materials, not `Shader.Find` strings | Serialized material references on components |
| Add the shader to `Always Included Shaders` | `Project Settings → Graphics` |
| Use a `ShaderVariantCollection` | For controlled variant sets |

`Shader.Find("Universal Render Pipeline/Lit")` works in the Editor and can return `null` in a build. It is one of the most expensive shortcuts in Unity.

---

## 6. Checklist

- [ ] Effective pipeline confirmed (quality override included).
- [ ] 2D vs 3D URP renderer identified.
- [ ] Every new material uses a shader from the correct prefix.
- [ ] Textures mapped to the correct property names.
- [ ] Post-processing system matches the pipeline (Volumes vs Stack v2).
- [ ] No `Shader.Find` for a shader that must exist in a build.
