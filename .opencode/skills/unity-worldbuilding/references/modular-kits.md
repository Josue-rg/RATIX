# Modular kits and trim sheets

Reference for `unity-worldbuilding`. A modular kit is a contract about grid, pivots and materials. Break one and the pieces stop fitting.

---

## 1. The grid

| Setting | Value |
|---|---|
| Module size | 1 m, 2 m or 4 m — one for the whole kit |
| Snap | Grid snap at half the module (0.5 m for a 1 m kit) |
| Wall thickness | Consistent: 0.1 m or 0.2 m, never both |
| Wall height | Standard: 3 m or 4 m |

A kit that mixes 1 m and 2 m modules produces gaps that look like design errors. Pick one, write it down, snap everything to it.

---

## 2. Pivots

The pivot decides whether a piece can be placed by hand or by code.

| Piece | Pivot |
|---|---|
| Floor | Centre of the tile, on the top surface |
| Wall | Base centre, on the inside face |
| Door frame | Base centre, at the floor line |
| Pillar | Base centre |
| Stairs | Bottom step, front edge |

Rule: **pivot on the surface that touches the grid** — the top face for a floor, the base for a wall or pillar. A piece that pivots at its geometric centre sinks into the floor or floats above it, and the next person spends ten minutes discovering it.

If a piece must be placed on a wall, its pivot goes on the wall face, not in the middle of the mesh.

---

## 3. Naming

```
Wall_A_1x3
Wall_Corner_A_1x3
Floor_A_1x1
Floor_A_2x2
Door_Frame_A_1x2
Stairs_A_1x0.5x3
```

Format: `Type_Variant_Size`. Sorting in the Project window then groups the kit, and a level designer can pick the piece by name without opening it.

---

## 4. Trim sheet

One texture holding every shared detail: mouldings, panel borders, edges, rivets, trim.

- Every modular piece UV-maps into a region of the sheet.
- All pieces share **one material**: one draw call per kit, consistent look.
- Fewer textures in memory than a texture per piece.

### Building one

1. Lay out the strips: flat wall, panel with border, moulding, trim, floor.
2. Keep every element axis-aligned so UV islands can be rectangles.
3. Export at a fixed texel density (for example 512 px per metre).
4. Map each piece to the strip it needs, repeating along the length.

### Texel density

| Rule | Why |
|---|---|
| Same px/m for every piece in the kit | Otherwise one wall looks sharper than its neighbour |
| Same density across the level's kits | Prevents the "imported asset" look |
| Do not stretch UVs to fit the texture | Distortion is visible at any distance |

---

## 5. Lightmap UVs

Modular pieces need a second UV channel for baking:

- Model → Inspector → `Generate Lightmap UVs` on.
- `Hard Angle` and `Angle Error` default values are fine for architecture.
- Alternatively, author a second UV channel in the DCC.
- Mark the pieces static (`ContributeGI`, `BatchingStatic`) — see `unity-scene-hierarchy`.

Without lightmap UVs, baked lighting on the level is noisy or fails.

---

## 6. Assembling a kit

| Need | Piece |
|---|---|
| Straight wall | `Wall_A_1x3` |
| Outside corner | `Wall_Corner_A_1x3` |
| Inside corner | `Wall_CornerIn_A_1x3` |
| Wall ending in open space | `Wall_End_A_1x3` |
| Doorway | `Door_Frame_A_1x2` + `Wall_Above_Door_A_1x1` |
| Window | `Window_Frame_A_1x2` + filler |
| Ceiling | `Ceiling_A_1x1` |

A kit without end pieces and door fillers is incomplete: the level ends up with gaps that get patched with stretched geometry.

---

## 7. Placing pieces

- Snap to grid while placing (ProGrids or ProBuilder grid snap).
- Place by pivot, never by visual alignment.
- Use vertex snap (`V`) only when joining two pieces that were authored off-grid.
- Prefer one Prefab per module with the collider already set up.

---

## 8. Common mistakes

| Mistake | Result |
|---|---|
| Mixed module sizes | Visible gaps |
| Centre pivots | Pieces sink or float |
| A texture per piece | Draw calls explode, look inconsistent |
| Stretched UVs | Obvious distortion |
| No lightmap UVs | Broken bakes |
| No end/corner pieces | Holes patched with stretched geometry |
| Non-integer scale on a piece | Gaps and broken lightmaps |
