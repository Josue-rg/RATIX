using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Paso 2 del mapa Zombi "Distrito Cero": modelado de cada pieza.
    ///
    /// Toma el blockout gris y le da estructura y detalle sin cambiar el layout:
    /// zócalos y cornisas en muros, marcos metálicos en puertas y ventanas, bordes
    /// en losas, curvas en rampas, escaleras con zancas, barandillas y peldaños,
    /// pilares con basa y capitel, cajas de madera con esquineras y flejes,
    /// coberturas de hormigón con remate y contenedores corrugados con castillos.
    ///
    /// Todo se crea en el editor como objetos de escena (Reglas 1-2). El pase es
    /// repetible: borra el grupo <c>Detail</c> anterior antes de reconstruirlo.
    /// </summary>
    public static class RATIXDistritoCeroModel
    {
        private const string MapFolder = "Assets/RATIX/Maps/DistritoCero";
        private const string MaterialFolder = MapFolder + "/Art/Materials";
        private const string PrefabFolder = MapFolder + "/Prefabs";
        private const string DetailName = "Detail";

        private static Material MFloor;
        private static Material MConcrete;
        private static Material MPanel;
        private static Material MSteel;
        private static Material MContainer;
        private static Material MWood;
        private static Material MTrim;

        private struct Doorway
        {
            public Vector3 Center;
            public float Width;
            public float Height;
            public bool AlongX;

            public Doorway(float x, float z, float width, float height, bool alongX)
            {
                Center = new Vector3(x, 0f, z);
                Width = width;
                Height = height;
                AlongX = alongX;
            }
        }

        private static readonly Doorway[] Doors =
        {
            new Doorway(-8f, -12f, 4f, 2.6f, true),
            new Doorway(8f, -12f, 4f, 2.6f, true),
            new Doorway(20f, -21f, 4f, 2.6f, false),
            new Doorway(20f, -5f, 4f, 2.6f, false),
            new Doorway(20f, 6f, 4f, 2.6f, false),
            new Doorway(-8f, 12f, 4f, 2.6f, true),
            new Doorway(8f, 12f, 4f, 2.6f, true),
            new Doorway(-6f, 24f, 4f, 2.6f, true),
            new Doorway(6f, 24f, 4f, 2.6f, true),
            new Doorway(20f, 19f, 4f, 2.6f, false),
            new Doorway(20f, 27f, 4f, 2.6f, false),
            new Doorway(-20f, -4f, 4f, 2.6f, false),
            new Doorway(-20f, 8f, 4f, 2.6f, false),
            new Doorway(-28.5f, -12f, 3f, 2.6f, true)
        };

        private static readonly Doorway[] Windows =
        {
            new Doorway(-20f, -10f, 2f, 2f, false),
            new Doorway(-20f, 2f, 2f, 2f, false)
        };

        [MenuItem("RATIX/Mapas/Modelar piezas (Distrito Cero)", false, 22)]
        public static void ModelOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != "ZombieMap_01_DistritoCero")
            {
                Debug.LogWarning("[RATIX] Abre ZombieMap_01_DistritoCero antes de modelar.");
                return;
            }

            var root = GameObject.Find("ZombieMap_01_DistritoCero");
            if (root == null)
            {
                Debug.LogWarning("[RATIX] No encuentro la raíz del mapa.");
                return;
            }

            Apply(root.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RATIX] Piezas modeladas en " + scene.name);
        }

        [MenuItem("RATIX/Mapas/Construir y modelar (Distrito Cero)", false, 19)]
        public static void BuildAndModel()
        {
            RATIXDistritoCeroBuilder.Build();

            var root = GameObject.Find("ZombieMap_01_DistritoCero");
            if (root == null)
            {
                Debug.LogWarning("[RATIX] El blockout no se construyó.");
                return;
            }

            Apply(root.transform);

            var scene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RATIX] Distrito Cero construido y modelado.");
        }

        // ------------------------------------------------------------------
        // Pase principal
        // ------------------------------------------------------------------

        public static void Apply(Transform mapRoot)
        {
            if (mapRoot == null) return;

            var environment = mapRoot.Find("Environment");
            if (environment == null)
            {
                Debug.LogWarning("[RATIX] El mapa no tiene Environment.");
                return;
            }

            EnsureMaterials();
            EnsureContainerPrefab();

            var previous = mapRoot.Find(DetailName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);

            var detail = RATIXMapKit.Group(mapRoot, DetailName);

            AssignMaterials(environment);
            ModelWalls(environment, detail);
            ModelSlabs(environment, detail);
            ModelRamps(environment, detail);
            ModelColumns(environment, detail);
            ModelCrates(environment, detail);
            ModelContainers(environment, detail);
            ModelStairs(environment, detail);
            ModelWarehouseStructure(detail);
            ModelOpenings(detail);

            RATIXMapKit.Polish(detail);
        }

        // ------------------------------------------------------------------
        // Materiales
        // ------------------------------------------------------------------

        private static void EnsureMaterials()
        {
            RATIXMapKit.EnsurePath(MaterialFolder);

            MFloor = EnsureMaterial("M_Concrete_Floor", new Color(0.46f, 0.47f, 0.49f),
                new Vector2(8f, 6f), 0f, 0.06f);
            MConcrete = EnsureMaterial("M_Concrete_Wall", new Color(0.6f, 0.61f, 0.63f),
                new Vector2(3f, 2f), 0f, 0.08f);
            MPanel = EnsureMaterial("M_Panel_Wall", new Color(0.55f, 0.58f, 0.61f),
                new Vector2(3f, 2f), 0.15f, 0.22f);
            MSteel = EnsureMaterial("M_Steel", new Color(0.58f, 0.61f, 0.65f),
                new Vector2(2f, 2f), 0.65f, 0.35f);
            MContainer = EnsureMaterial("M_Container_Corrugated", new Color(0.5f, 0.55f, 0.6f),
                new Vector2(2f, 1f), 0.6f, 0.32f);
            MWood = EnsureMaterial("M_Wood", new Color(0.5f, 0.43f, 0.35f),
                new Vector2(2f, 2f), 0f, 0.12f);
            MTrim = EnsureMaterial("M_Trim_Metal", new Color(0.34f, 0.36f, 0.39f),
                new Vector2(2f, 2f), 0.55f, 0.3f);
        }

        private static Material EnsureMaterial(string fileName, Color color, Vector2 tiling,
            float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + fileName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    Debug.LogError("[RATIX] No encuentro el shader URP/Lit.");
                    return null;
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;

            RATIXSurfaceLibrary.Upgrade(material);

            // Upgrade ajusta textura y color; se fijan después para conservar el tinte.
            material.SetColor("_BaseColor", color);
            material.SetTextureScale("_BaseMap", tiling);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Asigna los materiales modelados a la geometría del blockout.</summary>
        private static void AssignMaterials(Transform environment)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null) continue;
                string name = renderer.name;
                string zone = ZoneName(environment, renderer.transform);
                Material material = null;

                if (name.StartsWith("Crate")) material = MWood;
                else if (name.Contains("Container")) material = MContainer;
                else if (name.StartsWith("Mezz") || name.StartsWith("Catwalk")) material = MSteel;
                else if (name.Contains("Wall"))
                    material = zone == "Warehouse" || zone == "WestBuilding" ? MPanel : MConcrete;
                else if (name.Contains("Parapet") || name.Contains("Ramp") || name.StartsWith("Stairs"))
                    material = MConcrete;
                else if (name == "Floor") material = MFloor;
                else if (name.StartsWith("Roof") || name == "Platform" || name == "WatchDeck" ||
                         name == "UpperFloor" || name.StartsWith("Column") ||
                         name.StartsWith("Cover") || name.StartsWith("Barrier"))
                    material = MConcrete;

                if (material != null) renderer.sharedMaterial = material;
            }
        }

        // ------------------------------------------------------------------
        // Muros: zócalo y cornisa
        // ------------------------------------------------------------------

        private static void ModelWalls(Transform environment, Transform detail)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null) continue;
                string name = renderer.name;
                if (!name.Contains("Wall") && !name.Contains("Parapet")) continue;
                if (name.Contains("_Head") || name.Contains("_Sill")) continue;

                Bounds bounds = renderer.bounds;
                Vector3 size = bounds.size;
                bool alongX = size.x >= size.z;
                float length = alongX ? size.x : size.z;
                float thickness = alongX ? size.z : size.x;

                var target = ZoneGroup(environment, detail, renderer.transform);

                // Cornisa / remate superior.
                Vector3 capSize = alongX
                    ? new Vector3(length + 0.08f, 0.09f, thickness + 0.1f)
                    : new Vector3(thickness + 0.1f, 0.09f, length + 0.08f);
                WorldBox(target, name + "_Cap", new Vector3(bounds.center.x, bounds.max.y + 0.045f, bounds.center.z),
                    Quaternion.identity, capSize, MTrim);

                // Zócalo solo si el muro apoya en el suelo.
                if (bounds.min.y > 0.15f) continue;

                float offset = thickness * 0.5f + 0.03f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 position = alongX
                        ? new Vector3(bounds.center.x, 0.1f, bounds.center.z + side * offset)
                        : new Vector3(bounds.center.x + side * offset, 0.1f, bounds.center.z);
                    Vector3 trimSize = alongX
                        ? new Vector3(length, 0.2f, 0.08f)
                        : new Vector3(0.08f, 0.2f, length);

                    WorldBox(target, name + "_Base" + (side > 0 ? "P" : "N"), position,
                        Quaternion.identity, trimSize, MTrim);
                }
            }
        }

        // ------------------------------------------------------------------
        // Losas: borde perimetral
        // ------------------------------------------------------------------

        private static readonly HashSet<string> Slabs = new HashSet<string>
        {
            "Platform", "WatchDeck", "Mezzanine", "Catwalk", "UpperFloor",
            "Roof", "RoofSouth", "RoofNorth", "RoofWest", "RoofEast"
        };

        private static void ModelSlabs(Transform environment, Transform detail)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null || !Slabs.Contains(renderer.name)) continue;

                Bounds bounds = renderer.bounds;
                var target = ZoneGroup(environment, detail, renderer.transform);
                float top = bounds.max.y;
                float y = top - 0.08f;
                const float band = 0.15f;

                WorldBox(target, renderer.name + "_EdgeN",
                    new Vector3(bounds.center.x, y, bounds.min.z - 0.02f), Quaternion.identity,
                    new Vector3(bounds.size.x + 0.08f, band, 0.08f), MTrim);
                WorldBox(target, renderer.name + "_EdgeS",
                    new Vector3(bounds.center.x, y, bounds.max.z + 0.02f), Quaternion.identity,
                    new Vector3(bounds.size.x + 0.08f, band, 0.08f), MTrim);
                WorldBox(target, renderer.name + "_EdgeW",
                    new Vector3(bounds.min.x - 0.02f, y, bounds.center.z), Quaternion.identity,
                    new Vector3(0.08f, band, bounds.size.z), MTrim);
                WorldBox(target, renderer.name + "_EdgeE",
                    new Vector3(bounds.max.x + 0.02f, y, bounds.center.z), Quaternion.identity,
                    new Vector3(0.08f, band, bounds.size.z), MTrim);
            }
        }

        // ------------------------------------------------------------------
        // Rampas: curvas laterales
        // ------------------------------------------------------------------

        private static void ModelRamps(Transform environment, Transform detail)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null || !renderer.name.Contains("Ramp")) continue;

                Transform ramp = renderer.transform;
                Vector3 scale = ramp.lossyScale;
                if (scale.z < 1f) continue;

                var target = ZoneGroup(environment, detail, ramp);
                float localX = 0.5f - 0.06f / Mathf.Max(0.1f, scale.x);
                float localY = 0.5f + 0.11f / Mathf.Max(0.1f, scale.y);

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 position = ramp.TransformPoint(new Vector3(side * localX, localY, 0f));
                    WorldBox(target, ramp.name + "_Curb" + (side > 0 ? "E" : "W"), position,
                        ramp.rotation, new Vector3(0.16f, 0.22f, scale.z), MTrim);
                }
            }
        }

        // ------------------------------------------------------------------
        // Pilares: basa y capitel
        // ------------------------------------------------------------------

        private static void ModelColumns(Transform environment, Transform detail)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null || !renderer.name.StartsWith("Column")) continue;

                Bounds bounds = renderer.bounds;
                var target = ZoneGroup(environment, detail, renderer.transform);

                WorldBox(target, renderer.name + "_Base",
                    new Vector3(bounds.center.x, bounds.min.y + 0.14f, bounds.center.z), Quaternion.identity,
                    new Vector3(bounds.size.x + 0.16f, 0.28f, bounds.size.z + 0.16f), MConcrete);
                WorldBox(target, renderer.name + "_Capital",
                    new Vector3(bounds.center.x, bounds.max.y - 0.06f, bounds.center.z), Quaternion.identity,
                    new Vector3(bounds.size.x + 0.14f, 0.16f, bounds.size.z + 0.14f), MConcrete);
            }
        }

        // ------------------------------------------------------------------
        // Cajas y coberturas
        // ------------------------------------------------------------------

        private static void ModelCrates(Transform environment, Transform detail)
        {
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null) continue;

                string name = renderer.name;

                if (name.StartsWith("Crate"))
                {
                    Bounds bounds = renderer.bounds;
                    var target = ZoneGroup(environment, detail, renderer.transform);
                    float w = bounds.size.x;
                    float h = bounds.size.y;
                    float d = bounds.size.z;
                    float inset = 0.02f;

                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            WorldBox(target, name + "_Post" + (sx > 0 ? "E" : "W") + (sz > 0 ? "S" : "N"),
                                new Vector3(bounds.center.x + sx * (w * 0.5f - inset), bounds.center.y,
                                    bounds.center.z + sz * (d * 0.5f - inset)),
                                Quaternion.identity, new Vector3(0.12f, h, 0.12f), MWood);
                        }
                    }

                    for (int i = 0; i < 2; i++)
                    {
                        float y = bounds.min.y + h * (0.32f + i * 0.4f);
                        WorldBox(target, name + "_Band" + i,
                            new Vector3(bounds.center.x, y, bounds.center.z), Quaternion.identity,
                            new Vector3(w + 0.05f, 0.09f, d + 0.05f), MTrim);
                    }
                }
                else if (name.StartsWith("Cover") || name.StartsWith("Barrier"))
                {
                    Bounds bounds = renderer.bounds;
                    var target = ZoneGroup(environment, detail, renderer.transform);

                    WorldBox(target, name + "_Cap",
                        new Vector3(bounds.center.x, bounds.max.y + 0.04f, bounds.center.z), Quaternion.identity,
                        new Vector3(bounds.size.x * 0.82f, 0.12f, bounds.size.z * 0.82f), MConcrete);
                    WorldBox(target, name + "_Plinth",
                        new Vector3(bounds.center.x, bounds.min.y + 0.05f, bounds.center.z), Quaternion.identity,
                        new Vector3(bounds.size.x + 0.08f, 0.1f, bounds.size.z + 0.08f), MTrim);
                }
            }
        }

        // ------------------------------------------------------------------
        // Contenedores: prefab corrugado
        // ------------------------------------------------------------------

        private static void ModelContainers(Transform environment, Transform detail)
        {
            string path = PrefabFolder + "/P_Container.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return;

            var containers = new List<GameObject>();
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer != null && renderer.name.StartsWith("Container"))
                    containers.Add(renderer.gameObject);

            foreach (var placeholder in containers)
            {
                Transform parent = placeholder.transform.parent;
                Vector3 position = placeholder.transform.position;
                Quaternion rotation = placeholder.transform.rotation;

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = placeholder.name;
                instance.transform.SetPositionAndRotation(position, rotation);
                instance.transform.localScale = Vector3.one;

                Object.DestroyImmediate(placeholder);
                RATIXMapKit.Polish(instance.transform);
            }
        }

        private static void EnsureContainerPrefab()
        {
            RATIXMapKit.EnsurePath(PrefabFolder);

            string path = PrefabFolder + "/P_Container.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) return;

            const float width = 2.5f;
            const float height = 2.6f;
            const float length = 6f;

            var root = new GameObject("P_Container");
            RATIXMapKit.Box(root.transform, "Body", new Vector3(0f, height * 0.5f, 0f),
                new Vector3(width, height, length), MContainer);

            // Costillas verticales en los dos costados largos.
            float[] ribs = { -2.2f, -1.1f, 0f, 1.1f, 2.2f };
            foreach (float z in ribs)
            {
                RATIXMapKit.Box(root.transform, "RibW" + z, new Vector3(-width * 0.5f - 0.03f, height * 0.5f, z),
                    new Vector3(0.08f, height - 0.2f, 0.12f), MContainer, false);
                RATIXMapKit.Box(root.transform, "RibE" + z, new Vector3(width * 0.5f + 0.03f, height * 0.5f, z),
                    new Vector3(0.08f, height - 0.2f, 0.12f), MContainer, false);
            }

            // Castillos en las esquinas.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = 0; sy <= 1; sy++)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        RATIXMapKit.Box(root.transform, "Cast" + sx + sy + sz,
                            new Vector3(sx * (width * 0.5f - 0.05f), sy == 0 ? 0.12f : height - 0.12f,
                                sz * (length * 0.5f - 0.05f)),
                            new Vector3(0.22f, 0.24f, 0.22f), MTrim, false);
                    }
                }
            }

            // Largueros superior e inferior.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                RATIXMapKit.Box(root.transform, "RailTop" + sx, new Vector3(sx * (width * 0.5f + 0.02f), height - 0.08f, 0f),
                    new Vector3(0.1f, 0.14f, length), MTrim, false);
                RATIXMapKit.Box(root.transform, "RailBottom" + sx, new Vector3(sx * (width * 0.5f + 0.02f), 0.08f, 0f),
                    new Vector3(0.1f, 0.14f, length), MTrim, false);
            }

            // Puertas y barras de cierre en un extremo.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                RATIXMapKit.Box(root.transform, "DoorLeaf" + sx,
                    new Vector3(sx * width * 0.2f, height * 0.5f, -length * 0.5f - 0.02f),
                    new Vector3(width * 0.38f, height - 0.24f, 0.06f), MSteel, false);
                RATIXMapKit.Box(root.transform, "DoorBar" + sx,
                    new Vector3(sx * width * 0.2f, height * 0.5f, -length * 0.5f - 0.08f),
                    new Vector3(0.07f, height - 0.3f, 0.07f), MTrim, false);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ------------------------------------------------------------------
        // Escaleras: zancas, pasamanos y postes
        // ------------------------------------------------------------------

        private static void ModelStairs(Transform environment, Transform detail)
        {
            foreach (var group in environment.GetComponentsInChildren<Transform>(true))
            {
                if (!group.name.StartsWith("Stairs") || group.childCount == 0) continue;

                var renderers = group.GetComponentsInChildren<MeshRenderer>();
                if (renderers.Length < 2) continue;

                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

                bool alongX = bounds.size.x >= bounds.size.z;
                float run = alongX ? bounds.size.x : bounds.size.z;
                float width = alongX ? bounds.size.z : bounds.size.x;
                float height = bounds.size.y;
                float angle = Mathf.Atan2(height, Mathf.Max(0.1f, run)) * Mathf.Rad2Deg;

                float minCoordinate = float.MaxValue;
                float maxCoordinate = float.MinValue;
                float minHeight = 0f;
                float maxHeight = 0f;

                foreach (var step in renderers)
                {
                    float coordinate = alongX ? step.bounds.center.x : step.bounds.center.z;
                    if (coordinate < minCoordinate) { minCoordinate = coordinate; minHeight = step.bounds.center.y; }
                    if (coordinate > maxCoordinate) { maxCoordinate = coordinate; maxHeight = step.bounds.center.y; }
                }

                bool ascendingPositive = maxHeight > minHeight;
                Quaternion rotation = alongX
                    ? Quaternion.Euler(0f, 0f, ascendingPositive ? angle : -angle)
                    : Quaternion.Euler(ascendingPositive ? -angle : angle, 0f, 0f);

                float slopeLength = Mathf.Sqrt(run * run + height * height);
                Vector3 slopeDirection = rotation * (alongX ? Vector3.right : Vector3.forward);
                float sideOffset = width * 0.5f + 0.07f;
                Vector3 sideAxis = alongX ? Vector3.forward : Vector3.right;

                var target = ZoneGroup(environment, detail, group);

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 offset = sideAxis * (side * sideOffset);

                    WorldBox(target, group.name + "_Stringer" + side, bounds.center + offset, rotation,
                        new Vector3(0.12f, 0.3f, slopeLength), MTrim);
                    WorldBox(target, group.name + "_Rail" + side, bounds.center + offset + Vector3.up * 1f,
                        rotation, new Vector3(0.06f, 0.06f, slopeLength), MTrim);

                    for (int i = 1; i <= 2; i++)
                    {
                        float t = 0.2f + i * 0.25f;
                        Vector3 basePoint = bounds.center + offset + slopeDirection * ((t - 0.5f) * slopeLength);
                        WorldBox(target, group.name + "_Post" + side + i, basePoint + Vector3.up * 0.5f,
                            Quaternion.identity, new Vector3(0.06f, 1f, 0.06f), MTrim);
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // Estructura interior del almacén
        // ------------------------------------------------------------------

        private static void ModelWarehouseStructure(Transform detail)
        {
            var target = DetailGroup(detail, "Warehouse");

            // Vigas longitudinales bajo la entreplanta (fondo en 2,5 m).
            for (int i = 0; i < 3; i++)
            {
                float z = 20f + i * 1.5f;
                WorldBox(target, "MezzBeam" + i, new Vector3(-10f, 2.35f, z), Quaternion.identity,
                    new Vector3(60f, 0.3f, 0.25f), MSteel);
            }

            // Viguetas transversales (5 cm más bajas para no coplanar).
            for (int i = 0; i < 6; i++)
            {
                float x = -35f + i * 10f;
                WorldBox(target, "MezzJoist" + i, new Vector3(x, 2.3f, 21.5f), Quaternion.identity,
                    new Vector3(0.25f, 0.3f, 5f), MSteel);
            }

            // Pórticos de cubierta.
            WorldBox(target, "RoofBeamLong", new Vector3(-10f, 5.55f, 18f), Quaternion.identity,
                new Vector3(60f, 0.4f, 0.35f), MSteel);

            foreach (float x in new[] { -30f, -10f, 10f })
            {
                WorldBox(target, "RoofRafter" + x, new Vector3(x, 5.5f, 18f), Quaternion.identity,
                    new Vector3(0.35f, 0.4f, 12f), MSteel);
            }

            // Franjas antideslizantes de la pasarela.
            var street = DetailGroup(detail, "EastStreet");
            for (int i = 0; i < 9; i++)
            {
                float z = -16f + i * 4f;
                WorldBox(street, "CatwalkGrip" + i, new Vector3(37.3f, 3.21f, z), Quaternion.identity,
                    new Vector3(4.2f, 0.02f, 0.08f), MTrim);
            }
        }

        // ------------------------------------------------------------------
        // Puertas y ventanas: marcos metálicos
        // ------------------------------------------------------------------

        private static void ModelOpenings(Transform detail)
        {
            foreach (var door in Doors)
            {
                var target = DetailGroup(detail, "Openings");
                float depth = 0.72f;
                float jamb = 0.14f;

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 position = door.AlongX
                        ? new Vector3(door.Center.x + side * (door.Width * 0.5f - jamb * 0.5f + 0.03f),
                            door.Height * 0.5f, door.Center.z)
                        : new Vector3(door.Center.x, door.Height * 0.5f,
                            door.Center.z + side * (door.Width * 0.5f - jamb * 0.5f + 0.03f));

                    Vector3 size = door.AlongX
                        ? new Vector3(jamb, door.Height, depth)
                        : new Vector3(depth, door.Height, jamb);

                    WorldBox(target, "DoorJamb" + side, position, Quaternion.identity, size, MSteel);
                }

                WorldBox(target, "DoorHead",
                    new Vector3(door.Center.x, door.Height - 0.01f, door.Center.z), Quaternion.identity,
                    door.AlongX
                        ? new Vector3(door.Width, 0.14f, depth)
                        : new Vector3(depth, 0.14f, door.Width), MSteel);

                WorldBox(target, "DoorThreshold",
                    new Vector3(door.Center.x, 0.035f, door.Center.z), Quaternion.identity,
                    door.AlongX
                        ? new Vector3(door.Width - 0.1f, 0.05f, depth)
                        : new Vector3(depth, 0.05f, door.Width - 0.1f), MTrim);
            }

            foreach (var window in Windows)
            {
                var target = DetailGroup(detail, "Openings");
                float depth = 0.68f;
                float bottom = 1f;
                float top = 3f;
                float centerY = (bottom + top) * 0.5f;
                float height = top - bottom;

                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 position = new Vector3(window.Center.x, centerY,
                        window.Center.z + side * (window.Width * 0.5f - 0.04f));
                    WorldBox(target, "WindowJamb" + side, position, Quaternion.identity,
                        new Vector3(depth, height, 0.14f), MSteel);
                }

                WorldBox(target, "WindowSill", new Vector3(window.Center.x, bottom - 0.03f, window.Center.z),
                    Quaternion.identity, new Vector3(depth, 0.1f, window.Width + 0.16f), MTrim);
                WorldBox(target, "WindowHead", new Vector3(window.Center.x, top + 0.03f, window.Center.z),
                    Quaternion.identity, new Vector3(depth, 0.1f, window.Width + 0.16f), MTrim);
                WorldBox(target, "WindowMullion", new Vector3(window.Center.x, centerY, window.Center.z),
                    Quaternion.identity, new Vector3(0.05f, height, 0.06f), MSteel);
            }
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        private static Transform ZoneGroup(Transform environment, Transform detail, Transform source)
        {
            Transform zone = source;
            while (zone.parent != null && zone.parent != environment) zone = zone.parent;

            string zoneName = zone.parent == environment ? zone.name : "Misc";
            return DetailGroup(detail, zoneName);
        }

        private static Transform DetailGroup(Transform detail, string name)
        {
            var group = detail.Find(name);
            if (group == null) group = RATIXMapKit.Group(detail, name);
            return group;
        }

        private static string ZoneName(Transform environment, Transform source)
        {
            Transform zone = source;
            while (zone.parent != null && zone.parent != environment) zone = zone.parent;
            return zone.parent == environment ? zone.name : "Misc";
        }

        private static GameObject WorldBox(Transform parent, string name, Vector3 position, Quaternion rotation,
            Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = size;

            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}
