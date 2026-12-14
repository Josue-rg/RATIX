---
name: unity-worldbuilding
metadata:
  category: worlds
description: Builds Unity levels with the right technique — Tilemaps and Rule Tiles for 2D grids, Terrain, ProBuilder and modular Prefabs for 3D — with correct colliders, scale conventions, spawn points, trigger zones and a blockout-to-art workflow. Use when creating or extending a level, choosing between tilemap, terrain, ProBuilder or modular pieces, setting up tilemap collisions, placing spawns and zones, or fixing a level whose scale and collision feel wrong.
---

# Worldbuilding

## Purpose

A level is **data you can walk through and edit**, built at a real scale, in a technique that fits the game.

Two failures cause almost every bad level: the wrong technique for the job (a tilemap for a house interior, terrain for a corridor) and the wrong scale (a 10-metre character, a 4-metre door). Both are decided in the first ten minutes.

## When this applies

- Building a level, a room, a corridor, an outdoor area.
- Choosing the technique: tilemap, terrain, ProBuilder, modular kit.
- Tilemap collision setup.
- Placing spawns, checkpoints, trigger zones and kill volumes.
- A level that plays wrong: too big, too small, everything blocked, nothing blocks.

## When it does not apply

| If the job is… | Use |
|---|---|
| UI, menus, tabs, Canvas layout | `unity-ui-ugui` |
| Container hierarchy, transforms, static flags | `unity-scene-hierarchy` |
| Collision matrix, Layers, trigger physics | `unity-tags-layers` |
| NavMesh, agents, patrol routes | `unity-navigation` (planned) |
| Modelling a prop or a character | separate Blender skills repo (outside this pack) |

---

## Decision: which technique?

| Situation | Technique | Why |
|---|---|---|
| 2D grid: platforms, floors, walls, rooms | **Tilemap + Rule Tiles** | Cells are free, edges connect automatically |
| 2D with non-grid art (hand-drawn scenes) | Sprites + colliders | A tilemap forces a grid that the art does not have |
| Large natural outdoors: hills, valleys, forests | **Terrain** | Designed for big heightmaps and painted details |
| Interior, architecture, precise geometry | **Modular Prefabs** | Terrain cannot do walls, doors and corners |
| Fast blockout, stairs, corridors, one-off shapes | **ProBuilder** | Editable geometry inside the Editor |
| Repeating rooms, corridors, props | **Modular Prefabs + trim sheet** | Reuse, consistent look, fewer materials |
| A unique hero prop | Modelled asset | Not a level technique |

Terrain is not a world builder: it is a **surface**. Anything with a ceiling, a wall or a right angle is not terrain.

Full 2D setup: `references/tilemaps-2d.md`. Terrain and ProBuilder: `references/terrain-and-probuilder.md`. Modular kits: `references/modular-kits.md`.

---

## Scale conventions

Fix these once, before anything is built. Every "the level feels wrong" bug is usually one of them.

| Thing | Value |
|---|---|
| 1 Unity unit | 1 metre |
| Character height | 1.7–1.8 m |
| Door | 2.0 m high × 0.9 m wide |
| Step / stair riser | 0.15–0.2 m |
| Corridor width | 2.0–3.0 m (minimum 1.5) |
| Jump gap a player clears | 2–3 m horizontally, 1 m vertically |
| Grid cell (2D) | 1 unit, matching sprite pixels per unit |

If the character is 18 units tall, the level is 10× too big and every speed, gravity and camera value is now wrong. Fix the scale, not the numbers.

---

## 2D: Tilemaps

```
Level_01
├── GRID
│   ├── Tilemap_Ground      Tilemap + TilemapRenderer + TilemapCollider2D + Rigidbody2D(Static) + CompositeCollider2D
│   ├── Tilemap_Walls       same, separate collider
│   ├── Tilemap_Decor       no collider
│   └── Tilemap_Hazards     TilemapCollider2D + Is Trigger on the collider
```

Rules:

1. **One Tilemap per visual layer**, not one for everything. Ground, walls, decor, hazards.
2. **Rule Tiles** for anything that connects: walls, edges, pipes, fences. Painting a corner should not need a manual tile choice. Requires the `2D Tilemap Extras` package.
3. **Order**: Sorting Layer for the concept (`World`, `Characters`, `FX`), Order in Layer inside it. Never mix sorting values across unrelated objects.
4. **Collision is separate from visuals.** A decor tilemap has no collider; a hazard tilemap has a trigger.

### The collider setup that actually merges cells

```
TilemapCollider2D  → Used By Composite: on
Rigidbody2D        → Body Type: Static        (required, or the composite does nothing)
CompositeCollider2D → Geometry Type: Polygons
```

Without the `Rigidbody2D`, the `CompositeCollider2D` cannot build and the console reports a requirement error. Without `Used By Composite`, every cell stays a separate collider: the player catches on seams and the physics cost multiplies.

---

## 3D: Terrain, ProBuilder, modular

### Terrain

- Set **size and heightmap resolution before painting**. Changing the size later rescales every height and destroys the work.
- Use it for open ground, hills, painted ground layers, trees and detail meshes.
- Not for interiors, walls, roofs, stairs or furniture.
- The `TerrainCollider` is costly: keep it on its own Layer and keep the vertical extent minimal above the playable surface.
- Trees and details are cheaper than meshes, but they are not colliders by default.

### ProBuilder

- For blockout and one-off geometry: stairs, ramps, corridor shapes, temporary walls.
- Everything made here is editable in the Editor months later, which is the point.
- Snap to grid while building (`V` for vertex snap, grid snap in ProBuilder).
- A blockout is meant to be replaced or refined. Do not ship grey boxes with final materials and call it done.

### Modular prefabs and trim sheets

- One kit = one grid (usually 1 m, sometimes 2 m or 4 m) and one texel density.
- **Pivot convention**: at the base centre of the piece. A piece that pivots in the middle cannot be snapped to the floor.
- A **trim sheet** is one texture holding mouldings, edges, panels and details. Every modular piece UV-maps into a strip of it, so all pieces share one material: fewer draw calls and a consistent look.
- Lightmap UVs: modular pieces need a second UV channel, generated on import (`Generate Lightmap UVs`).

Details, pivots and UV rules: `references/modular-kits.md`.

---

## Level content

```
Level_01
├── ENVIRONMENT
│   ├── Geometry          tilemaps / terrain / modular pieces
│   ├── Props
│   └── Lighting          point lights, reflection probes
├── GAMEPLAY
│   ├── Spawns            player start, enemy spawn points
│   ├── Zones             checkpoints, triggers, kill volumes
│   └── Interactables
├── SYSTEMS
└── UI
```

This is the level variant of the hierarchy in `unity-scene-hierarchy`. The container rules (origin, no scale, reset transforms) come from there; do not restate them differently.

| Element | Rule |
|---|---|
| **Spawn points** | Empty `GameObject` with a `Gizmos.DrawIcon` or a small gizmo, never a position hardcoded in a script |
| **Solid collider** | Blocks movement. On `World_*` Layers, matrix as configured |
| **Trigger zone** | `Is Trigger`, needs a `Rigidbody` in the pair, on its own Layer so queries can filter it |
| **Kill volume** | Trigger below the level, not a script checking `transform.position.y` |
| **Checkpoint** | A trigger with an ordered id, not a name string |

Physics requirements for triggers and colliders live in `unity-tags-layers`. Do not duplicate them here.

---

## Workflow

1. **Blockout** with ProBuilder or tilemap blocks. Grey, no materials, no props.
2. **Play it.** Walk it, test the jumps, measure the corridors. Fix the layout now.
3. **Art pass** only after the layout plays.
4. **Details** last: decor, VFX, lights.
5. **Bake** lighting and NavMesh once the geometry is final.

Building the art first is the most expensive mistake in level design: every layout change after that costs textures, props and lighting.

---

## Verification before delivery

- [ ] The technique matches the situation (tilemap for grids, terrain only for outdoors).
- [ ] Scale follows the conventions; the character is ~1.8 units tall.
- [ ] Tilemaps are split by layer, with rules for connected tiles.
- [ ] Merged tilemap collision has `Rigidbody2D` + `Use By Composite` + `CompositeCollider2D`.
- [ ] Decor has no collider; hazards and zones are triggers.
- [ ] Spawns are objects with gizmos, not hardcoded positions.
- [ ] Modular pieces share a pivot convention and a material.
- [ ] No blockout geometry shipped as final art.

## Delivery

1. **Created/changed** — technique, geometry, tilemaps, terrain, modules, spawns, zones.
2. **Location** — scene path and the container paths inside the Hierarchy.
3. **How to edit** — paint and place in the Editor; spawn and zone components in the Inspector.
4. **Still manual** — blockout playtest, lighting and NavMesh bakes, art pass.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| One tilemap for the whole level | Cannot sort, cannot collide separately, cannot toggle | One per visual layer |
| Tilemap collider without composite | Player catches on seams, physics cost multiplies | `Rigidbody2D` + `Used By Composite` |
| Terrain for an interior | Cannot do walls or ceilings; collider is huge | Modular pieces |
| Resizing terrain after painting | Destroys the heightmap | Decide size first |
| ProBuilder blocks shipped as final | Grey boxes with a material | Art pass after blockout |
| Modular pieces with centre pivots | Cannot snap to the grid | Pivot on the contact surface (floor top, wall base) |
| A texture per modular piece | Draw calls explode | Trim sheet, shared material |
| Spawn positions in code | Invisible, cannot be moved by hand | Spawn objects |
| Kill plane checked in `Update` | Runs forever for a static condition | Trigger volume |
| Level built at 10× scale | Every speed and gravity value is wrong | Fix scale, then tuning |

## References

| File | Read it when… |
|---|---|
| `references/tilemaps-2d.md` | Grid, tile assets, rule tiles, colliders, sorting, seams |
| `references/terrain-and-probuilder.md` | Terrain setup and limits, ProBuilder workflow |
| `references/modular-kits.md` | Modules, pivots, trim sheets, texel density, lightmap UVs |
| `references/level-content.md` | Spawns, zones, checkpoints, kill volumes, level loading |
