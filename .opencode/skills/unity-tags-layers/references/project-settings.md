# Project settings, code and git

Reference for `unity-tags-layers`. Tags and Layers are project-level assets shared by every scene and everyone on the team.

---

## 1. Where the data lives

| Setting | File | Key |
|---|---|---|
| Tags | `ProjectSettings/TagManager.asset` | `tags:` |
| Layers | `ProjectSettings/TagManager.asset` | `layers:` (32 entries) |
| Sorting Layers | `ProjectSettings/TagManager.asset` | `m_SortingLayers:` |
| 3D collision matrix | `ProjectSettings/DynamicsManager.asset` | `m_LayerCollisionMatrix` |
| 2D collision matrix | `ProjectSettings/Physics2DSettings.asset` | `m_LayerCollisionMatrix` |

All of them are YAML text under version control.

---

## 2. Creating Tags and Layers by code

```csharp
using UnityEditor;
using UnityEngine;

static SerializedObject TagManager() =>
    new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

static void AddTag(string tag)
{
    var so = TagManager();
    var tags = so.FindProperty("tags");

    for (int i = 0; i < tags.arraySize; i++)
        if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;

    tags.InsertArrayElementAtIndex(tags.arraySize);
    tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
    so.ApplyModifiedProperties();
}

static void AddLayer(string layer)
{
    var so = TagManager();
    var layers = so.FindProperty("layers");

    for (int i = 8; i < 31; i++)          // 0-7 built-in, 31 reserved
    {
        var slot = layers.GetArrayElementAtIndex(i);
        if (!string.IsNullOrEmpty(slot.stringValue)) continue;

        slot.stringValue = layer;
        so.ApplyModifiedProperties();
        return;
    }

    Debug.LogError("No free Layers left (23 user slots, 8-30).");
}
```

Assigning them:

```csharp
int layer = LayerMask.NameToLayer("Player_Hitbox");
if (layer < 0) { Debug.LogError("Layer Player_Hitbox does not exist."); return; }

go.layer = layer;
go.tag = "Player";                       // the Tag must exist first
```

The `-1` check is mandatory: assigning `-1` throws or leaves an invalid Layer.

---

## 3. The git problem

Layers are referenced **by index** in every scene, Prefab and mask. A bad merge does not produce a compile error; it silently repoints masks and collisions.

Rules:

1. **Commit `TagManager.asset` and the physics assets alone**, in their own commit with a message that names the change.
2. **Never resolve a conflict by taking one side whole.** Both sides added different Layers; the merged file must contain both, at their original indices.
3. **Never reorder or compact indices after a merge.** Index 11 stays index 11, even if 9 and 10 are empty.
4. **Announce the change** to the team before merging: everyone has to pull before adding their own Layer, or the next conflict is guaranteed.
5. **Verify after merging**: open `Project Settings → Tags and Layers` and confirm every named Layer kept its position.

```csharp
// Dump the current mapping; paste it in the PR so reviewers can check the merge
[MenuItem("Tools/Audit/Dump Layers")]
static void DumpLayers()
{
    var sb = new System.Text.StringBuilder();
    for (int i = 0; i < 32; i++)
        sb.AppendLine($"{i}: {LayerMask.LayerToName(i)}");
    Debug.Log(sb.ToString());
}
```

---

## 4. Verifying project filtering after a change

| Check | How |
|---|---|
| Layer exists at the expected index | `LayerMask.NameToLayer("X")` returns the expected number |
| No mask broke | Grep the project for `LayerMask.GetMask(` and confirm names still exist |
| No Tag broke | Grep for `CompareTag("` and confirm every string still exists |
| Matrix pair is correct | `Project Settings → Physics`, read the row and column |
| Nothing on Layer 31 | `Tools/Audit/Dump Layers` shows entry 31 empty |
| Culling masks still reference real Layers | Inspect each `Camera` in the scene |

Grep is the cheapest audit and it catches the silent failures: `CompareTag` returns `false`, `NameToLayer` returns `-1`, and nothing throws.

---

## 5. What not to do

| Never | Why |
|---|---|
| Edit `TagManager.asset` or `DynamicsManager.asset` in a text editor | One wrong index repoints every mask in the project |
| Rename a Layer that other packages use (built-in ones) | Third-party code references them by name |
| Clear a Layer name to "free" a slot | Objects keep pointing at that index |
| Add a Layer on a branch that is not merged yet and use it | Masks resolve to `-1` until the settings merge |
| Copy `ProjectSettings` between projects | Indices rarely match; every mask breaks |
