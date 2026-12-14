# Hot loops and allocations

Reference for `unity-script-architecture`. Everything here runs 60+ times per second; a 48-byte allocation per frame is 2.8 KB/s and a GC spike every few seconds.

---

## 1. Measure before optimizing

| Tool | Use |
|---|---|
| Profiler → CPU | Which method costs time |
| Profiler → GC Alloc column | Which method allocates per frame |
| `ProfilerMarker` | Label your own systems: `Unity.Profiling` |
| Deep Profile | Last resort: very slow, changes the result |

The GC Alloc column in the Profiler is the fastest audit: sort by allocation and anything in `Update` is a bug.

```csharp
using Unity.Profiling;

static readonly ProfilerMarker s_tick = new("Enemy.Tick");

void Update()
{
    using (s_tick.Auto()) { /* work */ }
}
```

---

## 2. Allocation sources

| Source | Cost | Fix |
|---|---|---|
| `new List<T>()`, `new T[]` per frame | The list plus the backing array | Reuse a field; `Clear()` and refill |
| LINQ (`Where`, `Select`, `Any`) | Enumerator, delegate, closure | `for` loop |
| String concatenation, `$"..."` | One or more strings | `StringBuilder`, or log only on change |
| `Debug.Log` in a hot loop | Builds the string even when filtered | Guard with a flag, log on state change |
| Lambda subscribed per frame | Closure object | Method group stored in a field |
| `foreach` over `IEnumerable<T>` | Boxes the enumerator | `foreach` over `List<T>` / array, or `for` |
| `WaitForSeconds` created in a loop | One object per iteration | Cache in a field |
| `GetComponents<T>()` per frame | New array | Buffer overload or cache |
| `gameObject.name` | Managed string each access | Cache it |
| `gameObject.tag` | Managed string each access | `CompareTag` |
| `SendMessage` | Reflection | Direct call or event |
| `params object[]` | Array per call | Overloads |
| Boxing an enum into `object` / non-generic dictionary | Heap object | Generic collections |

---

## 3. Caching lookups

```csharp
// Wrong: a native call per access, hidden behind a property
private Rigidbody Body => GetComponent<Rigidbody>();

// Right
private Rigidbody _body;
private Animator _animator;
private Transform _target;

void Awake()
{
    TryGetComponent(out _body);
    TryGetComponent(out _animator);
}
```

`TryGetComponent` is preferable when the component is optional: one call, no separate null check.

Other lookups that must never be in a hot loop:

| Call | Why |
|---|---|
| `Camera.main` | Tag lookup underneath |
| `FindObjectOfType` / `FindFirstObjectByType` | Scene-wide search |
| `FindObjectsByType` | Scene-wide search plus array allocation |
| `GetComponentInChildren` | Recursive search |
| `Resources.Load` | Asset lookup by string |

`FindObjectOfType` is obsolete in Unity 6; use `FindFirstObjectByType` / `FindAnyObjectByType` where a search is genuinely needed (bootstrap only).

---

## 4. Pooling

Anything spawned and destroyed repeatedly belongs in a pool: bullets, hit VFX, damage numbers, enemies in a wave.

```csharp
public class Pool
{
    private readonly Stack<GameObject> _free = new();
    private readonly GameObject _prefab;
    private readonly Transform _parent;

    public Pool(GameObject prefab, Transform parent, int prewarm)
    {
        _prefab = prefab;
        _parent = parent;
        for (int i = 0; i < prewarm; i++) _free.Push(Create());
    }

    public GameObject Get()
    {
        var go = _free.Count > 0 ? _free.Pop() : Create();
        go.SetActive(true);
        return go;
    }

    public void Release(GameObject go)
    {
        go.SetActive(false);
        go.transform.SetParent(_parent, false);
        _free.Push(go);
    }

    GameObject Create()
    {
        var go = Object.Instantiate(_prefab, _parent);
        go.SetActive(false);
        return go;
    }
}
```

Notes that matter:

- Instances created inactive have **not** run `Awake` (see `lifecycle-and-order.md`). Initialize on first activation.
- `SetActive(false)` on release; never `Destroy`.
- Give the pool a max size, or it becomes a memory leak with extra steps.
- A pool is a system that owns a lifecycle; this is one of the legitimate cases of code-created objects (`unity-visual-first`).

---

## 5. Strings

```csharp
// Wrong: builds a string every frame
Debug.Log("Health: " + _health);

// Right: only when it changes
if (_health != _lastLogged) { _lastLogged = _health; Debug.Log($"Health: {_health}"); }
```

For UI updates, update the text only when the value changes, not in `Update` unconditionally.

---

## 6. Time

| Context | Use |
|---|---|
| `Update` | `Time.deltaTime` |
| `FixedUpdate` | `Time.fixedDeltaTime` (or `Time.deltaTime`, which equals it there) |
| UI, menus, pauses | `Time.unscaledDeltaTime` |
| Timers that must survive `timeScale = 0` | `unscaledDeltaTime` |

`FixedUpdate` stops when `timeScale` is `0`; `Update` does not. Logic that must run while paused belongs in `Update`.

---

## 7. Checklist

- [ ] No `new` of collections or arrays in `Update`/`FixedUpdate`.
- [ ] No LINQ in a per-frame path.
- [ ] No `Debug.Log` without a change guard.
- [ ] No `GetComponent`, `Find*` or `Camera.main` per frame.
- [ ] No `gameObject.name` or `.tag` in a hot loop.
- [ ] `WaitForSeconds` instances cached.
- [ ] Repeatedly spawned objects pooled.
- [ ] Profiler GC Alloc column checked after the change.
