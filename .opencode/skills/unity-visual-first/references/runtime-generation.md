# Runtime generation

Reference for `unity-visual-first`. When code is the right answer, here is how to stop it from becoming invisible.

---

## 1. Classify before generating

| The content is… | Generation is… | Why |
|---|---|---|
| Fixed layout, placed by design | Wrong | It belongs in the scene |
| Count and values fixed, positions authored | Wrong | Prefab instances |
| Count driven by balance data | Right | Waves, spawn tables |
| Layout decided per run | Right | Procedural |
| Transient (bullets, particles, floating text) | Right | Pooling |
| Loaded from save or network | Right | The scene cannot know it |

The test: **would a designer want to move this object by hand?** If yes, it is a scene object even if the code can create it.

---

## 2. Every generator needs a config asset

```csharp
[CreateAssetMenu(fileName = "Spawner_", menuName = "Game/Spawner Config")]
public class SpawnerConfig : ScriptableObject
{
    [SerializeField, Min(0)] private int _count = 8;
    [SerializeField, Min(0f)] private float _radius = 12f;
    [SerializeField] private int _seed = 1234;
    [SerializeField] private EnemyDefinition _enemy;

    public int Count => _count;
    public float Radius => _radius;
    public int Seed => _seed;
    public EnemyDefinition Enemy => _enemy;
}
```

```csharp
[SerializeField] private SpawnerConfig _config;
```

Now the balance lives in an asset a designer can open, and the spawner has no magic numbers. This is the single change that turns "invisible system" into "configurable system".

---

## 3. Fixed seed, reproducible runs

```csharp
void Awake()
{
    Random.InitState(_config.Seed);
}
```

Without a seed, a bug in a procedural level cannot be reproduced. With one, "level 4 with seed 1234 is broken" is a complete bug report.

For per-run variety, store the seed used in the save file and expose it in the debug overlay.

---

## 4. See it without pressing Play

```csharp
void OnDrawGizmosSelected()
{
    if (_config == null) return;

    Gizmos.color = new Color(0f, 1f, 0.4f, 0.4f);
    Gizmos.DrawWireSphere(transform.position, _config.Radius);

    // Show the spawn ring the generator will use
    for (int i = 0; i < _config.Count; i++)
    {
        float angle = i / (float)_config.Count * Mathf.PI * 2f;
        var p = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _config.Radius;
        Gizmos.DrawSphere(p, 0.15f);
    }
}
```

Gizmos are the cheapest way to make a runtime system visible in the Editor. They cost nothing in a build.

---

## 5. Bake to scene

The escape hatch: generate the result once, in the Editor, and keep the real objects.

```csharp
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private SpawnerConfig _config;
    [SerializeField] private Transform _container;

    [ContextMenu("Bake to scene")]
    void BakeToScene()
    {
        if (_config == null || _config.Enemy == null) { Debug.LogError("Config missing.", this); return; }

        for (int i = 0; i < _config.Count; i++)
        {
            var prefab = _config.Enemy.Prefab;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Bake enemy");

            float angle = i / (float)_config.Count * Mathf.PI * 2f;
            instance.transform.position = transform.position
                + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _config.Radius;
            instance.transform.SetParent(_container, true);
        }

        enabled = false;                 // keep the spawner for later bakes
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
}
#endif
```

What this gives you:

- The generated content becomes real Prefab instances: selectable, editable, referenced by other systems.
- The spawner stays as a recipe, disabled, so the bake can be repeated.
- The `#if UNITY_EDITOR` block keeps the bake out of the build.

When baking, say so in the report: "scene now contains 8 baked instances; the spawner is disabled".

---

## 6. Preview in the Editor

For procedural systems, a `[ContextMenu]` that generates a preview and a `[ContextMenu]` that clears it:

```csharp
[ContextMenu("Preview")]
void Preview()
{
    ClearPreview();
    // build children into a child object named "__Preview"
}

[ContextMenu("Clear preview")]
void ClearPreview()
{
    var existing = transform.Find("__Preview");
    if (existing != null) DestroyImmediate(existing.gameObject);
}
```

`DestroyImmediate` is acceptable here because the object is named, owned and recreated on demand. Use `Undo` if the preview should be undoable.

---

## 7. What to avoid

| Avoid | Why |
|---|---|
| `ExecuteAlways` generating children on every reload | Duplicates, dirty scenes, unkillable bugs |
| Generating in `Awake` and never exposing a bake | The only way to edit is to read the code |
| `Instantiate` in `Start` for content that never changes | That content belonged in the scene |
| Random without a serialized seed | The bug cannot be reproduced |
| `Resources.Load` with a string path | No compile-time reference, breaks silently on rename |
| A generator with no config asset | Every value is a magic number |
