using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Pase de piezas completas para "Distrito Cero".
    ///
    /// Sustituye las formas montadas por partes (escalones, contenedores,
    /// cajas, barreras, pilares, marcos y rampas) por mallas completas hechas en
    /// Sculpta, conservando el sitio de cada objeto. Además asienta cada prop
    /// sobre el apoyo que tiene debajo: no mueve piezas de zona ni cambia el
    /// layout, solo corrige la altura y los apoyos.
    ///
    /// No reconstruye el mapa: trabaja sobre la escena abierta y respeta los
    /// cambios hechos a mano (duplicados, props movidos…).
    /// </summary>
    public static class RATIXDistritoCeroComplete
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MeshFolder = "Assets/RATIX/Maps/DistritoCero/Meshes";
        private const string MaterialFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials";

        private static Material MWall;
        private static Material MCover;
        private static Material MWood;
        private static Material MSteel;
        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        private sealed class DoorSpec
        {
            public float X;
            public float Z;
            public float Width;
            public bool AlongX;

            public DoorSpec(float x, float z, float width, bool alongX)
            {
                X = x; Z = z; Width = width; AlongX = alongX;
            }
        }

        private static readonly DoorSpec[] Doors =
        {
            new DoorSpec(-8f, -12f, 4f, true),
            new DoorSpec(8f, -12f, 4f, true),
            new DoorSpec(20f, -21f, 4f, false),
            new DoorSpec(20f, -5f, 4f, false),
            new DoorSpec(20f, 6f, 4f, false),
            new DoorSpec(-8f, 12f, 4f, true),
            new DoorSpec(8f, 12f, 4f, true),
            new DoorSpec(-6f, 24f, 4f, true),
            new DoorSpec(6f, 24f, 4f, true),
            new DoorSpec(20f, 19f, 4f, false),
            new DoorSpec(20f, 27f, 4f, false),
            new DoorSpec(-20f, -4f, 4f, false),
            new DoorSpec(-20f, 8f, 4f, false),
            new DoorSpec(-28.5f, -12f, 3f, true)
        };

        private static readonly DoorSpec[] Windows =
        {
            new DoorSpec(-20f, -10f, 2f, false),
            new DoorSpec(-20f, 2f, 2f, false)
        };

        private enum ColliderKind { None, Box, Mesh }

        private sealed class Place
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public Vector3 Scale;
            public Mesh Mesh;
            public Material Material;
            public Vector3 BoxSize;
            public bool MeshCollider;
        }

        [MenuItem("RATIX/Mapas/Completar piezas (Distrito Cero)", false, 23)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName)
            {
                Debug.LogWarning("[RATIX] Abre " + SceneName + " antes de completar piezas.");
                return;
            }

            var root = GameObject.Find(SceneName);
            if (root == null) { Debug.LogWarning("[RATIX] No encuentro la raíz del mapa."); return; }

            var environment = root.transform.Find("Environment");
            var detail = root.transform.Find("Detail");
            if (environment == null) { Debug.LogWarning("[RATIX] Sin Environment."); return; }

            EnsureMaterials();
            LoadMeshes();

            ReplaceStairs(environment, detail);
            ReplaceContainers(environment);
            ReplaceProps(environment, detail);
            ReplaceColumns(environment, detail);
            ReplaceRamps(environment, detail);
            RebuildFrames(detail);
            AddObstacles(environment, detail);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[RATIX] Piezas completas aplicadas en " + scene.name + ". Props asentados sobre su apoyo.");
        }

        // ------------------------------------------------------------------
        // Materiales / mallas
        // ------------------------------------------------------------------

        private static void EnsureMaterials()
        {
            MWall = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Block_Wall.mat");
            MCover = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Block_Cover.mat");
            MWood = EnsureSolid("M_Block_Wood", new Color(0.45f, 0.34f, 0.24f), 0f, 0.1f);
            MSteel = EnsureSolid("M_Block_Steel", new Color(0.3f, 0.32f, 0.35f), 0.45f, 0.3f);
        }

        private static Material EnsureSolid(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void LoadMeshes()
        {
            Meshes.Clear();
            foreach (var guid in AssetDatabase.FindAssets("", new[] { MeshFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".obj")) continue;

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var filter = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
                if (filter != null && filter.sharedMesh != null)
                    Meshes[Path.GetFileNameWithoutExtension(path)] = filter.sharedMesh;
            }

            if (Meshes.Count == 0)
                Debug.LogWarning("[RATIX] No hay mallas en " + MeshFolder);
        }

        [MenuItem("RATIX/Mapas/Completar escaleras (Distrito Cero)", false, 24)]
        public static void RunStairsOnly()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var environment = root != null ? root.transform.Find("Environment") : null;
            if (environment == null) { Debug.LogWarning("[RATIX] Sin Environment."); return; }

            EnsureMaterials();
            LoadMeshes();
            ReplaceStairs(environment, root.transform.Find("Detail"));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RATIX] Escaleras completas aplicadas.");
        }

        // ------------------------------------------------------------------
        // Escaleras completas
        // ------------------------------------------------------------------

        private static void ReplaceStairs(Transform environment, Transform detail)
        {
            // El kit antiguo crea los escalones sueltos: StairsEast_0, StairsEast_1…
            // Se agrupan por prefijo para sustituir la escalera entera.
            var clusters = new Dictionary<string, List<Transform>>();
            var pattern = new System.Text.RegularExpressions.Regex(@"^(Stairs[A-Za-z]*)_\d+$");

            foreach (var t in environment.GetComponentsInChildren<Transform>(true))
            {
                var match = pattern.Match(t.name);
                if (!match.Success) continue;

                string prefix = match.Groups[1].Value;
                if (!clusters.TryGetValue(prefix, out var list))
                {
                    list = new List<Transform>();
                    clusters[prefix] = list;
                }
                list.Add(t);
            }

            foreach (var cluster in clusters)
            {
                var steps = cluster.Value;
                if (steps.Count == 0) continue;

                var renderers = new List<MeshRenderer>();
                foreach (var step in steps)
                {
                    var renderer = step.GetComponent<MeshRenderer>();
                    if (renderer != null) renderers.Add(renderer);
                }

                if (renderers.Count == 0) continue;

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Count; i++) bounds.Encapsulate(renderers[i].bounds);

                bool warehouseStair = cluster.Key == "StairsEast" || cluster.Key == "StairsWest";
                string meshName = warehouseStair ? "SM_Stairs_45x30"
                    : bounds.size.y > 3.1f ? "SM_Stairs_6x3.2"
                    : bounds.size.y > 2.8f ? "SM_Stairs_6x3.0"
                    : "SM_Stairs_8x2.6";

                bool reversed = cluster.Key == "StairsNorth";
                float lowZ = warehouseStair ? 14.5f : reversed ? bounds.max.z : bounds.min.z;
                var position = new Vector3(bounds.center.x, 0f, lowZ);
                Transform parent = steps[0].parent;

                DeleteDetail(detail, cluster.Key + "_");

                foreach (var step in steps) Object.DestroyImmediate(step.gameObject);

                var group = RATIXMapKit.Group(parent, cluster.Key);
                Spawn(group, "Complete", meshName, MWall, position,
                    Quaternion.Euler(0f, reversed ? 180f : 0f, 0f), Vector3.one, ColliderKind.Mesh);

                Debug.Log("[RATIX] Escalera completa: " + cluster.Key + " (" + meshName + ")");
            }
        }

        // ------------------------------------------------------------------
        // Contenedores completos
        // ------------------------------------------------------------------

        private static void ReplaceContainers(Transform environment)
        {
            var roots = new List<Transform>();
            foreach (var t in environment.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Container") && t.Find("Complete") == null)
                    roots.Add(t);

            foreach (var root in roots)
            {
                var firstFilter = root.GetComponentInChildren<MeshFilter>();
                if (firstFilter == null || firstFilter.sharedMesh == null ||
                    firstFilter.sharedMesh.name != "Cube") continue;

                Bounds bounds = BoundsOf(root);
                float support = SupportBelow(bounds);
                var position = new Vector3(bounds.center.x, support, bounds.center.z);
                var rotation = root.rotation;
                var parent = root.parent;
                string name = root.name;

                Object.DestroyImmediate(root.gameObject);

                var size = new Vector3(2.5f, 2.6f, 6f);
                var go = Spawn(parent, name, "SM_Container", MCover, position, rotation, Vector3.one, ColliderKind.Box, size);
                if (go != null) Debug.Log("[RATIX] Contenedor completo y asentado: " + name);
            }
        }

        // ------------------------------------------------------------------
        // Cajas, coberturas y barreras
        // ------------------------------------------------------------------

        private static void ReplaceProps(Transform environment, Transform detail)
        {
            var props = new List<MeshRenderer>(environment.GetComponentsInChildren<MeshRenderer>(true));

            foreach (var renderer in props)
            {
                string name = renderer.name;
                bool isCrate = name.StartsWith("Crate") && !name.Contains("_Post") && !name.Contains("_Band");
                bool isCover = name.StartsWith("Cover");
                bool isBarrier = name.StartsWith("Barrier");
                if (!isCrate && !isCover && !isBarrier) continue;
                if (!IsPrimitive(renderer)) continue;

                Bounds bounds = renderer.bounds;
                float support = SupportBelow(bounds);
                var position = new Vector3(bounds.center.x, support, bounds.center.z);
                var rotation = renderer.transform.rotation;
                var parent = renderer.transform.parent;
                Vector3 size = renderer.transform.lossyScale;

                string meshName;
                Vector3 scale = Vector3.one;
                Vector3 colliderSize;
                Material material;

                if (isCrate)
                {
                    meshName = ChooseCrate(size);
                    if (meshName == null) { Debug.LogWarning("[RATIX] Sin malla de caja para " + name); continue; }
                    colliderSize = size;
                    material = MWood;
                }
                else if (isCover)
                {
                    meshName = "SM_Cover_Unit";
                    scale = size;
                    colliderSize = Vector3.one;
                    material = MCover;
                }
                else
                {
                    meshName = "SM_Barrier";
                    scale = new Vector3(size.x / 3f, size.y / 1.1f, size.z / 0.8f);
                    colliderSize = new Vector3(3f, 1.1f, 0.8f);
                    material = MCover;
                }

                DeleteDetail(detail, name + "_");
                Object.DestroyImmediate(renderer.gameObject);

                var go = Spawn(parent, name, meshName, material, position, rotation, scale, ColliderKind.Box, colliderSize);
                if (go != null) Debug.Log("[RATIX] Prop completo: " + name + " => " + meshName + " y=" + support.ToString("0.00"));
            }
        }

        private static string ChooseCrate(Vector3 size)
        {
            var variants = new (string name, Vector3 size)[]
            {
                ("SM_Crate_24x12x12", new Vector3(2.4f, 1.2f, 1.2f)),
                ("SM_Crate_20x13x16", new Vector3(2.0f, 1.3f, 1.6f)),
                ("SM_Crate_30x12x16", new Vector3(3.0f, 1.2f, 1.6f)),
                ("SM_Crate_14x12x40", new Vector3(1.4f, 1.2f, 4.0f)),
                ("SM_Crate_20x14x20", new Vector3(2.0f, 1.4f, 2.0f)),
                ("SM_Crate_22x12x22", new Vector3(2.2f, 1.2f, 2.2f)),
                ("SM_Crate_20x12x20", new Vector3(2.0f, 1.2f, 2.0f))
            };

            string best = null;
            float bestDistance = float.MaxValue;
            foreach (var variant in variants)
            {
                float distance = (variant.size - size).magnitude;
                if (distance < bestDistance) { bestDistance = distance; best = variant.name; }
            }

            return best;
        }

        // ------------------------------------------------------------------
        // Pilares
        // ------------------------------------------------------------------

        private static void ReplaceColumns(Transform environment, Transform detail)
        {
            var columns = new List<MeshRenderer>();
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.name.StartsWith("Column") && IsPrimitive(renderer)) columns.Add(renderer);

            foreach (var renderer in columns)
            {
                Bounds bounds = renderer.bounds;
                Vector3 size = renderer.transform.lossyScale;
                var position = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                var rotation = renderer.transform.rotation;
                var parent = renderer.transform.parent;
                string name = renderer.name;
                float height = size.y > 0.1f ? size.y : bounds.size.y;

                DeleteDetail(detail, name + "_");
                Object.DestroyImmediate(renderer.gameObject);

                Spawn(parent, name, "SM_Column", MWall, position, rotation, Vector3.one, ColliderKind.Box,
                    new Vector3(1f, height, 1f));
                Debug.Log("[RATIX] Pilar completo: " + name);
            }
        }

        // ------------------------------------------------------------------
        // Rampas completas
        // ------------------------------------------------------------------

        private static void ReplaceRamps(Transform environment, Transform detail)
        {
            var names = new Dictionary<string, string>
            {
                { "RampSouth", "SM_Ramp_35x5x22" },
                { "RampNorth", "SM_Ramp_35x5x22" },
                { "WatchRamp", "SM_Ramp_30x5x18" },
                { "RoofRamp", "SM_Ramp_30x9x52" }
            };

            foreach (var pair in names)
            {
                var renderer = FindRenderer(environment, pair.Key);
                if (renderer == null || !IsPrimitive(renderer)) continue;

                Transform ramp = renderer.transform;
                Vector3 low = ramp.TransformPoint(new Vector3(0f, 0.5f, -0.5f));
                Quaternion rotation = ramp.rotation;
                Transform parent = ramp.parent;
                string name = ramp.name;

                DeleteDetail(detail, name + "_");
                Object.DestroyImmediate(ramp.gameObject);

                Spawn(parent, name, pair.Value, MWall, low, rotation, Vector3.one, ColliderKind.Mesh);
                Debug.Log("[RATIX] Rampa completa: " + name + " => " + pair.Value);
            }
        }

        private static MeshRenderer FindRenderer(Transform environment, string name)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.name == name) return renderer;
            return null;
        }

        private static bool IsPrimitive(MeshRenderer renderer)
        {
            var filter = renderer != null ? renderer.GetComponent<MeshFilter>() : null;
            return filter != null && filter.sharedMesh != null && filter.sharedMesh.name == "Cube";
        }

        // ------------------------------------------------------------------
        // Marcos de puertas y ventanas
        // ------------------------------------------------------------------

        private static void RebuildFrames(Transform detail)
        {
            if (detail == null) return;

            var old = detail.Find("Openings");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var group = RATIXMapKit.Group(detail, "Openings");

            foreach (var door in Doors)
            {
                string mesh = door.Width > 3.5f ? "SM_DoorFrame_4" : "SM_DoorFrame_3";
                var position = new Vector3(door.X, 0f, door.Z);
                Spawn(group, "DoorFrame_" + door.X + "_" + door.Z, mesh, MSteel, position,
                    Quaternion.Euler(0f, door.AlongX ? 0f : 90f, 0f), Vector3.one, ColliderKind.None);
            }

            foreach (var window in Windows)
            {
                var position = new Vector3(window.X, 0f, window.Z);
                Spawn(group, "WindowFrame_" + window.X + "_" + window.Z, "SM_WindowFrame", MSteel, position,
                    Quaternion.Euler(0f, 90f, 0f), Vector3.one, ColliderKind.None);
            }

            Debug.Log("[RATIX] Marcos completos: " + Doors.Length + " puertas + " + Windows.Length + " ventanas.");
        }

        // ------------------------------------------------------------------
        // Obstáculos nuevos (cobertura de juego, sin mover nada existente)
        // ------------------------------------------------------------------

        private static void AddObstacles(Transform environment, Transform detail)
        {
            var candidates = new (string zone, Vector3 position)[]
            {
                ("Plaza", new Vector3(-11f, 0f, 5f)),
                ("Plaza", new Vector3(11f, 0f, -5f)),
                ("PatioSur", new Vector3(-12f, 0f, -19f)),
                ("NorthAlley", new Vector3(0f, 0f, 27f))
            };

            int index = 0;
            foreach (var candidate in candidates)
            {
                var zone = environment.Find(candidate.zone);
                if (zone == null) continue;

                float support = SupportAt(candidate.position);
                var position = new Vector3(candidate.position.x, support, candidate.position.z);
                var half = new Vector3(1.5f, 0.55f, 0.4f);

                if (!IsClear(position, half, 0.35f, 3.2f)) continue;

                index++;
                Spawn(zone, "Obstacle_Barrier_" + index, "SM_Barrier", MCover, position,
                    Quaternion.Euler(0f, index * 23f, 0f), Vector3.one, ColliderKind.Box,
                    new Vector3(3f, 1.1f, 0.8f));
                Debug.Log("[RATIX] Obstáculo añadido en " + candidate.zone + " " + position.ToString("0.0"));
            }
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        private static GameObject Spawn(Transform parent, string name, string meshName, Material material,
            Vector3 position, Quaternion rotation, Vector3 scale, ColliderKind kind, Vector3 boxSize = default)
        {
            if (parent == null || !Meshes.TryGetValue(meshName, out var mesh) || mesh == null)
            {
                Debug.LogWarning("[RATIX] Falta la malla " + meshName + " para " + name);
                return null;
            }

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = rotation;
            go.transform.localScale = scale;

            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;

            if (kind == ColliderKind.Box)
            {
                var collider = go.AddComponent<BoxCollider>();
                collider.size = boxSize;
                collider.center = new Vector3(0f, boxSize.y * 0.5f, 0f);
            }
            else if (kind == ColliderKind.Mesh)
            {
                var collider = go.AddComponent<MeshCollider>();
                collider.sharedMesh = mesh;
                collider.convex = false;
            }

            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);

            return go;
        }

        private static Bounds BoundsOf(Transform root)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new Bounds(root.position, Vector3.zero);

            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        /// <summary>Apoyo más alto justo debajo del objeto (sin contarse a sí mismo).</summary>
        private static float SupportBelow(Bounds bounds)
        {
            var origin = new Vector3(bounds.center.x, bounds.min.y - 0.02f, bounds.center.z);
            if (Physics.Raycast(origin, Vector3.down, out var hit, 120f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return bounds.min.y;
        }

        private static float SupportAt(Vector3 position)
        {
            if (Physics.Raycast(new Vector3(position.x, 40f, position.z), Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return position.y;
        }

        private static bool IsClear(Vector3 position, Vector3 halfExtents, float margin, float spawnClearance)
        {
            var hits = Physics.OverlapBox(position + Vector3.up * halfExtents.y, halfExtents + Vector3.one * margin,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

            foreach (var hit in hits)
            {
                if (hit == null) continue;
                if (hit.bounds.max.y <= 0.05f) continue; // suelo
                return false;
            }

            foreach (var spawn in Object.FindObjectsByType<RATIX.SpawnPoint>(FindObjectsInactive.Include))
            {
                if (spawn == null) continue;
                if ((spawn.transform.position - position).sqrMagnitude < spawnClearance * spawnClearance) return false;
            }

            return true;
        }

        private static void DeleteDetail(Transform detail, string prefix)
        {
            if (detail == null || string.IsNullOrEmpty(prefix)) return;

            var victims = new List<GameObject>();
            foreach (var t in detail.GetComponentsInChildren<Transform>(true))
                if (t != detail && t.name.StartsWith(prefix))
                    victims.Add(t.gameObject);

            foreach (var victim in victims) Object.DestroyImmediate(victim);
        }
    }
}

