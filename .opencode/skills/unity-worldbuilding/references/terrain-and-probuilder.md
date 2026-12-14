# Terrain and ProBuilder

Reference for `unity-worldbuilding`. Two 3D tools with opposite jobs: Terrain makes ground, ProBuilder makes shapes.

---

## 1. Terrain

### Before painting anything

| Setting | Why it must be decided first |
|---|---|
| `Terrain Width / Length` | Changing them rescales every painted height |
| `Terrain Height` | Same: it stretches the heightmap |
| `Heightmap Resolution` | Power of two (513, 1025). Changing it later loses detail |
| `Neighbours` | Seamless stitching with adjacent terrains |

Rule: **set the size, then paint.** Resizing a painted terrain distorts the whole level.

### What it is good for

- Open ground, hills, valleys, slopes.
- Painted ground layers (grass, dirt, rock) blended by slope and height.
- Tree and detail instancing, which is cheaper than meshes.
- Large outdoor areas where a modular kit would need thousands of pieces.

### What it cannot do

- Walls, ceilings, interiors, corridors.
- Precise architecture, stairs, furniture.
- Anything that must be a clean right angle.

If the level has a roof, terrain is the wrong tool.

### Cost

| Element | Cost |
|---|---|
| `TerrainCollider` | Expensive on large terrains; keep the height range tight |
| Trees and details | Cheap to draw, no collision by default |
| Painted layers | Cheap; one material, blended |
| Basemap distance | Lower it and distant terrain switches to a flat texture (cheaper, blurrier) |

Put terrain on its own Layer (`World_Terrain`) so raycasts and the collision matrix can treat it separately.

---

## 2. ProBuilder

Install: Package Manager → `ProBuilder`.

### Workflow

1. Create a shape (`New Shape`) or draw a face.
2. Extrude (`Ctrl+E`), move, bevel, merge.
3. Snap to grid or to vertices while building (`V` vertex snap).
4. Apply a material from the kit.
5. Keep the `ProBuilderMesh` component so the geometry stays editable.

### When to use it

- Blockout and greyboxing: fast, editable, disposable.
- One-off shapes: a ramp at a specific angle, a corridor with a turn.
- Deviating from the modular kit without modelling a new asset.

### When not to

- Final architecture that must match a trim sheet: use modular pieces.
- Anything repeated more than a few times: a Prefab beats a unique mesh.
- Organic shapes: model them in Blender.

### Shipping

| Situation | Action |
|---|---|
| Blockout phase | Keep ProBuilder, iterate freely |
| Layout approved | Replace or refine with modular/final meshes |
| Unique geometry that stays | Keep it, mark static, generate lightmap UVs |
| Performance problem | Check that ProBuilder meshes are merged or batched where possible |

ProBuilder meshes are ordinary meshes with an extra component: they batch and lightmap like anything else, but the extra component and the editor tooling should not be treated as a final asset pipeline.

---

## 3. Choosing between them, in one table

| The geometry is… | Terrain | ProBuilder | Modular |
|---|---|---|---|
| Open ground with hills | ✔ | | |
| A corridor with a turn | | ✔ | ✔ |
| A room with walls and a door | | | ✔ |
| A staircase | | ✔ | ✔ |
| A mountain range | ✔ | | |
| A repeated wall segment | | | ✔ |
| A unique ramp | | ✔ | |
| A platform floating in the air | | ✔ | ✔ |

---

## 4. Checklist

- [ ] Terrain size and heightmap resolution set before painting.
- [ ] Terrain on its own Layer.
- [ ] No interior built with terrain.
- [ ] Blockout geometry is marked as blockout and not shipped as final.
- [ ] ProBuilder geometry snapped to the project grid.
- [ ] Modular pieces used for anything repeated.
