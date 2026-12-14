# Special folders and assemblies

Reference for `unity-project-structure`. Some folder names are configuration: Unity changes how it compiles or ships based on them.

---

## 1. Folders with meaning

| Folder | What Unity does | Use it for |
|---|---|---|
| `Editor/` | Compiles into an Editor-only assembly | Code that uses `UnityEditor` |
| `Resources/` | **Everything ships**, loaded by string path | Small runtime-loaded assets, never large ones |
| `StreamingAssets/` | Copied verbatim, not imported | Videos, external config, files read at runtime |
| `Plugins/` | Native and managed plugins, platform rules | `.dll`, `.so`, `.aar`, `.framework` |
| `Gizmos/` | Icons for `Gizmos.DrawIcon` | Editor visuals |
| `Editor Default Resources/` | Assets for Editor tools | Editor-only UI images |
| `Packages/` | Package Manager manifest and local packages | Dependencies |

Any folder named `Editor` at any depth triggers the Editor assembly. `Scripts/Editor/` and `Features/Combat/Editor/` both work.

---

## 2. `Resources/` — the expensive one

```csharp
var prefab = Resources.Load<GameObject>("Enemies/Grunt");
```

- Everything inside `Resources/` is **included in the build**, whether or not it is used.
- Loading is by string: rename the asset and you get `null` at runtime, with no compile error.
- It slows startup and inflates the build.

| Need | Use |
|---|---|
| A reference known at design time | Serialized field |
| A Prefab chosen by config | Serialized field on a ScriptableObject |
| Content loaded by name at runtime, large | Addressables |
| Truly tiny, always-needed assets | `Resources/` is acceptable |

Rule: **no level textures, audio or models in `Resources/`.** If you are already there, migrate to serialized references first; Addressables only if the project actually needs dynamic loading.

---

## 3. `StreamingAssets/`

Files are copied as-is; Unity does not import them. They are read with `Application.streamingAssetsPath`.

| Platform | Access |
|---|---|
| Windows / macOS / Linux | Normal file path, `File.ReadAllBytes` works |
| Android | Inside the APK/AAB; use `UnityWebRequest` with a `jar:file://` URL |
| iOS | Read-only bundle path |

Use for: intro videos, external JSON that must be editable after the build, mod content.

Do not use for: anything that needs import settings (textures, audio clips), anything addressed by GUID.

---

## 4. `Plugins/`

```
Assets/Plugins/
├── Android/
│   └── mylibrary.aar
├── iOS/
│   └── MyFramework.framework
└── x86_64/
    └── native.dll
```

- Platform subfolders control which platform gets which binary.
- Managed `.dll` files placed here are available to scripts.
- Adding an `.asmdef` changes what references the plugin; check "Auto Reference" in the plugin inspector.

Do not put ordinary gameplay scripts here. The folder is for binaries, not for organisation.

---

## 5. Assemblies: why and how

By default:

| Code | Compiles into |
|---|---|
| Runtime scripts with no `.asmdef` | `Assembly-CSharp` |
| Scripts under `Editor/` with no `.asmdef` | `Assembly-CSharp-Editor` |

The problem: **one change recompiles the whole assembly**. On a project with 500 scripts, every save costs seconds, and every script can reference every other script (no boundaries at all).

An assembly definition (`.asmdef`) is a JSON file that splits compilation:

```json
{
  "name": "Game.Combat",
  "rootNamespace": "Game.Combat",
  "references": ["Game.Core"],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "autoReferenced": true
}
```

Editor assembly:

```json
{
  "name": "Game.Combat.Editor",
  "references": ["Game.Combat", "Game.Core"],
  "includePlatforms": ["Editor"]
}
```

Rules:

| Rule | Why |
|---|---|
| One runtime asmdef per area (`Game.Core`, `Game.Combat`, `Game.UI`) | Change one area, recompile one area |
| One Editor asmdef per area | Keeps `UnityEditor` out of runtime |
| Editor asmdef references the runtime it operates on | Otherwise it cannot see the types |
| Runtime asmdefs never reference the Editor one | Build would fail |
| `autoReferenced: true` on shared assemblies | The predefined assemblies (`Assembly-CSharp`) reference it automatically; other asmdefs still need an explicit entry in `references` |
| Add asmdefs when the project passes ~50 scripts | Below that, the overhead is not worth it |

Pitfall: after adding an asmdef, code that "suddenly cannot find" a type usually needs an explicit reference or the package's assembly (for example `Unity.TextMeshPro`).

---

## 6. `Packages/` and `Library/`

| Path | Content | Touch it? |
|---|---|---|
| `Packages/manifest.json` | Package list and versions | Yes, versioned |
| `Packages/packages-lock.json` | Resolved versions | Commit, do not edit by hand |
| `Library/PackageCache/` | Downloaded package source | **Never** edit or commit |
| `Library/` | Import cache, artefact database | Never commit |

To customise a package, use an embedded package (copy it into `Packages/`), not an edit inside `Library`.

---

## 7. Checklist

- [ ] Every file using `UnityEditor` is under an `Editor` folder.
- [ ] No large asset in `Resources/`.
- [ ] `StreamingAssets/` contains only files that must be read as-is.
- [ ] Native binaries are under `Plugins/<Platform>/`.
- [ ] Assemblies split by area once the project grows.
- [ ] Every Editor assembly references its runtime assembly.
