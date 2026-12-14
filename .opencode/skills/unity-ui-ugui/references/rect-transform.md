# RectTransform, anchors and pivots

Reference for `unity-ui-ugui`. Almost every "the UI moves when I resize" bug is an anchor.

---

## 1. The four numbers

| Property | Meaning |
|---|---|
| `anchorMin` / `anchorMax` | Normalised point(s) in the parent (`0..1`). Equal = fixed point, different = stretch |
| `pivot` | The point of this element that stays put when it resizes |
| `anchoredPosition` | Offset from the anchor point (when anchors are equal) |
| `sizeDelta` | Size, but relative to the anchors when they stretch |
| `offsetMin` / `offsetMax` | Distance from each anchor edge; the clear way to set a stretch |

---

## 2. Anchor presets by intent

| Intent | anchorMin | anchorMax | pivot | Set |
|---|---|---|---|---|
| Fill parent | (0,0) | (1,1) | (0.5,0.5) | offsets 0 |
| Top bar, full width | (0,1) | (1,1) | (0.5,1) | height |
| Bottom bar, full width | (0,0) | (1,0) | (0.5,0) | height |
| Centre, fixed size | (0.5,0.5) | (0.5,0.5) | (0.5,0.5) | width/height |
| Bottom-right button | (1,0) | (1,0) | (1,0) | width/height, negative anchoredPosition |
| Left panel, full height | (0,0) | (0,1) | (0,0.5) | width |
| Corner badge | (1,1) | (1,1) | (1,1) | small offset |

The pivot matters as soon as the element changes size: a text label that grows pushes away from its pivot.

---

## 3. Stretch, done correctly

```csharp
// Fill the parent with a margin
rt.anchorMin = Vector2.zero;
rt.anchorMax = Vector2.one;
rt.offsetMin = new Vector2(16f, 16f);
rt.offsetMax = new Vector2(-16f, -16f);
```

`offsetMin` is measured from the bottom-left anchor, `offsetMax` from the top-right. A negative `offsetMax` pulls the right/top edge inward.

Do not use `anchoredPosition` and `sizeDelta` for a stretch: their meaning changes with the anchors and the result is unpredictable.

---

## 4. Size and content

| Situation | Setting |
|---|---|
| Fixed button | Anchors equal, `sizeDelta` = size |
| Button that hugs its text | `ContentSizeFitter` (both fit = preferred) |
| Text that wraps in a fixed box | Fixed width, `Vertical Fit = Preferred` |
| Image that keeps aspect | `AspectRatioFitter`, `Fit In Parent` |

---

## 5. Inside a Layout Group

A child of `VerticalLayoutGroup`, `HorizontalLayoutGroup` or `GridLayoutGroup` has its position and often its size owned by the group:

- `anchoredPosition` and `sizeDelta` are overwritten on the next rebuild.
- Per-child exceptions go in `LayoutElement` (`minWidth`, `preferredHeight`, `flexibleWidth`).
- Do not put a `ContentSizeFitter` on the child of a Layout Group: the two fight.

---

## 6. Common bugs

| Symptom | Cause | Fix |
|---|---|---|
| Element drifts when the window resizes | Anchors equal, anchoredPosition in pixels far from where it should be | Anchor to the correct edge |
| Text pushes a button off-centre | Pivot at centre, text grows | Pivot at the anchor edge |
| Panel shrinks when empty | `ContentSizeFitter` with no content | Set a minimum via `LayoutElement` |
| Scroll content does not grow | `ContentSizeFitter` on the scroll view instead of the content | Move it to `Content` |
| Child ignores anchors | Parent has a Layout Group | Use `LayoutElement` |
| Everything renders at 4× size | Parent scale not 1 | Reset scale; scale is not a layout tool |
| Canvas looks fine in Game view, off in the Editor | Scene view zoom, not a real bug | Check at the target resolution |
