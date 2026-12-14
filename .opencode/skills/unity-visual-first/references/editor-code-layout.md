# Editor code layout

Reference for `unity-visual-first`. Code that references `UnityEditor` cannot ship; how you separate it decides whether the build compiles.

---

## 1. The rule

Anything that touches `UnityEditor` must live in:

1. a folder named `Editor`, **or**
2. an assembly definition whose platform is Editor only.

If it does neither, the build fails with `The type or namespace name 'UnityEditor' could not be found`.

---

## 2. Option A — `Editor` folder (small projects)

```
Assets/
├── Scripts/
│   ├── Player/
│   │   └── PlayerController.cs        runtime
│   └── Editor/
│       └── PlayerControllerEditor.cs  editor only
└── Editor/
    └── LevelTools.cs                  editor only
```

- Any `Editor` folder anywhere under `Assets` is compiled into the Editor assembly.
- No configuration needed.
- Any script inside can use `UnityEditor` freely.

Use this until the project has several assemblies or long compile times.

---

## 3. Option B — Assembly Definitions (scalable)

```
Assets/
├── Scripts/
│   ├── Game.Runtime.asmdef            no Editor reference
│   └── Player/
│       └── PlayerController.cs
└── Editor/
    ├── Game.Editor.asmdef            includePlatforms: ["Editor"]
    └── LevelTools.cs
```

`Game.Editor.asmdef`:

```json
{
  "name": "Game.Editor",
  "references": ["Game.Runtime"],
  "includePlatforms": ["Editor"],
  "excludePlatforms": []
}
```

- `includePlatforms: ["Editor"]` is the part that keeps it out of the build.
- The Editor assembly must reference the runtime assembly to see its types.
- The runtime assembly must **not** reference the Editor one.

Benefits: faster incremental compiles, and the compiler refuses to let runtime code touch editor code.

---

## 4. `#if UNITY_EDITOR` is not a substitute

```csharp
#if UNITY_EDITOR
using UnityEditor;
#endif

public class Foo : MonoBehaviour
{
#if UNITY_EDITOR
    void OnValidate() { UnityEditor.EditorUtility.SetDirty(this); }
#endif
}
```

This compiles for the build, but:

- The runtime assembly still contains editor-shaped code, which invites mistakes outside the guard.
- Team members forget the guard on the next method.
- It hides the fact that the tooling should be a separate assembly.

Use it for one-line hooks (`OnValidate`, a `[ContextMenu]`), not for editor tooling. Anything larger belongs in `Editor/`.

---

## 5. How to verify

| Check | How |
|---|---|
| No `UnityEditor` in runtime | `rg "using UnityEditor" Assets --glob "!**/Editor/**"` |
| Build still compiles | Switch platform, or make a development build |
| Assembly separation | Select the runtime `.asmdef`, confirm no Editor reference |
| Editor tool not shipped | Inspect the build log, or search the built assembly for the tool's types |

The grep is the cheapest and catches 95% of cases.

---

## 6. Common mistakes

| Mistake | Result |
|---|---|
| Editor script outside `Editor/` | Build fails |
| `using UnityEditor` inside a runtime script | Build fails |
| Editor asmdef without `includePlatforms: ["Editor"]` | Ships editor code, fails the build |
| Runtime asmdef referencing the Editor asmdef | Build fails, circular by design |
| Editor asmdef not referencing the runtime asmdef | Tool cannot see the game types |
| An `Editor` folder nested inside a package or plugin | Rules differ; follow the package's asmdef |
| Tooling in `Assets/Plugins` | Imported as a plugin assembly; editor-only rules may not apply |

---

## 7. Checklist

- [ ] Every file using `UnityEditor` is under an `Editor` folder or an Editor asmdef.
- [ ] No runtime assembly references an Editor assembly.
- [ ] The Editor assembly references the runtime assembly it operates on.
- [ ] `#if UNITY_EDITOR` used only for small hooks, not for tooling.
- [ ] The project still builds for the target platform.
