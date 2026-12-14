# Folder layout

Reference for `unity-project-structure`. Two layouts work; pick one and stay consistent.

---

## 1. Type-based (default for small and medium projects)

```
Assets/
├── _Project/
│   ├── Art/
│   │   ├── Characters/
│   │   ├── Environment/
│   │   ├── Props/
│   │   ├── VFX/
│   │   └── UI/
│   ├── Audio/
│   │   ├── Music/
│   │   ├── SFX/
│   │   └── Mixers/
│   ├── Data/
│   │   ├── Enemies/
│   │   ├── Items/
│   │   └── Waves/
│   ├── Prefabs/
│   │   ├── Enemies/
│   │   ├── Player/
│   │   └── Environment/
│   ├── Scenes/
│   │   ├── Bootstrap.unity
│   │   ├── MainMenu.unity
│   │   └── Gameplay_Forest_01.unity
│   ├── Scripts/
│   │   ├── Gameplay/
│   │   ├── UI/
│   │   └── Editor/          editor-only code
│   └── Sandbox/             prototypes, never in Build Settings
├── ThirdParty/
├── Plugins/
└── Settings/                URP assets, input actions, quality
```

Advantages: easy to find "all models", "all scenes". Works well up to a few thousand assets and a handful of systems.

---

## 2. Feature-based (teams and large projects)

```
Assets/
├── _Project/
│   ├── Core/                bootstrapping, services, shared utilities
│   ├── Combat/
│   │   ├── Art/
│   │   ├── Audio/
│   │   ├── Data/
│   │   ├── Prefabs/
│   │   ├── Scripts/
│   │   └── Combat.asmdef
│   ├── Inventory/
│   ├── UI/
│   └── Sandbox/
├── ThirdParty/
└── Plugins/
```

Advantages: each feature is self-contained, an assembly boundary is obvious, and deleting a feature is one folder. Cost: the same asset type lives in several places.

**Never mix both.** A project that is half by type and half by feature is a project nobody searches.

---

## 3. Where each asset type goes

| Asset | Location | Note |
|---|---|---|
| Scenes | `Scenes/` | Boot scene first in Build Settings |
| Prefabs | `Prefabs/<Type>/` | Naming from `unity-prefabs` |
| ScriptableObjects | `Data/<Type>/` | One folder per definition type |
| Materials | Next to the models, or `Art/Materials/` | Pick one |
| Shaders | `Art/Shaders/` or the render pipeline folder | |
| Textures | `Art/Textures/<Type>/` | Source `.psd` may live outside `Assets` |
| Animations | `Art/Animations/` or next to the character | |
| Audio | `Audio/SFX/`, `Audio/Music/` | Mixers in their own folder |
| Editor tools | `Scripts/Editor/` or a feature `Editor/` | Must be `Editor` |
| Third-party | `ThirdParty/<Vendor>/` | Never reorganise inside |
| Native plugins | `Plugins/<Platform>/` | `Android/`, `iOS/`, `x86_64/` |

---

## 4. Depth and path length

```
Assets/_Project/Prefabs/Enemies/Enemy_Grunt.prefab     4 levels   ok
Assets/_Project/Art/Characters/Enemies/Grunt/Materials/ 6 levels  too deep
```

- Keep it at **4 levels or fewer** under `Assets/`.
- Windows default path limit is 260 characters; deep folders plus long asset names hit it during builds and library imports.
- Unity can use long paths if enabled in Windows, but CI machines often cannot.

---

## 5. Sandbox

```
Assets/_Project/Sandbox/
├── Sandbox_EnemyAI.unity
├── Sandbox_Combat.unity
└── Prefabs/
```

Rules:

- Prefixed `Sandbox_` or `Test_`.
- Never added to Build Settings.
- Safe to delete before a release.
- Promotion rule: if a sandbox scene becomes a real level, move it to `Scenes/` and rename it.

Keeping prototypes in `Sandbox/` is what stops them from appearing in the build or in a code review.

---

## 6. Third party

```
Assets/ThirdParty/
├── DOTween/
├── KinematicCharacterController/
└── UnityTechnologies/
```

- One folder per vendor or package.
- Do not edit files inside; changes are lost on update.
- If a script must be customised, copy it into `_Project/` and adjust the references.
- Asset Store imports often include their own `Editor/` and `Plugins/` folders. Do not move them individually: import into `ThirdParty/` and let the package keep its structure.

---

## 7. Settings

Keep project settings assets out of `_Project/Art`:

```
Assets/Settings/
├── URP/
│   ├── URP-HighFidelity.asset
│   └── URP-Renderer.asset
├── Input/
│   └── PlayerControls.inputactions
└── Quality/
```

`ProjectSettings/` (next to `Assets/`, not inside) holds scenes list, physics, tags and layers. It is versioned and shared by everyone.
