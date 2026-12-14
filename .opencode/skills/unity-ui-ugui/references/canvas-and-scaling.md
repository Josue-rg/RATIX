# Canvas, scaling and safe area

Reference for `unity-ui-ugui`. The Canvas decides how the UI is drawn; the Scaler decides how it survives another device.

---

## 1. Render modes

| Mode | Needs | Use |
|---|---|---|
| Screen Space - Overlay | Nothing | Most menus, HUD, mobile |
| Screen Space - Camera | A camera + plane distance | UI with 3D depth or post-processing |
| World Space | Nothing | UI attached to objects, health bars |

Overlay ignores camera culling masks entirely. If the UI must be hidden from a camera, it is not Overlay.

---

## 2. Canvas Scaler

### Scale With Screen Size

| Setting | Typical |
|---|---|
| Reference Resolution | 1920 × 1080 (or the design resolution) |
| Screen Match Mode | Match Width Or Height |
| Match | 0.5 landscape balanced; 1.0 height critical; 0.0 width critical |

How match works: at `0` the UI scales with width, at `1` with height, at `0.5` with a blend. Neither is universally right: `0` guarantees content fits horizontally, `1` vertically. Choose by which dimension must not overflow, then test portrait, ultrawide and 4:3.

### When to use the other modes

| Mode | Use |
|---|---|
| Constant Pixel Size | Debug overlays, tools that must stay 1:1 |
| Constant Physical Size | UI specified in millimetres (rare) |

---

## 3. Reference resolution and design

- Design the screens at the **reference resolution**.
- Anything anchored to an edge must survive a much wider or taller screen.
- A 21:9 ultrawide with match `1` crops the sides; with match `0` adds empty space. Decide which is acceptable.
- Safe area is not the same as aspect ratio: notches and rounded corners cut the usable rectangle.

---

## 4. Safe area

```csharp
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    RectTransform _rt;
    Rect _last;

    void Awake() => _rt = GetComponent<RectTransform>();

    void Update()
    {
        if (Screen.safeArea == _last) return;
        _last = Screen.safeArea;

        var min = _last.position;
        var max = _last.position + _last.size;
        min.x /= Screen.width;  min.y /= Screen.height;
        max.x /= Screen.width;  max.y /= Screen.height;

        _rt.anchorMin = min;
        _rt.anchorMax = max;
        _rt.offsetMin = Vector2.zero;
        _rt.offsetMax = Vector2.zero;
    }
}
```

Apply it to a child container of the Canvas, not the Canvas itself, so backgrounds can still bleed to the edges.

---

## 5. Testing

| Test | Why |
|---|---|
| 1920 × 1080 | Reference |
| 2560 × 1080 (ultrawide) | Horizontal stretch |
| 1080 × 1920 (portrait) | Vertical stretch |
| 2340 × 1080 (phone with notch) | Safe area |
| 4:3 | Legacy monitors, tablets |

In the Game view, add custom resolutions rather than resizing the window: resizing the Editor window changes the aspect in ways that are hard to reproduce.

---

## 6. Canvas and rebuilds

A Canvas rebuild regenerates the mesh and the batches for **every element in that canvas**.

| Cause | Effect |
|---|---|
| Any element moves, changes text or colour | Full canvas rebuild |
| A nested Canvas | Only that canvas rebuilds |
| Layout Groups | Rebuild on any child change |
| `Raycast Target` on decorative images | Extra raycasts every click |

Practical split:

```
Canvas_HUD
├── Static          (icons, frames: rebuilt rarely)
└── Canvas_Dynamic  (health bar, timer: rebuilt every frame)
    └── ...
```

The nested Canvas is the difference between a 6 ms stall every frame and none.

---

## 7. Checklist

- [ ] Scaler on Scale With Screen Size with a deliberate match value.
- [ ] Tested at ultrawide, portrait and 4:3.
- [ ] Safe area applied on mobile.
- [ ] Dynamic elements in a nested Canvas.
- [ ] `Raycast Target` disabled on decoration.
- [ ] Screen Space - Camera only when the depth is needed.
