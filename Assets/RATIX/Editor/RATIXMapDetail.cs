using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RATIX
{
    public enum MapTheme
    {
        Generic = 0,
        Foundry = 1,
        Kasbah = 2,
        Pier7 = 3,
        Metro9 = 4
    }

    /// <summary>
    /// Pase de remaster de los mapas Shooter. Trabaja sobre la escena ya montada:
    /// <list type="number">
    /// <item>Sube la calidad de los materiales (albedo + normal + máscara).</item>
    /// <item>Añade detalle geométrico: zócalos, pilastras, tuberías, bandejas de
    /// cables, rejillas, lámparas, carteles y props; lo caro queda en grupos
    /// <see cref="QualityDetail"/> que se apagan en Bajo.</item>
    /// <item>Ajusta luz, niebla, cielo y postprocesado del mapa.</item>
    /// <item>Crea el menú de pausa (SALIR AL LOBBY + calidad gráfica).</item>
    /// </list>
    /// Todo se guarda como escena/prefab/material en disco (Reglas 1 y 2).
    /// </summary>
    public static class RATIXMapDetail
    {
        private const string SharedFolder = "Assets/RATIX/Maps/Shared";
        private const string DetailMaterials = SharedFolder + "/Materials/Detail";
        private const string DetailPrefabs = SharedFolder + "/Prefabs/Detail";
        private const string UIFolder = "Assets/RATIX/UI/";

        private static Material DSteel;
        private static Material DDark;
        private static Material DRust;
        private static Material DWood;
        private static Material DWoodDark;
        private static Material DConcrete;
        private static Material DConcreteDark;
        private static Material DClothCream;
        private static Material DClothRed;
        private static Material DClothBlue;
        private static Material DClay;
        private static Material DSand;
        private static Material DLeaf;
        private static Material DHazard;
        private static Material DLine;
        private static Material DOil;
        private static Material DPuddle;
        private static Material DLampWarm;
        private static Material DLampCold;
        private static Material DLampGreen;
        private static Material DLampRed;
        private static Material DGlowWhite;

        private static GameObject PBarrel;
        private static GameObject PPallet;
        private static GameObject PCrateStack;
        private static GameObject PACUnit;
        private static GameObject PVent;
        private static GameObject PLamp;
        private static GameObject PWallLamp;
        private static GameObject PLantern;
        private static GameObject PPot;
        private static GameObject PSack;
        private static GameObject PBench;
        private static GameObject PBollard;
        private static GameObject PExitSign;
        private static GameObject PSignal;
        private static GameObject PIBeam;
        private static GameObject PRope;

        private static bool prefabsReady;

        // ------------------------------------------------------------------
        // Menú
        // ------------------------------------------------------------------

        [MenuItem("RATIX/Mapas/Remaster visual (escena abierta)", false, 910)]
        public static void RemasterOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            var definition = Object.FindAnyObjectByType<MapDefinition>();
            if (definition == null)
            {
                Debug.LogWarning("[RATIX] La escena abierta no tiene MapDefinition.");
                return;
            }

            if (scene.isDirty) EditorSceneManager.SaveOpenScenes();

            Apply(definition.transform.root, FindEnvironment(definition), definition, ThemeFor(definition.MapId));
            RATIXLightingTools.PrepareOpenScene();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RATIX] Remaster visual aplicado a " + scene.name + ".");
        }

        [MenuItem("RATIX/Mapas/Ajustar luz y post (escena abierta)", false, 914)]
        public static void TuneLightingOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            var definition = Object.FindAnyObjectByType<MapDefinition>();
            if (definition == null)
            {
                Debug.LogWarning("[RATIX] La escena abierta no tiene MapDefinition.");
                return;
            }

            TuneLighting(definition.transform.root, definition, ThemeFor(definition.MapId));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RATIX] Luz y postprocesado ajustados en " + scene.name + ".");
        }

        [MenuItem("RATIX/Mapas/Promover props de juego (escena abierta)", false, 915)]
        public static void PromoteGameplayPropsOpenScene()
        {
            var scene = SceneManager.GetActiveScene();
            var definition = Object.FindAnyObjectByType<MapDefinition>();
            if (definition == null) return;

            int moved = PromoteGameplayProps(definition.transform.root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RATIX] Props de juego movidos a Structure: " + moved);
        }

        /// <summary>
        /// Los props con collider (cobertura) deben existir en todos los niveles:
        /// se mueven de HighDetail a Structure sin rehornear. Solo lo decorativo
        /// (rejillas, manchas, polvo) se queda en las capas altas.
        /// </summary>
        public static int PromoteGameplayProps(Transform mapRoot)
        {
            var detail = mapRoot != null ? mapRoot.Find("Detail") : null;
            if (detail == null) return 0;

            var structure = detail.Find("Structure");
            var high = detail.Find("HighDetail");
            if (structure == null || high == null) return 0;

            string[] gameplay =
            {
                "D_Barrel", "D_Pallet", "D_CrateStack", "D_Pot", "D_Sack", "D_Bench", "D_Bollard"
            };

            var move = new List<Transform>();
            foreach (Transform child in high)
            {
                foreach (var prefix in gameplay)
                {
                    if (!child.name.StartsWith(prefix)) continue;
                    move.Add(child);
                    break;
                }
            }

            foreach (var child in move) child.SetParent(structure, true);
            return move.Count;
        }

        [MenuItem("RATIX/Mapas/Menú de pausa (escena abierta)", false, 911)]
        public static void PauseMenuOnly()
        {
            var scene = SceneManager.GetActiveScene();
            var definition = Object.FindAnyObjectByType<MapDefinition>();
            if (definition == null) return;

            EnsurePauseMenu(definition.transform.root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("RATIX/Mapas/Remaster mapas Shooter (los 4)", false, 912)]
        public static void RemasterShooterMaps()
        {
            EditorSceneManager.SaveOpenScenes();

            string[] scenes =
            {
                "Assets/RATIX/Maps/Foundry/ShooterMap_01.unity",
                "Assets/RATIX/Maps/Kasbah/ShooterMap_02_Kasbah.unity",
                "Assets/RATIX/Maps/Pier7/ShooterMap_03_Muelle7.unity",
                "Assets/RATIX/Maps/Metro9/ShooterMap_04_Metro9.unity"
            };

            foreach (var path in scenes)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var definition = Object.FindAnyObjectByType<MapDefinition>();
                if (definition == null)
                {
                    Debug.LogWarning("[RATIX] Sin MapDefinition en " + path);
                    continue;
                }

                Apply(definition.transform.root, FindEnvironment(definition), definition, ThemeFor(definition.MapId));
                RATIXLightingTools.PrepareOpenScene();

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[RATIX] Remaster visual: " + scene.name);
            }

            Debug.Log("[RATIX] Los 4 mapas Shooter quedaron remasterizados. Hornea la luz de cada uno.");
        }

        // ------------------------------------------------------------------
        // Pase principal
        // ------------------------------------------------------------------

        public static void Apply(Transform mapRoot, Transform environment, MapDefinition definition, MapTheme theme)
        {
            if (mapRoot == null) return;

            EnsureMaterials();
            EnsurePrefabs();

            var old = mapRoot.Find("Detail");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var detail = RATIXMapKit.Group(mapRoot, "Detail");
            var structure = RATIXMapKit.Group(detail, "Structure");
            var high = RATIXMapKit.Group(detail, "HighDetail");
            var ultra = RATIXMapKit.Group(detail, "UltraDetail");
            AddQuality(high, GraphicsTier.High);
            AddQuality(ultra, GraphicsTier.Ultra);

            UpgradeMaterials(environment);

            Vector3 size = definition != null ? definition.ArenaSize : new Vector3(90f, 8f, 60f);
            float hx = size.x * 0.5f;
            float hz = size.z * 0.5f;
            float top = size.y;

            BuildPerimeter(structure, high, theme, hx, hz, top);
            BuildWallGreeble(environment, structure, high, theme);
            BuildFloorMarkings(structure, high, theme, hx, hz);
            BuildThemeProps(structure, high, theme, hx, hz, top, definition);
            BuildMidFieldProps(structure, high, theme, hx, hz, definition);
            BuildSilhouettes(structure, theme, hx, hz, top);
            BuildAtmosphere(ultra, theme, hx, hz, top);

            TuneLighting(mapRoot, definition, theme);

            RATIXMapKit.Polish(environment);
            RATIXMapKit.Polish(detail);

            EnsurePauseMenu(mapRoot);
        }

        private static void AddQuality(Transform group, GraphicsTier minimum)
        {
            var detail = group.gameObject.AddComponent<QualityDetail>();
            detail.Configure(minimum);
        }

        private static Transform FindEnvironment(MapDefinition definition)
        {
            var root = definition.transform.root;
            var environment = root.Find("Environment");
            return environment != null ? environment : root;
        }

        public static MapTheme ThemeFor(string mapId)
        {
            switch (mapId)
            {
                case "shooter_foundry": return MapTheme.Foundry;
                case "shooter_kasbah": return MapTheme.Kasbah;
                case "shooter_pier7": return MapTheme.Pier7;
                case "shooter_metro9": return MapTheme.Metro9;
                default: return MapTheme.Generic;
            }
        }

        // ------------------------------------------------------------------
        // Materiales
        // ------------------------------------------------------------------

        private static void EnsureMaterials()
        {
            if (DSteel != null) return;

            RATIXMapKit.EnsurePath(DetailMaterials);

            DSteel = Mat("D_Steel", new Color(0.62f, 0.65f, 0.68f), 0.85f, 0.45f);
            DDark = Mat("D_Dark", new Color(0.17f, 0.18f, 0.2f), 0.6f, 0.35f);
            DRust = Mat("D_Rust", new Color(0.55f, 0.34f, 0.2f), 0.3f, 0.2f);
            DWood = Mat("D_Wood", new Color(0.55f, 0.4f, 0.26f), 0f, 0.25f);
            DWoodDark = Mat("D_WoodDark", new Color(0.34f, 0.24f, 0.16f), 0f, 0.2f);
            DConcrete = Mat("D_Concrete", new Color(0.55f, 0.56f, 0.57f), 0f, 0.2f);
            DConcreteDark = Mat("D_ConcreteDark", new Color(0.5f, 0.51f, 0.52f), 0f, 0.18f);
            DClothCream = Mat("D_ClothCream", new Color(0.82f, 0.76f, 0.62f), 0f, 0.1f);
            DClothRed = Mat("D_ClothRed", new Color(0.58f, 0.18f, 0.15f), 0f, 0.1f);
            DClothBlue = Mat("D_ClothBlue", new Color(0.2f, 0.3f, 0.42f), 0f, 0.1f);
            DClay = Mat("D_Clay", new Color(0.6f, 0.38f, 0.24f), 0f, 0.15f);
            DSand = Mat("D_Sand", new Color(0.78f, 0.68f, 0.52f), 0f, 0.12f);
            DLeaf = Mat("D_Leaf", new Color(0.2f, 0.32f, 0.16f), 0f, 0.15f);
            DHazard = Mat("D_Hazard", Color.white, 0.2f, 0.45f);
            DLine = Mat("D_Line", new Color(0.78f, 0.59f, 0.19f), 0f, 0.3f);
            DOil = Transparent("D_Oil", new Color(0.05f, 0.05f, 0.06f, 0.62f));
            DPuddle = Transparent("D_Puddle", new Color(0.2f, 0.25f, 0.3f, 0.45f));

            DLampWarm = Emissive("D_LampWarm", new Color(1f, 0.74f, 0.44f), 3.5f);
            DLampCold = Emissive("D_LampCold", new Color(0.74f, 0.86f, 1f), 3.5f);
            DLampGreen = Emissive("D_LampGreen", new Color(0.35f, 1f, 0.55f), 3.5f);
            DLampRed = Emissive("D_LampRed", new Color(1f, 0.22f, 0.16f), 3.5f);
            DGlowWhite = Emissive("D_GlowWhite", new Color(1f, 0.97f, 0.9f), 3f);
        }

        private static Material Mat(string name, Color color, float metallic, float smoothness)
        {
            var material = RATIXMapKit.Lit(DetailMaterials, name, color, metallic, smoothness);
            RATIXSurfaceLibrary.Upgrade(material);
            return material;
        }

        private static Material Emissive(string name, Color color, float intensity)
        {
            var material = RATIXMapKit.Lit(DetailMaterials, name, color, 0f, 0.6f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Material transparente para manchas y charcos (no parecen discos).</summary>
        private static Material Transparent(string name, Color color)
        {
            string path = DetailMaterials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Sube los materiales del mapa (los del arma y compartidos no).</summary>
        private static void UpgradeMaterials(Transform environment)
        {
            if (environment == null) return;

            var seen = new HashSet<Material>();
            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                foreach (var material in renderer.sharedMaterials)
                {
                    if (material == null || !seen.Add(material)) continue;
                    RATIXSurfaceLibrary.Upgrade(material);
                }
            }
        }

        // ------------------------------------------------------------------
        // Prefabs de detalle
        // ------------------------------------------------------------------

        private static void EnsurePrefabs()
        {
            if (prefabsReady) return;
            RATIXMapKit.EnsurePath(DetailPrefabs);

            PBarrel = BuildPrefab("D_Barrel", Barrel);
            PPallet = BuildPrefab("D_Pallet", Pallet);
            PCrateStack = BuildPrefab("D_CrateStack", CrateStack);
            PACUnit = BuildPrefab("D_ACUnit", ACUnit);
            PVent = BuildPrefab("D_Vent", Vent);
            PLamp = BuildPrefab("D_Lamp", HangingLamp);
            PWallLamp = BuildPrefab("D_WallLamp", WallLamp);
            PLantern = BuildPrefab("D_Lantern", Lantern);
            PPot = BuildPrefab("D_Pot", Pot);
            PSack = BuildPrefab("D_Sack", Sack);
            PBench = BuildPrefab("D_Bench", Bench);
            PBollard = BuildPrefab("D_Bollard", Bollard);
            PExitSign = BuildPrefab("D_ExitSign", ExitSign);
            PSignal = BuildPrefab("D_Signal", Signal);
            PIBeam = BuildPrefab("D_IBeam", IBeam);
            PRope = BuildPrefab("D_Rope", RopeCoil);

            prefabsReady = true;
        }

        private static GameObject BuildPrefab(string name, System.Action<Transform> build)
        {
            var root = new GameObject(name);
            build(root.transform);
            return RATIXMapKit.SavePrefab(DetailPrefabs, name, root);
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, bool collider = true, Quaternion? rotation = null)
        {
            return RATIXMapKit.Box(parent, name, position, size, material, collider, rotation);
        }

        private static GameObject Cyl(Transform parent, string name, Vector3 position, float radius,
            float height, Material material, bool collider = true, Quaternion? rotation = null)
        {
            return RATIXMapKit.Cylinder(parent, name, position, radius, height, material, collider, rotation);
        }

        private static GameObject Instance(Transform parent, GameObject prefab, Vector3 position, float yaw, string name = null)
        {
            return RATIXMapKit.Instance(parent, prefab, position, yaw, name);
        }

        private static void Barrel(Transform t)
        {
            Cyl(t, "Body", new Vector3(0f, 0.45f, 0f), 0.32f, 0.9f, DRust);
            Cyl(t, "Rib0", new Vector3(0f, 0.22f, 0f), 0.345f, 0.06f, DDark, false);
            Cyl(t, "Rib1", new Vector3(0f, 0.45f, 0f), 0.345f, 0.06f, DDark, false);
            Cyl(t, "Rib2", new Vector3(0f, 0.68f, 0f), 0.345f, 0.06f, DDark, false);
            Cyl(t, "Lid", new Vector3(0f, 0.91f, 0f), 0.3f, 0.05f, DDark, false);
        }

        private static void Pallet(Transform t)
        {
            for (int i = -1; i <= 1; i++)
                Box(t, "Runner" + i, new Vector3(0f, 0.07f, i * 0.32f), new Vector3(1.1f, 0.14f, 0.12f), DWoodDark);

            for (int i = 0; i < 5; i++)
                Box(t, "Slat" + i, new Vector3(-0.42f + i * 0.21f, 0.18f, 0f), new Vector3(0.16f, 0.05f, 0.92f), DWood);

            Box(t, "Top", new Vector3(0f, 0.2f, 0f), new Vector3(1.1f, 0.03f, 0.9f), DWood, false);
        }

        private static void CrateStack(Transform t)
        {
            Box(t, "CrateA", new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f), DWood);
            Box(t, "BandA", new Vector3(0f, 0.45f, 0f), new Vector3(0.94f, 0.08f, 0.94f), DDark, false);
            Box(t, "CrateB", new Vector3(0.15f, 1.2f, 0.08f), new Vector3(0.72f, 0.6f, 0.72f), DWood, true, Quaternion.Euler(0f, 14f, 0f));
            Box(t, "BandB", new Vector3(0.15f, 1.2f, 0.08f), new Vector3(0.76f, 0.06f, 0.76f), DDark, false, Quaternion.Euler(0f, 14f, 0f));
        }

        private static void ACUnit(Transform t)
        {
            Box(t, "Body", new Vector3(0f, 0.5f, 0f), new Vector3(1.5f, 1f, 0.7f), DSteel);
            Box(t, "Top", new Vector3(0f, 1.02f, 0f), new Vector3(1.56f, 0.06f, 0.76f), DDark, false);
            Cyl(t, "Fan", new Vector3(0.25f, 0.5f, 0.36f), 0.3f, 0.04f, DDark, false, Quaternion.Euler(90f, 0f, 0f));
            for (int i = -2; i <= 2; i++)
                Box(t, "Grille" + i, new Vector3(-0.5f, 0.5f + i * 0.14f, 0.38f), new Vector3(0.55f, 0.03f, 0.02f), DSteel, false);
            Box(t, "LegL", new Vector3(-0.6f, 0.15f, 0f), new Vector3(0.08f, 0.3f, 0.6f), DDark, false);
            Box(t, "LegR", new Vector3(0.6f, 0.15f, 0f), new Vector3(0.08f, 0.3f, 0.6f), DDark, false);
            Cyl(t, "Pipe", new Vector3(0.75f, 0.4f, -0.3f), 0.05f, 0.9f, DRust, false, Quaternion.Euler(90f, 0f, 0f));
        }

        private static void Vent(Transform t)
        {
            Box(t, "Frame", new Vector3(0f, 0f, 0f), new Vector3(1.2f, 0.7f, 0.12f), DSteel);
            Box(t, "Hole", new Vector3(0f, 0f, 0.065f), new Vector3(1f, 0.54f, 0.02f), DDark, false);
            for (int i = -3; i <= 3; i++)
                Box(t, "Slat" + i, new Vector3(0f, i * 0.14f, 0.085f), new Vector3(1f, 0.055f, 0.03f), DSteel, false);
        }

        private static void HangingLamp(Transform t)
        {
            Cyl(t, "Cable", new Vector3(0f, 1.1f, 0f), 0.02f, 1.4f, DDark, false);
            Cyl(t, "Shade", new Vector3(0f, 0.36f, 0f), 0.34f, 0.16f, DDark);
            Cyl(t, "Lens", new Vector3(0f, 0.26f, 0f), 0.3f, 0.03f, DLampWarm, false);
            Box(t, "GuardA", new Vector3(0f, 0.24f, 0f), new Vector3(0.68f, 0.02f, 0.04f), DDark, false);
            Box(t, "GuardB", new Vector3(0f, 0.24f, 0f), new Vector3(0.04f, 0.02f, 0.68f), DDark, false);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.78f, 0.55f);
            light.range = 14f;
            light.intensity = 4.2f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void WallLamp(Transform t)
        {
            Box(t, "Bracket", new Vector3(0f, 0f, -0.12f), new Vector3(0.24f, 0.24f, 0.24f), DDark);
            Box(t, "Arm", new Vector3(0f, 0.06f, 0.12f), new Vector3(0.08f, 0.08f, 0.34f), DDark, false);
            Box(t, "Shade", new Vector3(0f, 0.02f, 0.3f), new Vector3(0.36f, 0.12f, 0.42f), DSteel, false);
            Box(t, "Lens", new Vector3(0f, -0.05f, 0.3f), new Vector3(0.3f, 0.03f, 0.36f), DLampWarm, false);
        }

        private static void Lantern(Transform t)
        {
            Cyl(t, "Chain", new Vector3(0f, 0.9f, 0f), 0.015f, 0.6f, DDark, false);
            Cyl(t, "Top", new Vector3(0f, 0.6f, 0f), 0.2f, 0.06f, DDark, false);
            Cyl(t, "Core", new Vector3(0f, 0.4f, 0f), 0.16f, 0.3f, DLampWarm, false);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f;
                var rot = Quaternion.Euler(0f, angle, 0f);
                var offset = rot * new Vector3(0.17f, 0f, 0f);
                Box(t, "Bar" + i, new Vector3(0f, 0.4f, 0f) + offset, new Vector3(0.03f, 0.34f, 0.03f), DDark, false);
            }
            Cyl(t, "Bottom", new Vector3(0f, 0.24f, 0f), 0.18f, 0.05f, DDark, false);

            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.66f, 0.36f);
            light.range = 7f;
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void Pot(Transform t)
        {
            RATIXMapKit.Sphere(t, "Body", new Vector3(0f, 0.34f, 0f), new Vector3(0.55f, 0.7f, 0.55f), DClay);
            Cyl(t, "Neck", new Vector3(0f, 0.72f, 0f), 0.14f, 0.16f, DClay, false);
            Cyl(t, "Rim", new Vector3(0f, 0.82f, 0f), 0.19f, 0.04f, DClay, false);
        }

        private static void Sack(Transform t)
        {
            Capsule(t, "Body", new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 0.55f, 0.9f), DClothCream);
            Cyl(t, "Tie", new Vector3(0f, 1.08f, 0f), 0.16f, 0.12f, DDark, false);
            Box(t, "Fold", new Vector3(0f, 1.16f, 0f), new Vector3(0.5f, 0.1f, 0.5f), DClothCream, false);
        }

        private static GameObject Capsule(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static void Bench(Transform t)
        {
            for (int i = 0; i < 3; i++)
                Box(t, "Seat" + i, new Vector3(0f, 0.46f, -0.22f + i * 0.18f), new Vector3(1.8f, 0.06f, 0.16f), DWood);

            for (int i = 0; i < 2; i++)
                Box(t, "Back" + i, new Vector3(0f, 0.72f + i * 0.18f, 0.32f), new Vector3(1.8f, 0.06f, 0.14f), DWood, false);

            Box(t, "LegL", new Vector3(-0.75f, 0.23f, 0f), new Vector3(0.08f, 0.46f, 0.6f), DDark);
            Box(t, "LegR", new Vector3(0.75f, 0.23f, 0f), new Vector3(0.08f, 0.46f, 0.6f), DDark);
            Box(t, "BackPostL", new Vector3(-0.75f, 0.62f, 0.32f), new Vector3(0.07f, 0.6f, 0.07f), DDark, false);
            Box(t, "BackPostR", new Vector3(0.75f, 0.62f, 0.32f), new Vector3(0.07f, 0.6f, 0.07f), DDark, false);
        }

        private static void Bollard(Transform t)
        {
            Cyl(t, "Base", new Vector3(0f, 0.06f, 0f), 0.34f, 0.12f, DConcrete);
            Cyl(t, "Post", new Vector3(0f, 0.5f, 0f), 0.2f, 0.8f, DRust);
            Cyl(t, "Cap", new Vector3(0f, 0.92f, 0f), 0.26f, 0.1f, DRust, false);
            Cyl(t, "Band", new Vector3(0f, 0.7f, 0f), 0.215f, 0.06f, DDark, false);
        }

        private static void ExitSign(Transform t)
        {
            Box(t, "Box", new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.34f, 0.12f), DDark);
            Box(t, "Face", new Vector3(0f, 0f, 0.07f), new Vector3(0.82f, 0.26f, 0.02f), DLampGreen, false);
            Box(t, "ArrowStem", new Vector3(-0.06f, 0f, 0.09f), new Vector3(0.35f, 0.07f, 0.01f), DDark, false);
            Box(t, "ArrowHead1", new Vector3(0.14f, 0.055f, 0.09f), new Vector3(0.2f, 0.05f, 0.01f), DDark, false, Quaternion.Euler(0f, 0f, 40f));
            Box(t, "ArrowHead2", new Vector3(0.14f, -0.055f, 0.09f), new Vector3(0.2f, 0.05f, 0.01f), DDark, false, Quaternion.Euler(0f, 0f, -40f));
        }

        private static void Signal(Transform t)
        {
            Cyl(t, "Pole", new Vector3(0f, 1f, 0f), 0.05f, 2f, DDark);
            Box(t, "Head", new Vector3(0f, 2.05f, 0f), new Vector3(0.3f, 0.5f, 0.22f), DDark);
            Cyl(t, "Red", new Vector3(0f, 2.15f, 0.12f), 0.08f, 0.03f, DLampRed, false, Quaternion.Euler(90f, 0f, 0f));
            Cyl(t, "Green", new Vector3(0f, 1.95f, 0.12f), 0.08f, 0.03f, DLampGreen, false, Quaternion.Euler(90f, 0f, 0f));
        }

        private static void IBeam(Transform t)
        {
            const float height = 4f;
            Box(t, "Web", new Vector3(0f, height * 0.5f, 0f), new Vector3(0.1f, height, 0.34f), DSteel);
            Box(t, "FlangeA", new Vector3(0f, height * 0.5f, 0f), new Vector3(0.4f, height, 0.06f), DSteel);
            Box(t, "FlangeB", new Vector3(0f, 0.1f, 0f), new Vector3(0.44f, 0.06f, 0.4f), DSteel, false);
            Box(t, "FlangeC", new Vector3(0f, height - 0.1f, 0f), new Vector3(0.44f, 0.06f, 0.4f), DSteel, false);
            for (int i = 0; i < 4; i++)
                Box(t, "Bolt" + i, new Vector3(0f, 0.35f + i * 1.1f, 0.19f), new Vector3(0.07f, 0.07f, 0.03f), DDark, false);
        }

        private static void RopeCoil(Transform t)
        {
            Cyl(t, "Coil", new Vector3(0f, 0.08f, 0f), 0.34f, 0.16f, DClothCream);
            Cyl(t, "Hole", new Vector3(0f, 0.16f, 0f), 0.14f, 0.02f, DDark, false);
            Cyl(t, "Ring", new Vector3(0f, 0.17f, 0f), 0.2f, 0.03f, DClothCream, false);
        }

        // ------------------------------------------------------------------
        // Detalle de perímetro
        // ------------------------------------------------------------------

        private static void BuildPerimeter(Transform structure, Transform high, MapTheme theme, float hx, float hz, float top)
        {
            float inner = 0.62f;
            bool industrial = theme == MapTheme.Foundry || theme == MapTheme.Pier7 || theme == MapTheme.Metro9;

            var baseMat = theme == MapTheme.Kasbah ? DConcreteDark : DConcreteDark;

            // Zócalo en las cuatro paredes.
            Box(structure, "SkirtingN", new Vector3(0f, 0.11f, hz - inner), new Vector3(hx * 2f - 1.2f, 0.22f, 0.1f), baseMat, false);
            Box(structure, "SkirtingS", new Vector3(0f, 0.11f, -hz + inner), new Vector3(hx * 2f - 1.2f, 0.22f, 0.1f), baseMat, false);
            Box(structure, "SkirtingE", new Vector3(hx - inner, 0.11f, 0f), new Vector3(0.1f, 0.22f, hz * 2f - 1.2f), baseMat, false);
            Box(structure, "SkirtingW", new Vector3(-hx + inner, 0.11f, 0f), new Vector3(0.1f, 0.22f, hz * 2f - 1.2f), baseMat, false);

            // Cornisa superior.
            float corniceY = Mathf.Max(1f, top - 0.55f);
            Box(structure, "CorniceN", new Vector3(0f, corniceY, hz - inner - 0.06f), new Vector3(hx * 2f - 1f, 0.22f, 0.24f), DConcreteDark, false);
            Box(structure, "CorniceS", new Vector3(0f, corniceY, -hz + inner + 0.06f), new Vector3(hx * 2f - 1f, 0.22f, 0.24f), DConcreteDark, false);
            Box(structure, "CorniceE", new Vector3(hx - inner - 0.06f, corniceY, 0f), new Vector3(0.24f, 0.22f, hz * 2f - 1f), DConcreteDark, false);
            Box(structure, "CorniceW", new Vector3(-hx + inner + 0.06f, corniceY, 0f), new Vector3(0.24f, 0.22f, hz * 2f - 1f), DConcreteDark, false);

            if (industrial)
                BuildIndustrialRuns(structure, high, hx, hz, top);
            else
                BuildKasbahRuns(structure, high, hx, hz, top);

            BuildWallLamps(structure, theme, hx, hz, top);

            if (theme == MapTheme.Metro9) BuildMetroLamps(structure, hx, hz, top);
        }

        /// <summary>Dos hileras de lámparas colgadas del techo de la estación.</summary>
        private static void BuildMetroLamps(Transform structure, float hx, float hz, float top)
        {
            float y = Mathf.Min(top - 1.3f, 7.2f);
            float zLane = Mathf.Min(hz * 0.45f, 14f);

            for (float x = -hx + 10f; x <= hx - 10f; x += 12f)
            {
                Instance(structure, PLamp, new Vector3(x, y, zLane), 0f, "CeilingLampN");
                Instance(structure, PLamp, new Vector3(x, y, -zLane), 0f, "CeilingLampS");

                // Relleno bajo la entreplanta: quita el negro de las caras ocultas.
                FillLight(structure, new Vector3(x, 3.6f, zLane * 0.6f), 10f);
                FillLight(structure, new Vector3(x, 3.6f, -zLane * 0.6f), 10f);
            }
        }

        private static void FillLight(Transform parent, Vector3 position, float range)
        {
            var go = new GameObject("FillLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.62f, 0.72f, 0.86f);
            light.range = range;
            light.intensity = 1.4f;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Baked;
        }

        private static void BuildIndustrialRuns(Transform structure, Transform high, float hx, float hz, float top)
        {
            float face = 0.78f;

            // Tuberías a lo largo de las cuatro paredes.
            PipeRun(structure, "PipeN", new Vector3(0f, 2.5f, hz - face), hx * 2f - 2f, true, 0.14f, null, new Vector3(0f, 0f, 0.3f));
            PipeRun(structure, "PipeS", new Vector3(0f, 2.5f, -hz + face), hx * 2f - 2f, true, 0.14f, null, new Vector3(0f, 0f, -0.3f));
            PipeRun(structure, "PipeE", new Vector3(hx - face, 2.5f, 0f), hz * 2f - 2f, false, 0.14f, null, new Vector3(0.3f, 0f, 0f));
            PipeRun(structure, "PipeW", new Vector3(-hx + face, 2.5f, 0f), hz * 2f - 2f, false, 0.14f, null, new Vector3(-0.3f, 0f, 0f));

            PipeRun(structure, "ConduitN", new Vector3(0f, 0.55f, hz - face), hx * 2f - 2f, true, 0.055f, null, new Vector3(0f, 0f, 0.3f));
            PipeRun(structure, "ConduitS", new Vector3(0f, 0.55f, -hz + face), hx * 2f - 2f, true, 0.055f, null, new Vector3(0f, 0f, -0.3f));
            PipeRun(structure, "ConduitE", new Vector3(hx - face, 0.55f, 0f), hz * 2f - 2f, false, 0.055f, null, new Vector3(0.3f, 0f, 0f));
            PipeRun(structure, "ConduitW", new Vector3(-hx + face, 0.55f, 0f), hz * 2f - 2f, false, 0.055f, null, new Vector3(-0.3f, 0f, 0f));

            PipeRun(high, "SteamN", new Vector3(0f, 3.35f, hz - face + 0.08f), hx * 2f - 2f, true, 0.09f, DRust, new Vector3(0f, 0f, 0.3f));
            PipeRun(high, "SteamS", new Vector3(0f, 3.35f, -hz + face - 0.08f), hx * 2f - 2f, true, 0.09f, DRust, new Vector3(0f, 0f, -0.3f));
            PipeRun(high, "SteamE", new Vector3(hx - face + 0.08f, 3.35f, 0f), hz * 2f - 2f, false, 0.09f, DRust, new Vector3(0.3f, 0f, 0f));
            PipeRun(high, "SteamW", new Vector3(-hx + face - 0.08f, 3.35f, 0f), hz * 2f - 2f, false, 0.09f, DRust, new Vector3(-0.3f, 0f, 0f));

            // Bandeja de cables cerca del techo.
            float trayY = Mathf.Max(2f, top - 1.4f);
            Box(high, "TrayN", new Vector3(0f, trayY, hz - 0.8f), new Vector3(hx * 2f - 2f, 0.08f, 0.42f), DSteel, false);
            Box(high, "TrayS", new Vector3(0f, trayY, -hz + 0.8f), new Vector3(hx * 2f - 2f, 0.08f, 0.42f), DSteel, false);
            Box(high, "TrayE", new Vector3(hx - 0.8f, trayY, 0f), new Vector3(0.42f, 0.08f, hz * 2f - 2f), DSteel, false);
            Box(high, "TrayW", new Vector3(-hx + 0.8f, trayY, 0f), new Vector3(0.42f, 0.08f, hz * 2f - 2f), DSteel, false);

            // Pilastras metálicas y rejillas de ventilación.
            for (float x = -hx + 4f; x <= hx - 4f; x += 9f)
            {
                Instance(structure, PIBeam, new Vector3(x, 0f, hz - 0.58f), 0f, "IBeamN");
                Instance(structure, PIBeam, new Vector3(x, 0f, -hz + 0.58f), 180f, "IBeamS");
            }

            for (float z = -hz + 4f; z <= hz - 4f; z += 9f)
            {
                Instance(structure, PIBeam, new Vector3(hx - 0.58f, 0f, z), 90f, "IBeamE");
                Instance(structure, PIBeam, new Vector3(-hx + 0.58f, 0f, z), -90f, "IBeamW");
            }

            for (float x = -hx + 7f; x <= hx - 7f; x += 13f)
            {
                Instance(high, PVent, new Vector3(x, 3.9f, hz - 0.56f), 180f, "VentN");
                Instance(high, PVent, new Vector3(x, 3.9f, -hz + 0.56f), 0f, "VentS");
            }

            for (float z = -hz + 7f; z <= hz - 7f; z += 13f)
            {
                Instance(high, PVent, new Vector3(hx - 0.56f, 3.9f, z), 270f, "VentE");
                Instance(high, PVent, new Vector3(-hx + 0.56f, 3.9f, z), 90f, "VentW");
            }

            // Aparatos de aire apoyados en el suelo, contra la pared.
            for (float x = -hx + 11f; x <= hx - 11f; x += 22f)
            {
                Instance(structure, PACUnit, new Vector3(x, 0f, hz - 0.95f), 180f, "ACN");
                Instance(structure, PACUnit, new Vector3(x, 0f, -hz + 0.95f), 0f, "ACS");
            }
        }

        private static void BuildKasbahRuns(Transform structure, Transform high, float hx, float hz, float top)
        {
            // Vigas de madera que asoman del muro (arquitectura de tierra).
            // A media altura: si van cerca del borde superior parecen flotar.
            float beamY = Mathf.Min(top - 1.1f, 4.8f);
            for (float x = -hx + 3f; x <= hx - 3f; x += 2.6f)
            {
                Cyl(structure, "VigaN", new Vector3(x, beamY, hz - 0.85f), 0.07f, 0.75f, DWoodDark, false, Quaternion.Euler(90f, 0f, 0f));
                Cyl(structure, "VigaS", new Vector3(x, beamY, -hz + 0.85f), 0.07f, 0.75f, DWoodDark, false, Quaternion.Euler(90f, 0f, 0f));
            }

            for (float z = -hz + 3f; z <= hz - 3f; z += 2.6f)
            {
                Cyl(structure, "VigaE", new Vector3(hx - 0.85f, beamY, z), 0.07f, 0.75f, DWoodDark, false, Quaternion.Euler(0f, 0f, 90f));
                Cyl(structure, "VigaW", new Vector3(-hx + 0.85f, beamY, z), 0.07f, 0.75f, DWoodDark, false, Quaternion.Euler(0f, 0f, 90f));
            }

            // Toldos de tela sobre el muro.
            for (float x = -hx + 8f; x <= hx - 8f; x += 12f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var z = side * (hz - 1.5f);
                    Box(high, "Awning", new Vector3(x, 3.1f, z), new Vector3(4.4f, 0.08f, 2.2f), side > 0 ? DClothCream : DClothRed,
                        false, Quaternion.Euler(side * 12f, 0f, 0f));
                    Box(high, "AwningTrim", new Vector3(x, 3.0f, z - side * 1.05f), new Vector3(4.5f, 0.16f, 0.08f),
                        side > 0 ? DClothRed : DClothBlue, false);
                    Cyl(high, "AwningPoleA", new Vector3(x - 2f, 1.55f, z - side * 1f), 0.05f, 3.1f, DWoodDark, false);
                    Cyl(high, "AwningPoleB", new Vector3(x + 2f, 1.55f, z - side * 1f), 0.05f, 3.1f, DWoodDark, false);
                }
            }

            // Faroles colgados.
            for (float x = -hx + 10f; x <= hx - 10f; x += 15f)
            {
                Instance(structure, PLantern, new Vector3(x, top - 2.1f, hz - 1.6f), 0f, "LanternN");
                Instance(structure, PLantern, new Vector3(x, top - 2.1f, -hz + 1.6f), 0f, "LanternS");
            }
        }

        private static void PipeRun(Transform parent, string name, Vector3 position, float length, bool alongX,
            float radius, Material material = null, Vector3 wallOffset = default)
        {
            material = material != null ? material : DRust;
            var rotation = alongX ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f);

            Cyl(parent, name, position, radius, length, material, false, rotation);

            bool toWall = wallOffset.sqrMagnitude > 0.0001f;
            float step = 4.5f;
            int count = Mathf.FloorToInt(length / step);
            for (int i = 0; i <= count; i++)
            {
                float offset = -length * 0.5f + i * step;
                var bracketPos = position + (alongX ? new Vector3(offset, 0f, 0f) : new Vector3(0f, 0f, offset));

                if (!toWall)
                {
                    Box(parent, name + "_Bracket" + i, bracketPos, alongX
                        ? new Vector3(0.1f, radius * 2f + 0.1f, 0.28f)
                        : new Vector3(0.28f, radius * 2f + 0.1f, 0.1f), DDark, false);
                    continue;
                }

                var center = bracketPos + wallOffset * 0.5f;
                var size = new Vector3(0.1f, radius * 2f + 0.12f, Mathf.Abs(wallOffset.z) + 0.06f);
                if (!alongX) size = new Vector3(Mathf.Abs(wallOffset.x) + 0.06f, radius * 2f + 0.12f, 0.1f);
                Box(parent, name + "_Bracket" + i, center, size, DDark, false);
            }
        }

        private static void BuildWallLamps(Transform structure, MapTheme theme, float hx, float hz, float top)
        {
            float y = Mathf.Min(4.6f, top - 2.2f);
            if (theme == MapTheme.Metro9) y = Mathf.Min(5f, top - 3f);

            for (float x = -hx + 8f; x <= hx - 8f; x += 14f)
            {
                WallLamp(structure, theme, new Vector3(x, y, hz - 0.52f), 180f, "LampN");
                WallLamp(structure, theme, new Vector3(x, y, -hz + 0.52f), 0f, "LampS");
            }

            for (float z = -hz + 8f; z <= hz - 8f; z += 14f)
            {
                WallLamp(structure, theme, new Vector3(hx - 0.52f, y, z), 270f, "LampE");
                WallLamp(structure, theme, new Vector3(-hx + 0.52f, y, z), 90f, "LampW");
            }
        }

        /// <summary>
        /// Lámpara de pared: aplique industrial o farol de Kasbah con su viga.
        /// Nunca cuelga de un cable si no hay techo (eso parecía un objeto flotante).
        /// </summary>
        private static void WallLamp(Transform parent, MapTheme theme, Vector3 position, float yaw, string name)
        {
            if (theme == MapTheme.Kasbah)
            {
                var rotation = Quaternion.Euler(0f, yaw, 0f);
                Box(parent, name + "_Bracket", position + rotation * new Vector3(0f, 0.78f, 0.24f),
                    new Vector3(0.7f, 0.08f, 0.6f), DWoodDark, false, rotation);
                Cyl(parent, name + "_Chain", position + rotation * new Vector3(0f, 0.62f, 0.42f),
                    0.013f, 0.35f, DDark, false);
                Instance(parent, PLantern, position + rotation * new Vector3(0f, 0.1f, 0.42f), yaw, name);
                return;
            }

            Instance(parent, PWallLamp, position, yaw, name);
        }

        // ------------------------------------------------------------------
        // Detalle sobre los edificios interiores
        // ------------------------------------------------------------------

        /// <summary>
        /// Recorre las paredes grandes de la escena (edificios, almacenes, casas) y
        /// les añade zócalo, cornisa, tubería y una rejilla. La cara solo se decora
        /// si tiene 2 m libres delante, así no se mete dentro de otro edificio.
        /// </summary>
        private static void BuildWallGreeble(Transform environment, Transform structure, Transform high, MapTheme theme)
        {
            if (environment == null) return;

            bool industrial = theme == MapTheme.Foundry || theme == MapTheme.Pier7 || theme == MapTheme.Metro9;
            int decorated = 0;
            int lamps = 0;

            foreach (var renderer in environment.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (decorated >= 22) break;

                var collider = renderer.GetComponent<Collider>();
                if (collider == null) continue;

                var b = renderer.bounds;
                bool alongX = b.size.z < b.size.x;
                float thickness = alongX ? b.size.z : b.size.x;
                float length = alongX ? b.size.x : b.size.z;

                if (b.size.y < 2.2f || b.size.y > 12f) continue;
                if (length < 5f || thickness > 1.4f) continue;
                if (length > 40f) continue; // muros del perímetro: ya tienen detalle

                bool any = false;
                for (int side = -1; side <= 1; side += 2)
                {
                    var normal = alongX ? new Vector3(0f, 0f, side) : new Vector3(side, 0f, 0f);
                    var face = b.center + normal * (thickness * 0.5f + 0.02f);

                    // ¿Hay hueco delante de esta cara?
                    if (!Physics.Raycast(face + normal * 2.4f + Vector3.up * 1.2f, -normal, out var hit, 2.8f))
                        continue;
                    if (hit.collider != collider) continue;

                    any = true;

                    var bottom = new Vector3(face.x, b.min.y + 0.13f, face.z) + normal * 0.03f;
                    var bottomSize = alongX
                        ? new Vector3(length - 0.7f, 0.26f, 0.1f)
                        : new Vector3(0.1f, 0.26f, length - 0.7f);
                    Box(structure, "WallSkirt", bottom, bottomSize, DConcreteDark, false);

                    var top = new Vector3(face.x, b.max.y - 0.35f, face.z) + normal * 0.04f;
                    var topSize = alongX
                        ? new Vector3(length - 0.6f, 0.2f, 0.2f)
                        : new Vector3(0.2f, 0.2f, length - 0.6f);
                    Box(structure, "WallCornice", top, topSize, DConcreteDark, false);

                    if (industrial)
                    {
                        var pipePos = face + normal * 0.2f + Vector3.up * 2.35f;
                        Cyl(structure, "WallPipe", pipePos, 0.06f, length - 0.9f, DRust, false,
                            alongX ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f));

                        if (length > 8f)
                        {
                            var ventPos = face + normal * 0.08f + Vector3.up * 3.4f;
                            var ventYaw = alongX
                                ? (side > 0 ? 0f : 180f)
                                : (side > 0 ? 90f : 270f);
                            Instance(high, PVent, ventPos, ventYaw, "WallVent");
                        }

                        if (lamps < 8 && length > 9f && (theme == MapTheme.Foundry || theme == MapTheme.Metro9))
                        {
                            var lampYaw = alongX ? (side > 0 ? 0f : 180f) : (side > 0 ? 90f : 270f);
                            var lampPos = face + normal * 0.02f + Vector3.up * Mathf.Min(4.4f, b.max.y - 1f);
                            Instance(structure, PWallLamp, lampPos, lampYaw, "WallBuildingLamp");
                            lamps++;
                        }
                    }
                    else if (theme == MapTheme.Kasbah)
                    {
                        for (float t = -length * 0.5f + 1.4f; t <= length * 0.5f - 1.4f; t += 2.5f)
                        {
                            var beamPos = face + normal * 0.3f + Vector3.up * Mathf.Min(4.6f, b.max.y - 0.9f);
                            if (alongX) beamPos.x += t; else beamPos.z += t;
                            Cyl(structure, "WallBeam", beamPos, 0.06f, 0.45f, DWoodDark, false,
                                alongX ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, 0f, 90f));
                        }
                    }
                }

                if (any) decorated++;
            }
        }

        private static void BuildFloorMarkings(Transform structure, Transform high, MapTheme theme, float hx, float hz)
        {
            if (theme == MapTheme.Kasbah || theme == MapTheme.Metro9) return;

            float y = 0.018f;

            Box(structure, "SafetyLineN", new Vector3(0f, y, hz * 0.36f), new Vector3(hx * 1.5f, 0.014f, 0.16f), DLine, false);
            Box(structure, "SafetyLineS", new Vector3(0f, y, -hz * 0.36f), new Vector3(hx * 1.5f, 0.014f, 0.16f), DLine, false);
            Box(structure, "SafetyLineE", new Vector3(hx * 0.36f, y, 0f), new Vector3(0.16f, 0.014f, hz * 1.5f), DLine, false);
            Box(structure, "SafetyLineW", new Vector3(-hx * 0.36f, y, 0f), new Vector3(0.16f, 0.014f, hz * 1.5f), DLine, false);

            for (float x = -hx * 0.55f; x <= hx * 0.55f; x += 1.8f)
                Box(structure, "Dash", new Vector3(x, y, 0f), new Vector3(0.85f, 0.012f, 0.1f), DLine, false);

            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(-hx * 0.62f, hx * 0.62f, Hash(i, 1.7f, 41));
                float z = Mathf.Lerp(-hz * 0.62f, hz * 0.62f, Hash(i, 3.1f, 43));
                float radius = Mathf.Lerp(0.9f, 2.4f, Hash(i, 5.3f, 47));

                // Varios discos solapados: la mancha deja de ser un círculo perfecto.
                for (int b = 0; b < 3; b++)
                {
                    float ox = (Hash(i, b + 2.3f, 48) - 0.5f) * radius * 0.8f;
                    float oz = (Hash(i, b + 4.7f, 49) - 0.5f) * radius * 0.8f;
                    float r = radius * Mathf.Lerp(0.55f, 0.95f, Hash(i, b + 6.1f, 50));
                    Cyl(high, "Stain", new Vector3(x + ox, 0.006f, z + oz), r, 0.008f, DOil, false);
                }
            }

            if (theme == MapTheme.Foundry || theme == MapTheme.Pier7)
            {
                for (int i = 0; i < 5; i++)
                {
                    float x = Mathf.Lerp(-hx * 0.5f, hx * 0.5f, Hash(i, 7.7f, 53));
                    float z = Mathf.Lerp(-hz * 0.5f, hz * 0.5f, Hash(i, 9.1f, 59));
                    float radius = Mathf.Lerp(0.7f, 1.8f, Hash(i, 11.3f, 61));

                    Cyl(high, "PuddleA", new Vector3(x, 0.008f, z), radius, 0.008f, DPuddle, false);
                    Cyl(high, "PuddleB", new Vector3(x + radius * 0.5f, 0.008f, z + radius * 0.3f),
                        radius * 0.6f, 0.008f, DPuddle, false);
                }
            }
        }

        // ------------------------------------------------------------------
        // Props por tema
        // ------------------------------------------------------------------

        private static void BuildThemeProps(Transform structure, Transform high, MapTheme theme,
            float hx, float hz, float top, MapDefinition definition)
        {
            var spawns = new List<Vector3>();
            if (definition != null && definition.SpawnPoints != null)
            {
                foreach (var spawn in definition.SpawnPoints)
                    if (spawn != null) spawns.Add(spawn.transform.position);
            }

            float xEdge = hx - 3.4f;
            float zEdge = hz - 3.4f;

            for (int side = -1; side <= 1; side += 2)
            {
                for (float z = -zEdge + 2f; z <= zEdge - 2f; z += 8.5f)
                {
                    var pos = new Vector3(side * xEdge, 0f, z);
                    if (!Clear(pos, spawns, 4f)) continue;

                    if (theme == MapTheme.Kasbah)
                    {
                        PlaceIfFree(structure, PPot, pos, Hash(side, z, 1) * 360f, new Vector3(0.7f, 0.7f, 0.7f));
                        PlaceIfFree(structure, PSack, pos + new Vector3(-side * 1.1f, 0f, 0.9f), 0f, new Vector3(0.8f, 0.8f, 0.8f));
                        if (Hash(side, z, 2) > 0.5f)
                            PlaceIfFree(structure, PCrateStack, pos + new Vector3(0f, 0f, -1.4f), 20f, new Vector3(1f, 1f, 1f));
                    }
                    else if (theme == MapTheme.Metro9)
                    {
                        PlaceIfFree(structure, PBench, pos, side > 0 ? 270f : 90f, new Vector3(1f, 1f, 1f));
                        Instance(high, PExitSign, new Vector3(side * (hx - 0.62f), 2.6f, pos.z),
                            side > 0 ? 270f : 90f, "ExitSign");
                    }
                    else if (theme == MapTheme.Pier7)
                    {
                        PlaceIfFree(structure, PBarrel, pos, Hash(side, z, 3) * 360f, new Vector3(1f, 1f, 1f));
                        PlaceIfFree(structure, PPallet, pos + new Vector3(-side * 1.2f, 0f, 1.1f), 0f, new Vector3(1f, 1f, 1f));
                        PlaceIfFree(high, PRope, pos + new Vector3(0f, 0f, -1.3f), 0f, new Vector3(1f, 1f, 1f));
                    }
                    else
                    {
                        PlaceIfFree(structure, PBarrel, pos, Hash(side, z, 4) * 360f, new Vector3(1f, 1f, 1f));
                        PlaceIfFree(structure, PPallet, pos + new Vector3(-side * 1.3f, 0f, 0.8f), 10f, new Vector3(1f, 1f, 1f));
                        if (Hash(side, z, 5) > 0.55f)
                            PlaceIfFree(structure, PCrateStack, pos + new Vector3(0f, 0f, -1.5f), 15f, new Vector3(1f, 1f, 1f));
                    }
                }

                for (float x = -hx + 6f; x <= hx - 6f; x += 10f)
                {
                    var pos = new Vector3(x, 0f, side * zEdge);
                    if (!Clear(pos, spawns, 4f)) continue;

                    if (theme == MapTheme.Pier7)
                        PlaceIfFree(structure, PBollard, pos, 0f, Vector3.one);
                    else if (theme == MapTheme.Metro9)
                        PlaceIfFree(structure, PBench, pos, side > 0 ? 180f : 0f, Vector3.one);
                    else if (theme == MapTheme.Kasbah)
                        PlaceIfFree(structure, PSack, pos, Hash(x, side, 6) * 90f, Vector3.one);
                    else
                        PlaceIfFree(structure, PCrateStack, pos, Hash(x, side, 7) * 90f, Vector3.one);
                }
            }

            // Un punto de anclaje visual delante de cada base (sin tapar el spawn).
            if (theme == MapTheme.Foundry || theme == MapTheme.Pier7 || theme == MapTheme.Metro9)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (float z = -6f; z <= 6f; z += 6f)
                    {
                        var pos = new Vector3(side * (hx - 7f), 0f, z);
                        if (!Clear(pos, spawns, 5f)) continue;
                        PlaceIfFree(structure, PCrateStack, pos, 0f, Vector3.one);
                    }
                }
            }
        }

        private static void BuildMidFieldProps(Transform structure, Transform high, MapTheme theme,
            float hx, float hz, MapDefinition definition)
        {
            if (theme == MapTheme.Metro9) return;

            var spawns = new List<Vector3>();
            if (definition != null && definition.SpawnPoints != null)
                foreach (var spawn in definition.SpawnPoints)
                    if (spawn != null) spawns.Add(spawn.transform.position);

            float radius = Mathf.Min(hx, hz) * 0.56f;
            const int count = 8;

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + 0.35f;
                var pos = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                if (!Clear(pos, spawns, 5f)) continue;

                if (theme == MapTheme.Kasbah)
                {
                    PlaceIfFree(structure, PPot, pos, Hash(i, 2.2f, 71) * 360f, Vector3.one);
                    PlaceIfFree(structure, PSack, pos + new Vector3(1.1f, 0f, 0.6f), 0f, Vector3.one);
                }
                else if (theme == MapTheme.Pier7)
                {
                    PlaceIfFree(structure, PBarrel, pos, Hash(i, 4.4f, 73) * 360f, Vector3.one);
                    PlaceIfFree(structure, PPallet, pos + new Vector3(1.4f, 0f, -0.4f), 12f, Vector3.one);
                }
                else
                {
                    PlaceIfFree(structure, PPallet, pos, Hash(i, 6.6f, 75) * 360f, Vector3.one);
                    PlaceIfFree(structure, PBarrel, pos + new Vector3(1.3f, 0f, 0.9f), 0f, Vector3.one);
                }
            }
        }

        private static void PlaceIfFree(Transform parent, GameObject prefab, Vector3 position, float yaw, Vector3 scale)
        {
            if (prefab == null) return;

            // Apoya el prop en el suelo real (andén, muelle, cubierta…).
            if (!Physics.Raycast(position + Vector3.up * 3f, Vector3.down, out var ground, 8f, ~0,
                    QueryTriggerInteraction.Ignore))
                return;

            position.y = ground.point.y + 0.01f;

            float footprint = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)) * 1.1f;
            var size = new Vector3(footprint, footprint, footprint);
            var center = position + Vector3.up * (size.y * 0.5f + 0.05f);
            if (Physics.CheckBox(center, size * 0.45f, Quaternion.Euler(0f, yaw, 0f), ~0, QueryTriggerInteraction.Ignore)) return;

            var go = RATIXMapKit.Instance(parent, prefab, position, yaw, prefab.name);
            if (go != null) go.transform.localScale = scale;
        }

        private static bool Clear(Vector3 position, List<Vector3> spawns, float radius)
        {
            foreach (var spawn in spawns)
                if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(spawn.x, spawn.z)) < radius)
                    return false;

            return true;
        }

        private static float Hash(float a, float b, int seed)
        {
            unchecked
            {
                int h = Mathf.RoundToInt(a * 100f) * 73856093 ^ Mathf.RoundToInt(b * 100f) * 19349663 ^ seed * 83492791;
                h = (h ^ (h >> 13)) * 1274126177;
                return Mathf.Abs(h % 1000) / 1000f;
            }
        }

        // ------------------------------------------------------------------
        // Siluetas y atmósfera
        // ------------------------------------------------------------------

        private static void BuildSilhouettes(Transform structure, MapTheme theme, float hx, float hz, float top)
        {

            switch (theme)
            {
                case MapTheme.Foundry:
                    for (int i = -1; i <= 1; i++)
                    {
                        Cyl(structure, "Chimney" + i, new Vector3(i * 34f, 16f, hz + 22f), 2.2f, 32f, DConcreteDark, false);
                        Cyl(structure, "ChimneyBand" + i, new Vector3(i * 34f, 26f, hz + 22f), 2.35f, 0.6f, DDark, false);
                    }
                    Box(structure, "DistantBlockA", new Vector3(-hx - 26f, 7f, -hz - 18f), new Vector3(26f, 14f, 18f), DConcreteDark, false);
                    Box(structure, "DistantBlockB", new Vector3(hx + 30f, 10f, hz + 10f), new Vector3(22f, 20f, 24f), DConcreteDark, false);
                    Cyl(structure, "WaterTower", new Vector3(hx + 26f, 12f, -hz - 14f), 3f, 6f, DRust, false);
                    Cyl(structure, "WaterTowerLeg", new Vector3(hx + 26f, 4.5f, -hz - 14f), 2.4f, 9f, DDark, false);
                    break;

                case MapTheme.Kasbah:
                    for (int i = -2; i <= 2; i++)
                        RATIXMapKit.Sphere(structure, "Dune" + i, new Vector3(i * 28f, -2.2f, hz + 16f + Mathf.Abs(i) * 4f),
                            new Vector3(34f, 9f, 24f), DSand, false);
                    Box(structure, "Minaret", new Vector3(hx + 26f, 15f, hz + 24f), new Vector3(5f, 30f, 5f), DSand, false);
                    Box(structure, "MinaretTop", new Vector3(hx + 26f, 31f, hz + 24f), new Vector3(6.5f, 3f, 6.5f), DSand, false);
                    Cyl(structure, "DistantPalm", new Vector3(-hx - 20f, 7f, hz + 16f), 0.5f, 14f, DWoodDark, false);
                    break;

                case MapTheme.Pier7:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Box(structure, "CraneLeg" + i, new Vector3(i * 30f, 12f, hz + 26f), new Vector3(1.4f, 24f, 1.4f), DDark, false);
                        Box(structure, "CraneArm" + i, new Vector3(i * 24f, 24f, hz + 26f), new Vector3(26f, 1.2f, 1.2f), DDark, false);
                    }
                    Box(structure, "DistantWarehouse", new Vector3(-hx - 28f, 8f, -hz - 10f), new Vector3(30f, 16f, 22f), DConcreteDark, false);
                    Cyl(structure, "Silo", new Vector3(hx + 28f, 12f, -hz - 8f), 4f, 24f, DConcrete, false);
                    break;

                case MapTheme.Metro9:
                    for (int i = -2; i <= 2; i++)
                    {
                        Cyl(structure, "Tunnel" + i, new Vector3(i * 18f, 4f, hz + 12f), 4f, 6f, DDark, false,
                            Quaternion.Euler(90f, 0f, 0f));
                    }
                    break;
            }
        }

        private static void BuildAtmosphere(Transform ultra, MapTheme theme, float hx, float hz, float top)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(ultra, false);

            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 16f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.05f);
            main.startColor = theme == MapTheme.Kasbah
                ? new Color(0.9f, 0.8f, 0.62f, 0.4f)
                : new Color(0.8f, 0.85f, 0.95f, 0.32f);
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = 14f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(hx * 1.8f, Mathf.Max(3f, top - 1f), hz * 1.8f);

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.06f, 0.02f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = DustMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.alignment = ParticleSystemRenderSpace.View;
        }

        private static Material dustMaterial;

        private static Material DustMaterial()
        {
            if (dustMaterial != null) return dustMaterial;

            string path = DetailMaterials + "/D_Dust.mat";
            dustMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (dustMaterial == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                dustMaterial = new Material(shader);
                AssetDatabase.CreateAsset(dustMaterial, path);
            }

            dustMaterial.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.55f));
            dustMaterial.SetFloat("_Surface", 1f);
            dustMaterial.SetFloat("_Blend", 0f);
            dustMaterial.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            dustMaterial.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            dustMaterial.SetFloat("_ZWrite", 0f);
            dustMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            dustMaterial.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(dustMaterial);
            return dustMaterial;
        }

        // ------------------------------------------------------------------
        // Luz, cielo y postprocesado
        // ------------------------------------------------------------------

        private static void TuneLighting(Transform mapRoot, MapDefinition definition, MapTheme theme)
        {
            var lighting = mapRoot.Find("Lighting");

            Light sun = null;
            Light fill = null;
            Volume volume = null;

            if (lighting != null)
            {
                foreach (var light in lighting.GetComponentsInChildren<Light>(true))
                {
                    if (light.type != LightType.Directional) continue;
                    if (sun == null) sun = light;
                    else fill = light;
                }

                volume = lighting.GetComponentInChildren<Volume>(true);
            }

            Color sunColor = new Color(1f, 0.94f, 0.86f);
            Color fillColor = new Color(0.6f, 0.7f, 0.86f);
            float sunIntensity = 2.1f;
            float fillIntensity = 0.9f;
            float fogDensity = 0.0042f;
            Color fogColor = new Color(0.17f, 0.21f, 0.26f);
            Color skyTint = new Color(0.42f, 0.52f, 0.66f);
            Color groundColor = new Color(0.13f, 0.15f, 0.18f);
            float exposure = 0.95f;
            float temperature = 0f;
            float ambient = 1f;
            float sunPitch = 30f;
            float sunYaw = 25f;
            Color ambientColor = new Color(0.33f, 0.37f, 0.43f);
            bool flatAmbient = true;

            switch (theme)
            {
                case MapTheme.Kasbah:
                    sunColor = new Color(1f, 0.82f, 0.62f);
                    fillColor = new Color(0.55f, 0.62f, 0.8f);
                    sunIntensity = 2.4f;
                    fillIntensity = 0.7f;
                    fogDensity = 0.0022f;
                    fogColor = new Color(0.55f, 0.46f, 0.37f);
                    skyTint = new Color(0.66f, 0.6f, 0.62f);
                    groundColor = new Color(0.36f, 0.29f, 0.22f);
                    exposure = 1f;
                    temperature = 16f;
                    ambient = 0.45f;
                    ambientColor = new Color(0.42f, 0.35f, 0.28f);
                    sunPitch = 24f;
                    sunYaw = 35f;
                    break;

                case MapTheme.Pier7:
                    sunColor = new Color(0.92f, 0.96f, 1f);
                    fillColor = new Color(0.5f, 0.62f, 0.78f);
                    sunIntensity = 2.4f;
                    fillIntensity = 0.95f;
                    fogDensity = 0.0045f;
                    fogColor = new Color(0.45f, 0.52f, 0.58f);
                    skyTint = new Color(0.55f, 0.65f, 0.78f);
                    groundColor = new Color(0.15f, 0.19f, 0.23f);
                    exposure = 1f;
                    temperature = -8f;
                    ambient = 0.42f;
                    ambientColor = new Color(0.3f, 0.35f, 0.42f);
                    sunPitch = 28f;
                    sunYaw = 20f;
                    break;

                case MapTheme.Metro9:
                    sunIntensity = 0.25f;
                    fillIntensity = 0.35f;
                    fogDensity = 0.008f;
                    fogColor = new Color(0.14f, 0.16f, 0.19f);
                    skyTint = new Color(0.26f, 0.31f, 0.36f);
                    groundColor = new Color(0.06f, 0.07f, 0.08f);
                    exposure = 1f;
                    temperature = -14f;
                    ambient = 0.9f;
                    ambientColor = new Color(0.24f, 0.27f, 0.32f);
                    sunPitch = 55f;
                    flatAmbient = true;
                    break;
            }

            if (sun != null)
            {
                sun.color = sunColor;
                sun.intensity = sunIntensity;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.92f;
                sun.transform.rotation = Quaternion.Euler(sunPitch, sunYaw, 0f);
            }

            if (fill != null)
            {
                fill.color = fillColor;
                fill.intensity = fillIntensity;
                fill.shadows = LightShadows.None;
                fill.transform.rotation = Quaternion.Euler(24f, sunYaw + 180f, 0f);
            }

            RenderSettings.ambientMode = flatAmbient ? AmbientMode.Flat : AmbientMode.Skybox;
            if (flatAmbient) RenderSettings.ambientLight = ambientColor;
            RenderSettings.ambientIntensity = ambient;
            RenderSettings.reflectionIntensity = 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.fogColor = fogColor;

            var skybox = RenderSettings.skybox;
            if (skybox != null)
            {
                if (skybox.HasProperty("_SkyTint")) skybox.SetColor("_SkyTint", skyTint);
                if (skybox.HasProperty("_GroundColor")) skybox.SetColor("_GroundColor", groundColor);
                if (skybox.HasProperty("_AtmosphereThickness")) skybox.SetFloat("_AtmosphereThickness", theme == MapTheme.Metro9 ? 0.6f : theme == MapTheme.Kasbah ? 1f : 0.88f);
                if (skybox.HasProperty("_Exposure")) skybox.SetFloat("_Exposure", exposure);
                if (skybox.HasProperty("_SunSize")) skybox.SetFloat("_SunSize", 0.022f);
                EditorUtility.SetDirty(skybox);
            }

            if (volume == null) return;

            // Los builders antiguos asignaban volume.profile (copia en memoria).
            // Se recupera el VolumeProfile que vive en disco junto a la escena.
            if (volume.sharedProfile == null)
            {
                string directory = System.IO.Path.GetDirectoryName(SceneManager.GetActiveScene().path);
                var guids = AssetDatabase.FindAssets("t:VolumeProfile", new[] { directory });
                if (guids.Length > 0)
                {
                    volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(
                        AssetDatabase.GUIDToAssetPath(guids[0]));
                    EditorUtility.SetDirty(volume);
                }
            }

            if (volume.sharedProfile == null) return;

            var profile = volume.sharedProfile;

            var bloom = Profile<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(theme == MapTheme.Metro9 ? 0.6f : 0.7f);
            bloom.scatter.Override(0.62f);
            bloom.highQualityFiltering.Override(true);

            var tonemapping = Profile<Tonemapping>(profile);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            var color = Profile<ColorAdjustments>(profile);
            color.active = true;
            color.postExposure.Override(theme == MapTheme.Metro9 ? 0.65f : 0.5f);
            color.contrast.Override(theme == MapTheme.Metro9 ? 10f : 12f);
            color.saturation.Override(-6f);

            var vignette = Profile<Vignette>(profile);
            vignette.active = true;
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.5f);

            var grain = Profile<FilmGrain>(profile);
            grain.active = true;
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.1f);
            grain.response.Override(0.7f);

            var ca = Profile<ChromaticAberration>(profile);
            ca.active = true;
            ca.intensity.Override(0.06f);

            var white = Profile<WhiteBalance>(profile);
            white.active = true;
            white.temperature.Override(temperature);

            EditorUtility.SetDirty(profile);
        }

        private static T Profile<T>(VolumeProfile profile) where T : VolumeComponent
        {
            return RATIXMapKit.EnsureProfileComponent<T>(profile);
        }

        // ------------------------------------------------------------------
        // Menú de pausa
        // ------------------------------------------------------------------

        public static void EnsurePauseMenu(Transform mapRoot)
        {
            if (mapRoot == null) return;

            var hud = FindSceneRoot(mapRoot.gameObject.scene, "HUD");
            if (hud != null && hud.Find("PauseMenu") != null) return;

            EnsureEventSystem();

            if (hud == null)
            {
                var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                hud = canvasGo.transform;
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
            }

            Color window = Hex(0x0F1929);
            Color card = Hex(0x16222F);
            Color cardAlt = Hex(0x1D2C3A);
            Color accent = Hex(0x5B9FB8);
            Color accentDeep = Hex(0x1F6180);
            Color text = Hex(0xEAF5FA);
            Color muted = Hex(0x93A2B5);

            var root = new GameObject("PauseMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var rootRect = (RectTransform)root.transform;
            rootRect.SetParent(hud, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var rootCanvas = root.GetComponent<Canvas>();
            rootCanvas.overrideSorting = true;
            rootCanvas.sortingOrder = 50;

            var rootScaler = root.GetComponent<CanvasScaler>();
            rootScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            rootScaler.referenceResolution = new Vector2(1920f, 1080f);
            rootScaler.matchWidthOrHeight = 0.5f;

            var panel = CreateRect(root.transform, "Panel", 1920f, 1080f);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.offsetMin = Vector2.zero;
            panel.offsetMax = Vector2.zero;
            var backdrop = panel.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0f, 0f, 0f, 0.74f);
            backdrop.raycastTarget = true;

            var windowRect = CreateRect(panel, "Window", 760f, 520f);
            windowRect.anchorMin = windowRect.anchorMax = new Vector2(0.5f, 0.5f);
            windowRect.pivot = new Vector2(0.5f, 0.5f);
            windowRect.anchoredPosition = Vector2.zero;
            var windowImage = windowRect.gameObject.AddComponent<Image>();
            windowImage.sprite = LoadSprite("ui_round_lg");
            windowImage.type = Image.Type.Sliced;
            windowImage.pixelsPerUnitMultiplier = 1f;
            windowImage.color = window;

            var header = CreateRect(windowRect, "Header", 760f, 6f);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 6f);
            header.anchoredPosition = Vector2.zero;
            var headerImage = header.gameObject.AddComponent<Image>();
            headerImage.color = accent;
            headerImage.raycastTarget = false;

            AddText(windowRect, "Title", "PAUSED", 32f, 448f, 600f, 48f, 34f, text, TextAlignmentOptions.Left, true, "pause.title");
            AddText(windowRect, "Subtitle", "RATIX", 32f, 412f, 400f, 28f, 15f, accent, TextAlignmentOptions.Left, true, null);

            var resume = AddButton(windowRect, "ResumeButton", "RESUME", 32f, 300f, 696f, 64f, accentDeep, text, 22f, "pause.resume");
            AddButton(windowRect, "ExitButton", "EXIT TO LOBBY", 32f, 48f, 696f, 64f, cardAlt, text, 20f, "pause.exit");

            var row = CreateRect(windowRect, "QualityRow", 696f, 92f);
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.sizeDelta = new Vector2(0f, 92f);
            row.anchoredPosition = new Vector2(0f, 136f);
            var rowImage = row.gameObject.AddComponent<Image>();
            rowImage.sprite = LoadSprite("ui_round_sm");
            rowImage.type = Image.Type.Sliced;
            rowImage.pixelsPerUnitMultiplier = 1f;
            rowImage.color = card;
            rowImage.raycastTarget = false;

            AddText(row, "Label", "GRAPHICS", 20f, 52f, 320f, 30f, 16f, muted, TextAlignmentOptions.Left, true, "pause.quality");
            AddText(row, "Hint", "QUALITY", 20f, 22f, 320f, 24f, 13f, muted, TextAlignmentOptions.Left, false, "pause.quality_hint");

            var chip = CreateRect(row, "QualityChip", 220f, 44f);
            chip.anchorMin = new Vector2(1f, 0.5f);
            chip.anchorMax = new Vector2(1f, 0.5f);
            chip.pivot = new Vector2(1f, 0.5f);
            chip.anchoredPosition = new Vector2(-24f, 0f);
            var chipImage = chip.gameObject.AddComponent<Image>();
            chipImage.sprite = LoadSprite("ui_round_sm");
            chipImage.type = Image.Type.Sliced;
            chipImage.pixelsPerUnitMultiplier = 1f;
            chipImage.color = accentDeep;
            var chipButton = chip.gameObject.AddComponent<Button>();
            chipButton.targetGraphic = chipImage;
            var chipLabel = AddText(chip, "Label", "LOW", 0f, 0f, 220f, 44f, 18f, text, TextAlignmentOptions.Center, true, null);
            var qualityChip = chip.gameObject.AddComponent<QualityChip>();
            var chipSerialized = new SerializedObject(qualityChip);
            chipSerialized.FindProperty("label").objectReferenceValue = chipLabel;
            chipSerialized.FindProperty("applyImmediately").boolValue = true;
            chipSerialized.ApplyModifiedPropertiesWithoutUndo();

            AddText(windowRect, "Hint", "ESC · RESUME", 32f, 16f, 400f, 22f, 12f, muted, TextAlignmentOptions.Left, false, "pause.hint");

            var pauseMenu = root.AddComponent<MapPauseMenu>();
            var serialized = new SerializedObject(pauseMenu);
            serialized.FindProperty("panel").objectReferenceValue = panel.gameObject;
            serialized.FindProperty("qualityChip").objectReferenceValue = qualityChip;
            serialized.FindProperty("resumeButton").objectReferenceValue = resume.GetComponent<Button>();
            serialized.FindProperty("exitButton").objectReferenceValue = windowRect.Find("ExitButton").GetComponent<Button>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
            Debug.Log("[RATIX] Menú de pausa creado en " + mapRoot.name + ".");
        }

        private static Transform FindSceneRoot(Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == name) return go.transform;

            return null;
        }

        private static void EnsureEventSystem()
        {            var existing = Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (existing != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetAsLastSibling();
        }

        private static RectTransform CreateRect(Transform parent, string name, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static TMP_Text AddText(Transform parent, string name, string content, float x, float y,
            float width, float height, float size, Color color, TextAlignmentOptions alignment, bool bold, string key)
        {
            var rect = CreateRect(parent, name, width, height);
            rect.anchoredPosition = new Vector2(x, y);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = LoadFont();
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;

            if (!string.IsNullOrEmpty(key))
            {
                var localizer = rect.gameObject.AddComponent<TextLocalizer>();
                localizer.SetKey(key);
            }

            return text;
        }

        private static GameObject AddButton(Transform parent, string name, string label, float x, float y,
            float width, float height, Color background, Color labelColor, float size, string key)
        {
            var rect = CreateRect(parent, name, width, height);
            rect.anchoredPosition = new Vector2(x, y);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = background;
            image.sprite = LoadSprite("ui_round_sm");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 1f;
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            AddText(rect, "Label", label, 0f, 0f, width, height, size, labelColor, TextAlignmentOptions.Center, true, key);
            return rect.gameObject;
        }

        private static Sprite LoadSprite(string file)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UIFolder + file + ".png");
            if (sprite == null) Debug.LogWarning("[RATIX] Falta el sprite " + UIFolder + file + ".png");
            return sprite;
        }

        private static TMP_FontAsset LoadFont()
        {
            if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;

            var guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (var guid in guids)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (font != null) return font;
            }

            return null;
        }

        private static Color Hex(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }
    }
}
