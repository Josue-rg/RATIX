# Masks and queries

Reference for `unity-tags-layers`. `LayerMask` is an `int` bitfield; almost every filtering bug is a bit operation.

---

## 1. The mask is a bitfield

```
Layer 0  →  bit 0  →  0000...0001
Layer 5  →  bit 5  →  0000...100000
Layer 31 →  bit 31 →  1000...0000   (negative as int)
```

```csharp
LayerMask mask = LayerMask.GetMask("World_Static", "World_Dynamic");
int raw = mask.value;                 // same as (int)mask
bool contains = (mask.value & (1 << 8)) != 0;
```

Rules:

- `LayerMask.GetMask("A", "B")` accepts several names and is the safe way to build a mask.
- `LayerMask.NameToLayer("X")` returns `-1` when the Layer does not exist. Always check.
- `1 << 31` overflows into the sign bit. Never shift by a value you did not read from a defined Layer.
- `~mask` means "everything except these". `~` on the wrong side of the expression inverts the meaning silently.

```csharp
// Hit everything except UI and FX
int mask = ~LayerMask.GetMask("UI", "FX");

// Only these two
int mask = LayerMask.GetMask("World_Static", "World_Dynamic");
```

---

## 2. Operator precedence

```csharp
// Wrong: == binds tighter than &, so this compares to a bool
if (mask & 1 == 1) { }

// Right
if ((mask & (1 << layer)) != 0) { }
```

Wrap every bit operation in parentheses. The compiler will not warn about the wrong version in all cases, and the code still runs.

---

## 3. 3D queries

```csharp
// Raycast: the usual form
if (Physics.Raycast(origin, direction, out RaycastHit hit,
        distance, mask, QueryTriggerInteraction.Ignore))
{
    // hit.collider, hit.point, hit.normal
}

// Capsule cast: character controllers, thick rays
Physics.CapsuleCast(p1, p2, radius, direction, out hit, distance, mask);

// Overlap: buffered, no allocation per call
private readonly Collider[] _buffer = new Collider[16];

int count = Physics.OverlapSphereNonAlloc(center, radius, _buffer, mask,
    QueryTriggerInteraction.Ignore);
for (int i = 0; i < count; i++) { /* _buffer[i] */ }

// Several hits
int hits = Physics.RaycastNonAlloc(origin, direction, _hitBuffer, distance, mask);
```

Notes:

- `QueryTriggerInteraction.Ignore` vs `Collide` vs `UseGlobal`. Pass it explicitly: a global flip of `Physics.queriesHitTriggers` changes every query in the project.
- `Physics.Raycast` does **not** detect a collider whose interior contains the origin. If the ray starts inside a wall, it misses.
- Allocating variants (`OverlapSphere`, `RaycastAll`) are fine for occasional editor tools, not in `Update`.
- Newer Unity versions expose buffer overloads that replace the older `...NonAlloc` names; both avoid the allocation, so pick the one that compiles in your version.

## 4. 2D queries

```csharp
RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance, mask);
if (hit.collider != null) { }

int count = Physics2D.OverlapCircleNonAlloc(center, radius, _buffer2D, mask);
```

- `Physics2D.queriesHitTriggers` is separate from the 3D setting.
- `RaycastHit2D` is a struct and can be implicitly converted to `bool`, so `if (hit)` works.
- The 2D collision matrix is a different asset; disabling a 3D pair does nothing here.

---

## 5. Camera culling masks

```csharp
camera.cullingMask = LayerMask.GetMask("World_Static", "World_Dynamic", "Characters");
```

| Canvas render mode | Affected by culling mask |
|---|---|
| Screen Space - Overlay | No, drawn after the cameras |
| Screen Space - Camera | Not reliably; do not depend on it |
| World Space | Yes, behaves like any world object |

Legitimate uses: a minimap camera that only sees `MinimapOnly` markers, a reflection probe camera that excludes characters, a security-camera view that hides UI.

Illegitimate: using the culling mask to hide UI from an Overlay canvas. Disable the `Canvas` component or move it to a separate camera stack.

---

## 6. Common mistakes

| Code | Problem | Fix |
|---|---|---|
| `Physics.Raycast(o, d, out h, 10f)` | Mask omitted: defaults to `DefaultRaycastLayers` (everything except `Ignore Raycast`) | Pass the mask |
| `Physics.Raycast(o, d, out h, 10f, ~mask)` | Inverted | `mask` |
| `1 << LayerMask.NameToLayer(name)` | `-1` when missing, `31` overflows | Validate, or `GetMask` |
| `mask == (1 << layer)` | Fails when the mask has more than one bit | `(mask & bit) != 0` |
| Mask built once in `Awake` and a Layer added later | Stale mask | Build from names at use time, or rebuild on a project change |
| `Physics.OverlapSphere` in `Update` | Allocation per frame | Buffer overload |
| Relying on `Physics.queriesHitTriggers` | Global, changes under you | Explicit `QueryTriggerInteraction` |
| Layer name as a string in gameplay code | Rename breaks it silently | `LayerMask` field |
