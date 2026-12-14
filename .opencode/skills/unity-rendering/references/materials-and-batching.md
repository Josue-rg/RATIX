# Materials, property blocks and batching

Reference for `unity-rendering`. Most "rendering performance" problems are material instances nobody noticed.

---

## 1. Material assets

```
Assets/_Project/Art/Materials/
├── M_Environment_Stone.mat
├── M_Environment_Wood.mat
└── M_Character_Player.mat
```

- One asset per **look**, shared by every object with that look.
- Created from the correct shader for the pipeline.
- Named `M_` so they sort with other materials.

Creating at runtime:

```csharp
// Only when the material genuinely must be unique.
// Always destroy it with the object that owns it.
var mat = new Material(baseMaterial);
mat.color = Color.red;
_renderer.sharedMaterial = mat;
// ... later
void OnDestroy() => Destroy(mat);
```

Forgetting the `Destroy` leaks one material per instantiation: the classic "the game gets slower over time" in a spawner.

---

## 2. `.material` vs `.sharedMaterial`

| Access | Effect |
|---|---|
| `renderer.sharedMaterial` | The actual asset. Changing it changes every user |
| `renderer.material` | **Clones** the material the first time, returns the clone |

- In the Editor, `.material` creates a clone that is not saved: the change seems to work and disappears on Play Mode exit.
- At runtime, the clone is never destroyed unless you do it.
- Reading `.material` in `Update` creates a clone per frame.

Rule: use `sharedMaterial` unless the object genuinely needs a private copy, and if it does, create it once in `Awake`.

---

## 3. `MaterialPropertyBlock`

Changes properties per renderer without duplicating the material:

```csharp
static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
private MaterialPropertyBlock _block;

void Awake() => _block = new MaterialPropertyBlock();

void SetColor(Color color)
{
    _renderer.GetPropertyBlock(_block);
    _block.SetColor(BaseColorId, color);
    _renderer.SetPropertyBlock(_block);
}
```

Rules:

- **It disables the SRP Batcher.** In URP, using a property block on hundreds of renderers can be slower than several materials.
- Use it for a handful of objects, or when batching is already not happening.
- Cache the block and the property IDs: `Shader.PropertyToID` per frame allocates a string lookup.
- Merging blocks (`GetPropertyBlock` before setting) preserves values set elsewhere.

---

## 4. Batching, in order of impact

| Technique | Requires | Typical gain |
|---|---|---|
| **SRP Batcher** (URP/HDRP) | Same shader variant | High, automatic, no setup |
| **GPU instancing** | Same mesh + material, instanced properties in the shader | High for repeated props |
| **Static batching** | `BatchingStatic`, never moves | High for level geometry, costs memory |
| **Dynamic batching** (Built-in) | Small meshes (<300 verts legacy) | Low and unreliable |
| **Atlas** | Shared texture across objects/sprites | High for 2D and UI |

What breaks batching:

| Cause | Effect |
|---|---|
| Different shader per object | Separate batches |
| `MaterialPropertyBlock` | SRP Batcher disabled |
| `renderer.material` clone per object | Each clone is a different material |
| Distinct materials with the same look | Separate batches |
| Non-uniform scale with some shaders | Cannot instance |

---

## 5. GPU instancing

1. Enable `Enable GPU Instancing` on the material.
2. For per-instance values, use instanced properties in the shader (`UNITY_INSTANCING_BUFFER`).
3. `Graphics.DrawMeshInstanced` has a **1023 instance limit per call**; split larger sets.

If properties must vary per instance and instancing is not an option, the fallback is one material per variant (few variants) or a property block (few objects). Both are acceptable; choosing wrong is what costs.

---

## 6. Diagnosing draw calls

| Tool | Use |
|---|---|
| **Frame Debugger** | See every batch, and why one broke |
| **Rendering Statistics** (`Window → Analysis → Rendering Statistics`) | Batches, triangles, set-pass calls |
| **Profiler → Rendering** | CPU vs GPU cost |
| **URP Render Graph Viewer** | Passes in the current pipeline |

In the Frame Debugger, a batch labelled `SRP Batch` is batched. A run of `Draw Mesh` entries with the same mesh means batching is broken: check shader, material and property blocks.

---

## 7. Common mistakes

| Mistake | Result |
|---|---|
| `renderer.material` in `Update` | Clone per frame, leak |
| A material per object | No batching |
| MPB on hundreds of objects in URP | SRP Batcher off |
| `Shader.Find` at runtime | Null in builds |
| Textures not in an atlas | One batch per texture |
| Changing `sharedMaterial` at runtime | Every object with that material changes |
| Instancing enabled but properties not instanced | Values do not vary |
| 2000 instances in one `DrawMeshInstanced` call | Only 1023 draw |
