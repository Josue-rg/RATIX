# ScriptableObject patterns

Reference for `unity-serialized-data`. The whole point of a ScriptableObject is to be a **shared, read-only definition**. Everything here follows from that.

---

## 1. Configuration vs state

```
WeaponDefinition (asset)          WeaponRuntime (plain class, per instance)
├── damage = 12                   ├── definition → points to the asset
├── cooldown = 0.3                ├── currentAmmo = 30
└── falloff curve                 └── lastShotTime = 12.4
        read-only                        read-write, lives and dies with the object
```

If a value changes during play, it belongs on the right. If it is the same for every instance, it belongs on the left.

---

## 2. Why: the Play Mode trap

Scene objects revert when you exit Play Mode. **ScriptableObject assets do not.** A field written during play stays written in memory: the Inspector shows the changed value, the asset stays dirty, and the next save (manual `Ctrl+S`, `AssetDatabase.SaveAssets`, a build, a domain reload that triggers a save) writes it to disk.

The result is a design asset silently modified by a test session:

```csharp
// In a configuration asset: wrong, and it corrupts the design data
public class EnemyDefinition : ScriptableObject
{
    public float CurrentHp;    // written at runtime, saved to disk
}
```

---

## 3. Pattern A — runtime class (default choice)

```csharp
[CreateAssetMenu(fileName = "Enemy_", menuName = "Game/Enemy Definition")]
public class EnemyDefinition : ScriptableObject
{
    [SerializeField] private float _maxHealth = 100f;
    [SerializeField] private float _moveSpeed = 3f;

    public float MaxHealth => _maxHealth;
    public float MoveSpeed => _moveSpeed;
}

public class EnemyRuntime
{
    private readonly EnemyDefinition _definition;

    public float Health { get; private set; }

    public EnemyRuntime(EnemyDefinition definition)
    {
        _definition = definition;
        Health = definition.MaxHealth;
    }

    public void TakeDamage(float amount) => Health -= amount;
}
```

The MonoBehaviour owns one `EnemyRuntime`. The asset is never written to.

## 4. Pattern B — copy the asset

```csharp
[SerializeField] private EnemyDefinition _definition;
private EnemyDefinition _instance;

void Awake() => _instance = Instantiate(_definition);
```

`Instantiate` on a ScriptableObject returns a **runtime clone**, not an asset. It is safe to mutate and disappears with the domain reload.

Cost: a deep copy per instance (fine for a handful, wasteful for thousands), and references inside the clone still point to the original assets.

## 5. Pattern C — service owns the state

When state is shared across systems (economy, progression, inventory), the asset is the definition and a service is the owner:

```csharp
public class WalletService
{
    private readonly WalletDefinition _definition;
    private int _coins;

    public WalletService(WalletDefinition definition) => _definition = definition;
    public int Coins => _coins;
    public int Capacity => _definition.Capacity;
}
```

The service is registered once and injected. The asset stays untouched.

**Never** hide mutable state in a `[NonSerialized]` field of a ScriptableObject to "avoid saving it": that field is shared by every user of the asset in the session, so it behaves like a global variable with extra steps.

---

## 6. Nested and referenced assets

| Need | Shape |
|---|---|
| A weapon with a list of effects | `List<EffectDefinition>` where each element is an asset |
| A loot table | `List<LootEntry>` with a `ItemDefinition` reference and a weight |
| A palette | `Color[]` inside the asset, or a `List<ColorDefinition>` |
| A level's enemy roster | `List<EnemyDefinition>` |

Referencing other assets is fine and encouraged: that is the direction that works. Prefabs, materials, textures, curves and other ScriptableObjects are all valid targets.

---

## 7. Assets cannot point at scene objects

| From | To | Works? |
|---|---|---|
| Scene object | Asset (Prefab, ScriptableObject, material) | Yes |
| Asset | Another asset | Yes |
| Prefab | Another asset | Yes |
| Asset (ScriptableObject or Prefab) | **Scene object** | **No** |
| Prefab | Scene object | **No** |

A Prefab or ScriptableObject outlives the scene. If it stored a reference to a `GameObject` in `Level_01`, that reference would be meaningless (or point at a destroyed object) as soon as the scene unloads.

Resolve it in the other direction:

```csharp
// The scene object registers itself with a shared service on enable.
public class PlayerRef : MonoBehaviour
{
    void OnEnable()  => PlayerRegistry.Set(transform);
    void OnDisable() => PlayerRegistry.Clear(transform);
}
```

Or have the loader inject the reference after the scene loads. Either way, **the scene knows the asset, not the reverse**.

---

## 8. Editor hygiene

- `[CreateAssetMenu(fileName = "Weapon_", menuName = "Game/Weapon Definition")]` on every config asset type, so designers create them from the menu instead of duplicating assets.
- One folder per type: `Assets/Data/Weapons/`, `Assets/Data/Enemies/`.
- `OnValidate()` in the asset is fine for cheap clamping; it runs when the asset is edited.
- `OnEnable()` in a ScriptableObject runs on domain reload and can be used for editor-only caches. It is not a reliable runtime initializer.
- Never let an asset hold editor-only code that assumes a scene exists.

---

## 9. When not to use a ScriptableObject

- A value used by exactly one component → serialized field.
- A value that changes at runtime → runtime object.
- A value that is a constant for the whole game → `const` or a static readonly.
- Event channels and cross-system messaging → a separate skill, not this one.

A ScriptableObject per component instance is indirection with no benefit.
