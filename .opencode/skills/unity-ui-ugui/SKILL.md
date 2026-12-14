---
name: unity-ui-ugui
metadata:
  category: rendering
description: Builds responsive uGUI screens with correct RectTransform anchors, Canvas Scaler settings, Layout Groups, nested canvases and tab structures, keeping layout separate from game logic. Use when creating a menu, HUD, pause screen or settings panel, when a UI breaks on another resolution or aspect ratio, or when a Canvas causes performance drops.
---

# UI with uGUI

## Purpose

A uGUI screen is **layout data**, not a set of pixel positions. Anchors decide how it survives a different resolution; nesting decides whether it is cheap.

Two rules outrank the rest:

1. **Nothing inside a screen uses fixed pixel positions** unless it is genuinely fixed (a logo, a crosshair centre).
2. **The UI is built in the scene or a Prefab**, never assembled from code (`unity-visual-first`).

## When this applies

- Creating a menu, HUD, pause screen, settings panel or inventory.
- The UI looks right at 1920×1080 and breaks on a phone or an ultrawide.
- A Canvas rebuilds every frame and costs milliseconds.
- Adding tabs, popups or screen transitions.

## When it does not apply

| If the job is… | Use |
|---|---|
| UI Toolkit (UXML/USS) | `unity-ui-toolkit` (planned) |
| World-space UI attached to characters | This skill, with a World Space `Canvas` |
| Material and shader problems on UI | `unity-rendering` |
| Knowing which screen is open, game state | `unity-script-architecture` |
| Which EventSystem survives a scene load | `unity-scene-loading` |

---

## Decision: uGUI or UI Toolkit?

| Need | uGUI | UI Toolkit |
|---|---|---|
| Screen-space menus, HUD, mobile UI | ✔ | ✔ |
| Animation of individual elements with Animator | ✔ | Limited |
| World-space UI on 3D objects | ✔ | No |
| Dense editor-style layouts, tables, lists of hundreds of rows | | ✔ |
| USS styles, flexbox, reusable stylesheets | | ✔ |
| Team already knows one | Use that one | Use that one |

Do not mix both in the same screen. Pick per project if possible.

---

## Canvas structure

```
UI
├── Canvas_HUD            (Screen Space - Overlay)
│   └── CanvasGroup
│       ├── HealthBar
│       ├── AmmoCounter
│       └── Crosshair
├── Canvas_Pause          (Overlay, disabled by default)
├── Canvas_Settings
└── EventSystem
```

| Render mode | Use |
|---|---|
| Screen Space - Overlay | Most UI. No camera needed, drawn on top |
| Screen Space - Camera | When the UI must sit in front of a specific camera (3D depth, post effects on UI) |
| World Space | UI attached to objects in the scene |

Rules:

1. **One Canvas per screen**, plus **nested Canvases for elements that change every frame** (health bar, timer). A nested Canvas isolates its rebuild from the rest.
2. **Disable the screen root, not every child.** `SetActive(false)` on the Canvas root is one operation.
3. **`CanvasGroup` for fading and interaction blocking.** `alpha = 0` and `interactable = false` without disabling the object, so tweens keep working.
4. **One `EventSystem` active across the loaded scenes.** Two means double clicks and broken input. With a Bootstrap, it lives there.

---

## Canvas Scaler

| Mode | Use |
|---|---|
| **Scale With Screen Size** | Default for every game UI |
| Constant Pixel Size | Tools and debug overlays only |
| Constant Physical Size | Physical-millimetre UI, rare |

Typical setup:

| Setting | Value |
|---|---|
| Reference Resolution | 1920 × 1080 |
| Screen Match Mode | Match Width Or Height |
| Match | `0` scales with width, `1` with height, `0.5` balanced. Choose by which dimension must not overflow, then test portrait and ultrawide |

Match is the setting that decides whether the UI grows by width or by height on a different aspect ratio. 0.5 is balanced; the value is a design decision, not a default to ignore.

Details and safe area: `references/canvas-and-scaling.md`.

---

## RectTransform: anchors first

```csharp
// Full-screen panel
var rt = panel.rectTransform;
rt.anchorMin = Vector2.zero;
rt.anchorMax = Vector2.one;
rt.offsetMin = Vector2.zero;
rt.offsetMax = Vector2.zero;
```

| Intent | Anchor setup |
|---|---|
| Fill the parent | Min `(0,0)`, Max `(1,1)`, offsets 0 |
| Top bar full width | Min `(0,1)`, Max `(1,1)`, height via size |
| Centred fixed element | Min = Max = `(0.5,0.5)`, pivot `(0.5,0.5)` |
| Bottom-right button | Min = Max = `(1,0)`, pivot `(1,0)` |
| Left column, fixed width, full height | Min `(0,0)`, Max `(0,1)`, width via sizeDelta |

The `pivot` is the point that stays fixed when the element resizes. A button anchored bottom-right with a centre pivot moves when its text grows.

Anchors in detail, with the offset math: `references/rect-transform.md`.

---

## Layout Groups

Use them for anything that is a list, a grid or a row of buttons.

| Component | Use |
|---|---|
| `VerticalLayoutGroup` | Menus, settings rows, chat |
| `HorizontalLayoutGroup` | Toolbars, tab bars |
| `GridLayoutGroup` | Inventories, galleries |
| `LayoutElement` | Min / preferred / flexible size per child |
| `ContentSizeFitter` | The parent grows with its content |

Rules:

1. **Never set `anchoredPosition` on a child of a Layout Group.** The group owns it and overwrites it.
2. **`ContentSizeFitter` on a scroll content, not on the scroll view.** `Vertical Fit = Preferred Size`.
3. **`LayoutElement` for exceptions**, not for everything.
4. Layout Groups rebuild the canvas on change: do not use them for elements that change every frame.

---

## Screens and tabs

```
Canvas_Settings
├── Panel_Settings
│   ├── TabBar          (Toggle group: Audio, Video, Controls)
│   └── Content
│       ├── Panel_Audio
│       ├── Panel_Video
│       └── Panel_Controls     (only one active)
```

| Rule | Why |
|---|---|
| One sub-container per tab | No duplicated canvases, no orphan elements |
| One `ToggleGroup` | Only one tab active is the group's job |
| Show/hide panels, do not recreate them | Rebuilding loses scroll position and focus |
| Tab content in its own Prefab if it is large | Keeps the parent screen readable |

A screen is a **Prefab**. Opening a screen means instantiating or activating it, not building it in code.

Screens, transitions and safe area: `references/screens-and-tabs.md`.

---

## Separation: layout vs logic

| Layer | Contains |
|---|---|
| Prefab / scene | Panels, buttons, anchors, layout, styles |
| View script | References to the widgets, shows and hides, exposes events |
| Game logic | Health, score, inventory rules — no knowledge of the UI |

```csharp
public class HealthBarView : MonoBehaviour
{
    [SerializeField] private Image _fill;

    public void Set(float normalized) => _fill.fillAmount = Mathf.Clamp01(normalized);
}
```

The gameplay system calls `Set`; it does not know `Image`, `fillAmount` or the Canvas. That is the whole point of the separation.

---

## Performance

| Problem | Fix |
|---|---|
| Canvas rebuilds every frame | Split dynamic elements into their own nested Canvas |
| Text updated every frame | Update only when the value changes |
| Decorative images block clicks | `Raycast Target = false` on non-interactive graphics |
| One canvas for a 200-row list | Virtualise, or use UI Toolkit |
| Many different sprites | Sprite atlas |

---

## Verification before delivery

- [ ] Every element has intentional anchors, not default centre.
- [ ] Canvas Scaler is Scale With Screen Size with a reference resolution.
- [ ] Layout Groups own their children's positions.
- [ ] No fixed pixel positions on responsive elements.
- [ ] Dynamic elements sit in their own nested Canvas.
- [ ] `Raycast Target` off on decorative graphics.
- [ ] One `EventSystem` active across the loaded scenes.
- [ ] Each screen is a Prefab and is activated, not built in code.
- [ ] Tabs are sub-containers with one `ToggleGroup`.
- [ ] `Tools > Audit > UI` reports one EventSystem and no missing scalers (`tools/unity-audits/UIAudit.cs`).

## Delivery

1. **Created/changed** — screens, canvases, tabs, layouts.
2. **Location** — `Assets/` Prefab paths; the Canvas in the scene.
3. **How to edit** — the screen Prefab (anchors, scaler, layout groups); the Canvas Scaler in the Inspector.
4. **Still manual** — checking other resolutions and the safe area, and assigning references inside the Prefab.

## Anti-patterns

| Anti-pattern | Why it hurts | Do this instead |
|---|---|---|
| Fixed pixel positions | Breaks at any other resolution | Anchors and layout groups |
| Default anchors everywhere | Everything piles at the centre | Anchor by intent |
| Building UI in code | Not editable, not art-directable | Prefab or scene |
| One Canvas for everything | Every change rebuilds everything | Split by update frequency |
| `anchoredPosition` inside a Layout Group | Overwritten on rebuild | Let the group position it |
| Text updated in `Update` | Rebuild per frame | Update on change |
| `Raycast Target` on everything | Blocks clicks, costs raycasts | Disable on decoration |
| Two `EventSystem`s | Double input | One active, in the Bootstrap |
| Recreating a screen to reset it | Loses state, costs allocations | Reset values |

## References

| File | Read it when… |
|---|---|
| `references/rect-transform.md` | Anchors, pivots and offsets are not doing what you expect |
| `references/canvas-and-scaling.md` | Resolution, aspect ratio, match mode, safe area |
| `references/screens-and-tabs.md` | Screen management, tabs, transitions, popups |
