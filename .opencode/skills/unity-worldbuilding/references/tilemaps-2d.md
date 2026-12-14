# Tilemaps (2D)

Reference for `unity-worldbuilding`. Grid-based levels live or die on the grid settings.

---

## 1. Grid and pixels per unit

| Setting | Rule |
|---|---|
| `Grid → Cell Size` | `1, 1, 0` unless the project has a reason |
| Sprite `Pixels Per Unit` | Equal to the tile size in pixels (32 px tile → PPU 32) |
| Tile size | All tiles in a set share the same pixel size |

A mismatch between PPU and cell size produces gaps or overlaps between cells that no amount of repositioning fixes.

---

## 2. Creating tiles

1. Import the sprite sheet, slice it in the Sprite Editor (`Grid By Cell Size`, matching the tile size).
2. `Assets → Create → 2D → Tiles → Tile` for a plain tile.
3. `Assets → Create → 2D → Tiles → Rule Tile` for anything that connects (requires `2D Tilemap Extras`).
4. Paint with the Tile Palette (`Window → 2D → Tile Palette`).

Rule Tile basics: define which sprite appears for each neighbour combination (up, down, left, right, corners). A well-built rule tile paints corridors, corners and T-junctions without choosing tiles by hand.

---

## 3. Layering

| Tilemap | Content | Collider |
|---|---|---|
| `Tilemap_Ground` | Floor | Yes, solid |
| `Tilemap_Walls` | Walls, ceilings | Yes, solid |
| `Tilemap_Decor` | Grass, cracks, signs | No |
| `Tilemap_Hazards` | Spikes, lava, damage zones | Yes, trigger |

- Each Tilemap has one `TilemapRenderer` and one `TilemapCollider2D`.
- Draw order: `Sorting Layer` for the concept, `Order in Layer` inside it.
- Tilemap `Mode`: `Chunk` (default, fewer draw calls) for large maps, `Individual` only when tiles need per-tile behaviour.

---

## 4. Collision that merges cells

```
Tilemap_Ground
├── Tilemap
├── TilemapRenderer
├── TilemapCollider2D        Used By Composite: ✔
├── Rigidbody2D              Body Type: Static
└── CompositeCollider2D      Geometry Type: Polygons, Generation Type: Synchronous
```

- The `Rigidbody2D` is **required**. Without it, `CompositeCollider2D` cannot build.
- `Used By Composite` on the `TilemapCollider2D` is what feeds the composite. Without it, every cell is its own collider.
- Result: one polygon per contiguous shape. No seams, no snagging, far fewer contacts.

If the player still catches on flat ground, check in order: composite not built, collider offset, non-integer scale on the grid, or a moving `Rigidbody2D` with `Interpolate` disabled.

---

## 5. Sorting

| Concept | Setting |
|---|---|
| Background, world, characters, FX, UI | Sorting Layers |
| Order inside a layer | `Order in Layer` |
| Tilemap-specific priority | `TilemapRenderer → Sort Order` |

Never manage draw order by moving Z in a 2D game. It works until the camera or the pivot changes, then the whole scene flips.

---

## 6. Seams and pixel-perfect

| Symptom | Cause | Fix |
|---|---|---|
| Thin gaps between tiles | Sprite mesh type `Tight` | Set `Mesh Type: Full Rect` |
| Tiles blur or shimmer | Camera not pixel-perfect | `PixelPerfectCamera` component |
| Gaps only when moving | Non-integer camera position | Pixel-perfect camera with `Upscale Render Texture` |
| Gaps only at some scales | Non-integer `Transform` scale | Keep scale at 1 |

For pixel art, the pixel-perfect camera is not optional: without it, every moving object shimmers.

---

## 7. Checklist

- [ ] Grid cell size matches sprite PPU.
- [ ] One tilemap per visual layer.
- [ ] Rule Tiles for connected geometry.
- [ ] Solid tilemaps: `TilemapCollider2D` + `Used By Composite` + `Rigidbody2D (Static)` + `CompositeCollider2D`.
- [ ] Decor without collider, hazards as triggers.
- [ ] Sorting by layer, not by Z.
- [ ] Pixel-perfect camera if the art is pixel art.
