# .meta files and git

Reference for `unity-project-structure`. The GUID is the identity of an asset; everything here protects it.

---

## 1. How identity works

```
Assets/Player.prefab          the asset
Assets/Player.prefab.meta     { guid: 3f2a... , importer settings }
```

A scene does not store the path `Assets/Player.prefab`. It stores `guid: 3f2a...`. Move the file inside Unity and the GUID follows, so references survive. Lose the `.meta` and Unity assigns a **new** GUID on the next import: every reference points at nothing.

---

## 2. Safe and unsafe operations

| Operation | GUID | References |
|---|---|---|
| Move/rename inside the Project window | Kept | Keep working |
| `AssetDatabase.MoveAsset` / `RenameAsset` | Kept | Keep working |
| Move file **and** `.meta` together outside Unity | Kept, if nothing is left behind | Usually fine, not recommended |
| Move file, leave `.meta` | New GUID | **Broken** |
| Delete `.meta` | New GUID | **Broken** |
| Copy a folder without `.meta` | New GUIDs | Duplicates disconnect |
| Restore `.meta` from git | Original GUID | Repaired |
| Rename the class without the file (or the reverse) | n/a | Component becomes `Missing (Mono Script)` |

```csharp
// Correct way to move from an Editor script
var error = AssetDatabase.MoveAsset("Assets/Old/Path.prefab", "Assets/New/Path.prefab");
if (!string.IsNullOrEmpty(error)) Debug.LogError(error);
```

Never use `File.Move` or `Directory.Move`.

---

## 3. Project settings that must be on

`Edit → Project Settings → Editor`:

| Setting | Value | Why |
|---|---|---|
| Asset Serialization | **Force Text** | Scenes and Prefabs become diffable and mergeable |
| Version Control Mode | **Visible Meta Files** | `.meta` files appear and can be committed |

Binary serialization makes scenes unmergeable. Hidden meta files mean git cannot track identity.

---

## 4. `.gitignore`

```gitignore
# Unity generated
[Ll]ibrary/
[Tt]emp/
[Oo]bj/
[Bb]uild/
[Bb]uilds/
[Ll]ogs/
[Uu]ser[Ss]ettings/
[Mm]emoryCaptures/
[Rr]ecordings/

# IDE
.vs/
.idea/
*.csproj
*.sln
*.user
*.suo

# Builds
*.apk
*.aab
*.unitypackage
*.app
```

Never add `*.meta` to this file. Never add `ProjectSettings/` either: it holds the tags, layers, physics matrix and the build scene list.

---

## 5. `.gitattributes` and LFS

Binary assets in normal git make the repository grow forever and produce unusable diffs.

```gitattributes
* text=auto eol=lf

# Unity YAML merges
*.unity   merge=unityyamlmerge eol=lf
*.prefab  merge=unityyamlmerge eol=lf
*.asset   merge=unityyamlmerge eol=lf

# Binaries
*.fbx   filter=lfs diff=lfs merge=lfs -text
*.png   filter=lfs diff=lfs merge=lfs -text
*.psd   filter=lfs diff=lfs merge=lfs -text
*.wav   filter=lfs diff=lfs merge=lfs -text
*.mp4   filter=lfs diff=lfs merge=lfs -text
```

`unityyamlmerge` requires configuring the tool path in `.git/config` (Unity ships `UnityYAMLMerge`).

Rules:

- Add LFS **before** the first large import. Rewriting history afterwards is painful.
- Do not LFS small text assets; it adds overhead for no benefit.
- `.meta` files stay in normal git: they are small text and must diff.

---

## 6. Empty folders and clones

Git does not track empty directories, and Unity deletes an orphaned `Folder.meta` whose folder is gone. Committing `Sandbox.meta` alone does **not** recreate the folder on a fresh clone.

Fix: put a real file inside deliberately empty folders (`.gitkeep` is the convention), or do not keep empty folders.

---

## 7. Case sensitivity

| System | Behaviour |
|---|---|
| Windows | Case-insensitive |
| macOS (default) | Case-insensitive |
| Linux / CI | **Case-sensitive** |

`Player.cs` and `player.cs` can coexist on Windows and collide on Linux. Renaming only the case needs two commits:

```bash
git mv Player.cs player_tmp.cs
git mv player_tmp.cs player.cs
```

---

## 8. Recovering from a broken move

| Situation | Recovery |
|---|---|
| `.meta` deleted, still in git | `git checkout -- Assets/Path/Asset.prefab.meta` and reopen Unity |
| `.meta` deleted, never committed | References are lost. Reassign manually, or restore the whole folder from a backup |
| Folder moved outside Unity | Move it back to the original path, or restore from git |
| Scene shows `Missing Prefab` | The asset or its `.meta` is gone; restore it before touching the scene |
| Component shows `Missing (Mono Script)` | The script file was renamed without its class, or the class without its file |

Prevention is cheaper than repair: move inside Unity, commit `.meta`, and pull before reorganising.

---

## 9. Team workflow

1. Pull before moving or renaming anything.
2. Move in one commit that contains only that move.
3. Announce folder reorganisations: everyone has to pull before their next commit.
4. Never hand-merge scene or Prefab YAML; reopen in Unity and redo the change.
