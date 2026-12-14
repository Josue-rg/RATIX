---
name: unity-project-structure
metadata:
  category: project-assets
description: Keeps a Unity project's folders, assets, third-party packages, sandbox scenes and naming clean while protecting .meta GUIDs, git hygiene and build settings. Use when creating or reorganizing Assets folders, moving or renaming assets, isolating Asset Store imports, separating prototype scenes from production, or fixing broken references after a file move.
---

# Project structure

## Purpose

A Unity project is a **database of assets identified by GUID**, not a folder of files. Everything below follows from that one fact.

Structure has one test: **a new team member clones the repo, opens it, and every reference still works.** If a `.meta` is missing, a folder vanished or a path is too long, that test fails.

## When this applies

- Creating a project, or fixing one that grew without a plan.
- Moving, renaming or deleting assets or folders.
- Importing an Asset Store package or a third-party plugin.
- Separating prototypes and sandbox scenes from production.
- Broken references after a reorganisation.

## When it does not apply

| If the job is… | Use |
|---|---|
| Naming inside C#: namespaces, class names, file layout | `unity-code-conventions` (planned) |
| Import settings for models, textures, audio | `unity-asset-import` (planned) |
| Scene composition and containers | `unity-scene-hierarchy` |
| Prefab folders and Variant organisation | `unity-prefabs` |

---

## Rule 1: every asset has a `.meta`, and it travels with it

`Player.prefab` has a sibling `Player.prefab.meta` that stores the **GUID**. Every scene, Prefab and ScriptableObject references that GUID, not the path.

| Action | Result |
|---|---|
| Move inside the Project window | GUID preserved, references keep working |
| Move file and `.meta` together outside Unity | Usually preserved, but easy to break |
| Move the file, leave the `.meta` behind | New GUID: **every reference breaks** |
| Delete a `.meta` | Same as above; Unity regenerates it on next import |
| Copy a folder without its `.meta` | Duplicates with new GUIDs, references go to the original |
| Revert `.meta` files from git | GUID churn, broken references |

**Rules:**

1. Move and rename **from the Project window**, or with `AssetDatabase` in an Editor script.
2. **Commit `.meta` files.** Without them the project is not reproducible.
3. Never edit a `.meta` by hand except to fix a documented GUID problem.
4. Never `.gitignore` a `.meta`.

## Rule 2: your content, third-party content and sandbox are three different worlds

```
Assets/
├── _Project/            your game: scripts, prefabs, scenes, data
│   ├── Art/
│   ├── Audio/
│   ├── Data/
│   ├── Prefabs/
│   ├── Scenes/
│   ├── Scripts/
│   └── Sandbox/         prototypes, never in Build Settings
├── ThirdParty/          Asset Store, downloaded packages
├── Plugins/             native libraries and DLLs
└── Settings/            render pipeline, input, quality assets
```

- **_Project** keeps your work grouped and usually shows first in the Project window; it also separates it from anything you did not write.
- **ThirdParty** can be deleted, updated or replaced without touching your code.
- **Sandbox** keeps prototypes out of the final build and out of code review.
- **Plugins** is a Unity special folder: native `.dll`, `.so`, `.aar`, `.framework`.

Folder depth: keep it under 4 levels from `Assets/`. Windows still limits paths to 260 characters by default, and build tools fail on deep paths with cryptic errors.

Full layout, including feature-based and type-based variants: `references/folder-layout.md`.

---

## Rule 3: naming

| Rule | Why |
|---|---|
| No spaces | Breaks command-line tools, CI scripts, `git` paths |
| No accents or `ñ` | Encoding issues in builds, tooling and CI |
| No `(1)`, `Copy`, `Final`, `Final2` | Versioning belongs to git |
| `PascalCase` for folders and assets | Consistent sorting and search |
| `snake_case` only for data files if you already use it | Pick one and never mix |
| The script file name **equals** the class name | Required for `MonoBehaviour` and `ScriptableObject`; a plain C# class is free to differ |

The last one is not cosmetic: rename `PlayerController.cs` to `Player.cs` without renaming the class and every component using it becomes `Missing (Mono Script)`.

Case: Windows is case-insensitive, Linux and macOS are case-sensitive. `Player.cs` and `player.cs` can coexist on Windows and break the build on CI. Rename case-only files with `git mv` (two steps) so git records it.

---

## Rule 4: special folders mean something

Unity treats certain folder names as configuration, not as organisation.

| Folder | Meaning | Rule |
|---|---|---|
| `Editor/` | Code compiled only in the Editor | Anything using `UnityEditor` goes here |
| `Resources/` | Loaded by string path, **always included in the build** | Avoid unless you need runtime loading by name |
| `StreamingAssets/` | Copied verbatim into the build | For videos, external data, files read at runtime |
| `Plugins/` | Native plugins and managed DLLs | Platform subfolders: `Android/`, `iOS/`, `x86_64/` |
| `Gizmos/` | Icons for `Gizmos.DrawIcon` | Assets only |
| `Editor Default Resources/` | Resources for Editor tools | Not for game assets |
| `Packages/` | Package Manager manifest and packages | Never edit `Library/PackageCache` |
| `Library/`, `Temp/`, `Logs/`, `Obj/` | Generated by Unity | Never edited, never committed |

`Resources/` deserves emphasis: **everything inside it ships in the build**, even if nothing loads it. It also has no compile-time safety — a renamed asset returns `null` at runtime. Prefer serialized references, and Addressables only when you genuinely need dynamic loading.

Details and the `Assembly-CSharp` problem: `references/special-folders.md`.

---

## Rule 5: git hygiene

| File | Purpose |
|---|---|
| `.gitignore` | Exclude `Library/`, `Temp/`, `Logs/`, `Obj/`, `Build/`, `UserSettings/`, `*.csproj`, `.vs/` |
| `.gitattributes` | Mark binaries (`*.fbx`, `*.psd`, `*.wav`) as binary or LFS |
| `.meta` files | **Committed**, always |
| Editor settings | Asset Serialization: **Force Text**, Version Control: **Visible Meta Files** |

Text serialization makes scenes and Prefabs diffable and mergeable. Visible meta files make GUIDs explicit in the repository.

Large binaries (models, textures, audio, video) belong in **Git LFS**. Without it, a 2 GB `.fbx` history is permanent.

Git does **not** track empty folders. Unity creates a `Folder.meta` next to each folder, so committing the `.meta` is what preserves an otherwise empty folder on clone.

Full setup, LFS patterns and recovery: `references/meta-and-git.md`.

---

## Rule 6: assemblies are part of the structure

By default, every runtime script compiles into `Assembly-CSharp`. Change one file and the whole assembly recompiles.

| Situation | Action |
|---|---|
| Prototype, under ~50 scripts | No assembly definitions needed |
| Real project | One runtime asmdef per area, one Editor asmdef per area |
| Editor tooling | Always its own `Editor` asmdef |

This is structure (where the `.asmdef` lives and what references what), not style. Conventions for naming and contents of the assemblies go to `unity-code-conventions` (planned).

---

## Verification before delivery

- [ ] Every moved asset kept its `.meta`, and the `.meta` is staged in git.
- [ ] No asset moved outside Unity.
- [ ] No space, accent or `(1)` in a new path.
- [ ] Every new script file has the same name as its class.
- [ ] Third-party assets stayed inside `ThirdParty/`, unmodified.
- [ ] Test scenes live in `Sandbox/` and are not in Build Settings.
- [ ] No new asset inside `Resources/` without a runtime-loading reason.
- [ ] Path depth under 4 levels.
- [ ] `.gitignore` still excludes `Library/`, `Temp/`, `Logs/`, `Build/`.

## Delivery

1. **Created/changed** — folders, moved assets, sandbox and third-party isolation.
2. **Location** — exact `Assets/` paths.
3. **How to edit** — Project window; Build Settings if a scene moved.
4. **Still manual** — references to re-check after a move, and any package import still pending.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| Moving assets in Explorer | The `.meta` gets left behind → new GUID → broken refs | Project window or `AssetDatabase` |
| Ignoring `.meta` in git | Clone produces a broken project | Commit every `.meta` |
| Importing the Asset Store into `Assets/` root | Mixes with your code, impossible to update | Import into `ThirdParty/` |
| Editing inside a third-party folder | Breaks on the next update | Copy what you need into `_Project/` |
| Putting level textures in `Resources/` | Ships unused, slows startup | Serialized references |
| Prototypes next to production scenes | They end up in the build | `Sandbox/` |
| `Player Controller (1).cs` | Spaces, parentheses, duplicates | `PlayerController.cs` |
| Renaming a script without the class | `Missing (Mono Script)` everywhere | Rename both |
| Deep nesting | Windows path limit, unreadable Project window | Max 4 levels |
| Everything in one assembly | Full recompile per edit | Assembly definitions |

## References

| File | Read it when… |
|---|---|
| `references/folder-layout.md` | Designing a project layout, or deciding type-based vs feature-based |
| `references/meta-and-git.md` | `.meta` problems, git setup, LFS, moving assets, recovering references |
| `references/special-folders.md` | `Editor/`, `Resources/`, `StreamingAssets/`, `Plugins/`, asmdefs |
