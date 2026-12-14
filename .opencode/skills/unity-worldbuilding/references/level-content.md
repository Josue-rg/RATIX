# Level content

Reference for `unity-worldbuilding`. The objects that make a level playable: spawns, zones, checkpoints and limits.

---

## 1. Spawn points

A spawn point is a scene object, not a number in a script.

```csharp
using UnityEngine;

public class SpawnPoint : MonoBehaviour
{
    [SerializeField] private bool _playerStart;
    [SerializeField] private int _order;

    public bool IsPlayerStart => _playerStart;
    public int Order => _order;

    void OnDrawGizmos()
    {
        Gizmos.color = _playerStart ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        Gizmos.DrawRay(transform.position, transform.forward * 1.5f);
    }
}
```

Why an object and not a position:

- It is selectable in the Hierarchy.
- It can be moved without recompiling.
- The forward axis gives the spawn facing, which a `Vector3` cannot.
- Gizmos show it in the Scene view without playing.

---

## 2. Zones

| Zone | Setup | Note |
|---|---|---|
| **Checkpoint** | Trigger + an id | Store the id, not the position |
| **Kill volume** | Trigger below the level | Not a `y` check in `Update` |
| **Damage zone** | Trigger + `Is Trigger` | Needs a `Rigidbody` in the pair |
| **Camera zone** | Trigger + a camera target reference | Blend, do not teleport |
| **Audio zone** | Trigger + mixer snapshot | Fade on enter/exit |
| **Level exit** | Trigger + a scene reference | Load additively, do not hardcode a string |

Collider requirements, matrix and Layers: `unity-tags-layers`.

---

## 3. Structure

```
GAMEPLAY
├── Spawns
│   ├── PlayerStart
│   ├── Spawn_Enemy_01
│   └── Spawn_Enemy_02
├── Zones
│   ├── Checkpoint_01
│   ├── KillVolume
│   └── Exit_To_Level02
└── Interactables
```

Names carry the type: `Spawn_`, `Checkpoint_`, `Trigger_`, `Exit_`. A designer finds them in the Hierarchy without a search.

---

## 4. Level limits

| Limit | Implementation |
|---|---|
| Falling out of the world | Kill volume below the lowest geometry |
| Out of bounds horizontally | Collision walls, or a bounding trigger |
| Maximum height | Ceiling collider, or a soft limit |
| Respawn on death | Checkpoint id saved in the game state |

The kill volume is the cheapest and the most editable: move it in the scene instead of changing a magic number.

---

## 5. Loading levels

| Approach | Use |
|---|---|
| `SceneManager.LoadScene` (single) | Menus, full transitions |
| Additive loading | Level + UI + systems loaded separately |
| `SceneLoader` service | Any project that loads more than once |

Rules:

- One scene owns the flow (`Bootstrap`); levels do not load each other.
- Set the active scene before instantiating objects into it.
- Unload the previous level after the transition, not before.

Scene loading details belong to `unity-scene-hierarchy` and `unity-scene-loading`.

---

## 6. Debugging a level

| Tool | Use |
|---|---|
| Gizmos on spawns and zones | See what the level contains |
| `OnDrawGizmosSelected` for bounds | Check the playable volume |
| Scene view overlays | Collider shapes |
| Play mode with the Scene view open | Where the player actually is |

A level that can only be understood by pressing Play is a level that will be broken by the next edit.

---

## 7. Checklist

- [ ] Player start and enemy spawns are objects with gizmos.
- [ ] Zones are triggers with an id, not position checks.
- [ ] Kill volume exists below the level.
- [ ] Every trigger has a `Rigidbody` in the pair.
- [ ] Level loading goes through one owner, not level-to-level calls.
- [ ] Naming follows `Spawn_` / `Checkpoint_` / `Trigger_` / `Exit_`.
