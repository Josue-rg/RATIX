# Static flags

Reference for `unity-scene-hierarchy`. Static flags are **not** filtering: they tell the bake and batching systems that an object will never move. Tags, Layers and collision settings live in `unity-tags-layers`.

---

## 1. Static flags, one by one

`Static` is not a single switch. Each flag enables a different system.

| Flag | What it enables | Cost | Enable if… |
|---|---|---|---|
| `BatchingStatic` | Combines meshes into one draw call | Extra build memory | The mesh never moves and shares a material |
| `ContributeGI` | Contributes to and receives baked light (lightmaps, light probes) | Bake time | It must be affected by baked lights |
| `OccluderStatic` | Can hide other objects (occlusion) | Occlusion memory and CPU | It is large, opaque geometry |
| `OccludeeStatic` | Can be hidden | Occlusion memory | It is small or medium visible geometry |
| `NavigationStatic` | Baked into the NavMesh | NavMesh bake time | Agents walk on or around it |
| `OffMeshLinkGeneration` | Generates automatic links between surfaces | NavMesh bake | There are navigable jumps or drops |
| `ReflectionProbeStatic` | Appears in baked reflection probes | Cubemap memory | It reflects in probe-lit surfaces |

**Never enable static flags on anything that moves, rotates, scales, or is enabled/disabled at runtime.** The result is ghost geometry: the bake includes it where it was, then it moves.

Naming history: `LightmapStatic` → `ContributeGI` (Unity 2019.2+). If you see `LightmapStatic` in an example, it is outdated.

---

## 2. Setting flags from code

```csharp
using UnityEditor;
using UnityEngine;

static void MarkStatic(GameObject go)
{
    GameObjectUtility.SetStaticEditorFlags(go,
        StaticEditorFlags.BatchingStatic |
        StaticEditorFlags.ContributeGI |
        StaticEditorFlags.OccludeeStatic);

    EditorUtility.SetDirty(go);
}
```

Reading what is already set:

```csharp
var flags = GameObjectUtility.GetStaticEditorFlags(go);
bool bakes = (flags & StaticEditorFlags.ContributeGI) != 0;
```

On a Prefab instance, changing flags creates an **override**. If the change must apply to every instance, do it in Prefab Mode.

---

## 3. Which combination to use

| Object | Flags |
|---|---|
| Ground, walls, large level geometry | `BatchingStatic`, `ContributeGI`, `OccluderStatic` or `OccludeeStatic` |
| Small props, repeated details | `BatchingStatic`, `ContributeGI`, `OccludeeStatic` |
| Baked-only lights | `ContributeGI` |
| Static collider only | `NavigationStatic` if agents use it |
| Anything that moves, animates or is pooled | None |

---

## 4. Checklist

- [ ] Every static object truly never moves, scales or is disabled at runtime.
- [ ] `BatchingStatic` only on meshes that share a material.
- [ ] `ContributeGI` only where baked lighting matters.
- [ ] Occluders are large and opaque; occludees are what they hide.
- [ ] No flags on pooled, spawned or animated objects.
- [ ] Instances that need different flags were changed in Prefab Mode, not per instance.
