using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Contenido y rutas de "Distrito Cero":
    /// - Corrige la separación de las escaleras del almacén (ya no chocan con el muro).
    /// - Da acceso a la azotea del almacén desde la azotea oeste con una escalera corta.
    /// - Añade pretiles de azotea, barandilla del lucernario y cobertura en altura.
    /// - Añade barriles, palés, ventiladores, pasarela, escalones de parkour y
    ///   más obstáculos. No mueve ni borra la estructura existente.
    /// </summary>
    public static class RATIXDistritoCeroContent
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MeshFolder = "Assets/RATIX/Maps/DistritoCero/Meshes";
        private const string MaterialFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials";

        private enum ColliderKind { None, Box, Mesh }

        private static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();
        private static Material MWall;
        private static Material MCover;
        private static Material MWood;
        private static Material MSteel;
        private static Material MConcrete;

        [MenuItem("RATIX/Mapas/Contenido y azoteas (Distrito Cero)", false, 25)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var environment = root != null ? root.transform.Find("Environment") : null;
            if (environment == null) { Debug.LogWarning("[RATIX] Sin Environment."); return; }

            EnsureMaterials();
            LoadMeshes();

            FixWarehouseStairs(environment);
            BuildRoofAccess(environment);
            BuildRoofCover(environment);
            BuildGroundProps(environment);
            BuildParkour(environment);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RATIX] Contenido, azoteas y parkour añadidos en " + scene.name);
        }

        // ------------------------------------------------------------------
        // Materiales y mallas
        // ------------------------------------------------------------------

        private static void EnsureMaterials()
        {
            MWall = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Block_Wall.mat");
            MCover = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Block_Cover.mat");
            MWood = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Block_Wood.mat");
            MSteel = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Block_Steel.mat");
            MConcrete = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/M_Concrete_Wall.mat");
        }

        private static void LoadMeshes()
        {
            if (Meshes.Count > 0) return;
            foreach (var guid in AssetDatabase.FindAssets("", new[] { MeshFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".obj")) continue;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var filter = model != null ? model.GetComponentInChildren<MeshFilter>(true) : null;
                if (filter != null && filter.sharedMesh != null)
                    Meshes[Path.GetFileNameWithoutExtension(path)] = filter.sharedMesh;
            }
        }

        // ------------------------------------------------------------------
        // Escaleras del almacén: más huella y separadas del muro sur
        // ------------------------------------------------------------------

        private static void FixWarehouseStairs(Transform environment)
        {
            var warehouse = environment.Find("Warehouse");
            if (warehouse == null) return;

            foreach (var pair in new[] { ("StairsEast", 14f), ("StairsWest", -30f) })
            {
                var group = warehouse.Find(pair.Item1);
                if (group == null) continue;

                var complete = group.Find("Complete");
                if (complete != null && Mathf.Abs(complete.position.z - 14.5f) < 0.05f) continue;

                if (complete != null) Object.DestroyImmediate(complete.gameObject);

                SpawnMesh(group, "Complete", "SM_Stairs_45x30", MWall,
                    new Vector3(pair.Item2, 0f, 14.5f), Quaternion.identity, Vector3.one,
                    ColliderKind.Mesh, Vector3.zero);

                Debug.Log("[RATIX] Escalera separada del muro: " + pair.Item1 + " (z 14,5–19)");
            }
        }

        // ------------------------------------------------------------------
        // Acceso y defensa de azoteas
        // ------------------------------------------------------------------

        private static void BuildRoofAccess(Transform environment)
        {
            var warehouse = environment.Find("Warehouse");
            var west = environment.Find("WestBuilding");
            var street = environment.Find("EastStreet");
            if (warehouse == null || west == null || street == null) return;

            // Escalera corta: azotea oeste (5,2) -> azotea del almacén (6,25).
            if (west.Find("RoofStep") == null)
            {
                var step = RATIXMapKit.Group(west, "RoofStep");
                SpawnMesh(step, "Complete", "SM_Step_20x15x105", MWall,
                    new Vector3(-30f, 5.2f, 10.5f), Quaternion.identity, Vector3.one,
                    ColliderKind.Mesh, Vector3.zero);
            }

            // Pretiles de la azotea del almacén (dejan hueco para la escalera y un salto).
            if (warehouse.Find("RoofDetail") == null)
            {
                var roof = RATIXMapKit.Group(warehouse, "RoofDetail");

                AddBox(roof, "ParapetEast", new Vector3(19.85f, 6.7f, 18f), new Vector3(0.3f, 0.9f, 12f), MConcrete);
                AddBox(roof, "ParapetSouthW", new Vector3(-36f, 6.7f, 12.15f), new Vector3(8f, 0.9f, 0.3f), MConcrete);
                AddBox(roof, "ParapetSouthE", new Vector3(-4f, 6.7f, 12.15f), new Vector3(48f, 0.9f, 0.3f), MConcrete);
                AddBox(roof, "ParapetNorthW", new Vector3(-19f, 6.7f, 23.85f), new Vector3(42f, 0.9f, 0.3f), MConcrete);
                AddBox(roof, "ParapetNorthE", new Vector3(13f, 6.7f, 23.85f), new Vector3(14f, 0.9f, 0.3f), MConcrete);

                // Barandilla del lucernario (se puede saltar).
                AddBox(roof, "SkylightRailN", new Vector3(0f, 6.7f, 21f), new Vector3(12.16f, 0.9f, 0.08f), MSteel);
                AddBox(roof, "SkylightRailS", new Vector3(0f, 6.7f, 15f), new Vector3(12.16f, 0.9f, 0.08f), MSteel);
                AddBox(roof, "SkylightRailW", new Vector3(-6f, 6.7f, 18f), new Vector3(0.08f, 0.9f, 6.16f), MSteel);
                AddBox(roof, "SkylightRailE", new Vector3(6f, 6.7f, 18f), new Vector3(0.08f, 0.9f, 6.16f), MSteel);
            }

            // Abertura en el pretil de la pasarela para la pasarela de madera (z 10–14).
            var oldParapet = street.Find("CatwalkParapet");
            if (oldParapet != null)
            {
                Object.DestroyImmediate(oldParapet.gameObject);
                AddBox(street, "CatwalkParapetS", new Vector3(35.2f, 3.7f, -5f), new Vector3(0.25f, 1f, 30f), MConcrete);
                AddBox(street, "CatwalkParapetN", new Vector3(35.2f, 3.7f, 17f), new Vector3(0.25f, 1f, 6f), MConcrete);
            }
        }

        // ------------------------------------------------------------------
        // Cobertura en altura
        // ------------------------------------------------------------------

        private static void BuildRoofCover(Transform environment)
        {
            var warehouse = environment.Find("Warehouse");
            var west = environment.Find("WestBuilding");
            var street = environment.Find("EastStreet");
            var mezz = warehouse != null ? warehouse : null;

            if (warehouse != null && warehouse.Find("RoofProps") == null)
            {
                var roof = RATIXMapKit.Group(warehouse, "RoofProps");
                Crate(roof, "RoofCrateA", "SM_Crate_20x14x20", -20f, 6.25f, 14f, 0f);
                Crate(roof, "RoofCrateB", "SM_Crate_20x12x20", 14f, 6.25f, 14f, 0f);
                Crate(roof, "RoofCrateC", "SM_Crate_24x12x12", 14f, 6.25f, 22f, 0f);
                Crate(roof, "RoofCrateD", "SM_Crate_20x12x20", -14f, 6.25f, 22f, 0f);
                Prop(roof, "RoofBarrelA", "SM_Barrel", -2f, 6.25f, 13.2f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                Prop(roof, "RoofBarrelB", "SM_Barrel", 17.5f, 6.25f, 16f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                Prop(roof, "RoofVentA", "SM_Vent", -24f, 6.25f, 20f, 90f, MSteel, new Vector3(1.6f, 0.96f, 1.2f));
                Prop(roof, "RoofVentB", "SM_Vent", 8f, 6.25f, 22f, 0f, MSteel, new Vector3(1.6f, 0.96f, 1.2f));
                Prop(roof, "RoofPallet", "SM_Pallet", -34f, 6.25f, 22f, 0f, MWood, new Vector3(1.2f, 0.17f, 1f));
            }

            if (west != null && west.Find("RoofProps") == null)
            {
                var roof = RATIXMapKit.Group(west, "RoofProps");
                Prop(roof, "WestVent", "SM_Vent", -36f, 5.2f, 6f, 0f, MSteel, new Vector3(1.6f, 0.96f, 1.2f));
                Prop(roof, "WestBarrelA", "SM_Barrel", -34f, 5.2f, -6f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                Prop(roof, "WestBarrelB", "SM_Barrel", -26f, 5.2f, 6f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                Prop(roof, "WestPallet", "SM_Pallet", -38f, 5.2f, 0f, 90f, MWood, new Vector3(1.2f, 0.17f, 1f));
                Crate(roof, "WestCrateA", "SM_Crate_20x12x20", -26f, 5.2f, -8f, 0f);
                Crate(roof, "WestCrateB", "SM_Crate_24x12x12", -36f, 5.2f, -10f, 0f);
            }

            if (mezz != null && mezz.Find("MezzProps") == null)
            {
                var props = RATIXMapKit.Group(mezz, "MezzProps");
                Crate(props, "MezzCrate", "SM_Crate_20x12x20", -10f, 3f, 21.5f, 0f);
                Prop(props, "MezzBarrel", "SM_Barrel", 10f, 3f, 21.5f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
            }

            if (street != null && street.Find("CatwalkProps") == null)
            {
                var props = RATIXMapKit.Group(street, "CatwalkProps");
                Crate(props, "CatwalkCrate", "SM_Crate_20x12x20", 38.2f, 3.2f, 0f, 0f);
                Prop(props, "CatwalkBarrel", "SM_Barrel", 37.3f, 3.2f, 8f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
            }

            var patio = environment.Find("PatioSur");
            var plaza = environment.Find("Plaza");
            if (patio != null && patio.Find("HighProps") == null)
            {
                var props = RATIXMapKit.Group(patio, "HighProps");
                Prop(props, "WatchBarrel", "SM_Barrel", -25f, 1.8f, -25f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
            }
            if (plaza != null && plaza.Find("PlatformProps") == null)
            {
                var props = RATIXMapKit.Group(plaza, "PlatformProps");
                Prop(props, "PlatformBarrel", "SM_Barrel", 3f, 2.2f, 2f, 0f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
            }
        }

        // ------------------------------------------------------------------
        // Props a nivel de calle
        // ------------------------------------------------------------------

        private static void BuildGroundProps(Transform environment)
        {
            var patio = environment.Find("PatioSur");
            var plaza = environment.Find("Plaza");
            var warehouse = environment.Find("Warehouse");
            var street = environment.Find("EastStreet");

            if (patio != null && patio.Find("Props") == null)
            {
                var props = RATIXMapKit.Group(patio, "Props");
                GroundProp(props, "PatioBarrelA", "SM_Barrel", -14f, -18f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                GroundProp(props, "PatioBarrelB", "SM_Barrel", 14f, -17f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                GroundBarrier(props, "PatioBarrier", 12f, -17f, 22f);
            }

            if (plaza != null && plaza.Find("Props") == null)
            {
                var props = RATIXMapKit.Group(plaza, "Props");
                GroundProp(props, "PlazaBarrelA", "SM_Barrel", -15f, -2f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                GroundProp(props, "PlazaBarrelB", "SM_Barrel", 15f, 2f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                GroundProp(props, "PlazaPallet", "SM_Pallet", 12f, -2f, MWood, new Vector3(1.2f, 0.17f, 1f), 90f);
            }

            if (warehouse != null && warehouse.Find("Props") == null)
            {
                var props = RATIXMapKit.Group(warehouse, "Props");
                GroundProp(props, "WhBarrelA", "SM_Barrel", -4f, 17f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                GroundProp(props, "WhBarrelB", "SM_Barrel", 6f, 20f, MSteel, new Vector3(0.86f, 1.02f, 0.86f));
                GroundPalletStack(props, "WhPallets", -12f, 16f);
                GroundBarrier(props, "WhBarrier", 0f, 20f, -12f);
            }

            if (street != null && street.Find("Props") == null)
            {
                var props = RATIXMapKit.Group(street, "Props");
                GroundBarrier(props, "StreetBarrier", 27.5f, -22f, 0f);
            }
        }

        // ------------------------------------------------------------------
        // Parkour vertical
        // ------------------------------------------------------------------

        private static void BuildParkour(Transform environment)
        {
            var street = environment.Find("EastStreet");
            var plaza = environment.Find("Plaza");

            if (street != null && street.Find("Parkour") == null)
            {
                var parkour = RATIXMapKit.Group(street, "Parkour");

                // Escalones de cajas (0 -> 2,4 m) junto al contenedor B3 (2,6 m).
                Crate(parkour, "StreetCrateStepA", "SM_Crate_20x12x20", 27.5f, 0f, 12f, 0f);
                Crate(parkour, "StreetCrateStepB", "SM_Crate_20x12x20", 27.5f, 1.2f, 12f, 0f);

                // Pasarela del contenedor (2,6) a la pasarela elevada (3,2).
                var rotation = Quaternion.LookRotation(new Vector3(4.2f, 0.6f, 0f).normalized, Vector3.up);
                SpawnMesh(parkour, "ContainerPlank", "SM_Plank", MWood,
                    new Vector3(31f, 2.44f, 12f), rotation, Vector3.one, ColliderKind.Mesh, Vector3.zero);
            }

            if (plaza != null && plaza.Find("Parkour") == null)
            {
                var parkour = RATIXMapKit.Group(plaza, "Parkour");
                Crate(parkour, "PlazaCrateStepA", "SM_Crate_20x12x20", -7.5f, 0f, 2f, 0f);
                Crate(parkour, "PlazaCrateStepB", "SM_Crate_20x12x20", -7.5f, 1.2f, 2f, 0f);
            }
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        private static void Crate(Transform parent, string name, string mesh, float x, float y, float z, float yaw)
        {
            var size = mesh == "SM_Crate_24x12x12" ? new Vector3(2.4f, 1.2f, 1.2f)
                : mesh == "SM_Crate_20x14x20" ? new Vector3(2f, 1.4f, 2f)
                : new Vector3(2f, 1.2f, 2f);
            SpawnMesh(parent, name, mesh, MWood, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f),
                Vector3.one, ColliderKind.Box, size);
        }

        private static void Prop(Transform parent, string name, string mesh, float x, float y, float z, float yaw,
            Material material, Vector3 size)
        {
            SpawnMesh(parent, name, mesh, material, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f),
                Vector3.one, ColliderKind.Box, size);
        }

        private static void GroundProp(Transform parent, string name, string mesh, float x, float z,
            Material material, Vector3 size, float yaw = 0f)
        {
            float support = SupportAt(x, z);
            var center = new Vector3(x, support + size.y * 0.5f, z);
            if (!IsClear(center, size * 0.5f, 0.15f)) return;
            Prop(parent, name, mesh, x, support, z, yaw, material, size);
        }

        private static void GroundPalletStack(Transform parent, string name, float x, float z)
        {
            float support = SupportAt(x, z);
            var size = new Vector3(1.2f, 0.17f, 1f);
            if (!IsClear(new Vector3(x, support + 0.085f, z), size * 0.5f, 0.15f)) return;
            Prop(parent, name + "_A", "SM_Pallet", x, support, z, 0f, MWood, size);
            Prop(parent, name + "_B", "SM_Pallet", x, support + 0.17f, z, 0f, MWood, size);
        }

        private static void GroundBarrier(Transform parent, string name, float x, float z, float yaw)
        {
            float support = SupportAt(x, z);
            var size = new Vector3(3f, 1.1f, 0.8f);
            if (!IsClear(new Vector3(x, support + 0.55f, z), new Vector3(1.5f, 0.55f, 0.4f), 0.25f)) return;
            Prop(parent, name, "SM_Barrier", x, support, z, yaw, MCover, size);
        }

        private static void AddBox(Transform parent, string name, Vector3 center, Vector3 size, Material material)
        {
            var go = RATIXMapKit.Box(parent, name, center, size, material);
            GameObjectUtility.SetStaticEditorFlags(go,
                StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        private static GameObject SpawnMesh(Transform parent, string name, string meshName, Material material,
            Vector3 position, Quaternion rotation, Vector3 scale, ColliderKind kind, Vector3 boxSize)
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

        private static float SupportAt(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 40f, z), Vector3.down, out var hit, 80f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return 0f;
        }

        private static bool IsClear(Vector3 center, Vector3 halfExtents, float margin)
        {
            var hits = Physics.OverlapBox(center, halfExtents + Vector3.one * margin, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore);

            foreach (var hit in hits)
            {
                if (hit == null) continue;
                if (hit.bounds.max.y <= center.y - halfExtents.y + 0.05f) continue; // suelo
                return false;
            }

            return true;
        }
    }
}
