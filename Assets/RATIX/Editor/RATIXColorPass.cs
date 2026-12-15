using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RATIX
{
    /// <summary>
    /// Paso 3 — color base de "Distrito Cero".
    ///
    /// Crea variantes de los materiales actuales (conservando texturas, normales y
    /// máscaras) y asigna una paleta por zona y por pieza. No toca luces, post,
    /// geometría ni colliders.
    /// </summary>
    public static class RATIXColorPass
    {
        private const string SceneName = "ZombieMap_01_DistritoCero";
        private const string MaterialFolder = "Assets/RATIX/Maps/DistritoCero/Art/Materials";
        private const string ColorFolder = MaterialFolder + "/Color";

        private static Material MFloorAsphalt;
        private static Material MFloorConcrete;
        private static Material MPerimeter;
        private static Material MPatio;
        private static Material MStreet;
        private static Material MRoof;
        private static Material MWarehouse;
        private static Material MWest;
        private static Material MSteel;
        private static Material MSteelDark;
        private static Material MTrim;
        private static Material MHazard;
        private static Material MConcreteSolid;
        private static Material MConcreteLightSolid;
        private static Material MWood;
        private static Material MWoodLight;
        private static Material MSteelSolid;
        private static Material MRustSolid;
        private static Material MBarrier;
        private static Material MHazardSolid;
        private static Material MContainerRed;
        private static Material MContainerBlue;
        private static Material MContainerGreen;
        private static Material MContainerRust;
        private static Material MDoor;
        private static Material MWindow;
        private static Material MReja;

        [MenuItem("RATIX/Mapas/Colorear base (Distrito Cero)", false, 29)]
        public static void Run()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != SceneName) { Debug.LogWarning("[RATIX] Abre " + SceneName); return; }

            var root = GameObject.Find(SceneName);
            var environment = root != null ? root.transform.Find("Environment") : null;
            var detail = root != null ? root.transform.Find("Detail") : null;
            if (environment == null || detail == null) { Debug.LogWarning("[RATIX] Faltan grupos."); return; }

            EnsureMaterials();

            Transform player = root.transform.Find("Player");
            Transform hud = root.transform.Find("HUD");
            var counts = new Dictionary<Material, int>();
            int assigned = 0;

            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer == null) continue;
                if (player != null && renderer.transform.IsChildOf(player)) continue;
                if (hud != null && renderer.transform.IsChildOf(hud)) continue;
                if (!(renderer.transform.IsChildOf(environment) || renderer.transform.IsChildOf(detail))) continue;

                string name = renderer.name;
                string parentName = renderer.transform.parent != null ? renderer.transform.parent.name : string.Empty;
                string zone = ZoneOf(renderer.transform, environment, detail);
                Material material = Pick(name, parentName, zone);

                if (material == null) continue;

                Undo.RecordObject(renderer, "Color base");
                renderer.sharedMaterial = material;
                EditorUtility.SetDirty(renderer);
                assigned++;
                counts[material] = counts.TryGetValue(material, out var c) ? c + 1 : 1;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            var report = new StringBuilder();
            foreach (var pair in counts) report.AppendLine(pair.Key.name + ": " + pair.Value);
            Debug.Log("[RATIX] Color base asignado a " + assigned + " renderers.\n" + report);
        }

        // ------------------------------------------------------------------
        // Selección de color
        // ------------------------------------------------------------------

        private static Material Pick(string name, string parentName, string zone)
        {
            if (name.Equals("Rejas", System.StringComparison.OrdinalIgnoreCase)) return MReja;

            // Detalle
            if (name.Contains("_Cap") || name.Contains("_Base") || name.Contains("_Edge")) return MTrim;
            if (name.Contains("Grip")) return MHazard;
            if (name.Contains("Beam") || name.Contains("Joist") || name.Contains("Rafter")) return MSteelDark;
            if (name.StartsWith("DoorFrame")) return MDoor;
            if (name.StartsWith("WindowFrame")) return MWindow;
            if (name.Contains("SkylightRail")) return MSteel;

            // Madera antes de contenedores (existe ContainerPlank)
            if (name.Contains("Plank")) return MWoodLight;
            if (name.Contains("Pallet")) return MWoodLight;
            if (name.Contains("Crate")) return MWood;

            // Contenedores
            if (name.StartsWith("Container")) return ContainerColor(name);

            // Barriles / ventiladores
            if (name.Contains("Barrel")) return name.EndsWith("B") ? MRustSolid : MSteelSolid;
            if (name.Contains("Vent")) return MSteelSolid;

            // Coberturas y barreras
            if (name.StartsWith("Obstacle_Barrier")) return MHazardSolid;
            if (name.Contains("Cover") || name.Contains("Barrier")) return MBarrier;

            // Pilares, escaleras, rampas, escalón de azotea
            if (name.Contains("Column")) return MConcreteLightSolid;
            if (name.Contains("Ramp")) return MConcreteSolid;
            if (parentName.StartsWith("Stairs")) return MConcreteSolid;
            if (parentName == "RoofStep") return MConcreteSolid;

            // Suelos y plataformas
            if (name == "Floor") return MFloorAsphalt;
            if (name == "Platform" || name == "WatchDeck" || name == "UpperFloor") return MFloorConcrete;

            // Estructura metálica
            if (name == "Mezzanine" || name == "Catwalk") return MSteel;
            if (name.StartsWith("MezzParapet")) return MSteelDark;

            // Pretiles
            if (name.StartsWith("Parapet")) return MRoof;
            if (name.StartsWith("CatwalkParapet")) return MStreet;

            // Cubiertas
            if (name.StartsWith("Roof")) return MRoof;

            // Muros por zona
            if (name.Contains("Wall") || name.Contains("Parapet")) return WallForZone(zone);

            // Respaldo
            return WallForZone(zone);
        }

        private static Material WallForZone(string zone)
        {
            switch (zone)
            {
                case "Perimeter": return MPerimeter;
                case "PatioSur": return MPatio;
                case "Warehouse": return MWarehouse;
                case "WestBuilding": return MWest;
                case "EastStreet": return MStreet;
                case "NorthAlley": return MStreet;
                default: return MPerimeter;
            }
        }

        private static Material ContainerColor(string name)
        {
            switch (name)
            {
                case "ContainerA1": return MContainerRed;
                case "ContainerA2": return MContainerBlue;
                case "ContainerA3": return MContainerGreen;
                case "ContainerA4": return MContainerRust;
                case "ContainerB1": return MContainerRust;
                case "ContainerB2": return MContainerRed;
                case "ContainerB3": return MContainerBlue;
            }

            int hash = Mathf.Abs(name.GetHashCode()) % 4;
            return hash == 0 ? MContainerRed : hash == 1 ? MContainerBlue : hash == 2 ? MContainerGreen : MContainerRust;
        }

        private static string ZoneOf(Transform t, Transform environment, Transform detail)
        {
            Transform p = t;
            while (p.parent != null && p.parent != environment && p.parent != detail) p = p.parent;
            return p.parent == environment || p.parent == detail ? p.name : "Misc";
        }

        // ------------------------------------------------------------------
        // Materiales
        // ------------------------------------------------------------------

        private static void EnsureMaterials()
        {
            RATIXMapKit.EnsurePath(ColorFolder);

            Material concreteWall = Load("M_Concrete_Wall");
            Material panelWall = Load("M_Panel_Wall");
            Material concreteFloor = Load("M_Concrete_Floor");
            Material steel = Load("M_Steel");
            Material trim = Load("M_Trim_Metal");
            Material solidWall = Load("M_Block_Wall");
            Material solidCover = Load("M_Block_Cover");
            Material solidWood = Load("M_Block_Wood");
            Material solidSteel = Load("M_Block_Steel");

            MFloorAsphalt = Variant("M_C_Floor_Asphalt", concreteFloor, new Color(0.30f, 0.31f, 0.33f));
            MFloorConcrete = Variant("M_C_Floor_Concrete", concreteFloor, new Color(0.44f, 0.42f, 0.39f));
            MPerimeter = Variant("M_C_Wall_Perimeter", concreteWall, new Color(0.38f, 0.41f, 0.45f));
            MPatio = Variant("M_C_Wall_Patio", concreteWall, new Color(0.52f, 0.46f, 0.38f));
            MStreet = Variant("M_C_Wall_Street", concreteWall, new Color(0.38f, 0.43f, 0.47f));
            MRoof = Variant("M_C_Wall_Roof", concreteWall, new Color(0.30f, 0.32f, 0.35f));
            MWarehouse = Variant("M_C_Panel_Warehouse", panelWall, new Color(0.32f, 0.42f, 0.50f));
            MWest = Variant("M_C_Panel_West", panelWall, new Color(0.50f, 0.43f, 0.35f));
            MSteel = Variant("M_C_Steel", steel, new Color(0.34f, 0.38f, 0.43f));
            MSteelDark = Variant("M_C_Steel_Dark", steel, new Color(0.22f, 0.25f, 0.29f));
            MTrim = Variant("M_C_Trim", trim, new Color(0.18f, 0.19f, 0.21f));
            MHazard = Variant("M_C_Hazard", trim, new Color(0.72f, 0.56f, 0.18f));

            MConcreteSolid = Variant("M_C_Solid_Concrete", solidWall, new Color(0.38f, 0.39f, 0.41f));
            MConcreteLightSolid = Variant("M_C_Solid_Concrete_Light", solidWall, new Color(0.46f, 0.47f, 0.49f));
            MWood = Variant("M_C_Solid_Wood", solidWood, new Color(0.42f, 0.29f, 0.18f));
            MWoodLight = Variant("M_C_Solid_Wood_Light", solidWood, new Color(0.55f, 0.38f, 0.22f));
            MSteelSolid = Variant("M_C_Solid_Steel", solidSteel, new Color(0.26f, 0.29f, 0.33f));
            MRustSolid = Variant("M_C_Solid_Rust", solidSteel, new Color(0.42f, 0.28f, 0.20f));
            MBarrier = Variant("M_C_Solid_Barrier", solidCover, new Color(0.36f, 0.37f, 0.39f));
            MHazardSolid = Variant("M_C_Solid_Hazard", solidCover, new Color(0.68f, 0.52f, 0.16f));
            MContainerRed = Variant("M_C_Container_Red", solidCover, new Color(0.48f, 0.22f, 0.20f));
            MContainerBlue = Variant("M_C_Container_Blue", solidCover, new Color(0.20f, 0.34f, 0.44f));
            MContainerGreen = Variant("M_C_Container_Green", solidCover, new Color(0.26f, 0.38f, 0.29f));
            MContainerRust = Variant("M_C_Container_Rust", solidCover, new Color(0.44f, 0.29f, 0.20f));
            MDoor = Variant("M_C_Door", solidSteel, new Color(0.22f, 0.38f, 0.28f));
            MWindow = Variant("M_C_Window", solidSteel, new Color(0.26f, 0.34f, 0.40f));

            MReja = Load("M_Reja_Malla");
            if (MReja != null)
            {
                MReja.SetColor("_BaseColor", new Color(0.62f, 0.66f, 0.70f));
                EditorUtility.SetDirty(MReja);
            }
        }

        private static Material Load(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/" + name + ".mat");
        }

        private static Material Variant(string name, Material source, Color color)
        {
            if (source == null) { Debug.LogWarning("[RATIX] Falta el material base para " + name); return null; }

            string path = ColorFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(source);
                material.name = name;
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.CopyPropertiesFromMaterial(source);
            }

            material.SetColor("_BaseColor", color);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
