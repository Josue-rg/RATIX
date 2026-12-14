# Serialization rules

Reference for `unity-serialized-data`. If a field does not show up, does not save, or comes back empty, the answer is here.

---

## 1. What Unity serializes

| Type | Notes |
|---|---|
| `bool`, `int`, `float`, `double`, `string`, `enum` | `double` is serialized since 2020.2 |
| `Vector2/3/4`, `Quaternion`, `Color`, `Color32`, `Rect`, `Bounds` | Built in |
| `AnimationCurve`, `Gradient`, `LayerMask` | Built in |
| `UnityEngine.Object` and subclasses | `GameObject`, `Transform`, `Material`, components, assets |
| `[System.Serializable]` classes and structs | Fields inside them follow the same rules |
| Arrays `T[]` and `List<T>` | Of any supported type, one dimension |

## 2. What it does not serialize

| Type | Why | Workaround |
|---|---|---|
| Auto-properties `{ get; set; }` | The serializer only sees fields | Backing field with `[SerializeField]` |
| `Dictionary<K,V>` | Not supported | `List<Entry>` with a key field, or two parallel lists |
| Interfaces | No concrete type to instantiate | `[SerializeReference]`, or a base class |
| Abstract classes | Same | `[SerializeReference]` |
| `object` | Same | `[SerializeReference]` |
| Generic types other than `List<T>` | Not supported | Concrete wrapper class |
| Multidimensional arrays | Not supported | Nested `List<List<T>>` |
| `static` fields | Not per-instance | Nothing to serialize; rethink the design |
| `readonly` fields | Not assignable by the serializer | Remove `readonly` on serialized fields |

`[SerializeField]` on a property does nothing. This is the most common "it does not show up" cause.

---

## 3. Structs are copied by value

```csharp
[Serializable]
public struct WeaponSlot
{
    public string name;
    public float damage;
}

[SerializeField] private WeaponSlot _primary;      // field: direct access works
[SerializeField] private List<WeaponSlot> _slots;  // list: indexer returns a copy

void Example()
{
    _primary.damage = 10f;          // OK

    _slots[0].damage = 10f;         // compile error: cannot modify the return value
}
```

Correct form:

```csharp
var slot = _slots[0];
slot.damage = 10f;
_slots[0] = slot;
```

If a struct is mutated often, make it a class. Classes are reference types and mutate in place.

---

## 4. `null` is not what you think

**Custom serializable classes are never `null`.** Unity instantiates them during deserialization:

```csharp
[Serializable] public class Settings { public float speed = 5f; }

[SerializeField] private Settings _settings;   // shows "Settings" in the Inspector, never null
```

To detect "the designer never configured it", add an explicit flag or check individual fields.

**`UnityEngine.Object` has a fake null.** A destroyed object is `== null` but not `is null`:

| Expression | With a destroyed `UnityEngine.Object` |
|---|---|
| `obj == null` | `true` (Unity overloads the operator) |
| `obj is null` | `false` — **wrong** |
| `obj?.Method()` | Calls the method — **wrong**, throws |
| `obj` in an `if` | `false`, correct |

Always use `== null` / `!= null` / `if (!obj)` for Unity objects.

---

## 5. Defaults and why they seem to be ignored

```csharp
[SerializeField] private float _speed = 5f;
```

The initializer runs when the object is **created** (added in the Editor, instantiated at runtime). After that, the value lives in the scene file, the Prefab or the asset and **wins over the initializer**. Editing `5f` to `7f` changes nothing for existing components.

Consequences:

- `Reset()` does not help existing components; it only runs on add or when called by hand.
- Editing the Prefab in Prefab Mode and saving does update its instances, unless an instance overrode that value.
- Changing a default in a released game needs a migration, not a code edit.

Migration shape (Editor script, run once):

```csharp
// Walk the assets, detect the old value, write the new one, mark dirty, save.
foreach (var guid in AssetDatabase.FindAssets("t:Prefab"))
{
    var path = AssetDatabase.GUIDToAssetPath(guid);
    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
    foreach (var c in prefab.GetComponentsInChildren<MyComponent>(true))
    {
        // only touch components still holding the old default
    }
}
```

Always report a changed default in the delivery: the designer needs to know their existing values will not move.

---

## 6. Renaming a field: `[FormerlySerializedAs]`

The serializer matches by **field name**. Rename the field and every Inspector assignment in every scene and Prefab is lost, silently — the field comes back with its default.

```csharp
[FormerlySerializedAs("_speed")]
[FormerlySerializedAs("moveSpeed")]     // stackable, oldest last
[SerializeField] private float _moveSpeed = 5f;
```

Rules:

- Add it on **every** rename of a serialized field, including inside `[Serializable]` classes.
- Keep it until the next major version; removing it re-breaks every old asset.
- It works for the whole path: a rename inside a serialized class needs the attribute inside that class.

---

## 7. `[SerializeReference]`: polymorphism

```csharp
[SerializeReference] private List<IEffect> _effects;
[SerializeReference] private DamageRule _rule;   // abstract base
```

What it does: stores a managed reference instead of a value, so an interface or abstract type can be assigned and its concrete type survives.

Costs and traps:

- Unity 2019.3+. Not available in older versions.
- Renaming or moving the concrete type breaks stored references. Fix with `[MovedFrom]` on the type.
- Does not play well with Prefab Variants: overrides on polymorphic fields are fragile.
- The Inspector needs custom UI to create instances of the concrete types (an `Editor` or a `[ContextMenu]` helper).

Use it for genuinely polymorphic data (effects, conditions, rules). For "a few known variants", a `[SerializeField]` enum plus separate fields is simpler and safer.

---

## 8. Debugging checklist

| Symptom | Cause |
|---|---|
| Field does not appear | Property, `static`, `readonly`, unsupported type, or missing `[SerializeField]` |
| Field appears but is always the default | Type not serializable, or it is a property |
| Value resets after a rename | Missing `[FormerlySerializedAs]` |
| Value resets after code change | You expect the initializer to apply to existing data |
| `Dictionary` always empty | Not serializable |
| Interface field is empty and cannot be dragged | Interfaces need `[SerializeReference]` |
| Struct in a list does not keep changes | Copy semantics; assign the struct back |
| Value changed in Play Mode and stayed changed | Runtime mutation of an asset; see `scriptableobject-patterns.md` |
